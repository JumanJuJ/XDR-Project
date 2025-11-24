using Microsoft.Extensions.Logging;
using PacketDotNet;
using SharpPcap;
using SharpPcap.LibPcap;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CreatingCaptureFile
{
    public class Program
    {
        private static CaptureFileWriterDevice? captureWriter;
        private static LibPcapLiveDevice? globalDevice;
        private static int packetIndex = 0;
        private static int cycleCounter = 0;

        // Conversione pcap -> json usando lo script bash
        private static async Task Converter()
        {
            var scriptPath = Environment.GetEnvironmentVariable("XDR_SCRIPT_PATH") ?? "/usr/local/bin/scripts";
            var scriptFile = Path.Combine(scriptPath, "jsonConverter.sh");
            string scriptCommand = File.ReadAllText(scriptFile);

            //await scriptCommand.Bash();
            var task = scriptCommand.Bash();
            //chiamata sincrona
            task.GetAwaiter().GetResult();


            Log.WriteLog("Conversion pcap -> json completed");
        }

        public static void Main()
        {
            Console.WriteLine("XDR Agent started...");
            Log.WriteLog("XDR Agent started");

            while (true)
            {
                try
                {
                    RunCycle();
                }
                catch (Exception ex)
                {
                    Log.WriteLog($"Unexpected exception in cycle: {ex}", "ERROR");
                }

                // pausa tra cicli (millisecondi)
                Thread.Sleep(1000);
            }
        }

        private static void RunCycle()
        {
            int windowSeconds = 30;

            var basePath = Environment.GetEnvironmentVariable("XDR_PCAP_PATH") ?? "/var/captures";
            Directory.CreateDirectory(basePath);

            var pcapFile = Path.Combine(basePath, "out.pcap");
            var jsonFile = Path.Combine(basePath, "out.json");

            Log.WriteLog("Starting new capture window");

            // Start capture
            StartCapture(pcapFile);

            // Capture for windowSeconds
            Thread.Sleep(windowSeconds * 1000);

            // Stop capture (+ close writer)
            StopCapture();

            // Convert pcap to json
            Converter();
            string json = File.ReadAllText("/var/captures/out.json");
            Console.WriteLine(json);

            // Send json to manager
            // SendJsonToManager(jsonFile);

            // Cleanup
            if (File.Exists(pcapFile))
                File.Delete(pcapFile);

            if (File.Exists(jsonFile))
                File.Delete(jsonFile);



            cycleCounter++;
            Log.WriteLog($"Cycle {cycleCounter} completed successfully");
        }

        private static void StartCapture(string pcapFile)
        {
            var devices = LibPcapLiveDeviceList.Instance;
            if (devices.Count == 0)
            {
                Log.WriteLog("devices found", "ERROR");
                throw new InvalidOperationException("No capture devices found");
            }

   
            //selezione statica del device su eth0
            var device = devices.FirstOrDefault(d => d.Name.Contains("eth0")) ?? devices[0];

            device.OnPacketArrival += device_OnPacketArrival;

            captureWriter = new CaptureFileWriterDevice(pcapFile);
            captureWriter.Open(new DeviceConfiguration());


            device.Open();
            device.StartCapture();

            globalDevice = device; // salvo il device nella variabile globale
            Log.WriteLog($"Capture started on {device.Name}");
        }

        private static void StopCapture()
        {
            if (globalDevice != null)
            {
                globalDevice.StopCapture();
                globalDevice.Close();
                Log.WriteLog("Device capture stopped");
            }

            if (captureWriter != null)
            {
                captureWriter.Close();
                Log.WriteLog("Writer closed");
            }
        }

        private static void device_OnPacketArrival(object sender, PacketCapture e)
        {
            // forziamo header ethernet
            var rawPacket = e.GetPacket();

            var ethernetRaw = new RawCapture(
                LinkLayers.Ethernet,
                rawPacket.Timeval,
                rawPacket.Data
            );

            captureWriter?.Write(ethernetRaw);

            Log.WriteLog($"Packet dumped to file, len={rawPacket.Data.Length}");
            Console.WriteLine("Packet dumped to file.");

            if (rawPacket.LinkLayerType == LinkLayers.Ethernet)
            {
                var packet = Packet.ParsePacket(rawPacket.LinkLayerType, rawPacket.Data);
                var ethernetPacket = (EthernetPacket)packet;

                Console.WriteLine("{0} At: {1}:{2}: MAC:{3} -> MAC:{4}",
                                  packetIndex,
                                  rawPacket.Timeval.Date.ToString(),
                                  rawPacket.Timeval.Date.Millisecond,
                                  ethernetPacket.SourceHardwareAddress,
                                  ethernetPacket.DestinationHardwareAddress);

                packetIndex++;

                Log.WriteLog(
                    $"{packetIndex} At: {rawPacket.Timeval.Date:yyyy-MM-dd HH:mm:ss}:{rawPacket.Timeval.Date.Millisecond} " +
                    $"MAC:{ethernetPacket.SourceHardwareAddress} -> " +
                    $"MAC:{ethernetPacket.DestinationHardwareAddress}"
                );
            }

        }
    }
}

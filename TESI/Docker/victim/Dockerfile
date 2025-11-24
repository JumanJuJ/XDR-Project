### STAGE 1: BUILD .NET (compilazione)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

COPY Backend/XDR-Agent/XDR-Agent/XDR-Agent.csproj ./XDR-Agent/

# 2) Ripristino i pacchetti NuGet
#RUN dotnet restore "Backend/XDR-Agent/XDR-Agent/XDR-Agent.csproj"

# 3) copio il sorgente del progetto
COPY Backend/XDR-Agent/XDR-Agent ./XDR-Agent/
# 4) cartella del progetto
WORKDIR /src/XDR-Agent

# 5) Compilo e pubblico in modalità Release
RUN dotnet publish -c Release -o /app/published


### STAGE 2: RUNTIME (immagine finale)
FROM mcr.microsoft.com/dotnet/runtime:8.0

# Installo il necessario per l'agent
RUN apt-get update && \
    apt-get install -y \
        ca-certificates \
        curl \
        iputils-ping \
        tcpdump \
        libpcap0.8 \
        bash \
        tshark \
    && rm -rf /var/lib/apt/lists/*

RUN mkdir -p usr/local/bin/scripts/

WORKDIR /app

COPY --from=build /app/published/ ./XDR-Agent
COPY Backend/XDR-Agent/bashScripts /usr/local/bin/scripts/   
RUN chmod +x /usr/local/bin/scripts/*.sh || true
RUN mkdir -p /var/log/XDR && mkdir -p /var/captures

ENV XDR_LOG_PATH=/var/log/XDR
ENV XDR_PCAP_PATH=/var/captures
ENV XDR_SCRIPT_PATH=/usr/local/bin/scripts
ENV XDR_MODE=live


CMD ["dotnet", "/app/XDR-Agent/XDR-Agent.dll", "--mode", "live"]

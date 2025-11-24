FROM kalilinux/kali-rolling

#RUN apt-get update

WORKDIR /attacks
COPY attacks/ /attacks/

RUN apt-get update && \
    apt-get install -y \
        ca-certificates \
        curl \
        iputils-ping \
        tcpdump \
        libpcap0.8 \
    && rm -rf /var/lib/apt/lists/*

CMD ["sleep", "infinity"]

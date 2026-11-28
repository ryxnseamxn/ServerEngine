import socket, sys, time, statistics
mode, host = sys.argv[1], sys.argv[2]
s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
if mode == "server":
    s.bind(("0.0.0.0", 9999))
    while True:
        d, a = s.recvfrom(2048); s.sendto(d, a)
s.settimeout(1); payload = b"x" * 120; rtts = []; lost = 0
for i in range(20000):
    t = time.perf_counter_ns(); s.sendto(payload, (host, 9999))
    try: s.recvfrom(2048); rtts.append((time.perf_counter_ns() - t) / 1000)
    except socket.timeout: lost += 1
rtts.sort(); q = lambda p: rtts[int(len(rtts) * p)]
print(f"udp_rtt_us p50={q(.5):.0f} p99={q(.99):.0f} p999={q(.999):.0f} lost={lost}")

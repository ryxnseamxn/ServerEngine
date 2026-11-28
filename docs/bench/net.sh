#!/bin/sh
# Game-side endpoint ("srv") runs under $1; the load generator always runs under runc.
RT=$1; D="docker run --rm --network bench"
docker rm -f srv >/dev/null 2>&1
docker run -d --name srv --network bench --runtime=$RT nettool sh -c 'iperf3 -s -D; python3 /udp_rtt.py server x' >/dev/null
sleep 3
echo "== $RT"
$D nettool python3 /udp_rtt.py client srv
$D nettool iperf3 -c srv -t 8 -J | python3 -c 'import json,sys;j=json.load(sys.stdin);print("tcp_gbps", round(j["end"]["sum_received"]["bits_per_second"]/1e9,2))'
# game-like: 200-byte datagrams at 50 Mbit/s (~31k pkt/s) and an uncapped small-packet flood
for b in 50M 0; do
$D nettool iperf3 -c srv -u -l 200 -b $b -t 8 -J | python3 -c "import json,sys;s=json.load(sys.stdin)['end']['sum'];print('udp200 b=$b', 'mbps',round(s['bits_per_second']/1e6,1),'pps',int(s['packets']/s['seconds']),'loss%',round(s['lost_percent'],2),'jitter_ms',round(s['jitter_ms'],3))"
done
docker rm -f srv >/dev/null

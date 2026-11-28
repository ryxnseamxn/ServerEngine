#!/bin/sh
# Paper server under runtime $1: report Paper's own startup time, then pre-generate a fixed square of chunks.
RT=$1; N=mc-$RT-$$
docker volume rm -f $N >/dev/null 2>&1
docker run -d --name $N --runtime=$RT --cpus=4 --memory=4g -v $N:/data \
  -e EULA=TRUE -e TYPE=PAPER -e VERSION=1.21.4 -e MEMORY=3G -e ONLINE_MODE=false \
  -e SEED=8675309 -e MODRINTH_PROJECTS=chunky -e LEVEL_TYPE=minecraft:normal \
  itzg/minecraft-server:java21 >/dev/null
for i in $(seq 1 300); do docker logs $N 2>&1 | grep -q 'Done (' && break; sleep 2; done
start=$(docker logs $N 2>&1 | grep -o 'Done ([0-9.]*s)' | head -1)
docker exec $N rcon-cli chunky radius 320 >/dev/null
docker exec $N rcon-cli chunky start >/dev/null
for i in $(seq 1 600); do docker logs $N 2>&1 | grep -q 'Task finished for world' && break; sleep 2; done
gen=$(docker logs $N 2>&1 | grep -o 'Task finished for world.*' | head -1)
echo "== $RT startup: $start | $gen"
docker rm -f $N >/dev/null; docker volume rm -f $N >/dev/null

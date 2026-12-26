#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
offline_compose() {
    docker compose -f docker-compose.yml -f scripts/offline.yml "$@"
}
restore_portal() {
    docker compose up --no-build --pull never -d --wait
}
trap restore_portal EXIT
offline_compose down
offline_compose up --no-build --pull never -d --wait
for network in $(docker inspect -f '{{range $name, $_ := .NetworkSettings.Networks}}{{$name}} {{end}}' $(offline_compose ps -q)); do
    test "$(docker network inspect -f '{{.Internal}}' "$network")" = true
done
ip=$(docker inspect -f '{{range .NetworkSettings.Networks}}{{.IPAddress}} {{end}}' "$(offline_compose ps -q angular-app)" | cut -d' ' -f1)
(cd web-iot-management && OFFLINE_ORIGIN="http://$ip:4200" npm run e2e)

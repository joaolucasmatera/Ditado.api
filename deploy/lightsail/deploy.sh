#!/usr/bin/env bash
set -euo pipefail
umask 077
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"

compose=(docker compose --env-file "${1:-release.env}" --file compose.yml)
"${compose[@]}" config --quiet
"${compose[@]}" pull api frontend router
"${compose[@]}" up --detach --wait --wait-timeout 180 mysql

mkdir -p backups
backup="backups/ditado-$(date -u +%Y%m%dT%H%M%S%N).sql"
"${compose[@]}" exec -T mysql sh -ec \
  'export MYSQL_PWD="$MYSQL_ROOT_PASSWORD"; exec mysqldump -uroot --single-transaction --no-tablespaces --set-gtid-purged=OFF "$MYSQL_DATABASE"' \
  > "$backup.partial"
test -s "$backup.partial"
mv -- "$backup.partial" "$backup"

"${compose[@]}" up --detach --wait --wait-timeout 180
"${compose[@]}" restart frontend
for attempt in {1..60}; do
  status=$(curl --silent --max-time 3 --output /dev/null --write-out '%{http_code}' \
    http://127.0.0.1:8081/api/Alunos/meus-ditados || true)
  if [[ "$status" == 401 ]]; then
    curl --fail --silent --show-error --max-time 5 --output /dev/null http://127.0.0.1:8081/
    printf 'Frontend acessível em loopback. API protegida retornou HTTP 401. Backup: %s\n' "$backup"
    exit 0
  fi
  sleep 2
done
printf 'A API não ficou pronta. Confira docker compose logs api e preserve o backup %s.\n' "$backup" >&2
exit 1

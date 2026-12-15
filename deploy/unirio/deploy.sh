#!/usr/bin/env bash
set -euo pipefail
umask 077
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"

arquivo=${1:?Informe o arquivo de configuração candidato. Use pull-release.sh para atualizar.}
compose=(docker compose --env-file "$arquivo" --file compose.yml)
"${compose[@]}" config --quiet
"${compose[@]}" pull frontend api router
"${compose[@]}" up -d --wait --wait-timeout 240 mysql

mkdir -p backups
backup="backups/ditado-$(date -u +%Y%m%dT%H%M%S%N).sql.gz"
trap 'rm -f -- "$backup.partial"' EXIT
"${compose[@]}" exec -T mysql sh -ec \
    'export MYSQL_PWD="$MYSQL_ROOT_PASSWORD"; exec mysqldump --protocol=tcp -h 127.0.0.1 -P 2206 -uroot --single-transaction --no-tablespaces --set-gtid-purged=OFF --routines --events --databases "$MYSQL_DATABASE"' |
    gzip -1 > "$backup.partial"
test -s "$backup.partial"
gzip -t "$backup.partial"
mv -- "$backup.partial" "$backup"
printf 'Backup anterior ao deploy: %s\n' "$backup"

"${compose[@]}" up -d --wait --wait-timeout 240

host=$(sed -n 's/^DITADO_BIND=//p' "$arquivo")
if [[ -z "$host" || "$host" == 0.0.0.0 ]]; then host=127.0.0.1; fi
for tentativa in {1..90}; do
    status=$(curl -sS --max-time 3 -o /dev/null -w '%{http_code}' \
        "http://$host:6060/api/Alunos/meus-ditados" 2>/dev/null || true)
    if [[ "$status" == 401 ]]; then
        pagina=$(curl -fsS --max-time 5 "http://$host:5173/login")
        if ! grep -Fq '<base href="/pt-br/projeto/ditado/">' <<< "$pagina"; then
            echo 'O frontend não está preparado para o subcaminho institucional.' >&2
            exit 1
        fi
        echo 'Frontend no subcaminho esperado e API protegida acessível.'
        exit 0
    fi
    sleep 2
done
echo 'A API não ficou pronta. Consulte os logs e preserve o backup.' >&2
exit 1

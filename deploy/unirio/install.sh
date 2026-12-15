#!/usr/bin/env bash
set -euo pipefail
umask 077

[[ $EUID -eq 0 ]] || { echo 'Execute sudo bash install.sh.' >&2; exit 1; }
[[ $(uname -m) == x86_64 ]] || { echo 'As imagens aprovadas exigem Linux amd64 (x86_64).' >&2; exit 1; }
for comando in curl docker flock gzip openssl systemctl; do command -v "$comando" >/dev/null; done
docker compose version
docker info --format '{{.ServerVersion}}' >/dev/null

origem=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)
destino=/opt/ditado-unirio
install -d -m 0700 "$destino" "$destino/backups"
if [[ "$origem" != "$destino" ]]; then
    install -m 0755 "$origem"/{deploy.sh,pull-release.sh,install.sh} "$destino/"
    install -m 0644 "$origem"/{compose.yml,frontend.nginx.conf,apache.example.conf,release.env.example} "$destino/"
    install -m 0644 "$origem"/{ditado-unirio-release.service,ditado-unirio-release.timer,README.md} "$destino/"
fi

if [[ ! -e "$destino/release.env" ]]; then
    if docker volume inspect ditado-unirio_mysql-data >/dev/null 2>&1; then
        echo 'Existe um volume de produção. Recupere release.env antes de continuar.' >&2
        exit 1
    fi
    docker pull --platform linux/amd64 mysql:8.4
    mysql_image=$(docker image inspect mysql:8.4 --format '{{index .RepoDigests 0}}')
    [[ "$mysql_image" =~ ^(docker\.io/library/)?mysql@sha256:[a-f0-9]{64}$ ]] || { echo 'Digest do MySQL inválido.' >&2; exit 1; }
    temporario=$(mktemp "$destino/release.env.XXXXXX")
    trap 'rm -f -- "$temporario"' EXIT
    grep -Ev '^(MYSQL_IMAGE|MYSQL_PASSWORD|MYSQL_ROOT_PASSWORD|JWT_SECRET|ROUTER_KEY)=' \
        "$origem/release.env.example" > "$temporario"
    printf 'MYSQL_IMAGE=%s\n' "$mysql_image" >> "$temporario"
    for chave in MYSQL_PASSWORD MYSQL_ROOT_PASSWORD JWT_SECRET ROUTER_KEY; do
        segredo=$(openssl rand -hex 32)
        printf '%s=%s\n' "$chave" "$segredo" >> "$temporario"
    done
    mv -- "$temporario" "$destino/release.env"
fi
chmod 0600 "$destino/release.env"

install -m 0644 "$destino"/ditado-unirio-release.{service,timer} /etc/systemd/system/
systemctl daemon-reload
echo 'Instalação preparada. Primeiro deploy: sudo systemctl start ditado-unirio-release.service'
echo 'O instalador não ativa nem inicia o timer.'

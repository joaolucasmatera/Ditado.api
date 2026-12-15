#!/usr/bin/env bash
set -euo pipefail
umask 077
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"

url=https://raw.githubusercontent.com/joaolucasmatera/Ditado.api/master/deploy/unirio/producao.env
exec 9>.release.lock
flock -n 9 || { echo 'Já há uma operação em andamento.'; exit 1; }
[[ -f release.env ]] || { echo 'Execute o instalador antes de aplicar uma release.' >&2; exit 1; }

candidate=$(mktemp ./release.env.next.XXXXXX)
manifest=$(mktemp ./manifesto.next.XXXXXX)
trap 'rm -f -- "$candidate" "$manifest"' EXIT

case "${1:-}" in
    ""|--reaplicar)
        if [[ -e .release-pending ]]; then
            echo 'A release anterior requer inspeção. Veja o README e o journal do serviço.' >&2
            exit 1
        fi
        if [[ "${1:-}" == --reaplicar ]]; then
            grep -E '^(API|FRONTEND|ROUTER)_IMAGE=' release.env > "$manifest"
        else
            curl -fsS --connect-timeout 10 --max-time 30 --max-filesize 4096 --output "$manifest" "$url"
        fi
        ;;
    --rollback)
        [[ -f release.previous ]] || { echo 'Não há versão anterior registrada.' >&2; exit 1; }
        cp -- release.previous "$manifest"
        ;;
    *)
        echo 'Uso: pull-release.sh [--rollback|--reaplicar]' >&2
        exit 2
        ;;
esac

declare -A images
while IFS= read -r linha || [[ -n "$linha" ]]; do
    [[ "$linha" =~ ^(API|FRONTEND|ROUTER)_IMAGE=ghcr\.io/joaolucasmatera/ditado-lightsail-(api|frontend|router)@sha256:[a-f0-9]{64}$ ]] ||
        { echo 'Manifesto inválido.' >&2; exit 1; }
    servico=${BASH_REMATCH[1]}
    [[ "${servico,,}" == "${BASH_REMATCH[2]}" && ! ${images[$servico]+existe} ]] ||
        { echo 'Serviço duplicado ou incompatível no manifesto.' >&2; exit 1; }
    images[$servico]=$linha
done < "$manifest"
[[ ${#images[@]} -eq 3 ]] || { echo 'O manifesto precisa definir três imagens.' >&2; exit 1; }

# Segredos e configuração do host ficam no release.env; apenas imagens são trocadas.
sed -E '/^(API|FRONTEND|ROUTER)_IMAGE=/d' release.env > "$candidate"
printf '%s\n' "${images[API]}" "${images[FRONTEND]}" "${images[ROUTER]}" >> "$candidate"

if [[ -z "${1:-}" ]]; then
    if cmp -s <(grep -E '^(API|FRONTEND|ROUTER)_IMAGE=' release.env | sort) <(sort "$manifest"); then
        echo 'Produção já usa as imagens aprovadas.'
        exit 0
    fi
    if [[ $(grep -Ec '^(API|FRONTEND|ROUTER)_IMAGE=' release.env) -eq 3 ]]; then
        grep -E '^(API|FRONTEND|ROUTER)_IMAGE=' release.env > release.previous
    fi
fi

cp -- "$manifest" .release-pending
bash deploy.sh "$candidate"
mv -- "$candidate" release.env
rm -- .release-pending
echo 'Release da UNIRIO aplicada.'

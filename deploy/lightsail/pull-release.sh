#!/usr/bin/env bash
set -euo pipefail
umask 077
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"

# A fixed path and branch keep promotion in the repository's PR process.
url=https://raw.githubusercontent.com/joaolucasmatera/Ditado.api/development/deploy/lightsail/homologacao.env
exec 9>.pull-release.lock
flock -n 9 || exit 0

if [[ -e .pull-release-pending ]]; then
  echo 'Release anterior requer inspeção. Consulte o journal e o backup antes de liberar o timer.' >&2
  exit 1
fi

manifest=$(mktemp)
candidate=$(mktemp ./release.env.next.XXXXXX)
trap 'rm -f -- "$manifest" "$candidate"' EXIT
curl --fail --silent --show-error --connect-timeout 10 --max-time 30 --max-filesize 4096 \
  --output "$manifest" "$url"

declare -A images
while IFS= read -r line || [[ -n "$line" ]]; do
  [[ "$line" =~ ^(API|FRONTEND|ROUTER)_IMAGE=ghcr\.io/joaolucasmatera/ditado-lightsail-(api|frontend|router)@sha256:[a-f0-9]{64}$ ]] || {
    echo 'Manifesto de homologação inválido.' >&2
    exit 1
  }
  service=${BASH_REMATCH[1]}
  [[ "${service,,}" == "${BASH_REMATCH[2]}" && ! ${images[$service]+present} ]] || {
    echo 'Imagem duplicada ou incompatível com o serviço no manifesto.' >&2
    exit 1
  }
  images[$service]=$line
done < "$manifest"
[[ ${#images[@]} -eq 3 ]] || {
  echo 'O manifesto deve conter as imagens da API, do frontend e do Router.' >&2
  exit 1
}

changed=false
for service in API FRONTEND ROUTER; do
  current=$(sed -n "/^${service}_IMAGE=/p" release.env)
  [[ "$current" == "${images[$service]}" ]] || changed=true
done
if [[ "$changed" == false ]]; then
  echo 'A homologação já usa os digests do manifesto.'
  exit 0
fi

cp -p -- release.env release.env.previous
sed -E '/^(API|FRONTEND|ROUTER)_IMAGE=/d' release.env > "$candidate"
printf '%s\n' "${images[API]}" "${images[FRONTEND]}" "${images[ROUTER]}" >> "$candidate"
cp -- "$manifest" .pull-release-pending
chown --reference=release.env "$candidate"
bash deploy.sh "$candidate"
mv -- "$candidate" release.env
rm -- .pull-release-pending
echo 'Release de homologação aplicada.'

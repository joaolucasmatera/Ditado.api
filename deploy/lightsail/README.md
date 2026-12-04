# Homologação do Ditado no Lightsail

Ambiente de homologação planejado com Ubuntu 24.04 LTS amd64, Docker Compose e banco MySQL novo para dados sintéticos. O frontend escuta somente em `127.0.0.1:8081`. MySQL, API e Router não publicam portas. A API aplica as migrations quando inicia.

## Branches e promoção de releases

- `development` no backend e `develop` no frontend são as branches de integração e homologação na AWS. Mudanças entram por PR com build e testes. O primeiro deploy na AWS é por SSH. O Lightsail será o primeiro ambiente a testar o deploy periódico por pull.
- `main` representa a linha de produção na UNIRIO. O acesso, o endereço e o deploy da produção ainda não estão configurados. Os dois ambientes têm bancos, credenciais e backups próprios.
- Registre os SHAs de origem e os digests do frontend, da API e do Router na release de homologação. O aceite do QA vale para essa combinação. Quando a produção estiver pronta, promova os mesmos digests aprovados mediante autorização, reaproveitando as imagens construídas.

## Deploy periódico por pull na homologação

**Automação preparada, ainda não validada no GitHub.** Após um push para `development`, o workflow testa a API, valida o build da `develop` do frontend e publica as três imagens. Após um push para `develop`, o workflow do frontend solicita a execução no backend. O workflow escreve os digests em [`homologacao.env`](homologacao.env) somente após os testes e os pushes das imagens. O timer do Lightsail detecta o manifesto. As credenciais do servidor continuam no `release.env`.

Para ativar o disparo entre repositórios, configure no repositório do frontend o secret `BACKEND_DISPATCH_TOKEN` com uma credencial de acesso ao repositório backend com permissão **Actions: write**. O workflow do backend exige permissão `contents: write` para atualizar o manifesto e `packages: write` para publicar as imagens. Regras de proteção da `development` podem impedir o push automático e devem ser conferidas. O frontend precisa de acesso de leitura pelo `FRONTEND_READ_TOKEN` do backend caso o repositório seja privado. Não coloque tokens no código.

O workflow aborta se a `development` ou a `develop` mudar durante o build, evitando promover uma versão desatualizada. Se isso ocorrer, confira que outra execução foi iniciada e execute novamente o workflow na `development` quando necessário. A exclusão do manifesto dos gatilhos e o token de workflow impedem um ciclo de publicações.

Instalação única após o merge. Na sessão SSH, use o SHA completo aprovado e baixe os arquivos na pasta da instalação existente.

```bash
(
  set -eu
  cd "$HOME/ditado-lightsail"
  commit='<SHA_COMPLETO_APROVADO>'
  base="https://raw.githubusercontent.com/joaolucasmatera/Ditado.api/$commit/deploy/lightsail"
  temp_dir=$(mktemp -d)
  trap 'rm -rf -- "$temp_dir"' EXIT
  for file in deploy.sh pull-release.sh ditado-release.service ditado-release.timer; do
    curl -fsS --max-time 30 "$base/$file" -o "$temp_dir/$file"
  done
  bash -n "$temp_dir/deploy.sh"
  bash -n "$temp_dir/pull-release.sh"
  install -m 0755 "$temp_dir/deploy.sh" "$temp_dir/pull-release.sh" .
  sudo install -m 0644 "$temp_dir/ditado-release.service" "$temp_dir/ditado-release.timer" /etc/systemd/system/
  sudo systemctl daemon-reload
  sudo systemctl start ditado-release.service
  sudo systemctl enable --now ditado-release.timer
  systemctl list-timers ditado-release.timer
  sudo journalctl -u ditado-release.service -n 20 --no-pager
)
```

Com os digests instalados iguais aos do manifesto, a primeira execução registra que a versão já está em uso. A cada cinco minutos, o timer consulta a `development` por HTTPS. Quando algum digest muda, o serviço copia o `release.env` anterior em `release.env.previous`, prepara a configuração candidata e executa o deploy com backup e verificação pelo proxy. Se a verificação passar, a configuração candidata substitui o `release.env`. Os arquivos que contêm credenciais devem continuar privados.

Se o deploy parar depois de criar `.pull-release-pending`, o marcador impede novas tentativas automáticas. Consulte `sudo journalctl -u ditado-release.service`, `docker compose --env-file release.env -f compose.yml ps` e o backup. A falha pode deixar containers ou migrations da versão candidata ativos. Com esquema compatível, reaplique a configuração anterior com `sudo bash deploy.sh release.env.previous`. Para migration incompatível, valide primeiro a restauração do backup em um banco isolado. Após conferir a versão efetivamente ativa e corrigir ou reverter o manifesto, remova o marcador e rode o serviço novamente.

O timer deste guia atende à homologação. A promoção para a UNIRIO usará a combinação aprovada pelo QA e uma configuração de release separada em produção. Instalador, mudança de release e falha/recuperação precisam de evidência em instância antes do aceite operacional.

## Primeira publicação

1. Integre e publique o frontend que deve ser distribuído. No repositório da API, integre o workflow e execute **Ditado Lightsail images** na `development` com o SHA completo do frontend. O workflow testa a API, constrói as três imagens e registra seus digests. Se o frontend for privado, configure `FRONTEND_READ_TOKEN` com acesso de leitura ao repositório.
2. Copie apenas esta pasta ao servidor. Crie `release.env` a partir do exemplo, com permissão `600`. Use os digests do resumo da execução e gere segredos distintos com `openssl rand -hex 32`. Se os pacotes GHCR forem privados, faça login no registry com acesso de leitura usando `docker login --password-stdin`. Execute o login com o mesmo usuário que chamará o Docker.
3. Execute `bash deploy.sh` com acesso ao Docker. O script baixa as imagens, sobe somente o banco, grava um backup privado e inicia os demais serviços. O smoke espera `401` no endpoint protegido pelo proxy local. Os backups locais devem ser copiados para armazenamento separado antes de confiar neles para recuperação.
4. Antes de expor a homologação, confira o bootstrap no Linux e instale o proxy HTTPS com certificado para o IPv4 estático e renovação automática. Configure credenciais próprias de homologação antes de habilitar o Router e valide o fluxo com dados sintéticos. Em banco novo, a conta administrativa legada é criada inativa e sem hash de senha. Para criar o primeiro administrador de escola, use o cadastro de professor com criação de escola. Em banco restaurado, confira separadamente se algum administrador legado continua ativo.

### Instalação inicial da release de 03/12/2026

A primeira publicação registrou três imagens públicas no GHCR. A API, o Router e os arquivos de deploy usam o commit `12a8b26`. O frontend usa o merge `1478267` da `develop`. O Compose baixa `mysql:8.4` e mantém os dados em um volume persistente. [Execução aprovada](https://github.com/joaolucasmatera/Ditado.api/actions/runs/47225209103)

No SSH da instância `ditado-teste`, execute o bloco abaixo para uma instalação nova. Ele baixa o Compose e o script do commit da release, fixa as três imagens por digest e gera os segredos no servidor. O `umask 077` restringe a leitura dos novos arquivos, e o bloco encerra antes de sobrescrever um `release.env` existente.

```bash
(
  set -eu
  umask 077
  mkdir -p "$HOME/ditado-lightsail"
  cd "$HOME/ditado-lightsail"

  if [ -e release.env ]; then
    echo "Já existe um release.env. Parei para preservar a configuração atual."
    exit 1
  fi

  base="https://raw.githubusercontent.com/joaolucasmatera/Ditado.api/12a8b2697cf23d27e8408db566017d9a056d55e9/deploy/lightsail"
  curl -fsSL "$base/compose.yml" -o compose.yml
  curl -fsSL "$base/deploy.sh" -o deploy.sh

  cat > release.env <<EOF
API_IMAGE=ghcr.io/joaolucasmatera/ditado-lightsail-api@sha256:734b4772c0fbe01a9dc7679a1811d9a9313dca23c66780b4330ac41a147e77e0
FRONTEND_IMAGE=ghcr.io/joaolucasmatera/ditado-lightsail-frontend@sha256:4130856b65aa7a260e0641faa617e5bd75b168aefe71df1efda04b187e45fda0
ROUTER_IMAGE=ghcr.io/joaolucasmatera/ditado-lightsail-router@sha256:5073395d9f07c1accbbbea4147a9abd3597db44c851b13c37d4a58261dee6eb6
MYSQL_PASSWORD=$(openssl rand -hex 32)
MYSQL_ROOT_PASSWORD=$(openssl rand -hex 32)
JWT_SECRET=$(openssl rand -hex 32)
ROUTER_KEY=$(openssl rand -hex 32)
LLM_ENABLED=false
EOF

  sudo bash deploy.sh
)
```

O `deploy.sh` valida o Compose, baixa as imagens, espera o MySQL ficar saudável, grava o backup em `backups/` e inicia os outros serviços. A mensagem `Frontend acessível em loopback` confirma que a página inicial respondeu e que a rota protegida da API retornou `401` pelo proxy local.

Em 03/12/2026, a saída da primeira execução na instância `ditado-teste` confirmou o pull das três imagens e do MySQL, a criação do volume persistente e os quatro containers ativos. O smoke local passou e o backup inicial ficou em `backups/ditado-20261203T232205353453277.sql`. O HTTPS foi validado na etapa seguinte. O teste de correção pela aplicação segue pendente.

Se a execução falhar depois de criar `release.env`, confira o erro e repita `sudo bash deploy.sh` em `~/ditado-lightsail`, mantendo as senhas originais do MySQL e os demais segredos. Para inspecionar o estado, use `sudo docker compose --env-file release.env -f compose.yml ps`.

### Preparar o HTTPS no IPv4 estático

O Ditado responde em `127.0.0.1:8081` dentro do Ubuntu. O Nginx será o ponto de entrada público. O navegador se conectará por HTTPS na porta `443` do IPv4 estático, e o Nginx encaminhará a solicitação ao frontend na porta interna `8081`. O MySQL, a API e o Router continuam na rede do Compose.

**Estado confirmado em 03/12/2026.** O teste externo do desafio ACME retornou HTTP 200 com o corpo `ditado-acme-ok`. O Certbot 5.10.0 emitiu o certificado do IP, válido até 10/12/2026, e agendou a renovação. O Nginx passou a receber HTTPS na porta `443` e encaminhar à porta interna `8081`. A verificação externa confirmou certificado válido, HTTP 200 em `/login`, HTTP 401 sem autenticação em `/api/Alunos/meus-ditados` e redirecionamento HTTP 308 para HTTPS. A simulação de renovação passou com o hook habilitado. O aviso sobre a saída do hook mostrou apenas o teste de configuração bem-sucedido do Nginx. Após o ensaio, `/login` continuou retornando HTTP 200 por HTTPS com certificado válido. Lucas confirmou que fez login com sucesso na homologação. Ainda falta observar a primeira renovação real.

**Validar o acesso público pela porta 80.** No SSH, use o IPv4 estático associado à instância. O exemplo usa `18.116.22.77`. O bloco instala o Nginx e serve apenas um arquivo de teste no caminho do desafio ACME para esse IP. Esse caminho será usado pela Let's Encrypt para verificar que o servidor controla o endereço.

```bash
(
  set -eu
  sudo apt-get update
  sudo apt-get install -y nginx
  sudo install -d -m 755 /var/www/letsencrypt/.well-known/acme-challenge

  sudo tee /etc/nginx/conf.d/ditado-lightsail.conf >/dev/null <<'NGINX'
server {
    listen 80;
    server_name 18.116.22.77;

    location ^~ /.well-known/acme-challenge/ {
        root /var/www/letsencrypt;
        try_files $uri =404;
    }

    location / {
        return 404;
    }
}
NGINX

  printf 'ditado-acme-ok\n' | sudo tee \
    /var/www/letsencrypt/.well-known/acme-challenge/teste >/dev/null

  sudo nginx -t
  sudo systemctl reload nginx
  curl -fsS -H 'Host: 18.116.22.77' \
    http://127.0.0.1/.well-known/acme-challenge/teste
)
```

O resultado esperado é `ditado-acme-ok` tanto no SSH como no [teste pelo IP público](http://18.116.22.77/.well-known/acme-challenge/teste), aberto a partir de outra máquina. Se só o teste local funcionar, confira a associação do IP estático e a regra IPv4 **HTTP TCP 80** no Lightsail. [Firewall do Lightsail](https://docs.aws.amazon.com/lightsail/latest/userguide/understanding-firewall-and-port-mappings-in-amazon-lightsail.html)

**Emitir o certificado e publicar o acesso.** Após o teste público, emitir um certificado da Let's Encrypt para o IP com Certbot 5.4 ou superior, usando o desafio HTTP por `webroot` e o perfil `shortlived`. Esses certificados duram seis dias. Manter o caminho ACME na porta `80`, o proxy HTTPS para `127.0.0.1:8081` e a regra **HTTPS TCP 443** no firewall IPv4. O hook `/etc/letsencrypt/renewal-hooks/deploy/ditado-reload-nginx` verifica a configuração e recarrega o Nginx após a renovação. Na instância, usar `sudo /snap/bin/certbot renew --dry-run --run-deploy-hooks` para simular a renovação e testar a recarga. [Certificados para IP e renovação com Certbot](https://letsencrypt.org/2026/03/11/shorter-certs-certbot)

### Ativar a correção por IA

Com a instalação inicial verificada, abra `~/ditado-lightsail/release.env` no editor do servidor. Adicione a chave de ao menos um provedor autorizado em `GROQ_API_KEY`, `COHERE_API_KEY` ou `OPENROUTER_API_KEY` e altere `LLM_ENABLED=false` para `LLM_ENABLED=true`. As chaves externas chegam somente ao Router. A API usa a `ROUTER_KEY` interna criada no primeiro deploy. Mantenha o arquivo privado e preserve seus valores nas atualizações.

```bash
cd ~/ditado-lightsail
sudo docker compose --env-file release.env -f compose.yml up -d --no-deps router api
sudo docker compose --env-file release.env -f compose.yml restart frontend
```

O reinício do frontend faz o Nginx resolver novamente o endereço da API. Valide a ativação submetendo um ditado sintético e conferindo se a tentativa recebe feedback.

Em 03/12/2026, a API da instância confirmou `Llm__Enabled=true` após recriar a API e o Router. Após o reinício do frontend, a verificação pública retornou HTTP 200 no login e HTTP 401 na rota protegida sem sessão. O teste de feedback com uma tentativa sintética ainda está pendente.

Em 04/12/2026, o GitHub Actions publicou a imagem do Router com suporte a sete provedores. A instância recebeu o `compose.yml` do commit `5a396c4f02d37d2266106e8e5717cd43814d33f0`, baixou `ghcr.io/joaolucasmatera/ditado-lightsail-router@sha256:1e98954ded5b4f55f2ee95811b0a9e22c68403d0d68fe63cd90b1f72b185d329` e recriou somente o serviço `router` com `--no-deps`. A saída do Compose confirmou que o Router subiu. As credenciais são administradas no `release.env` do servidor. Aplicar as mudanças recriando somente o Router. Os ensaios com os provedores reais ainda estão pendentes. [Publicação](https://github.com/joaolucasmatera/Ditado.api/actions/runs/47258573603) · [Provedores, modelos e variáveis](https://github.com/joaolucasmatera/Ditado.api/blob/5a396c4f02d37d2266106e8e5717cd43814d33f0/docs/epicos/per69-piloto-free-llm-router.md#sete-provedores-na-homologação-do-lightsail)

Os testes diretos com dados sintéticos confirmaram JSON válido em seis provedores: Groq, Cohere, OpenRouter, Google AI Studio, Requesty e Cloudflare Workers AI. A Cloudflare obteve HTTP 200 em 3,3 segundos no reteste após o timeout inicial. A Vercel AI Gateway devolveu HTTP 200 em `/credits` e HTTP 403 na geração direta com `nvidia/nemotron-3.5-lightning-free`. O diagnóstico sanitizado encontrou referência a créditos ou plano, sem identificar a regra da conta.

Em 04/12/2026, Lucas retirou a Vercel da rotação de homologação removendo `VERCEL_AI_GATEWAY_API_KEY` do `release.env` e recriando apenas o serviço `router` com a imagem instalada. A saída mostrou o container saudável e confirmou a ordem Groq, Cohere, OpenRouter, Google AI Studio, Cloudflare Workers AI e Requesty. O teste de feedback pelo aplicativo continua pendente.

## Validação local de 03/12/2026

- API compilada com SDK .NET 10.0.404 e runtime 10.0.15. Mantido EF Core 9 com Pomelo 9, compatível com MySQL 8.4. O MySqlConnector foi atualizado para 2.6.1.
- A API aplicou 31 migrations em um MySQL 8.4.13 vazio e isolado. O Swagger retornou 200. A inspeção do banco mostrou zero usuários ativos, zero tentativas e a conta inicial legada inativa e sem hash. O login legado retornou 401.
- Frontend integrado à `develop` local no commit `61e0141`, com build e Playwright do painel e do resultado do aluno aprovados.
- A suíte da API apresentou inicialmente 394 aprovações, 15 falhas e 1 teste ignorado. A comparação com `6f362b1` em .NET 9 encontrou exatamente os mesmos 15 testes falhos. Após os ajustes da [PER-103](https://linear.app/joaomoutinho/issue/PER-103/desbloquear-o-ci-do-backend-para-a-homologacao-no-lightsail) e a conversão de três fontes para UTF-8, a suíte em .NET 10 passou no GitHub Actions com 409 aprovações, zero falhas e 1 teste ignorado. [Execução aprovada](https://github.com/joaolucasmatera/Ditado.api/actions/runs/47214191267/job/144639203976)
- O smoke de banco foi reproduzido no Docker local após o reinício do motor. A imagem da API no commit `e725be8` compilou para `linux/amd64` e executou com ASP.NET Core 10.0.15. No contêiner MySQL 8.4.13 isolado, de zero tabelas, a API aplicou as mesmas 31 migrations, respondeu HTTP 200 no Swagger e recusou o login legado com HTTP 401. Os contêineres e a rede do ensaio foram removidos.

Para voltar a uma versão anterior, recupere os digests da release anterior. Se a versão nova aplicou migrations incompatíveis, restaure o backup em um banco isolado e valide antes de trocar a conexão. Voltar imagens não desfaz migrations.

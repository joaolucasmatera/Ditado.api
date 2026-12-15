# Instalação do Ditado no servidor da UNIRIO

**Endereço final** — [spid.uniriotec.br/pt-br/projeto/ditado/](https://spid.uniriotec.br/pt-br/projeto/ditado/)

Este passo a passo considera Apache e Docker no mesmo servidor Ubuntu e um banco novo. Comece quando a equipe do Ditado entregar o pacote `ditado-unirio-producao.tar.gz` e avisar que a primeira versão foi aprovada para produção.

## 1. Conferir o servidor

No Ubuntu, execute:

```bash
uname -m
sudo docker compose version
sudo ss -ltn '( sport = :5173 or sport = :6060 )'
```

**Resultado esperado** — `x86_64`, Docker Compose v2 e nenhuma das duas portas ocupada. O servidor precisa ter acesso HTTPS ao GitHub, ao GHCR e ao Docker Hub.

## 2. Instalar e subir a aplicação

Copie o arquivo para o Ubuntu. No diretório onde ele foi salvo, execute:

```bash
tar -xzf ditado-unirio-producao.tar.gz
cd unirio
sudo bash install.sh
sudo systemctl start ditado-unirio-release.service
sudo journalctl -u ditado-unirio-release.service -n 40 --no-pager
```

**Resultado esperado** — o log termina com **Release da UNIRIO aplicada.** O instalador prepara `/opt/ditado-unirio` e gera o arquivo de segredos. A primeira subida cria o volume do MySQL e aplica as migrations. O MySQL usa a porta `2206` na rede interna do Docker.

Se o serviço falhar, consulte [Se a instalação ou atualização falhar](#se-a-instalação-ou-atualização-falhar) antes de prosseguir.

## 3. Configurar o Apache e conferir a URL pública

1. Abra o VirtualHost HTTPS de `spid.uniriotec.br`.
2. Copie para ele as regras de [apache.example.conf](apache.example.conf). A regra de `/api/` deve ficar antes da regra geral do Ditado.

   | Caminho público | Destino |
   |---|---|
   | `/pt-br/projeto/ditado/api/…` | `http://127.0.0.1:6060/api/…` |
   | `/pt-br/projeto/ditado/…` | `http://127.0.0.1:5173/…` |

3. Confira os módulos, valide a configuração e recarregue o Apache. Se faltar algum dos módulos listados, habilite-o conforme o padrão da universidade antes de recarregar.

```bash
sudo apachectl -M | grep -E 'alias_module|proxy_module|proxy_http_module'
sudo apachectl configtest && sudo systemctl reload apache2
```

**Resultado esperado** — `Syntax OK`. Abra a URL pública no navegador e confirme que a página de login carrega. Em seguida, rode:

```bash
curl -sS -o /dev/null -w '%{http_code}\n' \
  https://spid.uniriotec.br/pt-br/projeto/ditado/api/Alunos/meus-ditados
```

O resultado esperado é **401** sem login. Combine com a equipe do Ditado quem criará a primeira escola. Antes de divulgar o endereço, peça à equipe para validar o login e um ditado de teste.

## 4. Escolher como aplicar as próximas versões

**Manual, padrão.** Quando a equipe avisar que uma versão foi aprovada, execute:

```bash
sudo systemctl start ditado-unirio-release.service
sudo journalctl -u ditado-unirio-release.service -n 40 --no-pager
```

**Automático, opcional.** O instalador deixa o timer desligado. Para consultar e aplicar as versões aprovadas a cada cinco minutos:

```bash
sudo systemctl enable --now ditado-unirio-release.timer
systemctl list-timers ditado-unirio-release.timer
```

Para voltar ao modo manual, execute `sudo systemctl disable --now ditado-unirio-release.timer`. Nos dois modos, o serviço faz backup antes de aplicar uma versão nova. O log informa se a versão foi aplicada ou se o servidor já usa as imagens aprovadas.

## Se a instalação ou atualização falhar

1. Pause as aplicações automáticas e confira o log:

```bash
sudo systemctl disable --now ditado-unirio-release.timer
sudo journalctl -u ditado-unirio-release.service -n 80 --no-pager
```

2. Envie o erro à equipe do Ditado. Os backups ficam em `/opt/ditado-unirio/backups/`. Preserve o volume do MySQL, o arquivo `release.env` e o marcador `.release-pending` até a equipe conferir o estado da aplicação.
3. Se a equipe confirmar que o esquema do banco aceita a versão anterior, reaplique as imagens anteriores com `sudo bash /opt/ditado-unirio/pull-release.sh --rollback`. Mantenha o timer desligado até a equipe corrigir o manifesto de produção. Se a alteração no banco for incompatível, combine a restauração antes de reaplicar a versão anterior.

## Ativar a IA, se autorizado

A primeira instalação sobe com a IA desligada. Para habilitá-la, edite `/opt/ditado-unirio/release.env` com `sudoedit`, preencha as chaves autorizadas e altere `LLM_ENABLED=true`. Em uma janela de manutenção, execute:

```bash
sudo bash /opt/ditado-unirio/pull-release.sh --reaplicar
```

Peça à equipe do Ditado para validar a correção de uma tentativa sintética.

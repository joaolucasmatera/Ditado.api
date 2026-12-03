# Homologação do Ditado no Lightsail

Ambiente de homologação planejado com Ubuntu 24.04 LTS amd64, Docker Compose e banco MySQL novo para dados sintéticos. O frontend escuta somente em `127.0.0.1:8081`. MySQL, API e Router não publicam portas. A API aplica as migrations quando inicia.

## Branches e promoção de releases

- `development` no backend e `develop` no frontend são as branches de integração e homologação na AWS. Mudanças entram por PR com build e testes. O primeiro deploy na AWS é por SSH. O Lightsail será o primeiro ambiente a testar o deploy periódico por pull.
- `main` representa a linha de produção na UNIRIO. O acesso, o endereço e o deploy da produção ainda não estão configurados. Os dois ambientes têm bancos, credenciais e backups próprios.
- Registre os SHAs de origem e os digests do frontend, da API e do Router na release de homologação. O aceite do QA vale para essa combinação. Quando a produção estiver pronta, promova os mesmos digests aprovados mediante autorização, reaproveitando as imagens construídas.

## Deploy periódico por pull

Decisão aprovada em 03/12/2026. O timer, o arquivo de release por ambiente e a promoção automatizada ainda serão implementados.

1. O GitHub Actions publica as imagens no GHCR. Após o CI passar e as três imagens estarem publicadas, registra seus digests em uma configuração versionada de homologação. Após a validação do QA, um PR aprovado na `main` promove os mesmos digests para a configuração de produção.
2. Cada Ubuntu consulta a configuração do seu ambiente via HTTPS com um timer do `systemd`. Quando encontra uma versão nova, o serviço baixa as imagens por digest, reutiliza o procedimento de backup e deploy via Compose e verifica a saúde da aplicação. Sem mudança de versão, mantém os serviços em execução. O GitHub Actions dispensa acesso SSH aos servidores.
3. O serviço registra a versão em execução e sinaliza falhas à equipe. A recuperação usa os digests anteriores quando o esquema continua compatível. Para migrations incompatíveis, validar a restauração do backup isoladamente antes de recuperar produção.
4. Ensaiar no Lightsail uma segunda release, uma falha e a recuperação. Na UNIRIO, o técnico configura o serviço, o endereço, o HTTPS, as credenciais de leitura dos artefatos privados e os segredos no Ubuntu. A saída HTTPS é permitida e a instalação confirma o acesso com a identidade do serviço. Nas releases de rotina, a aprovação fica com a equipe do Ditado.

## Primeira publicação

1. Integre e publique o frontend que deve ser distribuído. No repositório da API, integre o workflow e execute **Ditado Lightsail images** na `development` com o SHA completo do frontend. O workflow testa a API, constrói as três imagens e registra seus digests. Se o frontend for privado, configure `FRONTEND_READ_TOKEN` com acesso de leitura ao repositório.
2. Copie apenas esta pasta ao servidor. Crie `release.env` a partir do exemplo, com permissão `600`. Use os digests do resumo da execução e gere segredos distintos com `openssl rand -hex 32`. Se os pacotes GHCR forem privados, faça login no registry com acesso de leitura usando `docker login --password-stdin`. Execute o login com o mesmo usuário que chamará o Docker.
3. Execute `bash deploy.sh` com acesso ao Docker. O script baixa as imagens, sobe somente o banco, grava um backup privado e inicia os demais serviços. O smoke espera `401` no endpoint protegido pelo proxy local. Os backups locais devem ser copiados para armazenamento separado antes de confiar neles para recuperação.
4. Antes de expor a homologação, confira o bootstrap no Linux e instale o proxy HTTPS com certificado para o IPv4 estático e renovação automática. Configure credenciais próprias de homologação antes de habilitar o Router e valide o fluxo com dados sintéticos. Em banco novo, a conta administrativa legada é criada inativa e sem hash de senha. Para criar o primeiro administrador de escola, use o cadastro de professor com criação de escola. Em banco restaurado, confira separadamente se algum administrador legado continua ativo.

## Validação local de 03/12/2026

- API compilada com SDK .NET 10.0.404 e runtime 10.0.15. Mantido EF Core 9 com Pomelo 9, compatível com MySQL 8.4. O MySqlConnector foi atualizado para 2.6.1.
- A API aplicou 31 migrations em um MySQL 8.4.13 vazio e isolado. O Swagger retornou 200. A inspeção do banco mostrou zero usuários ativos, zero tentativas e a conta inicial legada inativa e sem hash. O login legado retornou 401.
- Frontend integrado à `develop` local no commit `61e0141`, com build e Playwright do painel e do resultado do aluno aprovados.
- A suíte da API apresentou inicialmente 394 aprovações, 15 falhas e 1 teste ignorado. A comparação com `6f362b1` em .NET 9 encontrou exatamente os mesmos 15 testes falhos. Após os ajustes da [PER-103](https://linear.app/joaomoutinho/issue/PER-103/desbloquear-o-ci-do-backend-para-a-homologacao-no-lightsail) e a conversão de três fontes para UTF-8, a suíte em .NET 10 passou no GitHub Actions com 409 aprovações, zero falhas e 1 teste ignorado. [Execução aprovada](https://github.com/joaolucasmatera/Ditado.api/actions/runs/47214191267/job/144639203976)
- O smoke de banco foi reproduzido no Docker local após o reinício do motor. A imagem da API no commit `e725be8` compilou para `linux/amd64` e executou com ASP.NET Core 10.0.15. No contêiner MySQL 8.4.13 isolado, de zero tabelas, a API aplicou as mesmas 31 migrations, respondeu HTTP 200 no Swagger e recusou o login legado com HTTP 401. Os contêineres e a rede do ensaio foram removidos. A publicação das imagens no GHCR e o deploy no Lightsail ainda não ocorreram.

Para voltar a uma versão anterior, recupere os digests da release anterior. Se a versão nova aplicou migrations incompatíveis, restaure o backup em um banco isolado e valide antes de trocar a conexão. Voltar imagens não desfaz migrations.

O workflow de publicação de imagens está preparado e ainda precisa ser executado no GitHub. A primeira aplicação das imagens no Lightsail será disparada por SSH pelo operador. O GitHub Actions ainda não tem acesso direto ao servidor.

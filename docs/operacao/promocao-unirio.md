# Promoção de releases para a UNIRIO

Procedimento da equipe do Ditado. Para instalar e operar no Ubuntu, consulte o [README do técnico](../../deploy/unirio/README.md).

## Promover uma release

1. Integre as mudanças do frontend e do backend às branches de homologação (`develop` e `development`). Aguarde o workflow **Ditado Lightsail images** e a aplicação no servidor. Valide a mesma imagem no [subcaminho de ensaio do Lightsail](https://18.116.22.77/pt-br/projeto/ditado/) e na [raiz da homologação](https://18.116.22.77/).
2. Integre o código aprovado à `master` do backend e à `main` do frontend preservando os commits originais. A promoção verifica a ancestralidade dos SHAs que produziram as imagens. O workflow **Promover release para a UNIRIO** precisa estar na branch padrão (`master` do backend) para aparecer no GitHub Actions.
3. Execute o workflow na `master`. Informe em `homologacao_commit` o SHA completo do commit **ci: promover imagens de homologação** que registrou `deploy/lightsail/homologacao.env` e `deploy/lightsail/homologacao-origem.json`. O arquivo de origem informa os SHAs de código, a execução do CI e o hash do manifesto. Releases antigas, sem essa origem, precisam de uma nova publicação de homologação.
4. O workflow confere a execução de homologação e as branches de produção, consulta os digests aprovados no GHCR e testa a base do frontend publicado. Se passar, grava `deploy/unirio/producao.env` na `master`. Esse manifesto contém três referências por digest. A publicação não reconstrói as imagens. Se a proteção da `master` bloquear o push do workflow, aplique a regra institucional para a conta de automação poder atualizar o manifesto.

A execução manual do workflow é a aprovação de promoção. Se o repositório do frontend for privado, configure `FRONTEND_READ_TOKEN` com leitura do repositório. O workflow usa `GITHUB_TOKEN` com gravação no repositório backend e leitura no GHCR.

## Validação do pacote

Validação local: sintaxe Bash, configuração do Compose e build da imagem do frontend. Um ensaio Docker isolado subiu o MySQL 8.4 vazio na porta 2206, aplicou as migrations e confirmou HTTP 401 na rota protegida da API. No Playwright, a mesma imagem abriu na raiz e no subcaminho institucional com um proxy local de teste, incluindo recursos estáticos, login encaminhado à API e recarga de rota. Também foi conferida a consulta ao GHCR pelo digest. A execução do workflow de promoção e o teste com Apache e systemd no servidor da UNIRIO continuam pendentes.

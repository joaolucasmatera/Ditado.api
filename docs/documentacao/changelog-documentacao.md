# Changelog da documentação

## 14/12/2026 — Pacote de produção da UNIRIO

- Preparados o Compose, o exemplo de Apache, o instalador, as unidades systemd e o workflow de promoção por digest. O guia da UNIRIO registra o subcaminho institucional, as portas 5173, 6060 e 2206, o banco novo, o modo manual padrão, o timer opcional e o procedimento de recuperação. A primeira promoção no GitHub e a instalação institucional ainda estão pendentes. [Guia da UNIRIO](../../deploy/unirio/README.md)

## 12/12/2026 — Categorias pedagógicas personalizadas no catálogo

- A especificação PG2 registra a criação de categorias ortográficas e não ortográficas ao publicar ou editar um erro. O seletor reúne as categorias oficiais e os nomes já salvos em erros ativos visíveis no escopo do professor. O catálogo reutiliza os campos existentes de código e nome, e o histórico de correção continua usando os valores gravados em cada achado.

## 04/12/2026 — Automação da homologação entre repositórios

- Preparados gatilhos de build no backend e no frontend, publicação das imagens por digest e atualização do manifesto pelo workflow. A solução valida os commits antes da promoção e requer um secret de disparo no repositório do frontend. A execução entre repositórios, o push automático do manifesto e o primeiro deploy com novas imagens ainda aguardam validação no GitHub e no Lightsail. [Guia de deploy](../../deploy/lightsail/README.md#deploy-periódico-por-pull-na-homologação)

## 04/12/2026 — Regeneração do feedback do professor (PER-110)

- A visão geral de Relatórios passa a oferecer **Gerar novamente** quando há feedback salvo e respostas avaliadas. Durante a geração ou após falha, a versão anterior permanece visível. A nova versão inclui texto, data e modelo, se informado. A especificação PG2 e o plano de Relatórios registram o contrato e a retenção vigente.

## 04/12/2026 — Automação do deploy por pull no Lightsail

- Criados manifesto de digests da homologação, script de atualização e unidades do systemd. O script reutiliza o deploy com backup e smoke pelo proxy, preserva a configuração local e bloqueia novas tentativas após falha de implantação. Passaram as verificações de sintaxe e a simulação de manifesto inválido, promoção, versão idêntica e falha. Instalação do timer e correção por IA na aplicação ainda aguardam validação na instância. [Guia de operação](../../deploy/lightsail/README.md#deploy-periódico-por-pull-na-homologação)

## 04/12/2026 — Sete provedores de IA por configuração do Lightsail

- Registrados o commit do Compose, o digest publicado do Router e a atualização dedicada ao serviço `router`. O CI passou, a imagem Linux reconheceu os sete destinos com credenciais fictícias e os testes simulados cobriram a rotação e a troca e remoção de chaves no mesmo volume. No Lightsail, seis provedores retornaram JSON válido com dados sintéticos. A Vercel retornou HTTP 403 na geração e foi retirada da rotação. O Router ficou saudável com os seis destinos validados. O teste de feedback pelo aplicativo continua pendente. [Execução no GitHub Actions](https://github.com/joaolucasmatera/Ditado.api/actions/runs/47258573603)

## 03/12/2026 — Preparação do HTTPS do Lightsail

- Documentada a entrada pública pelo Nginx com proxy para o Ditado na porta interna `8081`. O guia inclui a configuração da porta `80`, o teste público do caminho ACME e os passos planejados de emissão, renovação, recarga do Nginx e abertura da porta `443`.
- O teste externo do desafio ACME retornou HTTP 200. O Certbot 5.10.0 emitiu o certificado com validade até 10/12/2026. O acesso público foi confirmado com certificado válido, HTTP 200 na página de login, HTTP 401 na rota protegida sem sessão e redirecionamento HTTP 308 para HTTPS. A simulação da renovação passou com o hook habilitado. Lucas confirmou o primeiro login na homologação. Ainda falta observar a primeira renovação real. [Guia de HTTPS](../../deploy/lightsail/README.md#preparar-o-https-no-ipv4-estático)

## 03/12/2026 — Primeira release de homologação no GHCR

- Registrado o bloco de instalação por SSH com os três digests publicados, o commit do Compose e do script, a geração de segredos no Ubuntu, o backup e a verificação local. Registrado como retomar a instalação preservando o `release.env` e como ativar a correção por IA com chaves privadas no Router.
- Confirmadas a publicação e a leitura anônima dos três digests, além da primeira instalação na instância `ditado-teste`: quatro containers ativos, volume persistente criado, backup inicial gravado e HTTP 401 na rota protegida pelo proxy local. Exposição por HTTPS e validação da IA continuam pendentes. [Guia da primeira instalação](../../deploy/lightsail/README.md#instalação-inicial-da-release-de-03122026)

## 03/12/2026 — Suíte do backend para homologação

- Em .NET 10, a suíte passou com 409 aprovações, zero falhas e uma comparação de modelos ignorada. Os ajustes cobrem estado de retentativa, acesso a gabarito conforme publicação, vínculo escolar para operações em turmas e usuários e acentuação das mensagens de edição. As regras de autorização foram preservadas. [Evidências da homologação](../../deploy/lightsail/README.md#validação-local-de-03122026)

## 03/12/2026 — Versões para homologação no Lightsail

- API direcionada ao .NET 10 LTS e frontend do aluno integrado à `develop` local. O bootstrap aplicou 31 migrations em MySQL 8.4.13 vazio, com zero usuários ativos e login legado bloqueado. A suíte completa reproduziu as mesmas 15 falhas do .NET 9, e os 60 testes focais do LLM passaram. Build da imagem Linux e publicação seguem pendentes. [Evidências e operação](../../deploy/lightsail/README.md#validação-local-de-03122026)

## 03/12/2026 — GitFlow simplificado e ambientes do Ditado

- Registrada a decisão de usar AWS Lightsail para homologação a partir de `development` (backend) e `develop` (frontend). A `main` representa a produção futura na UNIRIO. O primeiro deploy de homologação é manual. A promoção para produção reutilizará os digests aprovados pelo QA.
- Atualizados o README do backend, o referencial, o relatório da aplicação e o [guia do Lightsail](../../deploy/lightsail/README.md). O workflow Azure foi identificado como legado. O primeiro deploy na AWS ainda precisa ser validado e o ambiente de produção ainda não está configurado.

## 03/12/2026 — Retentativas da correção por IA

- QA independente confirmou os 60 testes focais. O ambiente compartilhado e a migration aplicada em MySQL ficaram fora dessa rodada.

- Atualizados o contrato da PER-69, a PG2, o referencial e o relatório vivo. A branch do backend passou a reagendar falhas recuperáveis no worker existente, com horário e índice no MySQL. A fonte é a implementação e os 60 testes focais, incluindo recuperação após 401, agendamento após 429 e esgotamento. Publicação, migração no ambiente compartilhado e reprocessamento administrativo pelo ID seguem pendentes. [Política e evidências](../epicos/per69-piloto-free-llm-router.md#retentativas-automáticas-da-análise)

## 29/11/2026 — Cobertura dos erros selecionados (PER-96)

- Especificação PG2 e referencial atualizados com visibilidade igual ou mais ampla, cobertura da escola e de todas as turmas alvo, e revalidação na atribuição. [Relatório de ciclo](../relatorio-ciclo-per96-2026-11-29.md)

## 27/11/2026 — Cadastro de alunos e listas do Word

- Atualizado o [referencial do projeto](../REFERENCIAL_PROJETO.md) com a página mais compacta, a ordem da revisão e a importação de listas em tabelas do Word na PER-43.
- O endpoint de prévia documenta CSV, XLS, XLSX, DOC e DOCX no Swagger. Os 22 testes focados validaram, entre outros casos, tabelas do Word 97–2003 e DOCX com dados sintéticos, matrículas com zeros iniciais e arquivos ilegíveis.

## 27/11/2026 — Dicas no resultado do aluno e criação de turma no cadastro

- Atualizada a especificação de resultados para refletir a decisão de mostrar escrita, resposta certa e dicas ao aluno e manter a classificação detalhada na visão do professor.
- Documentado o atalho da PER-68 que cria e seleciona uma turma durante o cadastro manual. [Relatório do ciclo](../relatorio-ciclo-resultado-aluno-e-cadastro-turma-2026-11-27.md)

## 26/11/2026 — Limite de saída da API no Router

- Registrado que `Llm__MaxOutputTokens=0` omite o limite de geração imposto pela API ao Free-LLM Router. O Router e o modelo mantêm seus limites. A leitura limitada e o tratamento de truncamento foram validados por testes focados. [Configuração e validação](../epicos/per69-piloto-free-llm-router.md#limite-de-saída-no-router)

## 27/11/2026 — Controles de áudio do ditado

- Registrada a remoção das ações sem implementação e do tempo estimado fixo da tela de realização. O E2E completo aprovou o player e a confirmação de saída. [Evidências e preview](../relatorio-ciclo-player-audio-2026-11-27.md#simplificação-da-tela-de-realização)
- Registrada a evolução da PER-86 com player compacto, ajuste de velocidade em passos de 0,05× e recuperação no próprio cartão. O build e o Playwright passaram em 390 px e no desktop. [Evolução e evidências](../relatorio-ciclo-player-audio-2026-11-27.md#evolução-do-player)
- Registrada na branch de entrega a melhoria do player da tela de realização. O botão alterna entre tocar e pausar, e o seletor oferece três velocidades. O build e o teste em navegador com áudio sintético e teclado foram aprovados. [Relatório de ciclo](../relatorio-ciclo-player-audio-2026-11-27.md)

## 25/11/2026 — Categoria pedagógica por achado

- Corrigida a leitura de achados de Código com categoria gravada e sem vínculo de catálogo. O catálogo passa a usar o mesmo mapeamento de categoria das regras programadas. A tela do professor chama a lista de classificações específicas de **Erros identificados**. [Correção, validação e roteiro de QA](../relatorio-ciclo-per77-base-2026-11-25.md#correção-da-exibição-de-categorias)
- Registrados na especificação o contrato da PER-78, o mapeamento da PER-79 e a preservação da categoria gravada nos achados de Código e LLM. A versão foi validada com testes de API e uma migração em schema MySQL isolado. [Mapeamento, arquivos e validação](../relatorio-ciclo-per77-base-2026-11-25.md)
- Registradas as telas de aluno e professor, a agregação pela melhor tentativa e a coluna de classificações no CSV operacional, conforme as PER-80 a PER-83. [Contrato e validação dos resultados e do CSV](../relatorio-ciclo-per77-base-2026-11-25.md#resultados-e-csv)

## 24/11/2026 — Categoria pedagógica dos erros

- Atualizadas a especificação e a referência do projeto para a PER-70. O catálogo usa as subdivisões ortográficas do GEALE descritas por Saggiomo e aceita nome próprio de categoria para definições não ortográficas. A primeira fatia cobre a API, o catálogo e a retirada da associação de categorias na interface dos ditados. [Relatório de ciclo](../relatorio-ciclo-per70-categorias-2026-11-24.md)

## 24/11/2026 — Exemplos do Catálogo de erros

- Registrado o contrato da lista de exemplos e sua compatibilidade com o par legado. A mudança envolve publicação, edição, recibo, detalhe e o congelamento dos pares na análise LLM. [Contrato do catálogo](../epicos/marketplace-cat02.md#vários-exemplos-24-nov-2026) · [Relatório de ciclo](../relatorio-ciclo-catalogo-exemplos-2026-11-24.md)

## 23/11/2026 — Contrato do Router por segmento

- A repetição híbrida no mesmo ditado confirmou cinco achados via LLM, classificações de Acentuação por código, um controle limpo, nota de 14,29 e releitura idêntica. A suíte final registrou 69 aprovações e um teste ignorado. [Retorno e comparação por lacuna](evidencias/per69-processo-e-validacao-2026-11-23.md#repetição-final-com-correção-híbrida-no-mesmo-ditado)

- Registrados o fluxo interno da API, o teste com cinco erros publicados e o retorno real do Router. O teste releu os cinco achados e manteve o controle correto e a nota 16,67. Duas repetições com uma revisão experimental do prompt corrigiram a sinalização da ausência e repetiram o falso positivo de concordância. O contrato implementado mantém o prompt v5 original. [Processo, pedidos e resultados](evidencias/per69-processo-e-validacao-2026-11-23.md)

- Dez sondas diretas, com as mesmas cinco definições e o mesmo prompt v5, retornaram JSON válido. O gabarito foi atendido integralmente em oito casos. Houve um falso positivo contextual e uma ausência sem sinalização de revisão. [Capturas e comparação por caso](evidencias/per69-dez-sondas-router-2026-11-23.md)

- A API passou a enviar ditado, candidatos congelados e respostas, e a validar a cobertura por ID de segmento. A política de revisão preserva achados já indicados em segmentos inconclusivos. As sondas reais e a demonstração pela API usam dados sintéticos. [Evidências do novo contrato](evidencias/per69-contrato-segmentos-2026-11-23.md)

## 22/11/2026 — Piloto local da PER-69

- Após a recuperação do Docker Desktop, as rodadas G e H confirmaram o fluxo em Compose com MySQL 8.0.21. O banco registrou o modelo efetivo com o Router ativo. Com o Router parado, a releitura preservou a nota 20 e a acentuação por código. A validação independente segue pendente. [Capturas e trilha SQL](evidencias/per69-piloto-router-2026-11-22.md#g-e-h--repetição-no-docker-compose-após-recuperação-do-engine)

- Registrados a configuração opt-in com revisão fixa, a trilha do modelo efetivo e a contingência da classificação híbrida. O histórico da PER-65 permanece referenciado. [Contrato do piloto](../epicos/per69-piloto-free-llm-router.md)
- Adicionadas capturas sintéticas da rotação e do envio sem `response_format`, a sonda com Groq autenticado e a demonstração da submissão e releitura. Os controles negativos e a contagem de inconclusivos foram registrados por rodada. [Caderno de evidências](evidencias/per69-piloto-router-2026-11-22.md)
- Atualizados o relatório vivo e o referencial do projeto com o escopo do piloto. O uso em ambiente escolar e o aceite independente continuam pendentes. [Relatório de ciclo](../relatorio-ciclo-per69-2026-11-22.md)

## 21/11/2026 — Ensaio do Free-LLM Router em modo guest

- Registrada a avaliação para o TCC com três amostras sintéticas do payload v4 e três repetições por amostra. O catálogo ao vivo e o snapshot não tinham entradas de acesso anônimo. O roteador devolveu HTTP 503 `no_providers` nas nove chamadas e a precisão ficou sem estimativa. O relatório vivo e o índice da PER-65 apontam para o método, as evidências e a reprodução. [Relatório do ensaio](evidencias/per65-free-llm-guest-2026-11-21.md)

## 21/11/2026 — Retirada do GonkaBroker da cadeia

- O usuário aprovou a retirada após falsos positivos nos controles e timeouts no lote longo. Groq, Cohere e OpenRouter ficam na cadeia acordada.
- Especificação PG2, contrato COR-01, relatório vivo e índice atualizados. Os comparativos e rastros dos quatro provedores permanecem como evidência dos ensaios. [Índice de ensaios](evidencias/per65-indice-ensaios.md)

## 21/11/2026 — Payload contextual e evidência da PER-65

- Alinhadas a especificação PG2, a COR-01 e o relatório vivo com o envio em lote por tentativa implementado em `9846a43`. A trilha registra o status HTTP de sucesso e a persistência mantém os achados por lacuna.
- Registradas a correção dos controles de concordância, a divergência lexical no lote longo e a repetição com teto de 6.144 tokens de saída. As evidências usam dados sintéticos e servem à avaliação do TCC. [Capturas do cliente v4](evidencias/per65-cliente-v4-2026-11-21.md)
- Registrados o aceite do QA para a correção híbrida na API, o perfil sintético de 4.096 tokens e a comparação dos quatro provedores. Os resultados de estrutura, cobertura e acerto embasam a avaliação dos modelos de backup. [Comparação dos provedores](evidencias/per65-provedores-v4-2026-11-21.md)
- Documentada a leitura dos blocos textuais no Cohere em `e6f2b8d`. Incluído o arquivo privado `.env.production` nas exclusões do Git e do contexto de build Docker. O modelo de configuração `.env.docker.example` permanece versionado.

## 19/11/2026 — Evidências do benchmark de classificação em lote

- Adicionado o [caderno de evidências do TCC](evidencias/per65-benchmark-llm-2026-11-19.md), com amostra rotulada, configuração dos ensaios, resultados dos quatro provedores e 29 registros de chamadas sanitizados. O experimento usa somente ditados sintéticos e mede tokens, cobertura e qualidade observada.
- Incluídas referências no relatório de ciclo da PER-65 e no relatório vivo. A medição usa um modelo por provedor, com a exceção do roteamento dinâmico do OpenRouter. A estabilidade em lotes maiores permanece em aberto.
- Adicionado o [ensaio de seguimento do Groq](evidencias/per65-groq-ab-2026-11-19.md) com corpos de request e resposta, validação de estrutura e verificação do par de controle de concordância. O modo estrito teve duas respostas utilizáveis para avaliação e o modo JSON falhou na validação local nas três tentativas concluídas pelo provedor.

## 18/11/2026 — Papel do LLM na classificação do catálogo

- Esclarecimento confirmado pelo usuário. O LLM classifica todos os erros selecionados sem regra programada, incluindo os publicados por professores. A submissão aciona essa análise independentemente dos achados por código.
- A conferência de `DitadoService.SubmeterRespostaAsync` e `LlmAnalysisProcessor` confirmou o fluxo na implementação. A [especificação PG2](../../Ditado/docs/ESPECIFICACAO_PG2.md), o [contrato da PER-63](../epicos/cor-01-classificacao-hibrida.md) e o [relatório vivo](relatorio-aplicacao.md) foram alinhados com a decisão. A validação com provedores reais segue na PER-65.

## 18/11/2026 — Operação Docker da PER-65

- Registrada a decisão de implantação inicial no servidor da faculdade: enviar a imagem sem credenciais e injetar chaves, modelos e limites por um `.env.production` privado no `docker compose`.
- O arquivo de ambiente permanece fora do Git e com acesso restrito; uma pipeline futura poderá substituir o arquivo por secrets do ambiente de deploy. Atualizados o Compose, o exemplo de configuração e o relatório da PER-65.

## 18/11/2026 — Plano da classificação híbrida e da pesquisa

- Registrada a COR-01 (PER-22) como concluída e detalhada a sequência aprovada para a PER-18. A PER-63 reúne o fluxo com provedor simulado (PER-64) e a validação dos quatro provedores (PER-65). Revisão humana e exportação auditada ficam na PER-66.
- Atualizados a [especificação PG2](../../Ditado/docs/ESPECIFICACAO_PG2.md), o [contrato da classificação](../epicos/cor-01-classificacao-hibrida.md), o [referencial](../REFERENCIAL_PROJETO.md) e o [relatório vivo](relatorio-aplicacao.md). A revisão registra critérios de aceite e pendências de ativação. As fatias novas permanecem planejadas.
- Referências conferidas no Linear e no contrato. A validação funcional das novas fatias pertence aos ciclos de implementação.
- Complementada a V0.27 do relatório com RF43 a RF49, RNF14 a RNF18 e CU15 a CU17. Os novos itens registram o plano aprovado, a coleta de lacunas, a fila MySQL, a cadeia de provedores, a validação da saída, a revisão e os dois CSVs de pesquisa. Corrigido o link da exportação para a seção vigente do contrato.
- Conferidos os identificadores, a correspondência entre requisitos e casos planejados, as tabelas e os links locais com âncoras. A consulta ao Linear confirmou a PER-22 concluída, a PER-63 em andamento e PER-64 a PER-66 no backlog.

## 17/11/2026 — Revisão dos requisitos e casos de uso do MVP

- Atualizados atores, requisitos funcionais e não funcionais, regras de negócio e casos de uso do [relatório vivo](relatorio-aplicacao.md). A correspondência com os IDs do PDF facilita a revisão acadêmica e preserva as metas históricas sem medição.
- Adicionada a [fonte editável do diagrama de casos de uso](diagramas/casos-de-uso.md) e atualizado o [índice](indice-diagramas.md). O diagrama acompanha as condições e exceções dos casos documentados.
- O levantamento cruzou o PDF de setembro de 2025, o backend `424ed94`, o frontend `14905a7`, os contratos de multi-tenant e catálogo, os relatórios COR-01 e PER-59 e as evidências do Linear. As diferenças entre API, interface, regras acordadas e cobertura de QA foram registradas no relatório.
- Verificadas a correspondência entre os requisitos atuais e os casos de uso, a cobertura dos IDs legados e os links do material atualizado. A implantação, os testes funcionais e a revisão acadêmica do diagrama não foram reexecutados nesta etapa.

## 17/11/2026 — PER-22 integra seleção e classificação por regras

- A seleção CAT-05 passou a ser gravada no backend oficial, validada por escola e turma e congelada na primeira resposta.
- A classificação por código usa as definições selecionadas com vínculo explícito. O resultado apresenta nomes do catálogo e mantém os tipos legados.
- A especificação PG2 passa a prever LLM assíncrono para definições selecionadas sem executor, inclusive em respostas já classificadas por outra regra. Pesquisa e LLM permanecem como planejamento da PER-18.
- Builds da API e do frontend concluídos. Os 139 testes pertinentes e o fluxo HTTP em MySQL isolado passaram. A comparação da suíte completa confirmou as mesmas 21 falhas da base. [Relatório de ciclo e limitações](../relatorio-ciclo-cor01-2026-11-17.md)
- A revisão da COR-01 alinhou as novas tentativas de ditados legados sem seleção ao contrato. Cada tentativa recebe nota, e respostas incorretas ficam revisáveis. As classificações históricas continuam disponíveis nos relatórios.
- A decisão de arquivamento foi incorporada ao contrato COR-01/CAT-05. Regras programadas continuam nas aplicações já atribuídas que conservem a seleção, e o item arquivado fica indisponível para novas seleções e atribuições.

## 16/11/2026 — PER-59 corrige publicação e consulta no Catálogo de erros

- A escola é inferida apenas para Instituição e Turmas. A definição ativa e sua publicação vigente passam pela validação antes de serem gravadas juntas.
- O POST diferencia escopo inválido (400) de acesso recusado (403). A especificação OpenAPI documenta o corpo, o alcance e as respostas de publicação.
- Build concluído com 0 erros. Os 65 testes pertinentes passaram, incluindo POST com 201, lista ativa, detalhe, isolamento entre escolas e ausência de gravação parcial em recusas. As 21 falhas da suíte completa já ocorriam na base.
- A validação inicial usou API em memória enquanto o Docker Engine estava indisponível. Fontes, arquivos e resultados estão no [relatório do ciclo PER-59](../relatorio-ciclo-per59-2026-11-16.md).
- Na revisão anterior ao QA, a alteração de visibilidade passou a verificar a autorização sobre o registro e o destino. A publicação vigente é preservada em recusas. Build com 0 erros e 72 testes pertinentes aprovados, com as mesmas 21 falhas preexistentes na suíte completa.
- O QA independente aprovou a publicação, a lista ativa, o detalhe e o isolamento entre escolas em MySQL e no navegador. O schema de QA exigiu um ajuste manual por três migrations preexistentes de cadastro, PIN e chamada que o EF não descobriu.

## 09/11/2026 — SDK local do backend estabilizado

- Fixado o SDK `9.0.320` em `global.json`, alinhado ao alvo `net9.0` da API.
- Adicionado `scripts/build-api.ps1`, que usa a instalação local do SDK, desativa servidores persistentes e limita o MSBuild a um nó para ambientes com poucos recursos/permissões restritas.
- Validação confirmada: restore e build da API concluídos com 0 erros; permanecem apenas avisos existentes de conflito de versões do EF Core e variável não utilizada.
- Fonte: diagnóstico do ambiente local em 09/11/2026 e arquivos de projeto do backend.

## 09/11/2026 — Correção da criação de turmas

- A tela de Turmas passou a carregar o contexto escolar ativo e enviar `escolaId` no POST de criação; o backend exige esse vínculo para novas turmas.
- Mensagens de erro da API agora são exibidas no snackbar em vez de apenas `Erro ao salvar turma`.
- Frontend recompilado e container local atualizado; MySQL preservado.

## 09/11/2026 — Criação de erro com visibilidade explícita

- Atualizado o texto da tela para `Criar novo "Erro"` e `Preencha os dados para registrar um novo tipo de erro encontrado em ditados.`
- Adicionado seletor de nível de privacidade, ordenado do mais restrito ao mais amplo; novos erros passam a ser publicados por padrão como `Instituição`, sem estado ambíguo de `Não publicado`.
- O POST de criação agora persiste a publicação de visibilidade junto com o erro; a opção `Turmas` permanece bloqueada no formulário até que existam turmas-alvo para seleção.
- A seção de visibilidade foi movida para antes de Exemplo e os rótulos foram simplificados para `Apenas professores da turma`, `Todos da escola` e `Todos os usuários da plataforma`; removida a referência à correção automática/IA do recibo.
- Fontes: decisão do usuário, `PublicarErro.vue`, `PublicarErroRequest`, `MarketplaceService` e `VisibilidadeService`; builds local da API, testes e frontend concluídos sem erros.

## 09/11/2026 — PER-55: atualização do catálogo de erros e controle de escopo

- Criado `PUT /api/ErrosCatalogo/{id}` com validação de autoria, vínculo escolar do Administrador da Escola e capability `AdministradorGeral`.
- Mantida a imutabilidade após a primeira associação do erro a uma aplicação de ditado; erros arquivados não podem ser editados.
- Atualizadas as anotações Swagger, testes de serviço/controller e a tela do catálogo para ocultar Editar/Arquivar quando o administrador não possui vínculo/capability global.
- Corrigida a regra visual para considerar qualquer contexto escolar ativo como escopo válido do Administrador da Escola; a capability global continua sendo reconhecida separadamente.
- Fontes: código do backend/frontend, testes `Per53TenantScopeTests` e `MarketplaceControllerTests`, issue `PER-55`; status: build validado, execução do host de testes pendente de ambiente.

## 09/11/2026 — Criação de erro apresentada como cartão

- Registrada a melhoria visual da tela de criação/edição de erros do catálogo: o formulário passou a ter um cartão próprio, com cabeçalho contextual, ícone e destaque visual.
- Mantidos os campos, validações, ações e contratos existentes.
- Issue de acompanhamento: [PER-54](https://linear.app/joaomoutinho/issue/PER-54/transformar-criacao-de-erro-em-cartao-no-catalogo).
- Status: implementação realizada no frontend `ditado-main`; `npm run build` concluído com sucesso (apenas aviso já existente sobre tamanho de chunks).
- Fonte: decisão do usuário em 09/11/2026 e alteração em `src/views/PublicarErro.vue`.

## 07/11/2026 — Escopo da importação de lista de chamada atualizado

- Registrado que o cadastro em lote e a importação de listas de presença em CSV, XLS e XLSX estão no fluxo funcional atual.
- Registrada a issue `PER-43` como melhoria planejada, sem reabrir o fluxo já funcional.
- Delimitadas as melhorias futuras: excluir linhas inválidas, corrigir a extração de matrícula do arquivo sintético, permitir mapeamento manual de colunas e avaliar a separação entre extração e revisão.
- Status: mudança de escopo documental baseada na decisão do usuário e na issue Linear PER-43; nenhuma alteração de código, banco ou artefato derivado foi feita nesta atualização.
- Fontes: decisão do usuário em 07/11/2026, arquivo de referência `C:\Users\lucas\Downloads\lista_presenca_ficticia.csv` e issue [PER-43](https://linear.app/joaomoutinho/issue/PER-43/importacao-de-chamada-melhorar-extracao-de-matricula-e-edicao-de).

## 07/11/2026 — V0 do relatório vivo

- Criado `docs/documentacao/relatorio-aplicacao.md`.
- Registrado o estado atual conhecido da aplicação Ditado.
- Separados itens implementados, planejados, legados, hipóteses e desconhecidos.
- Incluídas arquitetura, funcionalidades, requisitos, regras, persistência, fluxos, segurança, fundamentação pedagógica, QA, riscos e pendências.
- Referenciado o diagrama ER existente e listados os diagramas ainda necessários.
- Nenhum código, banco, serviço ou issue do Linear foi alterado nesta etapa.

### Fontes usadas

- código e estrutura do backend;
- `README.md`;
- `docs/REFERENCIAL_PROJETO.md`;
- `Ditado/docs/ESPECIFICACAO_PG2.md`;
- `Ditado/docs/HISTORIAS_EPICO_CATALOGO.md`;
- contratos e relatórios em `docs/epicos/` e `docs/relatorio-ciclo-*.md`;
- relatórios de QA;
- referências pedagógicas em `docs/referencias/`.

### Pendências

- revisão humana da V0;
- dados acadêmicos e institucionais;
- validação dos limites entre estado atual e planejamento;
- definição dos próximos diagramas e prioridade de detalhamento.

## 07/11/2026 — Refinamento MT-04 incorporado à prévia

- Registrado no relatório o refinamento técnico proposto para persistência, isolamento e histórico multi-tenant.
- Incluídas as decisões sobre atividades já atribuídas, aluno ingressante, arquivamento, suspensão do professor e adoção entre escolas.
- Mantido o status como planejamento, sem implementação, migration ou alteração de dados vivos.
- Pendências técnicas do MT-04 foram adicionadas à lista de validação.

## 07/11/2026 — Decisão confirmada sobre aplicações do MT-04

- Registrado que uma turma não pode receber aplicações duplicadas do mesmo ditado.
- Registrado que novos alunos entram na aplicação existente e só acessam após atribuição.
- Registrado que o aluno pode realizar várias tentativas, cada uma com resultado próprio, referenciando a mesma aplicação e revisão imutável.
- Status: decisão confirmada pelo usuário; sem alteração de código ou banco.
- Fontes: conversa do projeto e comentário Linear associado ao PER-29.

## 07/11/2026 — Imutabilidade simples de ditados no MT-04

- Registrado que ditado aplicado ou iniciado fica imutável nesta etapa.
- Correções de texto, áudio ou resposta esperada exigem novo ditado.
- Registrado que não haverá versionamento complexo do mesmo cadastro neste momento.
- Status: decisão confirmada pelo usuário; sem alteração de código ou banco.
- Fontes: decisão do usuário e comentário Linear associado ao PER-29.

## 07/11/2026 — Rastreamento do MT-04 no Linear

- Registrada a issue `PER-30 — Persistência, isolamento e histórico` como referência de acompanhamento do MT-04.
- Link: https://linear.app/joaomoutinho/issue/PER-30/mt-04-persistencia-isolamento-e-historico
- Status documental: refinamento técnico simples/incremental, sem implementação de código ou migration.

## 07/11/2026 — Parecer técnico incremental do MT-04

- Registrada como recomendação a manutenção do modelo atual, sem `DitadoRevisao` ou `AudioVersao` nesta etapa.
- Registrada a proposta de congelar o ditado na primeira atribuição, exigir novo `DitadoId` para correções e manter uma aplicação única por turma e ditado.
- Registrados múltiplos resultados em `RespostaDitado`, seleção de erros por aplicação, FKs/índices objetivos, transações curtas e testes MySQL.
- Status: parecer técnico, não decisão de escopo e não implementação.
- Fonte: comentário técnico na issue Linear PER-30.

## 07/11/2026 — Arquivamento e tentativas no MT-04

- Registrado que arquivamento bloqueia novas atribuições, mas não interrompe tentativas de alunos já vinculados à aplicação.
- Registrado que remover o aluno da turma bloqueia novas tentativas desse aluno e preserva o histórico.
- Status: decisão confirmada pelo usuário; sem alteração de código ou banco.
- Fonte: comentário do usuário na issue Linear PER-30.

## 07/11/2026 — Sequência planejada do MT-04

- Registradas as dez etapas: baseline/documentação/ER/contratos; inventário/migração; fundação tenant; sessões/auditoria; aplicações/tentativas; visibilidade; áudio/exportação; testes MySQL; QA; UX.
- Registrados riscos e dependências relacionados a isolamento entre escolas, histórico, revogação, disco, contratos e protótipos.
- Status: planejamento, sem alteração de código e sem autorização automática de implementação.

## 07/11/2026 — Refinamento da sequência do MT-04

- Ajustada a sequência para incluir backup/restauração em cópia, fundação de `EscolaId`, vínculos, integridade, autorização e sessões antes das rotas tenant-aware.
- Registrada a dependência de aplicações antes de CAT-05/COR-01 e de backup/armazenamento antes da limpeza de áudio.
- Mantidos QA e UX antes das telas.
- Status: planejamento, sem alteração de código ou banco.

## 07/11/2026 — Decomposição Linear do MT-04

- Registradas as etapas PER-31 a PER-38: baseline; EscolaId; autorização/sessões/auditoria; aplicações/participação/tentativas; visibilidade/arquivamento; áudio/exportação; testes MySQL/QA; protótipos UX.
- Registrado que PER-31 está In Progress e as demais etapas estão em Backlog, com dependências no Linear.
- Status: planejamento/executável, sem alteração de código nesta decomposição.

## 07/11/2026 — Baseline do PER-31

- Registrada a branch `codex/mt04-foundation-tenant`.
- Registrada a ausência de `Escolas` e `VinculosEscolares` e o histórico de migration até `20261106051829_PublicarErroMarketplace`.
- Registrado backup lógico privado pré-migration concluído com `mysqldump --single-transaction --no-tablespaces --routines --triggers`.
- Registrado que nenhuma migration, dado ou serviço foi alterado no baseline.
- Registrado bloqueio técnico de `pending model changes` por divergência entre assembly de inicialização/API e snapshot EF; fundação/migration permanecem locais até validação.
- Status: fatos do PER-31, sem parecer ou decisão de escopo.

## 07/11/2026 — Conclusão registrada do PER-31/PER-32

- Registrada a conclusão de PER-31 e PER-32.
- Registrada a aplicação única da migration `20261107044724_AdicionarFundacaoTenant` após backup e validação do modelo.
- Registradas as tabelas `Escolas` e `VinculosEscolares` vazias, FKs/índices/uniques validados e dados legados preservados.
- Registrados API/frontend HTTP 200 e `MarketplaceControllerTests` 33/33 aprovados.
- Registrada validação de schema/regressão pelo QA sem achado funcional, com limitação de runner por ausência de `testhost.dll`.
- Registrado início do PER-33.
- Status: atualização factual, sem opinião ou aprovação adicional da documentação.

## 07/11/2026 — Incidente controlado de migration no PER-33

- Registrado que `dotnet ef migrations remove --no-build --force` utilizou assembly anterior.
- Registrado rollback local apenas das tabelas novas vazias `Escolas`/`VinculosEscolares` e do histórico.
- Registrado que nenhum dado legado foi alterado.
- Registrado plano do Fullstack para recompilar, corrigir snapshot, regenerar migrations e validar SQL, histórico e contagens antes de reaplicar.
- Registrado QA como gate antes do PER-34.
- Status: incidente controlado, sem alteração de escopo.

## 07/11/2026 — Atualização do PER-33 após reaplicação

- Registrada a aplicação da migration `20261107050300_AdicionarFundacaoTenant` após backup e revisão SQL.
- Registradas as tabelas criadas `AuditoriaEventos`, `Escolas`, `SessoesUsuarios` e `VinculosEscolares`, todas com zero registros.
- Registrada a ausência de `DROP`, `UPDATE` e backfill, com dados legados preservados.
- Registradas a confirmação do histórico e de `has-pending-model-changes`.
- Registrada a limitação ambiental do runner/SDK: `SecurityException` de telemetria e falha de ambiente impediram concluir suíte/build; sem erro de código reportado.
- Registrados QA oficial acionado e PER-34 bloqueado até validação.

## 07/11/2026 — Contexto escolar e autorização no PER-33

- Registrado `GET /api/usuarios/contexto-escolar`.
- Registradas validação server-side por vínculo/escola ativa e auditoria de decisões permitidas/negadas.
- Registrados testes InMemory isolados de serviço e revogação revisados pelo QA.
- Registrada limitação de execução do runner/SDK por falha de workloads e saída vazia, com zero testes executados.
- Registradas lacunas de E2E autenticado, controller/claims, escola inativa e concorrência.
- PER-33 permanece In Progress e PER-34 bloqueada.

## 07/11/2026 — Fechamento do PER-33

- Registrada aceitação do QA após confirmação de schema/migration.
- Registrados 6/6 testes isolados aprovados, cobrindo serviço e controller/header.
- Registrado build .NET 9 estável, com zero erros e avisos preexistentes.
- Registradas como limitações futuras não bloqueantes as coberturas runtime de claims/JTI inválido, expiração e concorrência.
- Registrada transição no Linear: PER-33 Done e PER-34 In Progress.

## 07/11/2026 — Compatibilidade temporária do PER-34

- Registrada a preservação e legibilidade do legado `TurmaDitado`/`TurmaAluno`/`RespostasDitados`.
- Registradas novas escritas exclusivamente em `AplicacaoDitado`/`Participacao*`, sem escrita dupla.
- Registrado que limpeza do banco não está autorizada.
- Registrado que migrations dependem de adaptadores e testes.
- Status: decisão confirmada pelo usuário.

## 07/11/2026 — Melhor resultado principal nos relatórios

- Registrado conflito anterior em que relatórios do professor usavam a primeira tentativa.
- Registrado ajuste dos caminhos legado/novo para selecionar o melhor resultado por aluno em nota, data e métricas de erros.
- Registrada preservação de todas as tentativas.
- Registrados build com zero erros e 21/21 testes de `ProfessorService` aprovados.
- Registrada investigação detalhada de métricas no PER-40 para etapa posterior.

## 07/11/2026 — Fechamento do PER-34

- Registrada aplicação única da migration após backup verificável.
- Registradas contagens legadas preservadas e novas tabelas vazias.
- Registrados build sem erros, 9/9 testes isolados e 21/21 testes de `ProfessorService` aprovados.
- Registrada aceitação pelo QA.
- Registradas como limitações não bloqueantes a ausência de consumidores de `ParticipacaoTurma` nesta fatia e a investigação separada no PER-40.
- Registrada transição no Linear: PER-34 Done e PER-35 In Progress.

## 07/11/2026 — EscolaId nullable no PER-35

- Registrado que `Turma.EscolaId` será inicialmente nullable.
- Registrada a ausência de backfill automático para turmas legadas.
- Registrado que novas turmas e novas publicações exigem escola definida.
- Registrada a preservação da legibilidade de registros antigos nulos até mapeamento explícito.
- Status: decisão aprovada no PER-35.

## 07/11/2026 — Início funcional do PER-35

- Registrado que o gate de `Turma.EscolaId` foi concluído com migration aplicada e QA aceito.
- Registrado o início da implementação funcional de visibilidade e arquivamento para Ditados e Catálogo de erros.
- Registrados como pendentes arquivos, testes, revisão do QA e novo gate de backup/migration.

## 07/11/2026 — Correção fail-closed do PER-35

- Registrada exigência de vínculo, papel e ator para autorização.
- Registrado que Administrador sem vínculo é negado.
- Registradas restauração autorizada e concorrência controlada.
- Registrada validação final em andamento.
- Registrada pendência da capability/claim explícita do Administrador Geral/Técnico, sem inferência por ausência de vínculo.

## 07/11/2026 — Capability do Administrador Geral/Técnico

- Registrada decisão aprovada de identificação por capability explícita persistida.
- Registrado que a capability fica desativada por padrão.
- Registrado que acesso global não será inferido pela ausência de vínculo escolar.
- Implementação e validação permanecem pendentes.

## 07/11/2026 — Implementação da capability AdministradorGeral

- Registrado `Usuario.AdministradorGeral` com padrão `false`.
- Registrados claim JWT e guards fail-closed.
- Registrado que nenhuma conta existente foi promovida.
- Registrada migration aditiva gerada, ainda não aplicada.
- Registrados 6/6 testes aprovados e build sem erros.
- Registrados QA e gate de backup como pendências.

## 07/11/2026 — Transição PER-35 para PER-36

- Registrado encerramento do PER-35 após QA e gate pós-DDL.
- Registrado início do PER-36, dedicado a áudio e exportação segura.
- Reafirmadas as decisões de limpeza em duas fases após 24 horas, preservação de referenciados e exportação sem áudio com limites.

## 07/11/2026 — Persistência, áudios e exportação no MT-04

- Registrado MySQL/InnoDB compartilhado com isolamento por `EscolaId` e autorização server-side.
- Registrada retenção de 24 horas para áudios não atribuídos antes da limpeza em duas fases.
- Registrado que áudios referenciados por aplicação, tentativa ou histórico nunca são removidos.
- Registrada exportação direta sem áudio, com cursor/streaming limitado e limites de linhas, tamanho e tempo.
- Registrada recusa acima dos limites e ausência de arquivo temporário/e-mail nesta etapa.
- Status: decisões confirmadas pelo usuário; sem alteração de código ou banco.
- Fonte: comentário do usuário na issue Linear PER-30.

## 07/11/2026 — Estratégia de transição do PER-34

- Registrada a decisão do usuário pela compatibilidade temporária entre o modelo legado e as novas entidades de aplicação/participação.
- Dados legados permanecem preservados e legíveis durante a transição; novas escritas devem usar somente o modelo novo.
- Registrada a proibição de duas escritas concorrentes e de limpeza do banco de testes sem aviso e autorização explícitos.
- Migration de aplicações/participações permanece condicionada à definição dos adaptadores e testes de transição.
- Fontes: decisão do usuário, parecer do gerente de projetos e levantamento do Fullstack 01.
- Status: decisão confirmada; implementação da transição ainda pendente.

## 07/11/2026 — Métrica principal dos relatórios do professor

- A verificação identificou que os relatórios usavam a primeira tentativa como métrica principal, em conflito com a decisão do MT-04.
- O Fullstack ajustou os caminhos legado e novo para selecionar o melhor resultado por aluno; nota, data e métricas de erros passaram a usar esse resultado.
- Todas as tentativas continuam preservadas no histórico.
- Validação registrada: build sem erros e 21/21 testes do `ProfessorService` aprovados.
- A investigação detalhada de quais métricas devem exibir primeira tentativa, melhor resultado ou ambas foi registrada no PER-40 para etapa posterior.

## 07/11/2026 — Aplicação controlada do PER-34

- Registrada a aplicação única da migration `20261107052632_AdicionarAplicacoesParticipacoes` após backup lógico verificável e revisão do SQL.
- Registrado o backup `mt04-pre-per34-20261107.sql`, com 511.321 bytes e SHA-256 `3947C04632684444A0317108D2B598FD307B22A6EBD3E03455A5BC675CE3CF00`.
- Contagens legadas preservadas após a aplicação: TurmaDitados=2, TurmaAluno=1, RespostasDitados=15, RespostaSegmentos=112 e ErrosCatalogo=5; tabelas novas iniciaram vazias.
- Registrados build sem erros e 9/9 testes isolados relevantes aprovados; a suíte do ProfessorService alinhada ao melhor resultado passou 21/21.
- QA final ainda deve confirmar a transição e recomendar o fechamento do PER-34.

## 07/11/2026 — Escola canônica da turma no PER-35

- Registrada decisão de escopo aprovada pelo usuário: adicionar `Turma.EscolaId` inicialmente nullable, com FK e índice para `Escolas`.
- Não haverá backfill automático das turmas legadas; registros sem escola permanecem legíveis até mapeamento explícito.
- Novas turmas e novas publicações exigirão escola definida; o vínculo do professor continua como checagem adicional de autorização.
- Fonte: decisão do usuário, após parecer do gerente de projetos e do QA oficial.
- Status: decisão confirmada; implementação e validação do PER-35 pendentes.

## 07/11/2026 — Fundação `Turma.EscolaId` preparada e revisada

- O Fullstack adicionou `Turma.EscolaId` nullable, navegação, FK restritiva e índice; a criação de novas turmas exige escola ativa.
- Novas atribuições bloqueiam turmas legadas sem escola e validam, no servidor, o vínculo ativo do usuário autenticado e do professor responsável na mesma escola.
- A migration `20261107062008_AdicionarEscolaTurma` é aditiva (coluna nullable, índice e FK), sem backfill, `UPDATE` ou `DROP`; não foi aplicada ao banco.
- Validação registrada: build com 0 erros, `TurmaEscolaTests` 4/4 aprovados e modelo sem alterações pendentes.
- QA oficial aceitou esta fatia, condicionando qualquer aplicação ao gate separado de backup, revisão do SQL e verificação pós-DDL.
- Fonte: Fullstack 01, QA oficial e decisão de escopo do usuário; status: implementação preparada, migration pendente de gate operacional.

## 07/11/2026 — Aplicação controlada da migration do PER-35

- Após o aceite do QA, foi gerado o backup lógico `backups/mt04-pre-per35-20261107-032819.sql` com 475.566 bytes e SHA-256 `2539FC2BDB8B56CD99BC30E0C99865104640836141E796B544A2BFC057C3C7AE`.
- A migration `20261107062008_AdicionarEscolaTurma` foi aplicada uma única vez com lock do EF Core, sem backfill, `UPDATE` ou `DROP`.
- Verificação pós-DDL: `Turmas.EscolaId` é nullable; FK `FK_Turmas_Escolas_EscolaId` aponta para `Escolas(Id)` com `RESTRICT`; índice `IX_Turmas_EscolaId` existe; migration consta em `__EFMigrationsHistory`.
- Contagem após a aplicação: 1 turma, 1 sem escola; nenhum registro foi preenchido automaticamente.
- Limitação observada: o primeiro dump tentou tablespaces e encontrou falta de privilégio `PROCESS`; o backup válido foi refeito com `--no-tablespaces`, concluído e hash registrado acima.
- Fonte: Local App Runner e consultas SQL pós-DDL; status: gate de persistência concluído, permanecem as histórias funcionais de visibilidade/arquivamento do PER-35.

## 07/11/2026 — Capability explícita do Administrador Geral

- Registrada decisão do usuário: o acesso global do Administrador Geral/Técnico será uma capability persistida no usuário, desativada por padrão.
- A capability será validada no servidor e refletida em claims/contexto autenticado; não será inferida por ausência de vínculo nem recebida do frontend.
- Administradores escolares continuam limitados aos vínculos ativos; contas existentes não serão promovidas automaticamente.
- Status: decisão confirmada; implementação, testes e migration aditiva pendentes.

## 07/11/2026 — Parecer técnico sobre a capability global

- Gerente de projetos, QA e especialista em banco convergiram que o booleano `AdministradorGeral NOT NULL DEFAULT false` é adequado para a migration inicial, sem backfill ou promoção automática.
- O claim JWT deve ser apenas contexto; guards críticos devem consultar a capability atual, usuário ativo e sessão válida no servidor.
- Antes do gate operacional, deve existir operação dedicada de concessão/revogação, fora do DTO genérico, com transação, auditoria e invalidação das sessões do alvo.
- A capability não substitui `VinculoEscolar`; administradores escolares continuam limitados à própria escola. Não criar tabela genérica de capabilities nesta etapa.
- Status: recomendação técnica aceita para implementação; operação dedicada e testes ainda pendentes.

## 07/11/2026 — Aplicação das migrations de visibilidade e capability global

- Backup pré-DDL registrado em `backups/mt04-pre-visibility-capability-20261107-041412.sql`, com 475.810 bytes e SHA-256 `29DD3F41E43BCB4B0F10F1B4657C4A220EF64878EAF4D30F6809DBCE66C5CCDE`.
- Aplicadas, em ordem e uma única vez, as migrations `20261107063402_AdicionarVisibilidadeArquivamento` e `20261107070513_AdicionarCapabilityAdministradorGeral`, com lock do EF Core.
- Verificado por leitura: quatro tabelas de publicação; colunas de arquivamento nullable; `Usuarios.AdministradorGeral` NOT NULL com default 0; índices únicos/compostos; FKs de domínio `RESTRICT` e junções `CASCADE`.
- Contagens preservadas: usuários=3, administradores gerais=0, ditados=8 e erros=5; nenhuma conta foi promovida e nenhum backfill foi executado.
- Status: gate de persistência do PER-35 concluído; aguarda aceite pós-DDL do QA e validação final da suíte no ambiente compatível.

## 07/11/2026 — Encerramento do PER-36: áudio e exportação segura

- O Fullstack implementou retenção de áudio em duas fases: candidatos acima de 24 horas sem `AplicacaoDitado`, `TurmaDitado` ou `RespostaDitado`, confirmação com revalidação em transação `Serializable`, preservação de registros/metadados e auditoria de selecionados, removidos e preservados.
- A exportação de respostas não inclui áudio, valida escolas ativas e escola canônica da aplicação, aplica cursor e limites de linhas/tamanho/tempo, audita recusas e cancelamentos e gera o CSV incrementalmente em arquivo temporário limitado antes de iniciar o download; o temporário é removido em `finally`.
- A autorização global exige simultaneamente `TipoUsuario.Administrador` e `AdministradorGeral=true`; flags inconsistentes em professores são negadas.
- Evidências: `AudioExportacaoTests` 5/5 e build sem erros; nenhuma migration ou alteração de produção foi feita nesta história.
- O QA independente aceitou o PER-36. Limitação: o runner não executou a suíte por incompatibilidade já reproduzida entre VSTest 17.14.1 e TestHost/TestPlatform 18.0.1; o aceite baseou-se na inspeção e na suíte do Fullstack. Melhoria não bloqueante: evento específico para falha de limite durante a geração.
- Fonte: código, testes, parecer do gerente de projetos, QA independente e Linear `PER-36`; status: implementado e aceito, com limitação de ambiente registrada.

## 07/11/2026 — Início dos gates PER-37 e PER-38

- O PER-37 foi iniciado para repetir a validação real em MySQL e executar o QA independente. O gate está temporariamente bloqueado no ambiente atual: não há cliente `mysql`/`mariadb`, o Docker Desktop não está acessível pelo named pipe, não há listener MySQL local e o runner VSTest 17.14.1 não negocia com TestHost/TestPlatform 18.0.1. A verificação do Local App Runner foi somente leitura e não alterou dados.
- O PER-38 foi iniciado com o agente UX para prototipar os fluxos multi-tenant antes de qualquer implementação de telas: escola no cadastro, contexto escolar, visibilidade, atribuição, acesso negado, arquivamento, áudio e exportação. O padrão visual existente e a linguagem simples para professores permanecem requisitos.
- Fonte: QA oficial, Local App Runner, Linear `PER-37`/`PER-38` e coordenação; status: PER-37 bloqueado por infraestrutura externa, PER-38 em prototipação.

## 07/11/2026 — Protótipo UX do PER-38 disponível

- O agente UX produziu o protótipo navegável `per38-multi-tenant.html` no diretório de visualizações da tarefa. Ele cobre escolha/criação de escola, escola ativa, visibilidade Público geral/Instituição/Turmas, atribuição, acesso negado, arquivamento/restauração e limpeza/exportação de áudio.
- O protótipo preserva o shell visual existente e a nomenclatura de produto **Ditados** e **Catálogo de erros**. Ainda não há implementação de telas; a aprovação visual é pré-requisito para solicitar trabalho ao Fullstack.
- Fonte: protótipo e parecer do agente UX; status: artefato produzido, aguardando aprovação.

## 07/11/2026 — Gate de persistência isolada do PER-37

- O Docker Desktop foi reabilitado e o gate foi executado no container existente `ditado-mysql` (`mysql:8.0.21`, contexto `desktop-linux`, `127.0.0.1:3306`, estado `healthy`), sem recriar ou remover container/volume.
- Foi gerado backup lógico consistente antes dos cenários mutáveis: `work/backups/ditado-before-per37-root-20261107-044241.sql`, 480.858 bytes, SHA-256 `2D4CC003D712507AC44E382DE6371A8429E63548715C4FF7FF2D7A3D719BF627`.
- O backup foi restaurado no schema derivado `ditado_per37_validation_20261107`, preservado para auditoria. O dump pós-cenários ficou em `work/backups/ditado-per37-validation-schema-20261107.sql`, 481.918 bytes, SHA-256 `94BCAD9CD8DE2EE7127A93551DFFFCC5DA4B76EB9D5A635BF9AD3A9319B38923`.
- No derivado foram confirmados baseline/contagens, 25 tabelas, capability `AdministradorGeral` 0→1, arquivamento com metadados, sessão revogada, auditoria, rejeição de publicação duplicada por índice único (1062) e rejeição de escola inexistente por FK (1452). O banco compartilhado não foi alterado.
- O QA aceitou o gate de persistência/constraints, mas não o aceite final: ainda faltam execução de API/serviços contra o derivado, isolamento/guards por endpoints, concorrência, retenção de áudio, exportação/cancelamento/auditoria funcional e regressão automatizada. O runner continua incompatível entre VSTest 17.14.1 e TestHost/TestPlatform 18.0.1.
- Fonte: Local App Runner, Fullstack, QA, gerente de projetos e Linear `PER-37`; status: implementação de persistência validada, aceite funcional pendente.

## 07/11/2026 — Aceite funcional do PER-37 após correção MySQL

- O filtro de retenção foi corrigido para consulta SQL explícita com `OCTET_LENGTH(AudioLeitura) > 0`, pois tanto `Any()` quanto `.Length` eram reescritos pelo Pomelo para uma expressão não traduzível. A consulta projeta somente identificador, data e tamanho, sem carregar o BLOB para decidir elegibilidade.
- No schema derivado, o build SDK .NET 9.0.320 terminou com exit 0; a API temporária respondeu Swagger 200. Um ditado antigo com 3 bytes foi selecionado e removido, um ditado com áudio vazio foi ignorado, a confirmação retornou 200/1 e as fases de seleção/confirmação foram auditadas. Sem capability, o endpoint retornou 403 explícito.
- Regressões funcionais repetidas: contexto escolar sem vínculo 403, exportação global 200, revogação de sessão 204 e token revogado 401. O banco compartilhado, container e volume permaneceram intactos.
- O QA aceitou funcionalmente o PER-37 no ambiente isolado. A limitação residual é a não repetição da suíte automatizada pelo runner independente devido à incompatibilidade VSTest 17.14.1 × TestHost/TestPlatform 18.0.1; o Fullstack reportou 101/101 com SDK9. A limitação não foi confundida com falha funcional.
- Fonte: código, Local App Runner, Fullstack, QA, gerente de projetos e Linear `PER-37`; status: concluído com limitação de ambiente documentada.

## 07/11/2026 — Decisão do fluxo de escola no PER-38

- O usuário aprovou o fluxo recomendado: o professor escolhe uma escola existente ou cria uma nova no cadastro, mas a seleção não cria vínculo automaticamente.
- O vínculo só será criado por convite ou aprovação. Solicitação autônoma de entrada fica fora desta fatia.
- O protótipo UX será atualizado para mostrar escola selecionada, vínculo pendente/aguardando aprovação e vínculo ativo, sem implementar telas de produção antes da revisão visual.
- Fonte: decisão explícita do usuário, parecer do gerente e Linear `PER-38`; status: decisão confirmada, protótipo em atualização.

## 07/11/2026 — Regra de operações durante vínculo pendente

- Enquanto o professor aguarda convite/aprovação para uma escola existente, o sistema permitirá apenas concluir o próprio cadastro e acompanhar o estado. Turmas, alunos, publicações, atribuições, consultas escolares e exportações permanecerão bloqueadas até o vínculo ativo.
- Ao criar uma escola nova, o professor receberá vínculo ativo e os papéis de Professor e Administrador da Escola na mesma transação, podendo criar turmas e alunos após o cadastro.
- O QA aceitou o protótipo UX atualizado com ajustes menores de acessibilidade/semântica; o UX foi acionado para aplicá-los e tornar o contexto de vínculo pendente visualmente inequívoco.
- Fonte: parecer do gerente, QA e decisão consolidada do usuário; status: regra confirmada, protótipo em ajuste final.

## 07/11/2026 — Encerramento do MT-04

- As oito histórias do épico (`PER-31` a `PER-38`) foram encerradas no Linear.
- A implementação e validação cobrem fundação de tenant/escola, vínculos, autorização server-side, sessões revogáveis, auditoria, aplicações/participações/tentativas, visibilidade e arquivamento, retenção de áudio, exportação segura sem áudio, capability do Administrador Geral e protótipos UX alinhados às telas reais.
- O gate MySQL foi realizado no container existente, com backup e schema derivado preservado; os cenários mutáveis não tocaram o banco compartilhado. O QA aceitou funcionalmente o PER-37 e visualmente o PER-38.
- Limitações mantidas explícitas: a suíte independente do QA não foi repetível no Windows por incompatibilidade VSTest 17.14.1 × TestHost/TestPlatform 18.0.1; o Fullstack reportou 101/101 na execução com SDK9. A recomendação não bloqueante do protótipo é completar headings semânticos/`aria-label` do `aside` se houver nova iteração visual.
- Fonte: Linear `PER-30`/`PER-31`–`PER-38`, código, testes, Local App Runner, Fullstack, QA e gerente de projetos; status: MT-04 concluído com limitações documentadas.

## 07/11/2026 — Correção do reset pós-cadastro e nova história de autenticação

- O QA reproduziu que o cadastro retornava HTTP 200, mas `Cadastro.vue` executava redirecionamento automático para `/login` após 2,5 segundos; a tela desmontava e a confirmação desaparecia.
- O Fullstack removeu o timer/redirecionamento automático, manteve a confirmação persistente, adicionou o botão explícito **Ir para login**, bloqueou reenvio duplicado e limpou senha/confirmação da memória, preservando nome/login/matrícula.
- O build frontend passou com 684 módulos. O QA repetiu o fluxo no Playwright: URL permaneceu `/cadastro` após 30 segundos, alerta permaneceu visível, houve exatamente um POST, e o botão navegou uma vez para `/login`.
- Foi criada a história Linear `PER-41` para separar login/cadastro de Professor e Aluno. O protótipo `login-cadastro-per38.html` apresenta Professor por e-mail/senha/escola e Aluno por matrícula/código/PIN; a implementação aguarda aprovação explícita do usuário.
- Fonte: código, QA Playwright, Fullstack, gerente e Linear `PER-41`; status: correção implementada e validada, separação de autenticação planejada.

## 07/11/2026 — Cadastro de alunos em lote e PIN criado no primeiro acesso

- Decisão confirmada: o professor ou Administrador da Escola cadastra alunos pela administração de usuários, individualmente ou em lote.
- O lote pode ser preenchido em uma página em formato de planilha e também pode ser pré-preenchido pela importação da planilha de presença da turma. O professor revisa e corrige os dados manualmente antes de confirmar a gravação.
- Nome e número na chamada são obrigatórios para o pré-cadastro. A matrícula é opcional, mas altamente recomendada.
- O código de cadastro segue a composição escola–turma–número na chamada. No primeiro acesso, o aluno informa matrícula ou código de cadastro e cria o próprio PIN; professor e administrador não criam nem visualizam esse PIN.
- Fontes afetadas: `docs/epicos/multi-tenant-mt02.md` e `docs/REFERENCIAL_PROJETO.md`. Status: decisão confirmada, implementação ainda não autorizada até aprovação das telas UX.

## 07/11/2026 — Formatos confirmados para importação de presença

- Decisão confirmada: a importação de presença aceitará arquivos CSV, XLS e XLSX. TSV não faz parte do escopo.
- O fluxo permanece seleção do arquivo, mapeamento das colunas, revisão dos alunos, confirmação e geração dos códigos/convites.
- Fonte: decisão explícita do usuário e Linear `PER-41`; status: escopo confirmado, implementação pendente.

## 07/11/2026 — Escolha explícita de escola no cadastro do professor

- Decisão confirmada: a tela de cadastro do professor deve oferecer as opções **criar nova escola** ou **selecionar escola existente**.
- Ao criar uma escola, o professor recebe vínculo ativo e o papel de Administrador da Escola.
- Ao selecionar uma escola existente, o vínculo fica pendente até aprovação; operações escolares permanecem bloqueadas durante a espera.
- Fontes afetadas: `docs/epicos/multi-tenant-mt02.md` e `docs/REFERENCIAL_PROJETO.md`. Status: regra confirmada, implementação/validação visual pendentes.

## 07/11/2026 — Bloqueio de acesso enquanto vínculo escolar aguarda aprovação

- Decisão confirmada: ao selecionar uma escola existente, o professor fica pendente e não recebe sessão de uso, não entra na plataforma e não acessa dados/operações escolares até a aprovação.
- O acompanhamento do próprio pedido deverá ocorrer por mecanismo específico, sem transformar a pendência em acesso autenticado à aplicação.
- Fonte: decisão explícita do usuário; status: regra confirmada, contrato técnico de acompanhamento pendente.

## 07/11/2026 — Consolidação do fluxo simples de cadastro do professor

- Confirmado que o professor que cria uma escola acumula os papéis de Professor e Administrador da Escola.
- Confirmado que a escola criada fica ativa imediatamente.
- Para escola existente, haverá solicitação de entrada para aprovação; “sem convite separado” significa que não haverá uma segunda etapa de convite enviada por outro canal ou fluxo distinto: a própria solicitação pendente será aprovada pelo administrador da escola.
- O fluxo pendente será simples: mensagem de confirmação, sem token público de acompanhamento nesta etapa. Enquanto aguarda, o professor não recebe sessão nem acessa a plataforma.
- Atualizado `AGENTS.md` para exigir consulta prévia ao `docs/REFERENCIAL_PROJETO.md` e às especificações normativas antes de encaminhar dúvidas de escopo.

## 07/11/2026 — Confirmação do cadastro em página dedicada

- Após cadastro válido, o formulário agora é substituído por uma página dedicada de confirmação, com mensagem de aprovação pendente e ação **Ir para login**.
- A confirmação de senha é validada antes do envio; divergências exibem mensagem acessível sem disparar o POST.
- Após o envio, senhas não permanecem expostas no estado visual.
- QA Playwright aprovou os dois comportamentos; console sem erros funcionais.
- Fonte: código, Fullstack, QA Playwright e Linear `PER-41`; status: implementado e validado.

## 07/11/2026 — Fluxo “Cadastre-se como aluno” para conta pré-cadastrada

- Decisão confirmada: a tela oferece **Cadastre-se como aluno**, mas o fluxo apenas localiza uma conta pré-cadastrada pelo professor ou Administrador da Escola.
- O aluno informa matrícula ou código de cadastro; se encontrado, cria o próprio PIN e segue para a plataforma. Se não encontrado, recebe o aviso para falar com o professor ou administrador da escola.
- Fontes afetadas: `docs/epicos/multi-tenant-mt02.md`, `docs/REFERENCIAL_PROJETO.md` e `PER-41`. Status: implementado e validado por Playwright em 07/11/2026.

## 07/11/2026 — Confirmação do fluxo de ativação do aluno em duas telas

- Decisão confirmada: o aluno não cria uma conta nova. Na primeira tela de **Cadastre-se como aluno**, informa somente a matrícula ou o código de cadastro.
- Quando o pré-cadastro é localizado, a aplicação navega para a segunda tela de PIN já existente. O aluno cria o próprio PIN nessa tela e só então entra na plataforma.
- Quando não há pré-cadastro, deve ser exibida a mensagem: **Você ainda não foi pré-cadastrado na plataforma. Fale com seu professor ou administrador da sua escola.**
- Fontes afetadas: `docs/epicos/multi-tenant-mt02.md` e `docs/REFERENCIAL_PROJETO.md`. Status: implementado e validado por Playwright em 07/11/2026.

## 07/11/2026 — Login automático após criação do PIN do aluno

- Corrigido o fluxo para que a segunda tela configure o PIN e faça uma única autenticação automática, sem repetir o login com o PIN já limpo.
- A aplicação redireciona o aluno para `/aluno` após a criação do PIN; o campo informa o mínimo de quatro caracteres e apresenta erros de validação de forma clara.
- QA Playwright MCP confirmou: verificação HTTP 200, criação do PIN HTTP 200, login automático HTTP 200, navegação para `/aluno` e carregamento de `/api/Alunos/meus-ditados` HTTP 200. Não houve segunda chamada com PIN vazio.
- O caso de identificador inexistente continua exibindo a mensagem exata de não pré-cadastro. A validação usou schema isolado, sem alterar o banco compartilhado.
- Fonte: código do frontend, Fullstack, Runner, QA Playwright e Linear `PER-41`; status: implementado e validado.

## 09/11/2026 — Isolamento de tenant em usuários e ditados (PER-53)

- Consultas de usuários agora respeitam os vínculos escolares ativos do ator; Administrador Geral mantém escopo global explícito e contas sem vínculo não recebem acesso ampliado.
- Listagens e detalhes de ditados incluem o próprio autor e aplicam publicação pública/institucional/de turma conforme o vínculo do ator; atualização de ditado passou a validar escopo server-side.
- A consulta do catálogo permanece global conforme contrato vigente; a publicação exige papel autorizado e vínculo ativo ou capability global.
- Operações por ID de usuários, turmas e ditados agora recebem o ator e validam a escola vinculada; Administrador Geral permanece global, professor fica restrito ao próprio recurso/turma e publicação pública continua consultável.
- Testes de regressão cobrem atualização/aprovação entre escolas, listagem de turmas por ID e exclusão de ditado de outro tenant, além dos cenários anteriores.
- Fonte: código, testes `Per53TenantScopeTests`, `Ditado/docs/ESPECIFICACAO_PG2.md`, `docs/REFERENCIAL_PROJETO.md` e `PER-53`; status: implementação revisada, build validado, execução dos testes pendente por instabilidade do host VSTest local, QA independente ainda não acionado.

## 09/11/2026 — Correção CAT-03 e aceite final do isolamento (PER-53/PER-55)

- Criado o endpoint `PUT /api/ErrosCatalogo/{id}`, com autorização para professor autor, Administrador da Escola com vínculo ativo e Administrador Geral, preservando a imutabilidade de erros arquivados ou já utilizados.
- Ajustadas as ações da tela do catálogo: Administrador sem vínculo/capability não vê edição/arquivamento; Administrador da Escola com contexto ativo e Administrador Geral veem as ações permitidas; professor permanece limitado ao próprio erro.
- Swagger passou a documentar o PUT com respostas 200, 400, 401, 403 e 404. O erro anterior 405 foi eliminado.
- O QA COR-01 revalidou com Playwright visível: edição autorizada 200, arquivamento/restauração 204, bloqueio sem escopo 403, consulta pública compartilhada, ações corretas por perfil, Swagger 200 e console sem erros. Os registros sintéticos foram restaurados para Ativo.
- Limitação não bloqueante: os fluxos completos de ditado/turma não foram exercitados nesta rodada por ausência de fixture de áudio e pelo formulário ainda não enviar `EscolaId`; o isolamento server-side foi coberto pelos testes automatizados e pelos endpoints disponíveis.
- Fonte: código, `Per53TenantScopeTests`, `MarketplaceControllerTests`, Local App Runner, QA COR-01, `Ditado/docs/ESPECIFICACAO_PG2.md`, `docs/REFERENCIAL_PROJETO.md`, `PER-53` e `PER-55`; status: implementado e aceito pelo QA, com limitações de fixture documentadas.
## 2026-11-09 — Catálogo de erros e privacidade nas listagens

- **Status:** implementado/confirmado pelo código e build local.
- **Motivo:** corrigir a ausência de erros recém-criados no catálogo, a separação entre ativos e arquivados e a identificação incompleta de autoria; tornar explícito o nível de privacidade dos erros e ditados.
- **Alterações:** `GET /api/ErrosCatalogo` agora documenta e aplica o filtro `estado=ativo|arquivado`, inclui erros próprios sem publicação vigente e retorna `autorNome` e `nivelVisibilidade`; a consulta de recibo permite ao autor consultar seu próprio erro sem publicação vigente. A tabela do catálogo exibe autoria, privacidade e o estado real do item. A biblioteca de ditados ganhou a coluna de privacidade (`Público geral`, `Instituição`, `Turmas` ou `Não publicado`).
- **Arquivos:** `Ditado.Aplicacao/DTOs/Marketplace/ErroPublicadoResponse.cs`, `Ditado.Aplicacao/DTOs/DitadoResponse.cs`, `Ditado.Aplicacao/Services/MarketplaceService.cs`, `Ditado.Aplicacao/Services/DitadoService.cs`, `Ditado.API/Controllers/ErrosCatalogoController.cs`, `ditado-main/src/views/CatalogoErros.vue`, `ditado-main/src/views/Ditados.vue`.
- **Validação:** build da API concluído com 0 erros; `npm run build` concluído com sucesso; documentação Swagger do endpoint de listagem atualizada por XML annotations. Testes automatizados de integração não foram executados neste ciclo porque a execução local permanece bloqueada pelo runner de testes já identificado no ciclo anterior.
- **Pendência:** QA visual/API deve validar publicação, listagem, arquivamento/restauração e os três níveis de privacidade em ambiente de desenvolvimento.
## 29/11/2026 — PER-98: painel geral do professor

- **Status:** implementação local confirmada; QA e publicação pendentes.
- **Mudança:** novo painel geral com turmas autorizadas, alunos, ditados, respostas avaliadas, acerto médio, evolução observada e referência comparativa. Estados vazios/base zero são explícitos; posição, risco e tendência não são exibidos.
- **Fontes:** `Ditado/docs/ESPECIFICACAO_PG2.md` §17, `docs/epicos/estatisticas-professor-decisoes.md`, protótipo `work/prototipos-estatisticas-ditado.html#painel` e código/testes do ciclo PER-98.
- **Validação:** build API e frontend concluídos; E2E sintético desktop/mobile PASS; VSTest focal bloqueado por timeout de conexão do host local, sem falha de asserção.

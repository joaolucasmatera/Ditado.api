# Relatório de ciclo — PER-98 (painel geral do professor)

**Data:** 29/11/2026  
**Status:** implementação local concluída; publicação e QA independente pendentes.

## Entrega

- Criado `GET /api/Professores/painel`, protegido pelo mesmo escopo de professor/administrador já usado para turmas.
- O serviço agrega turmas autorizadas, alunos ativos, atribuições modernas e legadas, respostas avaliadas, média, ditados realizados e evolução observada em blocos de 14 dias.
- Respostas com aplicação desconhecida/inativa são descartadas; respostas legadas só entram quando a atribuição identifica uma única turma.
- O DTO preserva estado vazio/base zero (`acertoMedio: null`, listas vazias) e uma referência comparativa textual, sem posição, risco ou tendência.
- `PainelProfessor.vue` passou a exibir os quatro indicadores do protótipo, gráfico observado com tabela acessível, referência comparativa, lista de turmas autorizadas e navegação para a turma.

## Arquivos

- `Ditado.Aplicacao/DTOs/Professores/PainelProfessorDto.cs`
- `Ditado.Aplicacao/Services/ProfessorService.cs`
- `Ditado.API/Controllers/ProfessoresController.cs`
- `Ditado.Testes/Services/ProfessorPainelTests.cs`
- `ditado-main/src/services/ditadoService.js`
- `ditado-main/src/views/PainelProfessor.vue`
- `ditado-main/tests/e2e/per98-painel.e2e.js`

## Validação

- `dotnet build Ditado.API/Ditado.API.csproj --no-restore ...`: concluído com 0 erros; permanecem avisos preexistentes de versões do EF Core.
- Compilação do projeto de testes com o novo teste: concluída.
- `npm run build`: concluído (699 módulos; apenas avisos de chunks grandes/CJS).
- E2E focal no servidor npm temporário: PASS — indicadores, evolução, referência, ausência de posição/risco/tendência, navegação da turma, desktop/mobile sem overflow e estado vazio/base zero.
- A execução VSTest do filtro `ProfessorPainelTests` foi tentada, mas o host local não se conectou após 90s (`VSTEST_CONNECTION_TIMEOUT`); não houve falha de asserção observada.

## Limitações e próximos gates

- Não houve publicação, push, Docker ou alteração no banco compartilhado.
- O QA deve repetir Swagger/endpoint com API persistida e validar os agregados com dados reais, incluindo isolamento entre turmas/escolas.

## Handoff de 30/11/2026 — feedback no painel

Esta atualização registra a rodada recebida da coordenação como handoff/validação do ciclo, sem substituir as evidências anteriores nem marcar a issue como concluída.

- Frontend: branch `codex/per-98-painel-professor`, commit `6aaea3b`.
- Backend: commit `c2eecef`, ainda sem push; imagem `ditado-api:relatorios-feedback-c2eecef` em `5031`.
- Contrato de feedback: `PainelProfessorFeedbackDto` inclui `provedor` e `modelo`; GET/POST preservam esses metadados.
- Interface: `/relatorios` identifica “Feedback gerado utilizando modelo de IA <modelo>”; **Ver ditados por turma** abre cartões de turmas/ditados e navega para os resultados.
- Validação da rodada: `npm run build` PASS; `per98-painel.e2e.js` PASS em `5315`; Swagger respondeu HTTP 200 e smoke autenticado confirmou o modelo informado pelo feedback.
- Limites: esta é evidência da rodada e não aceite independente completo. QA, persistência/autorização com dados reais e critérios de conclusão permanecem pendentes. Não houve alteração no banco compartilhado nem push do backend.

## Adendo de QA frontend — 30/11/2026

- O frontend `6aaea3b` passou `npm.cmd run build` com 703 módulos.
- O E2E `tests/e2e/per98-painel.e2e.js` passou em preview npm (`E2E_BASE_URL=http://127.0.0.1:5233`). Foram cobertos início do professor com ditados e filtro, Relatórios com texto do modelo de IA, feedback GET/POST mockado, indicadores, cartões de turma/ditados, navegação para resultados, mobile, estado vazio e retry; nenhum defeito foi observado.
- O preview foi encerrado sem alteração de código ou banco. O backend `c2eecef`/5031 não foi mutado nesta validação; o smoke de integração do feedback permanece apenas como evidência informada anteriormente, não como nova validação de QA.

## Nova entrega frontend — 30/11/2026

- Frontend na branch `codex/per-98-painel-professor`, commit `be61b87`.
- **Relatórios:** removido o bloco **Ditados por turma**. Em **Turmas**, as ações agora oferecem **Ver ditados atribuídos**, com cartão e navegação até os resultados.
- A exportação PDF expande automaticamente os detalhes de valores e contagens antes da impressão/exportação.
- `npm run build` passou com 703 módulos e o E2E passou via npm em `5315`.
- O worktree ficou limpo; API, MySQL e banco compartilhado permaneceram inalterados.
- Estado: entrega frontend aguardando nova validação do QA; não marcar conclusão por inferência.

## Correção de agregação — 30/11/2026

- `Erros mais frequentes` continua listando classificações específicas.
- `Erros por categoria` passa a usar `PainelProfessorDto.Categorias`, agrupando os achados pelo snapshot de categoria pedagógica (código/nome/família), sem reutilizar a lista de erros.
- Registros legados sem categoria permanecem fora do agrupamento pedagógico, preservando sua ausência explícita.

## QA focal e nova entrega — 30/11/2026

- Frontend `48ab5a1`; backend `6c7b936`.
- O cartão de turma reutiliza `GET /api/Professores/meus-ditados-atribuidos` e filtra a turma selecionada.
- O painel separa **Erros por categoria**, formado por snapshots pedagógicos agregados, de **Erros mais frequentes**, formado por classificações específicas. Não há inferência de categoria para registros legados sem essa informação.
- Swagger respondeu HTTP 200. O smoke registrou `categorias=3`, `erros=3` e cinco ditados atribuídos para a turma 5. Build com 703 módulos e E2E `per98` já estavam registrados como PASS.
- Estado: entrega aguardando QA focal da turma de teste 02. Os fatos do smoke e do ciclo permanecem separados do aceite; não marcar conclusão por inferência. API, MySQL e banco compartilhado não foram alterados nesta etapa.

## Regra de cálculo confirmada — 01/12/2026

- **Erros por categoria:** contar ocorrências agrupadas por categoria; o denominador é o total de ocorrências que possuem categoria. Respostas apenas avaliadas não entram nesse denominador.
- **Erros mais frequentes:** contar ocorrências de todos os erros identificados; o denominador é o total de ocorrências identificadas. Respostas apenas avaliadas não entram nesse denominador.
- **Evolução:** o gráfico permanece contínuo nos agrupamentos Dia, Semana e Mês.
- **Diferença de bases:** a base local atual tem 12 erros e 3 ocorrências com categoria; a UI local exibiu 9/12 e 1/3. O cenário E2E usa fixture distinta e exibiu 9/13. Esses números não devem ser tratados como divergência funcional sem equalizar as bases.
- **Estado:** regra registrada após validação; integração e QA focal da turma de teste 02 permanecem pendentes.

## Referência consolidada da revisão — 01/12/2026

- `/relatorios` é uma página independente de `/professor`; o painel antigo foi removido de `/professor`. O recorte cobre 90 dias, indicadores, acerto ponderado por lacunas, ditados realizados por tentativa, evolução Dia/Semana/Mês (Semana padrão), tabela de valores, PDF local, categorias versus erros específicos, aguardando classificação, alunos/palavras, feedback persistido com retry/modelo, loading/erro/retry/vazio/base zero e responsividade em 390 px.
- O backend usa `GET /api/Professores/painel` com escopo autorizado, paginação e agrupamento; Swagger foi atualizado e as agregações usam período e snapshots de categoria. Fontes principais: `RelatoriosProfessor.vue`, `GraficoEvolucaoRelatorios.vue`, `per98-painel.e2e.js`, `ProfessoresController.cs`, `ProfessorService.Painel.cs`, `PainelProfessorDto` e testes.
- Validações informadas: build Vite com 703 módulos, E2E com fixtures em desktop/mobile, smoke Chrome para Dia/Semana/Mês e estados de interface. O E2E cobre categorias 1/3 e erros 9/13.
- Ambientes: frontend `5315`, API de demonstração `5037`; a API compartilhada `5031` não foi substituída. A branch `codex/per-98-painel-professor` ainda tem alterações no worktree, sem push.
- A base persistida local atual tem 3 ocorrências com categoria e 12 erros; o QA deve validar os denominadores na fixture escolhida. A evidência E2E não deve ser confundida com validação persistida. Integração e QA focal continuam pendentes.

## Agrupamento da evolução — 01/12/2026

- O seletor **Agrupar por** do gráfico em `/relatorios` alterna entre Dia, Semana e Mês. O recorte continua em 90 dias, com Semana por padrão. Os pontos usam UTC, em blocos semanais a partir do início do recorte ou meses civis.
- `GET /api/Professores/painel?agrupamento=dia|semana|mes` usa os mesmos acertos e respostas avaliadas do painel. Cada ponto divide a soma dos acertos pela soma das lacunas do período. Sem observações, o período não gera ponto. O parâmetro consta no Swagger.
- Frontend: `RelatoriosProfessor.vue`, `GraficoEvolucaoRelatorios.vue` e `per98-painel.e2e.js`. Backend: `ProfessoresController.cs`, `ProfessorService.Painel.cs` e testes focados do painel.
- Validação de desenvolvimento: build Vite, E2E com fixtures e 5 testes .NET aprovados. A API local de demonstração na porta 5037, com o MySQL de teste, retornou 11 pontos por dia, 8 por semana e 3 por mês, com a mesma base de 50 respostas. No navegador, as contagens foram verificadas em 1440 e 390 px no frontend da porta 5315.

### Correção da leitura do gráfico

- O espaçamento no eixo horizontal agora é uniforme entre períodos com respostas. A linha é contínua entre períodos consecutivos e tracejada quando há um intervalo sem dados. O gráfico não acrescenta medições nem altera percentuais.
- Arquivos frontend: `src/components/GraficoEvolucaoRelatorios.vue` e `tests/e2e/per98-painel.e2e.js`. Build Vite e Playwright passaram. Em Chrome com a base sintética local, inspeção do gráfico a 1440 e 390 px com 11 pontos em Dia, 8 em Semana e 3 em Mês. O frontend 5315 serve o build atualizado.

- Decisão posterior do Lucas: uma linha contínua liga os pontos observados em Dia, Semana e Mês. Os marcadores identificam os períodos com dados. A legenda de tracejado foi removida. Build Vite, E2E focal (linha contínua com períodos sem respostas) e smoke no Chrome a 1440 e 390 px passaram no frontend 5315.

### Totais de erros no relatório

- Em **Erros por categoria**, a base é a soma das ocorrências agrupadas por categoria pedagógica, exibida abaixo de “Todas as turmas”, nas barras e na tabela. Em **Erros mais frequentes**, a base é a soma das ocorrências de todos os erros identificados.
- `RelatoriosProfessor.vue` calcula os dois totais a partir das listas completas da API. Build Vite e E2E focal com os exemplos 1 de 3 e 9 de 13 aprovados. O smoke local em desktop e 390 px exibiu 1 de 3 para Acentuação e 9 de 12 para Substituição, conforme os 12 erros registrados na base de teste.

### 2026-12-01 — Coprofessores por turma

- A edição da turma permite vincular professores ativos da mesma escola. O professor responsável continua definido no cadastro e as permissões de edição seguem as regras existentes.
- `ProfessorService` passa a consultar o vínculo da turma para listar ditados atribuídos, resultados, tentativas e dados do painel. A nova tabela `TurmaCoprofessor` guarda apenas os vínculos explícitos, com chave composta e índice por turma.
- O teste de histórico cobre atribuição do coprofessor pelo endpoint de turma, leitura de ditados, alunos e tentativas e bloqueio para outra turma da mesma escola.
- Build da API e do frontend aprovados. Migração aplicada ao MySQL de teste. No smoke autenticado, a Turma Teste PER77 preservou o responsável e o segundo professor abriu os resultados de 5 ditados com 4 alunos na turma e 19 notas visíveis. Swagger confirmou `coprofessoresIds` e o frontend 5315 serviu o bundle atualizado.
- Histórico individual no MySQL de teste retornou HTTP 200 com 5 tentativas. Os dois testes focados de histórico e painel passaram. A negativa para outra turma foi validada no teste de integração, pois o cenário equivalente não estava disponível nos dados locais.

### Criação da turma e gestão de alunos

| Fluxo | Permissão da turma |
| --- | --- |
| Criar turma com coprofessores | O formulário `/turmas` envia `coprofessoresIds` na criação. Responsável e coprofessores são salvos na mesma operação. A API requer vínculo docente ativo na escola. |
| Consultar ditados atribuídos, resultados, histórico e Relatórios | Responsável e coprofessores vinculados à turma, conforme a regra anterior deste ciclo. |
| Matricular ou retirar alunos existentes | Responsável, coprofessores com vínculo ativo e administração no escopo autorizado. Abrange `PUT /Turmas/{id}` enviando apenas `alunosIds` e endpoints individuais de matrícula. |
| Editar dados da turma ou mudar coprofessores | Responsável ou administração no escopo autorizado. Uma solicitação de matrícula de coprofessor com campos de configuração recebe 403. |
| Professor da escola sem vínculo com a turma | Salvar os alunos recebe 403 com instrução para solicitar inclusão ao responsável em Turmas → Editar turma. `InsertAluno.vue` exibe o campo `mensagem` da API. |

Cadastro de novas contas de aluno, atribuição ou publicação de ditados, visibilidade do catálogo e exclusão da turma têm regras próprias. Esses fluxos não ganharam permissão nova neste ajuste.

Validação: builds da API e frontend aprovados, 3 testes focados passaram. Com a conta local do professor 02, a API retornou 403 com orientação na turma 9 e encaminhou a matrícula para validação dos alunos na turma 5, onde ele é coprofessor. O smoke usou um ID de aluno inválido para evitar alterações de matrícula.

No Chrome a 694 px, o seletor de coprofessores apareceu ao criar turma e listou o professor 01. A tentativa de salvar a turma 9 exibiu a orientação de acesso na interface.

### Largura do gráfico de erros por categoria

`RelatoriosProfessor.vue` distribui as categorias pela largura do cartão. Cada categoria tem uma largura mínima de 76 px, preservando a rolagem horizontal quando a lista não cabe. O teste focal da PER-98 verificou que a última coluna chega à borda da área do gráfico com duas categorias, a 1440 e 390 px. Build e E2E passaram no frontend 5315.

Os bytes armazenados no MySQL local confirmaram a corrupção de três rótulos dos dados de teste. O reparo de dados do schema `ditado_local_20261119` corrigiu o nome do erro fictício do catálogo (ID 20) e os nomes históricos em dois achados tradicionais (segmentos 148 e 150), com filtros pelos valores originais. A API autenticada confirmou os nomes “Acentuação”, “Concordância verbal” e “Acentuação em palavras”. Códigos, contagens e vínculos foram preservados.

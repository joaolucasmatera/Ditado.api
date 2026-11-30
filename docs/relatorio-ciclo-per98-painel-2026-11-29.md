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

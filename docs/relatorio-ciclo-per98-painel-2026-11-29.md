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

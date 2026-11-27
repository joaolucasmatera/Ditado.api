# Resultado do aluno e criação de turma no cadastro

## Resultado do aluno

- A tela mostra a escrita enviada e a resposta certa para cada lacuna. Ícones e mensagens identificam acerto, resposta diferente, ausência de resposta, dica em preparação, revisão e falha na correção.
- A dica usa a observação pedagógica da regra tradicional vinculada ou a observação gravada com o candidato confirmado pela análise. Lacunas incorretas sem observação e sem estado de análise recebem uma orientação curta para praticar a escrita.
- Em `GET /api/Alunos/tentativas/{tentativaId}/resultado` e na submissão feita pelo aluno, `ResultadoAlunoResponse` entrega `estadoDica` e `dicas`. O Swagger descreve os dois formatos da submissão. A visão detalhada do professor continua consultando os achados e seus metadados pelo histórico.
- Arquivos centrais no backend: `ResultadoTentativa.cs`, `ResultadoAlunoResponse.cs`, `AlunoService.cs`, `DitadoService.cs`, os dois controllers e o filtro Swagger. No frontend: `ResultadoAluno.vue` e `AcoesDitadoAluno.vue`.

## Criação de turma no cadastro manual

- Em **Usuários → Cadastrar alunos → Criar nova turma**, o modal pede nome, ano escolar e ano letivo. A API recebe a escola ativa e o responsável pelo mesmo fluxo da página de Turmas. Depois de salvar, a turma já fica selecionada e as linhas preenchidas permanecem disponíveis.
- A criação reutiliza `POST /api/Turmas` e a autorização existente. O formulário mínimo é compartilhado entre `Usuarios.vue` e `Turmas.vue` por `CamposObrigatoriosTurma.vue`.

## Validação e preview

- API: `scripts/build-api.ps1`, build da imagem Docker e `dotnet test Ditado.Testes/Ditado.Testes.csproj` com filtro de `Cor01ControllerTests`, `DitadosControllerTests`, `Per69ControllerTests` e `ProfessorHistoricoControllerTests`. 37 testes aprovados. Swagger conferido pela API local.
- Frontend: `npm run build` e `node tests/e2e/resultados-cartao-aluno.e2e.js`. A fixture em 390 px cobre dicas, legado sem dica, estado de revisão e falha, ausência de rolagem horizontal e acesso pelo cartão.
- Fluxos integrados no MySQL sintético: `node tests/e2e/cor01-fluxos.e2e.js` verificou a submissão, a releitura do aluno e as classificações do professor. `node tests/e2e/per64-classificacao.e2e.js` mostrou a dica após retomada da análise simulada e confirmou que outra escola recebe 404.
- Cadastro: `node tests/e2e/turma-cadastro-manual.e2e.js` no MySQL sintético. O teste cria a turma, registra o aluno com o ID retornado e confirma que a turma pode ser escolhida ao reabrir o cadastro.
- Preview em `http://127.0.0.1:5188`, com API em `5088` e dados do ambiente do preview anterior. A sessão é específica dessa origem e pode exigir novo login. O preview lê análises já gravadas e exibe resultados de novas tentativas. O worker de IA deste preview está desativado.
- Branch `codex/resultado-aluno-dicas` nos dois repositórios. Commits frontend `e68f9b4` para dicas e `c87792b` para criação de turma.

## Seletor de tentativas

- `ResultadoAlunoResponse` passou a incluir `ditadoId` na submissão e na consulta da tentativa. O Swagger documenta o campo em ambos os fluxos.
- `AlunoService` usa o mesmo critério de acesso para listar e consultar tentativas. A listagem mantém registros legados acessíveis, ordena cronologicamente com desempate por ID e envia a data da tentativa em UTC.
- O build da imagem da API e 22 testes focados passaram. O cenário sintético cobre tentativas de aplicações diferentes do mesmo ditado, tentativa legada e histórico restrito à escola. O Swagger também foi conferido na API local de preview.

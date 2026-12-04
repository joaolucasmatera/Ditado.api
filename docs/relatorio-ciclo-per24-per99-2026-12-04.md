# Relatórios de turma e ficha individual

Implementação local na branch `codex/retomar-desenvolvimento`, a partir dos recortes
`#turma` e `#aluna/1` do protótipo de estatísticas e da seção 17 da especificação PG2.
Histórias [PER-24](https://linear.app/joaomoutinho/issue/PER-24) e
[PER-99](https://linear.app/joaomoutinho/issue/PER-99).

- `/relatorios/turmas/:turmaId` abre a turma, com participação, alunos e ditados do período.
  A referência dos gráficos usa as turmas autorizadas do professor.
- `/relatorios/aluno/:turmaId/:alunoId` abre a ficha individual com a turma como referência.
  O título do ditado abre o melhor resultado do período e **Ver tentativas** abre o histórico
  existente do aluno naquele ditado, inclusive tentativas fora do período do relatório.
- `GET /api/Professores/painel` e `POST /api/Professores/painel/feedback` aceitam
  `turmaId` e `alunoId`. Um aluno exige turma autorizada e vínculo ativo.
  O feedback usa agregados e separa os registros dos três recortes.
- Os gráficos reutilizam os agrupamentos Dia, Semana e Mês, as linhas contínuas por série e a
  consulta de valores exatos. As categorias exibem as ocorrências e os respectivos totais.
  Recortes comparados usam uma base comum de respostas avaliadas para dimensionar as barras.

O acerto médio pondera as lacunas das melhores tentativas do período de 90 dias em UTC.
Ditados realizados são os ditados distintos com tentativa no período. A lista da turma
inclui atribuições no período e ditados com tentativa no período. O ranking de palavras
considera todas as tentativas elegíveis. Inexistência de dados e acesso indisponível
têm estados separados.

Código principal em `ProfessorService.Painel.cs`, `ProfessoresController.cs`,
`RelatoriosProfessor.vue`, `GraficoEvolucaoRelatorios.vue` e `ResultadoDitado.vue`.
O build npm e o Playwright em `tests/e2e/per98-painel.e2e.js` passaram com dados
sintéticos. O roteiro cobre navegação, melhor resultado, histórico de tentativas,
acesso indisponível e ficha em tela de 390 px. A suíte focada em painel, OpenAPI e
feedback passou com 6 testes no SDK local .NET 10.0.101.

### Validação do ambiente local

O frontend em `5341` apontava para a API anterior em `5031`, que devolvia o painel
geral mesmo ao receber filtros de turma ou aluno. A interface agora avisa quando o
contrato recebido é incompatível. O Vite aceita `DITADO_DEV_API_URL` para selecionar
a API local do worktree.

A API do worktree em `5037` e o Vite em `5345` foram validados com o MySQL local.
As consultas autenticadas retornaram HTTP 200 para painel geral, turma e ficha.
A turma da fixture trouxe cinco ditados e oito pontos de evolução em 965 ms.
O aceite independente permanece pendente.

### Ajustes na ficha individual

O gráfico mostra a média do aluno no período e destaca o ponto quando o agrupamento tem
uma única medição individual. As barras comparativas de categorias exibem taxas na mesma
base e a tabela conserva as contagens. Os títulos de erros frequentes e palavras explicitam
o recorte individual. **Ver tentativas** abre o cartão compartilhado na ficha, mantendo a URL
e devolvendo o foco ao botão quando o cartão fecha.

Na ficha, gráfico e tabela de categorias exibem apenas categorias com ocorrência para o aluno.
A base da referência continua incluindo todas as ocorrências categorizadas da turma. As legendas
de evolução mostram a média do período de cada série. O ponto individual isolado recebe um
rótulo no gráfico. Séries com valores idênticos recebem contornos distintos e um aviso de coincidência.

As barras comparativas exibem ocorrências da categoria divididas pelas respostas avaliadas de
cada série, em percentual. A tabela expõe as contagens e as bases usadas. Os pontos de evolução
mostram período, acerto e quantidade de respostas ao passar o mouse ou tocar.
Os percentuais comparativos ficam abaixo da categoria, em uma linha por série. A visão geral
lista as turmas acompanhadas em um cartão próprio, incluindo turmas sem respostas avaliadas.
Na visão geral, o total de tentativas inclui todas as entregas elegíveis da turma no período,
inclusive as repetições. A coluna de ditados atribuídos carrega a lista sob demanda, com filtro
de turma autorizado no endpoint de atribuições. Os títulos abrem os resultados do ditado.
Os percentuais dos relatórios usam duas casas decimais, e as contagens do gráfico geral
aparecem junto ao topo de cada barra. Os intervalos da evolução mostram as datas inicial
e final em UTC, limitadas aos dias do relatório. O professor pode clicar em um ponto ou
usar **Ver respostas** na tabela de valores para abrir as lacunas que compõem aquela série.
A rota `GET /api/Professores/painel/respostas` usa as melhores tentativas do recorte
de 90 dias, filtra as datas após a seleção e retorna até 30 lacunas por página.

Os cabeçalhos de **Turmas acompanhadas** ordenam todos os dados exibidos, inclusive a
contagem de ditados distintos atribuídos. **Alunos acompanhados** e **Alunos da turma**
usam `ordenarAlunos` e `direcaoAlunos` antes da paginação. Médias e datas ausentes ficam
no fim nos dois sentidos da ordenação.
O ranking de palavras aceita `ordenarPalavras` e `direcaoPalavras` e aplica a ordem antes da paginação.
O cartão de feedback informa que o texto é gerado por IA e recomenda revisão pedagógica.

A prévia em `5037` pode habilitar só o feedback com `Llm__FeedbackEnabled=true`, mantendo
`Llm__Enabled=false` para a fila de correções. Quando a variável opcional de feedback está
ausente, a API continua seguindo `Llm__Enabled`. A prévia usa o Router local na porta `4270`.

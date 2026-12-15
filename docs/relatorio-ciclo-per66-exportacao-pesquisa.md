# PER-66 — Exportação de tentativas para pesquisa

Em 14/12/2026, o fluxo de exportação foi implementado para professores nas branches `codex/retomar-desenvolvimento` do frontend e do backend. A página **Exportar dados para pesquisa** gera um ZIP com `respostas.csv` e `classificacoes.csv`. A revisão humana é uma entrega distinta dentro da PER-66.

O CSV de respostas mantém a grafia registrada, inclui acertos e lacunas vazias e usa códigos novos em cada extração para aluno, tentativa e lacuna. As classificações ligam-se à resposta pelo código da lacuna e trazem o erro, a categoria registrada e a origem. Categorias ausentes permanecem vazias. Para preservar a grafia e evitar interpretação de fórmulas, importe as colunas de palavras como texto em planilhas.

O escopo segue as turmas de que o professor é responsável ou coprofessor, com as regras existentes para atribuições legadas. O download exige a conta solicitante e revalida o acesso às turmas. A auditoria registra a geração e a autorização de download por escola. Os endpoints ficam em `/api/exportacoes/pesquisa`.

A API usa uma leitura consistente em lotes de 200 tentativas, com paginação pelo ID. O processo roda uma geração por vez, com limite de 10 minutos, até 128 MiB de conteúdo temporário por geração e até quatro exportações registradas simultaneamente. Os arquivos prontos ficam disponíveis por 10 minutos. A fila e os arquivos são temporários de uma única instância. Se a API reiniciar, o professor pode iniciar outra exportação.

Validação local: build da API e do frontend, rotas verificadas no Swagger, navegação pelo menu e download no Playwright com respostas de API simuladas. O teste MySQL em schema descartável exportou 201 tentativas em dois lotes, verificou os dois CSVs e confirmou a exclusão de uma tentativa de outra escola. O login da conta documentada para teste no banco local da aplicação respondeu 401, portanto o fluxo autenticado completo com essa conta e a publicação em homologação seguem pendentes.

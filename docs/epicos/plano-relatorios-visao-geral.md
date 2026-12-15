# Plano da primeira página de Relatórios

## Recorte da primeira entrega

Em 30/11/2026, a implementação dos passos 1 a 7 foi limitada à visão geral. A primeira alteração de schema acrescentou os dois índices de tentativas. A autorização posterior para a PER-23 permitiu uma migration separada para guardar o feedback. Os testes focais cobrem os cálculos, o isolamento e a composição do protótipo. As metas de capacidade e os ensaios de carga abaixo permanecem como planejamento.

A primeira página inclui geração de feedback sob demanda, reabertura do feedback salvo no mesmo recorte autorizado e exportação do recorte visível pela impressão do navegador. A retenção do feedback é de 60 dias por padrão. As fichas estatísticas de turma e aluno seguem nas histórias próprias. O nome da turma na tabela abre os detalhes existentes da turma.

O [relatório de ciclo](../relatorio-ciclo-per98-relatorios-2026-11-30.md) registra a implementação e os resultados das verificações focais.

## Escopo e referência

A primeira página é a visão geral acessada pelo menu **Relatórios** em `/relatorios`. A referência é o [HTML local em #relatorios](../../../prototipos-estatisticas-ditado.html#relatorios), confrontado com a seção 17 da PG2, as decisões de prototipação e o contrato vigente da [PER-98](https://linear.app/joaomoutinho/issue/PER-98/estatisticas-01-consultar-o-painel-geral-do-professor). O HTML foi aberto no Chrome em 1440 px e 390 px para conferir a ordem dos blocos, os títulos e o comportamento das colunas.

O plano cobre a visão geral completa, com entregas por bloco. As fichas de turma e aluno são destinos do fluxo e têm histórias próprias. A rota `/professor` continua sendo o Início, com saudação, atalhos e ditados passados.

| Referência | O que define |
| --- | --- |
| [Épico PER-20](https://linear.app/joaomoutinho/issue/PER-20/epico-5-relatorios-e-dashboard) e [PG2 §17](../../../../Ditado/docs/ESPECIFICACAO_PG2.md#17-estatísticas-do-professor--decisões-de-prototipação-de-29112026) | Objetivo, recortes, limites de acesso e ordem das entregas. |
| [Protótipo #relatorios](../../../prototipos-estatisticas-ditado.html#relatorios) e [decisões de prototipação](../../../../docs/epicos/estatisticas-professor-decisoes.md) | Composição, nomes das seções, navegação, gráficos e contexto da visão geral. |
| [Métricas](#api-e-definição-das-métricas), [estados](#estados-e-validação) e [etapas de implementação](#passo-a-passo-da-implementação) | Regras confirmadas, tratamento de falhas e critérios para executar a mudança. |

## Frontend

| Parte do protótipo | Estado na branch | Alteração planejada |
| --- | --- | --- |
| **Relatórios** e **Últimos 90 dias · Todas as turmas** | A rota existe, mas ainda reaproveita saudação e atalhos da página inicial. | Usar uma view dedicada com o menu lateral existente e a visão geral ativa. Manter o título, a hierarquia e o contexto do protótipo. Renderizar o período devolvido pela API. |
| **Turmas acompanhadas**, **Alunos acompanhados**, **Acerto médio** e **Ditados realizados** | Os quatro indicadores existem com base parcial. | Replicar a faixa do HTML e mostrar o número de respostas avaliadas junto do acerto médio. |
| **Evolução do acerto médio** | Colunas simples com pontos de 14 dias. | Usar linha de evolução observada, legenda **Todas as turmas** e tabela que o professor possa expandir. Tratar ponto único, datas sem observação e excesso de rótulos. |
| **Erros por categoria** e **Erros mais frequentes** | Os dois blocos estão ausentes. | Usar o mesmo conjunto de contagens nos dois blocos. Mostrar barras por tipo cadastrado no gráfico e barras horizontais com contagem e base no cartão lateral. Manter a tabela de valores exatos. |
| **Alunos acompanhados** | A seção atual lista turmas. | Exibir **Aluno**, **Turma**, **Acerto médio** e **Último ditado**, como no HTML. Manter ordenação crescente por acerto entre as linhas com dados e desempate estável. Usar os identificadores retornados para ligar as fichas quando PER-24 e PER-99 entregarem os destinos. |
| **Palavras com mais erros** | O bloco está ausente. | Exibir **Palavra**, **Erros**, **Avaliações** e **% de erros**. Ordenar por número de erros e manter rolagem interna quando necessário. |
| **Feedback personalizado do professor** | O HTML mostra texto de demonstração e uma inspeção de prompt e JSON. | Conectar o bloco ao feedback real sob demanda na PER-23. Mostrar geração, resposta e recuperação de falha no próprio bloco. O texto fictício e a inspeção da demonstração servem de referência para especificar a integração. |
| **Exportar PDF** | O HTML usa impressão do navegador. | Planejar ação de impressão com estilo próprio e recorte atual, na etapa prevista do épico PER-20. Os filtros avançados ficam nessa etapa posterior. |

Preservar a composição em duas colunas em desktop. À esquerda ficam evolução, categorias e alunos. À direita ficam erros frequentes, palavras e feedback. Em celular, empilhar na ordem do protótipo, com rolagem restrita às regiões que precisarem dela. Usar as cores do produto e os rótulos do HTML. A evolução é descritiva, conforme a decisão que retirou tendência, risco e posição.

## API e definição das métricas

Reaproveitar `GET /api/Professores/painel` para o intervalo aplicado, totais, bases, série observada, contagens por tipo e ranking inicial por palavra. Carregar as listas extensas de alunos e palavras em páginas no servidor, com limite de página, ordem determinística e IDs estáveis para os links. Cada consulta aplica o mesmo período e recalcula o escopo autorizado do solicitante. A composição visual do protótipo permanece, com mais linhas acessíveis na própria seção. Preservar os consumidores existentes durante a transição e atualizar OpenAPI. O feedback usa uma operação separada sob demanda. Na PER-110, `POST /api/Professores/painel/feedback?regenerar=true` recalcula os agregados atuais do professor e grava uma nova versão após sucesso. Sem esse parâmetro, o POST reaproveita o feedback salvo para o mesmo recorte e período. A consulta continua retornando o último feedback válido durante a geração ou após uma falha. Solicitações simultâneas para o mesmo professor na mesma instância da API recebem HTTP 409 enquanto uma geração está ativa. O histórico segue a retenção existente.

| Indicador | Regra de implementação |
| --- | --- |
| Turmas e alunos acompanhados | Contar as turmas autorizadas segundo a política vigente. Contar alunos distintos com vínculo elegível nessas turmas. Uma linha por aluno e turma na tabela mantém o contexto inequívoco mesmo quando o total deduplica o aluno. |
| Acerto médio e evolução | **Aprovado em 30/11/2026.** Selecionar a melhor tentativa concluída dentro do período por aluno e atribuição, com desempate pela entrega mais antiga e depois pelo ID. Dividir a soma dos acertos pela soma das lacunas avaliadas e exibir essa base como **respostas avaliadas**. Aplicar a mesma fórmula à tabela de alunos e à evolução semanal, agrupando as tentativas selecionadas pela data de entrega. |
| Ditados realizados | **Aprovado em 30/11/2026.** Contar uma vez cada atribuição por turma e ditado que tenha ao menos uma entrega concluída no período, inclusive quando a atribuição foi criada antes do início do recorte. Entregas repetidas na mesma turma mantêm a contagem em um. O mesmo ditado entregue em duas turmas conta duas vezes. Unificar as representações moderna e legada quando se referirem à mesma atribuição. |
| Último ditado | Usar a data da tentativa elegível mais recente do aluno na turma. A melhor tentativa continua sendo usada para a métrica principal. |
| Erros por categoria e mais frequentes | Usar o tipo/nome do Catálogo. Reaproveitar os achados confirmados de Código e IA, com fallback legado explícito. Propor uma ocorrência por lacuna e identidade de tipo quando as duas origens apontarem o mesmo erro. Uma lacuna pode ter vários tipos distintos. Publicar a base de lacunas e separar cobertura incompleta da ausência de ocorrências. |
| Palavras com mais erros | Considerar todas as tentativas elegíveis, conforme confirmado em 30/11/2026. Cada lacuna é uma oportunidade. Usar o gabarito histórico e a correção registrada, incluindo ausência conforme a regra de correção vigente. Contar uma lacuna incorreta uma vez, mesmo se tiver vários rótulos. Definir e testar agrupamento compatível com diacríticos e termos de múltiplas palavras. |

A consulta atual carrega respostas por ID de ditado e, depois, decide a origem em memória. Filtrar a origem no banco antes de agregar. Para aplicações novas, conferir a concordância entre aplicação, escola, turma, ditado, resposta e participação histórica. Para o legado, aceitar somente atribuições de origem inequívoca, considerando também candidatas fora da lista visível para identificar conflitos. Uma atribuição ambígua deve ficar fora dos agregados. Respeitar a política de acesso ao histórico após saída da turma e consultar o vínculo atual separadamente para a lista de alunos acompanhados.

## Banco e desempenho

### Consultas com volume alto

- Resolver o conjunto autorizado de turmas e aplicações no MySQL. Consultar aplicações atuais e atribuições legadas em caminhos separados. Usar intervalo semiaberto por data (`inicio <= DataRealizacao < fim`) para permitir busca por faixa no índice. Reunir apenas tentativas cuja origem foi resolvida e deduplicada.
- Selecionar a melhor tentativa por aluno e aplicação e agregar no banco. Para a média, contar acertos e lacunas antes de juntar os rótulos de erro. Para o ranking de palavras, usar todas as tentativas elegíveis e uma linha por lacuna antes de agrupar, para que a junção com classificações não multiplique oportunidades. Projetar só os campos necessários e limitar o resultado de cada lista no SQL.
- Reutilizar as tabelas de turma, vínculo, aplicação, participação, tentativa, lacuna e classificações confirmadas. Se a consulta ainda exceder a meta medida após a indexação, avaliar uma tabela de fatos derivada por tentativa, atualizada ao corrigir ou reclassificar e reconstruível a partir dos dados de origem. Selecionar a melhor tentativa no recorte consultado mesmo nesse cenário. Somar resumos diários de melhores tentativas não preserva essa regra quando há várias tentativas do mesmo aluno.

### Migrations de índices

Criar uma migration EF Core com os índices de tentativas da primeira entrega. Registrar os índices nas configurações do modelo, atualizar o snapshot e implementar a reversão no `Down`. Comparar o plano de execução antes e depois com a mesma distribuição de dados.

| Prioridade | Índice e ordem das colunas | Consulta atendida |
| --- | --- | --- |
| PER-98 | `RespostasDitados (AplicacaoDitadoId, DataRealizacao)` | Ler tentativas de aplicações autorizadas no intervalo, inclusive quando a consulta cobre todos os alunos. No índice atual, `AlunoId` fica entre a aplicação e a data. Conservar esse índice atual para consultas individuais. |
| PER-98 | `RespostasDitados (DitadoId, AplicacaoDitadoId, DataRealizacao)` | Ler o legado por ditado, filtrando `AplicacaoDitadoId IS NULL` antes da faixa de data. Verificar antes da entrega se o índice simples por ditado fica redundante e se sua substituição preserva a chave estrangeira e os planos dos fluxos existentes. |
| Próxima medição | `TurmaDitados (DitadoId, DataAtribuicao)` | Adicionar se a identificação de atribuições legadas ambíguas examinar muitas linhas por ditado no plano real. |
| Próxima medição | `Turmas (ProfessorResponsavelId, EscolaId)` e `ParticipacoesTurmas (TurmaId, Ativa, AlunoId)` | Adicionar se a resolução do escopo ou a leitura de alunos ativos representar custo relevante. Confirmar que os predicados reais usam essa ordem. |
| PER-101, se necessário | `LlmAnalisesCandidatos (LlmAnaliseTarefaId, Estado)` | Medir a leitura de achados confirmados quando houver muitos candidatos por análise. Já existe a chave única por tarefa e erro do catálogo. |

Preservar os índices existentes que atendem às junções de lacunas por resposta e classificações por lacuna. Em índices adicionais, considerar o custo de escrita durante a submissão do ditado. O índice da palavra esperada só faria sentido se houver uma consulta filtrando por palavra que se beneficie dele, pois o ranking precisa ler o conjunto elegível inteiro.

### Base de teste e critérios de capacidade

1. Criar um schema de desenvolvimento identificável como descartável, aplicar todas as migrations e gerar dados sintéticos com seed fixa. Se um schema de teste existente estiver desatualizado ou com fixtures inválidas, recriá-lo após confirmar o alvo e que os dados são descartáveis. A autorização para limpeza serve a esse cenário. O fluxo de migration deve funcionar também sobre uma base preenchida, sem precisar limpá-la. Conferir `CodigoCadastro` e a história das migrations antes de repetir o login e o teste autenticado.
2. Medir em três escalas propostas, de 100 mil, 1 milhão e 10 milhões de lacunas, com várias escolas, períodos dentro e fora da janela, tentativas repetidas, pelo menos uma turma com uso acima da média e dados legados ambíguos. Incluir acessos simultâneos a relatórios e submissões de ditado. Usar o mesmo seed e a mesma máquina para comparar resultados.
3. Registrar `EXPLAIN ANALYZE` das consultas de resumo, alunos, categorias e palavras. Conferir índices usados, linhas examinadas, tempo com dados em cache e na primeira leitura, latência p95, tamanho das respostas, uso de memória da API e impacto sobre escrita. Para cada lista, comprovar que o número de itens retornados por requisição fica limitado e que todas as páginas preservam contagem, ordenação e isolamento. Medir o custo do agrupamento no servidor mesmo quando o retorno estiver paginado. Fixar a meta de latência a partir da primeira medição no ambiente-alvo.
4. Na PER-23, persistir feedback por escola, escopo e período, com data, versão de prompt e retenção padrão de 60 dias. Se o modelo apropriado continuar ausente, incluir nessa migration os índices da consulta de feedback salvo e da limpeza por data.

## Estados e validação

| Condição | O que o professor vê e como prossegue |
| --- | --- |
| Abertura e recarga | Estrutura da página visível com carregamento dos indicadores. O menu permanece utilizável. |
| Sem turmas autorizadas | Totais em zero, média indisponível e orientação de que a visão depende de turmas atribuídas ao professor. |
| Turmas ou alunos sem respostas | Turmas e alunos aparecem. Média e último ditado ficam indisponíveis onde aplicável. Os gráficos indicam ausência de medições. |
| Base válida com zero acertos ou zero erros | Exibir zero e a base avaliada. Um único ponto aparece como marca no gráfico. |
| Correção incompleta | Manter nota e métricas que já são confiáveis. Indicar a cobertura dos erros confirmados e separar análises pendentes. |
| Timeout da API ou falha do feedback | Apresentar **Tentar novamente** no bloco que falhou. Uma falha de geração preserva as estatísticas e o recorte atual. |
| Recorte extenso, tela estreita ou teclado | Restringir a rolagem à tabela ou ao gráfico correspondente, manter valores exatos em tabela e fornecer foco visível nas ações. |

Validar o build das duas aplicações, contrato Swagger e API autenticada com dados sintéticos em MySQL. Cobrir melhor tentativa versus todas, lacuna ausente, dois tipos na mesma lacuna, o mesmo tipo nas duas origens, limites do período, legado ambíguo e isolamento entre escolas. No Playwright, abrir **Relatórios** pelo menu, conferir a composição e os rótulos em 1440 e 390 px, passar pelos estados vazio/erro e confirmar que **Início** continua independente. Comparar valores da tela com a fixture usada pela API.

## Passo a passo da implementação

1. **Fixar o contrato e as fixtures — PER-98.** Documentar as unidades no DTO e no OpenAPI. Criar uma fixture com duas atribuições cujas melhores entregas tenham 2 de 2 e 4 de 8 acertos. Esperar **60%**, **10 respostas avaliadas** e **2 ditados realizados**. Colocar uma entrega inferior na primeira atribuição e uma melhor fora do período. Ambas preservam os números da visão geral. Cobrir em uma segunda fixture o mesmo ditado entregue em duas turmas, múltiplas entregas de uma única turma, atribuição anterior ao recorte com entrega no período e atribuição sem entrega. Fixar o relógio da fixture para testar as bordas do intervalo.
2. **Preparar o MySQL e aplicar os índices — PER-98.** Criar e semear a base descartável. Aplicar as migrations existentes e verificar o login. Criar a nova migration com os dois índices de tentativas e testar aplicação em base vazia e preenchida, reversão e reaplicação. Pré-carregar os volumes definidos na seção de capacidade e comparar a mesma consulta com e sem os índices.
3. **Entregar os agregados e a lista de alunos — PER-98.** Em `ProfessorService`, usar um recorte autorizado comum para as consultas. Resolver a atribuição legada de forma inequívoca e agregar as lacunas no MySQL. Ajustar `ProfessoresController` e `PainelProfessorDto` para totais, bases, intervalo e tabela paginada de alunos. Validar o JSON autenticado no MySQL e conferir as contagens das fixtures, incluindo isolamento entre escolas.
4. **Montar a visão geral do protótipo — PER-98.** Ligar o menu **Relatórios** à view dedicada. Renderizar título, período, faixa de indicadores e tabela **Alunos acompanhados**, com os estados documentados. Comparar a composição em desktop e celular. Os links de turma e aluno usam o contexto da linha quando os destinos de PER-24 e PER-99 estiverem disponíveis. PER-100 conecta os resultados e as tentativas existentes nesses destinos.
5. **Completar evolução e erros — PER-101.** Ligar a série semanal ao gráfico de linha e à tabela de valores. Usar o mesmo agregado de tipos no gráfico **Erros por categoria** e no cartão **Erros mais frequentes**. Validar ponto único, período sem medições, classificação pendente e deduplicação de achados da mesma lacuna.
6. **Entregar o ranking de palavras — PER-102.** Consultar todas as tentativas elegíveis, agrupar por resposta esperada histórica e paginar em ordem decrescente de erros, com desempate estável. Validar que a tentativa inferior da primeira fixture altera as oportunidades do ranking e preserva o acerto médio da visão geral.
7. **Integrar feedback e exportação — PER-23 e PER-20.** Ligar **Feedback personalizado do professor** à solicitação explícita e à leitura do resultado persistido, com recuperação de falha no bloco. A etapa de exportação habilita **Exportar PDF** com o recorte exibido. Filtros avançados seguem na etapa própria da PER-20. Habilitar cada ação quando o fluxo real estiver disponível.
8. **Validar a página integrada.** Executar os builds, verificar OpenAPI, testar o fluxo autenticado com MySQL e comparar a tela com o HTML em 1440 e 390 px. Usar o Playwright para verificar menu, independência de `/professor`, layout, paginação, teclado e estados da API. Registrar a medição com carga, as evidências e o escopo entregue em cada issue.

A **PER-20** reúne as entregas de Relatórios. A **PER-87** serve para ajustes transversais de interface quando houver correspondência. A visão geral com indicadores reais e migração de índices é o aceite da primeira entrega. O aceite da página completa inclui os blocos reais de gráficos, ranking, feedback e a ação de exportação, conforme suas respectivas etapas.

## Decisões de apresentação e acesso

Os cartões exibem a base observada para dar contexto à porcentagem. Os gráficos mostram dados reais do recorte. A interface diferencia espera, falha, base vazia e valor zero. As listas têm paginação para permitir uma leitura com pontos de parada. A solicitação de feedback parte de uma ação explícita e usa agregados do recorte autorizado. A exportação segue o mesmo recorte visível e a política de acesso aplicada no servidor.

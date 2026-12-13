# Especificação técnica — Módulos planejados para PG2

**Status:** decisões de produto consolidadas; detalhes de implementação ainda sujeitos a refinamento.
**Escopo:** backend .NET, frontend Vue e banco MySQL.

## 1. Contexto atual

O backend está organizado em `Ditado.API`, `Ditado.Aplicacao`, `Ditado.Dominio` e `Ditado.Infra`, com EF Core/Pomelo e MySQL. A correção atual é feita em `DitadoService.SubmeterRespostaAsync`: comparação tradicional, cálculo de percentual de acertos, classificação heurística e persistência de `RespostaDitado`/`RespostaSegmento`. `TipoErro` já existe no domínio. `ProfessorService` agrega resultados de turma e aluno.

O frontend Vue/Vite já possui telas de realização e resultados, painéis de professor e aluno, serviços HTTP e rotas. O painel do professor possui atalho de relatórios ainda em desenvolvimento. Não foi localizada integração LLM existente.

## 2. Decisões confirmadas

- O catálogo de erros é compartilhado entre professores e administradores; alunos não consultam o catálogo.
- Professores e administradores podem publicar erros. Professores podem editar apenas erros próprios que ainda não estejam associados a ditados; administradores podem editar qualquer erro ainda não utilizado. Depois de associado a ditados, o registro fica imutável: para substituir sua definição, o autor ou administrador arquiva o registro e publica outro.
- Erros arquivados podem ser consultados e restaurados por seus autores e por administradores; administradores podem fazê-lo para qualquer autor.
- Exclusão de erro já utilizado será lógica/arquivamento, preservando referências e histórico.
- O professor escolhe quais erros/regras do catálogo se aplicam a um ditado; a seleção vale para o ditado inteiro.
- A observação pedagógica é um campo simples da definição do erro, em texto livre, com série/ano opcional; não é uma entidade separada nem recebe associação a turma/ditado.
- Erro recorrente é contado separadamente por aluno e por turma, tanto para o mesmo erro cadastrado quanto para o mesmo tipo de erro. O escopo é o histórico completo; três ocorrências caracterizam recorrência.
- Feedback é gerado para o aluno e para o professor, sobre o desempenho do aluno/turma. A geração ocorre somente quando solicitada, para economizar tokens.
- O aluno solicita seu feedback por botão. Se o LLM falhar, a correção padrão continua disponível e a interface informa que o feedback não pôde ser gerado.
- O professor pode solicitar: análise geral da turma, análises individuais de todos os alunos da turma em uma solicitação, ou análise de um aluno específico.
- O envio de uma resposta é iniciado uma única vez por acionamento: a interface mostra estado de carregamento e impede novo acionamento até receber a resposta.
- Feedbacks de aluno e professor têm retenção global, configurável por variável de ambiente, com padrão de dois meses.
- Métrica de desempenho: percentual de acertos.
- PDF é gerado no navegador e deve refletir os filtros e gráficos atualmente exibidos.
- Provedor/modelo LLM será escolhido após comparação com exemplos rotulados de português brasileiro, priorizando custo e depois latência.
- O catálogo deve ter backup em disco, com estratégia alinhada a boas práticas operacionais.
- Professores e administradores podem importar definições em JSON; itens com código estável duplicado são rejeitados sem sobrescrever definições existentes, e o resultado identifica os itens rejeitados.

## 3. Épicos e componentes afetados

### 3.1 Catálogo e gerenciamento de erros

**Frontend:** nova área de catálogo e formulários de criação/edição; seleção dos erros aplicáveis no cadastro/edição do ditado; lista de arquivados e ação de restauração para autores (itens próprios) e administradores (qualquer autor). Bloquear edição de erros já associados a ditados e orientar a substituição por arquivamento e novo cadastro. Integrar rota e navegação de professor/administrador.

**API/aplicação:** endpoints de consulta e CRUD/arquivamento/restauração; autorização por papel e autoria; bloqueio de edição após associação do erro a qualquer ditado; endpoint/contrato para associar erros escolhidos ao ditado. A observação pedagógica e a série opcional são campos do CRUD do erro e seguem suas mesmas permissões.

**PER-96 — Publicação dos ditados.** Cada erro selecionado deve estar vigente e cobrir o destino da publicação. Público geral exige erro público. Instituição aceita também erro institucional da mesma escola. Turmas aceita ainda erro restrito publicado para todas as turmas escolhidas. A criação e a mudança de visibilidade validam a seleção inteira antes de salvar. A atribuição verifica novamente a seleção para a turma de destino. É possível salvar um rascunho sem publicação.

**Domínio/MySQL:** entidade de erro com autor, nome (que identifica o tipo do erro), descrição/código estável, regra de identificação quando aplicável, observação pedagógica em texto livre, série/ano opcional, status ativo/arquivado e datas; associação N:N entre ditado e erros; configurações EF e migration. Não há categoria separada do nome do erro nem entidade separada para observação.

### 3.2 Correção por código e regras do catálogo

**Frontend:** telas de resultado devem exibir correção, zero ou mais nomes de erros identificados e recorrência. Vários tipos podem ser apresentados para a mesma resposta quando regras distintas se aplicarem. O feedback opcional do aluno deve ter acionamento explícito e estado de falha sem ocultar correção/nota tradicionais.

**API/aplicação.** Comparar resposta e esperado e calcular acerto e nota por código. Aplicar as regras programadas dos erros selecionados no ditado e retornar todos os nomes que corresponderem à ocorrência. Na primeira etapa da COR-01, ocorrências sem correspondência por código ficam revisáveis. Na entrega híbrida, o LLM é o classificador de todos os erros selecionados sem regra programada, incluindo os cadastrados pelos professores. A submissão elegível dispara a análise assíncrona por tentativa, independentemente do resultado das regras por código. O worker envia os trechos escritos e as lacunas associadas, com uma lista de candidatos por tentativa e uma chamada por provedor acionado. A API persiste resultados por lacuna após validar todo o lote. Uma mesma lacuna pode ter classificações das duas origens. O feedback pedagógico continua sob demanda. [Contrato da correção híbrida](../../docs/epicos/cor-01-classificacao-hibrida.md#payload-contextual-implementado-na-per-65)

**Domínio/MySQL:** persistir resposta, esperado, acerto, zero ou mais nomes/referências de erros identificados e método/estado da classificação. Uma resposta pode ter vários tipos de erro, sem categoria separada ou tipo principal. Sem correspondência confiável, persistir a ocorrência como não classificada/revisável. Preservar histórico e, para futuras identificações feitas pelo LLM, metadados mínimos de modelo, confiança/justificativa estruturada e versão das instruções quando necessário para auditoria.

**Entrega híbrida da PER-63.** Cada lacuna apresentada integra o registro da tentativa, incluindo acertos e lacunas sem resposta. A aplicação grava a tarefa e os candidatos selecionados sem executor junto da tentativa. Um worker processa a fila persistida no MySQL e a API retorna a nota sem aguardar essa análise. A consulta autorizada do resultado deve distinguir as classificações por código das classificações produzidas pelo LLM e mostrar o estado da análise. O [contrato da classificação híbrida](../../docs/epicos/cor-01-classificacao-hibrida.md#entrega-híbrida-planejada--per-63) detalha o fluxo, os critérios de aceite e as pendências de ativação.

**Integração da PER-69 com o Free-LLM Router.** A API envia o ditado completo, as definições congeladas do catálogo e as respostas em um lote por tentativa de processamento (`per69-v5-segmentos`). O Router escolhe o destino e gerencia a rotação entre provedores. A API valida a cobertura por ID de segmento e a identidade do provedor e modelo efetivos antes de aplicar os achados. A nota objetiva permanece disponível durante a análise. As validações do piloto usaram dados sintéticos. [Contrato](../../docs/epicos/per69-piloto-free-llm-router.md) · [Processo e evidências](../../docs/documentacao/evidencias/per69-processo-e-validacao-2026-11-23.md)

**Retentativas da correção por IA.** Em 03/12/2026, a branch do backend passou a reagendar falhas recuperáveis na fila MySQL, com até três novas chamadas após 5, 15 e 60 minutos e respeito a um prazo maior informado em `Retry-After` no HTTP 429. O esgotamento registra falha técnica e mantém o resultado por código disponível. Publicação, migração no ambiente compartilhado e reprocessamento administrativo estão pendentes. [Política e evidências](../../docs/epicos/per69-piloto-free-llm-router.md#retentativas-automáticas-da-análise)

### 3.3 Feedback personalizado do aluno

**Frontend:** botão para solicitar/mostrar feedback na tela de resultado do aluno; apresentar resumo de acertos/erros, tipo mais frequente, dica ortográfica e exercício de reforço. Exibir mensagem de falha do LLM mantendo resultado tradicional acessível.

**API/aplicação:** endpoint sob demanda autenticado, vinculado à tentativa do aluno; montar prompt com resultado, erros estruturados e regras/contexto aplicáveis. Evitar chamadas repetidas quando houver feedback válido salvo, salvo se houver decisão posterior de permitir regeneração.

**Domínio/MySQL:** persistir conteúdo gerado, data, tentativa/aluno e metadados mínimos do provedor/modelo; aplicar retenção configurada.

### 3.4 Feedback personalizado do professor

**Frontend:** ações para solicitar análise geral da turma, análise individual de todos os alunos ou análise de um aluno. Exibir erros mais frequentes, hipótese pedagógica e intervenção sugerida.

**API/aplicação:** endpoints por turma/sessão, lote de alunos e aluno específico, com autorização do professor para a turma. Montar análises apenas após solicitação explícita; reduzir dados enviados ao provedor ao mínimo necessário.

**Domínio/MySQL:** persistir análises com escopo (turma, lote/sessão ou aluno), referências, datas e metadados mínimos, com a mesma retenção global.

**Visão geral de Relatórios (PER-110):** o professor pode gerar novamente o feedback do recorte autorizado quando há respostas avaliadas. A solicitação explícita usa os agregados atuais. Enquanto a geração está em andamento ou quando falha, o resultado anterior permanece disponível. Após sucesso, a interface exibe o novo texto, data e modelo, quando informado.

### 3.5 Relatórios e dashboard

**Frontend:** página de relatórios com filtros, gráficos e exportação PDF local no navegador. Métricas: evolução percentual por aluno/turma, distribuição por tipo e palavra e comparação entre turmas.

**API/aplicação:** endpoints agregados para séries e distribuições, respeitando o acesso do professor às turmas. Reutilizar consultas de resultados onde possível; considerar paginação/filtros por período.

**Domínio/MySQL:** usar respostas, alunos, turmas, ditados e erros classificados; avaliar índices conforme consultas finais. O PDF deve exportar o estado filtrado e os gráficos visíveis, sem depender de geração no servidor.

## 4. Dependências

1. O catálogo e a associação de erros ao ditado fornecem regras executáveis ao código e, na etapa posterior, definições sem executor para a análise assíncrona por LLM.
2. A classificação por código/LLM e o cálculo de recorrência fornecem dados estruturados para os dois feedbacks e para distribuição por tipo nos relatórios.
3. O feedback do professor reutiliza os mesmos agregados do dashboard, mas é geração LLM sob demanda.
4. O dashboard pode começar com dados tradicionais existentes, porém os gráficos por classificação e erro cadastrado dependem da persistência definida para a correção por código.
5. A política de retenção dos feedbacks não deve remover respostas/sessões usadas nos relatórios; deve ser aplicada às entidades de feedback gerado.

## 5. Modelo de dados conceitual inicial

Os nomes abaixo são conceituais. No produto, o nome identifica o erro, e a categoria pedagógica identifica o grupo a que ele pertence. A PER-70 define o uso de categorias para erros ortográficos e não ortográficos na seção 10.1.

- **ErroCatalogo:** identificador, nome do erro, descrição, categoria pedagógica, regra executável opcional, exemplos/orientação, observação pedagógica em texto livre, série/ano opcional, autor, ativo/arquivado, criação/alteração. Registros legados podem estar sem categoria até a revisão pedagógica.
- **DitadoErro:** associação do ditado aos erros selecionados.
- **RespostaSegmento/ClassificacaoErro:** tentativa, segmento, resposta e palavra esperada existentes; zero ou mais tipos identificados por código ou LLM, com cada nome de erro como tipo; método/confiança/estado classificado-não classificado e dados de recorrência derivados ou consultáveis. Uma ocorrência pode corresponder a vários tipos sem eleger um principal.
- **FeedbackGerado:** público/alvo, escopo (aluno/turma), referência da tentativa/sessão, conteúdo, modelo/provedor, data de geração e expiração.

Recorrência pode ser calculada a partir das respostas persistidas, evitando contadores duplicados sujeitos a inconsistência. Se o volume exigir, introduzir agregação materializada posteriormente.

## 6. Sequência sugerida de entrega

1. **Preparar a base e o plano documental:** fechar os nomes e descrições iniciais dos erros e suas regras de identificação quando aplicáveis; levantar exemplos rotulados; revisar arquitetura, modelo ER e dependências globais; registrar pendências sem presumir respostas.
2. **Detalhar o épico do Catálogo de erros antes de implementá-lo:** documentar permissões, arquivamento, seleção por ditado, anotações, JSON, regras executáveis, descrições para análise LLM e backup/restauração. Implementar o Catálogo de erros e suas regras de acesso.
3. **Entregar a classificação em etapas.** A COR-01 concluiu a comparação objetiva e a integração das regras selecionadas. A PER-63 prevê primeiro o fluxo assíncrono completo com provedor simulado e depois a validação da cadeia de provedores. Revisão humana e exportação para pesquisa ficam em uma história própria da PER-18. A [sequência aprovada](../../docs/epicos/cor-01-classificacao-hibrida.md#sequência-da-entrega) registra as dependências e o aceite de cada fatia.
4. **Detalhar e implementar feedback do aluno:** geração LLM somente sob solicitação, retenção configurável e falha do provedor sem perda da correção tradicional.
5. **Detalhar e implementar feedback do professor:** os três escopos sob solicitação (geral da turma, análise individual de cada aluno da turma, ou aluno específico), com autorização e tratamento de falhas/lotes.
6. **Detalhar e implementar relatórios e dashboard:** consultas agregadas, métricas e filtros; começar por estatísticas descritivas e acrescentar evolução/comparações conforme o histórico amadureça; exportar PDF no navegador com os filtros e gráficos visíveis.

Para cada etapa, concluir e revisar primeiro o pacote de diagramas e documentação definido na seção 10.5; atualizar os artefatos durante a implementação quando contratos ou decisões mudarem. Não iniciar a implementação de um épico cujo fluxo, dados e critérios de aceite ainda não estejam documentados ou cujas pendências bloqueadoras não tenham destino acordado.

## 7. Decisões técnicas ainda abertas

- Provedor/modelo LLM e estratégia de configuração de credenciais. Critérios: custo prioritário, latência secundária, resposta estruturada, disponibilidade e tratamento de dados de menores.
- Para a análise posterior por LLM, definir critérios de aceitação em amostra rotulada, limites de custo, tempo e volume e dados autorizados para envio externo.
- Revisão pedagógica do mapeamento de regras programadas e definições legadas para as categorias da PER-70, com rastreabilidade dos achados históricos.
- Semântica da ocorrência: contar respostas erradas por palavra submetidas em cada sessão; cada envio iniciado pelo aluno é uma ocorrência, sem deduplicação de reenvios na interface, que bloqueia novo acionamento enquanto aguarda resposta.
- Contrato e versionamento do JSON do Catálogo de erros, incluindo validações e resposta de importação; papéis e rejeição de códigos duplicados estão definidos.
- Comportamento de regeneração de feedback já armazenado e limite de chamadas simultâneas/em lote.
- Backup integral do banco: baseline de cópia completa diária quando viável, três cópias completas verificadas, rotação segura, cópia protegida fora do mesmo servidor quando possível e procedimento periódico de restauração. Os parâmetros finais serão confirmados na instalação.
- Nome da variável de ambiente de retenção e política quando o valor estiver ausente/inválido; proposta de nome: `FEEDBACK_RETENTION_DAYS`, padrão `60`.
- Definição de “sessão” nos relatórios: cada `RespostaDitado` (tentativa) ou agrupamento de ditados realizados numa atividade.
- Comparativo entre turmas deve respeitar permissões; confirmar se há algum perfil com acesso transversal além de administrador.

## 8. Segurança e operação

- Segredos do provedor LLM devem vir de configuração segura do ambiente, nunca do frontend ou do repositório.
- Endpoints de feedback devem validar identidade, papel e vínculo com turma/tentativa antes de chamar o modelo.
- Enviar ao LLM somente informações necessárias; evitar nomes completos e outros identificadores pessoais sempre que possível.
- Respostas do LLM são conteúdo não confiável: validar formato e limitar tamanho antes de persistir/exibir.
- Falha ou timeout do provedor não deve desfazer a gravação da resposta nem impedir acesso à correção tradicional.
- Arquivamento mantém integridade das associações históricas; erros arquivados não devem ser selecionáveis em novos ditados.
- Backups precisam de teste de restauração e controle de acesso; arquivos de backup contêm dados do catálogo e devem ter política operacional explícita.

## 9. Critérios de aceite transversais

- Todas as telas novas devem funcionar em navegadores de computador e celular, com layout responsivo e controles utilizáveis nos dois formatos.
- Acerto e nota são calculados por código. Se a cadeia de provedores LLM estiver indisponível, a resposta permanece corrigida, as classificações por regra são preservadas e os candidatos sem resultado automático seguem revisáveis.
- Professor só altera/exclui erros próprios; administrador pode administrar todos; arquivamento preserva referências antigas.
- Recorrência é identificável por aluno e turma, para tipo e erro cadastrado, a partir de três ocorrências no histórico definido.
- Nenhum feedback é gerado sem solicitação explícita do aluno ou professor.
- Feedback de professor respeita o escopo escolhido e a autorização de acesso à turma.
- Feedback expirado deixa de ser servido conforme retenção configurada, sem remover resultados pedagógicos de origem.
- Relatórios exibem percentual de acertos e o PDF representa os filtros/gráficos visíveis no momento da exportação.

## 10. Complemento de pesquisa e planejamento

### 10.1 Taxonomia com foco no português brasileiro

A [PER-70](https://linear.app/joaomoutinho/issue/PER-70/aplicar-a-taxonomia-do-geale-a-todos-os-erros) fixa a categoria pedagógica no erro. Para ortografia, o catálogo adota a adaptação do GEALE apresentada por Fernanda Luiz Saggiomo (2018), orientada por Ana Ruth Moresco Miranda, nas seções 3.3.2.1 a 3.3.2.3 e no Quadro 16. [Dissertação, PDF pp. 49–54](../../docs/referencias/Tipo_Erros_Ortograficos_2_251127_114445.pdf#page=49)

| Família | Subdivisões |
| --- | --- |
| Fonologia da língua | Segmento, sílaba |
| Sistema ortográfico | Arbitrariedade, regras contextuais |
| Híbrida | Acentuação, supergeneralização |

Ao criar ou editar um erro no catálogo, o professor pode selecionar uma categoria oficial ou usar **Nova categoria** para informar o nome e indicar se ela é ortográfica ou não ortográfica. Ao salvar o erro, o nome fica disponível para reutilização a partir das definições ativas que o ator pode consultar na própria escola ou que são de sua autoria. A categoria é independente da origem da correção. Um ditado pode usar erros de várias categorias. As associações legadas entre ditado e categoria são preservadas, incluindo seus contratos técnicos, sem servir de base para mapear categorias pedagógicas.

A publicação e a edição do catálogo apresentam as categorias e a interface de ditados retira sua associação manual. A PER-78 registra código, nome e família em cada novo achado de Código e congela os mesmos valores na fila LLM para expor nas correspondências validadas. A API devolve `categoriaPedagogica` separada do tipo e da origem. A releitura usa os valores gravados. Achados anteriores à migração continuam com a categoria nula, e a análise LLM conserva seus estados.

A PER-79 aplica o mapeamento das regras programadas ao gravar novos achados. A categoria explícita da definição tem prioridade. Definições legadas sem correspondência segura podem continuar sem categoria. [Mapeamento e validação da PER-77](../../docs/relatorio-ciclo-per77-base-2026-11-25.md)

No histórico do professor, a interface identifica a categoria gravada em cada achado, inclusive quando um achado de Código já não tem vínculo com o catálogo. Um achado legado sem categoria aparece como “Categoria não registrada”. No resumo do professor, **Erros identificados** lista as classificações específicas e **Erros por categoria** agrupa os achados da melhor tentativa de cada aluno. O CSV operacional inclui a coluna `classificacoes` com achados por lacuna e campos de categoria vazios quando ausentes. A exportação pseudonimizada para pesquisa está especificada na PER-66.

No resultado do aluno, a interface mostra a escrita enviada, a resposta certa, o estado da dica e as observações pedagógicas dos erros confirmados. Para registros sem observação, orienta a ler a resposta certa e tentar escrever de novo. O contrato do aluno omite tipo, categoria e origem da classificação, além do modelo. A dica por lacuna usa a correção da tentativa. O feedback personalizado sob demanda segue o fluxo da seção 3.3.

Referências iniciais: [estudo sobre erros gráficos nos anos iniciais (SciELO)](https://www.scielo.br/j/edur/a/Z3trLgDyBBZWB466FLHFXtz/?lang=pt), [estudo sobre transposições na escrita infantil](https://revistas.gel.org.br/estudos-linguisticos/article/view/3307) e [avaliação ortográfica de escolares do 2º ao 5º ano](https://www.scielo.br/j/jsbf/a/Y68KLnGKkVvCBmPvckWnwbj/?lang=pt).

### 10.2 Comparação preliminar de provedores

Este levantamento de 04/11/2026 é histórico. A cadeia definida em 21/11/2026 inclui Groq, Cohere e OpenRouter. O GonkaBroker integra o estudo comparativo e saiu da cadeia por decisão do usuário. Os modelos e critérios de comparação seguem o contrato da PER-63.

Preços públicos consultados em 2026-11-04. Estimativa comparável: 1.000 chamadas com 1.000 tokens de entrada e 200 de saída por chamada (1 milhão de tokens de entrada e 0,2 milhão de saída). Valores USD, sem impostos, retries ou tokens adicionais de raciocínio.

| Provedor/modelo | Entrada / saída por 1M tokens | Estimativa / 1.000 chamadas | Observações |
|---|---:|---:|---|
| Alibaba Qwen 3.7 Flash (global, até 32K tokens) | $0.028 / $0.110 | ~$0.05 | Menor preço estimado; conferir região e cota contratada. [Tabela oficial](https://www.alibabacloud.com/help/en/model-studio/model-pricing) |
| DeepSeek Flash | $0.15 / $0.60 fora do pico; $0.30 / $1.20 no pico | ~$0.27 fora do pico; ~$0.54 no pico | Tem JSON output e modo sem raciocínio; tarifas variam por janela horária. [Tabela oficial](https://api-docs.deepseek.com/quick_start/pricing/) |
| OpenAI GPT-6 Luna | $0.10 / $0.50 | ~$0.20 | Modelo eficiente para alto volume e structured outputs. [Modelo oficial](https://developers.openai.com/api/docs/models/gpt-6-luna) |
| Anthropic Claude Haiku 5.5 | $0.10 / $0.50 | ~$0.20 | Posicionado pelo fornecedor para classificação rápida de alto volume. [Modelo oficial](https://platform.claude.com/docs/en/models/haiku-5-5/overview) |
| Moonshot Kimi K3.1 Pro | $2.00 / $10.00 | ~$4.00 | Suporta JSON Schema estrito, mas é flagship, sempre usa modo de raciocínio e custa bem mais para esse caso. [Modelo e preço](https://platform.kimi.ai/docs/guide/kimi-k3-1-pro-quickstart), [preços](https://platform.kimi.ai/docs/pricing/chat) |

Kimi K2.5 não deve ser usado como candidato de implementação: a documentação oficial informa descontinuação em agosto de 2026 e fim da série K2 até o fim de dezembro de 2026; o modelo atual da série K3 é K3.1 Pro. O recurso K3.1 Pro Highspeed prioriza velocidade com tarifa maior. [Lista oficial de modelos](https://platform.kimi.ai/docs/models), [início rápido K3.1 Pro](https://platform.kimi.ai/docs/guide/kimi-k3-1-pro-quickstart).

Não foi localizada avaliação independente direta comparando esses modelos na classificação pedagógica de erros de escrita infantil em português brasileiro. Portanto, os preços e descrições dos fornecedores servem para selecionar candidatos, mas não para declarar vencedor. A etapa de seleção deve medir classificação, explicação apropriada à série, latência e custo no mesmo conjunto local de exemplos rotulados.

### 10.3 Escopo inicial do dashboard

Mesmo com poucos dados, a primeira versão pode apresentar estatísticas descritivas: percentual de acertos, participação/conclusão, contagem e proporção de erros, distribuição por aluno/turma/palavra/regra, e recorrência após três ocorrências. Mostrar sempre o número de respostas/oportunidades junto à proporção. Comparações de palavras devem usar denominadores (erros por oportunidades), não apenas totais.

Evolução temporal, comparação entre turmas e efeitos de intervenções ficam progressivamente mais informativos com histórico. Quando a amostra for pequena, indicar o volume e evitar apresentar tendências ou hipóteses como conclusões. O primeiro release não depende de uma quantidade mínima de dados para mostrar resultados individuais e contagens.

### 10.4 Plano validado

1. Documentar a arquitetura e o modelo de dados PG2; fechar o vocabulário em português brasileiro e preparar exemplos rotulados por série.
2. Documentar e depois implementar o Catálogo de erros, permissões, arquivamento, seleção por ditado, anotações ligadas aos erros, regras executáveis e importação JSON; incluir a estratégia de backup/restauração.
3. Comparar os quatro modelos escolhidos na mesma amostra rotulada e registrar a configuração usada. Essa avaliação é separada da rotação operacional entre provedores.
4. Usar uma cadeia configurável por ambiente para classificar em segundo plano as definições selecionadas sem executor. O próximo provedor é acionado em caso de timeout, falha de rede, indisponibilidade ou limite informado. Uma saída válida sem correspondência encerra a análise. Validar a saída inteira antes de persistir sugestões e registrar a origem e o desfecho de cada chamada. O comparador e a nota permanecem sob responsabilidade do código.
5. Documentar e implementar feedback LLM do aluno e do professor somente sob demanda, com retenção global configurável de 60 dias por padrão.
6. Documentar e entregar dashboard descritivo primeiro; acrescentar tendências/comparações conforme o histórico amadureça e exportar PDF no navegador conforme filtros e gráficos. Cada épico deve ter seus diagramas e documentação revisados antes do início da implementação, conforme a seção 10.5.

### 10.5 Preparação de diagramas e documentação por épico

Antes de iniciar a implementação de cada épico, reservar uma etapa curta de detalhamento e revisão dos artefatos. A documentação deve refletir as decisões confirmadas neste arquivo; decisões técnicas ainda abertas devem aparecer como pendências, sem serem tratadas como requisitos já decididos. Atualizar os artefatos junto com mudanças relevantes na implementação.

**Artefatos compartilhados do PG2**

- Diagrama de contexto/arquitetura mostrando Vue, API .NET, camadas da aplicação, MySQL e provedor LLM, incluindo os limites de confiança e os fluxos de dados.
- Diagrama ER atualizado com entidades atuais e propostas, cardinalidades, arquivamento, retenção de feedback e relações entre ditado, erros selecionados, respostas/classificações e feedbacks; observação pedagógica e série/ano são campos do erro, sem entidade separada.
- Mapa de dependências e sequência dos épicos, destacando quais dados e contratos cada entrega fornece à seguinte.
- Registro de decisões técnicas (ADR ou seção equivalente nesta especificação) para decisões que afetem arquitetura, privacidade, operação ou contratos.

**Pacote mínimo para cada épico**

1. Objetivo, escopo incluído e excluído, atores/permissões e critérios de aceite.
2. Fluxo principal e fluxos alternativos/erro em diagrama de sequência ou atividade, cobrindo front, API, domínio/banco e integrações quando aplicável.
3. Diagrama de domínio/dados da parte afetada, com campos, relações e regras de integridade; indicar migrações necessárias.
4. Contratos de API e eventos/operações relevantes, com exemplos de requisição/resposta e códigos de erro, se aplicável.
5. Esboço das telas/estados de interface relevantes, incluindo carregamento, vazio, sucesso, falha e autorização negada; especificar e conferir o comportamento responsivo em navegador de computador e celular.
6. Notas de segurança, privacidade, observabilidade, retenção/backup e compatibilidade com dados existentes que se apliquem ao épico.
7. Estratégia de implementação incremental, dependências, riscos e pendências que possam bloquear o início.

**Foco dos diagramas por épico**

| Épico | Diagramas e documentação específicos |
|---|---|
| Catálogo de erros | Fluxo de publicação/edição/arquivamento por papel e autoria; modelo ER com observação e série/ano no próprio erro, associação ao ditado; formato JSON e validações para importação em lote; fluxo de backup e restauração. |
| Correção objetiva e classificação híbrida | COR-01 concluída com comparação objetiva e regras selecionadas. A entrega híbrida usa fila MySQL, análise assíncrona, cadeia de três provedores e resultado rastreável. Revisão humana e exportação para pesquisa na PER-66. |
| Feedback personalizado do aluno | Fluxo sob demanda do botão até resposta armazenada/exibida, autorização, reutilização/regeneração e falha; contrato do endpoint e ciclo de retenção. |
| Feedback personalizado do professor | Diagramas dos três escopos (geral da turma, análises individuais de toda a turma, aluno específico), autorização por turma, processamento em lote e resultados parciais/falhas; contrato de persistência e retenção. |
| Relatórios e dashboard | Fluxo de filtros para consultas agregadas e exportação PDF no navegador; definição de denominadores e métricas; mapa entre filtros, endpoints, gráficos e dados de origem. |

**Pronto para implementação quando:** o pacote mínimo do épico estiver revisado, as dependências estiverem identificadas, os contratos necessários às equipes estiverem estáveis e cada pendência estiver resolvida ou explicitamente aceita como risco. Guardar os arquivos em `docs/diagramas/` (preferir Mermaid versionado junto ao Markdown) e a documentação detalhada em `docs/epicos/`, com links cruzados para esta especificação. Não duplicar decisões: esta especificação continua sendo a fonte das decisões globais; páginas de épico detalham apenas o escopo e as decisões locais.

### 10.6 Erros da correção por código e objeto `tipoErroDitado`

Esta tabela define a taxonomia de tipos de erro. O nome do erro é o próprio tipo; os exemplos ilustram ocorrências, mas não autorizam inferir a causa do erro. A correção por código implementa somente regras observáveis e delimitadas, cobertas por testes. Uma resposta pode receber mais de um nome quando regras independentes se aplicarem; não há tipo principal. Quando não houver regra segura, a ocorrência fica sem classificação; isso é um estado, não um tipo de erro. Os termos e exemplos registram a síntese das pesquisas sobre escrita escolar em português e não constituem diagnóstico do aluno.

**Contrato executável desta entrega:** o classificador recebe somente o texto da lacuna esperado e digitado; não analisa a frase inteira. A comparação objetiva ignora apenas espaços externos e diferencia maiúsculas de minúsculas. Regras delimitadas devem ser testadas com exemplos positivos e negativos próximos; regras independentes retornam todos os tipos que se aplicarem. Uma regra não coberta deixa a resposta sem classificação. Nesta entrega, não se infere transcrição da fala por troca de vogais nem hipercorreção por alteração `-il`→`-io`: esses dois tipos exigem interpretação da motivação e ficam adiados para eventual cadastro do professor e tratamento futuro por LLM.

O enum que agrupava omissão/acréscimo/substituição e outros IDs legados permanecem disponíveis para leitura de registros históricos; novas respostas recebem os tipos operacionais separados e não há reclassificação em massa.

| Tipo | Regra delimitada implementada |
|---|---|
| Transcrição da fala / escrita fonética | Adiada na correção automática desta entrega. Não inferir esse tipo por uma troca de vogais; sem regra observável confirmada, manter apenas o erro objetivo identificável ou não classificar. |
| Troca de grafemas / surda-sonora | Substituição única entre `p/b`, `t/d` ou `f/v`; `s/z` no início da palavra; `c/g` antes de `a/o/u`, mantendo o restante igual. |
| Regra contextual | Inserção ou supressão de um dos dois `r` de `rr` entre vogais, como `carro/caro`, inclusive dentro de uma palavra maior. |
| Grafia arbitrária / irregular | Troca `s/z` no fim ou entre vogais; troca `c/s` antes de `e/i`; inserção ou supressão de `h` inicial. |
| Nasalização | Inserção, supressão ou troca de `m/n` em coda silábica (antes de consoante ou no fim da palavra), `nh` junto a vogal, ou diferença `a/ã` e `o/õ`. |
| Omissão | A resposta omite uma letra esperada; uma resposta vazia também é omissão. |
| Acréscimo | A resposta acrescenta uma letra que não existe no esperado. |
| Substituição | A resposta troca uma letra esperada por outra. Pode coexistir com um tipo específico quando outra regra independente se aplicar. |
| Complexidade silábica | Supressão ou acréscimo de uma consoante em encontro `br`, `cr`, `dr`, `fr`, `gr`, `pr`, `tr`, `bl`, `cl`, `fl`, `gl` ou `pl`, antes de vogal. |
| Hipercorreção / supergeneralização | Adiada na correção automática desta entrega. Não inferir intenção de hipercorrigir a partir de `-il`→`-io`; poderá ser cadastrada pelo professor para tratamento futuro. |
| Acentuação | Diferença explicada somente por acento gráfico; pode coexistir com nasalização quando o par também muda uma vogal nasal. |
| Juntura / segmentação | A sequência de letras é igual e a diferença está na separação em espaços entre palavras. |
| Concordância/flexão | Pares de forma verbal com radical idêntico e terminações `-aram/-ou`, `-eram/-eu` ou `-iram/-iu`. Sem esse padrão no par isolado, não classificar. |
| Maiúsculas e pontuação | Diferença explicada somente por caixa e/ou pontuação. A resposta continua errada para a nota quando caixa difere. |

| Nome do erro (tipo) | Descrição | Exemplo em frase (esperado → resposta) |
|---|---|---|
| Transcrição da fala / escrita fonética | Grafia influenciada pela pronúncia percebida. | “A bolacha quebrou.” → “A bulacha quebrou.” |
| Troca de grafemas / surda-sonora | Substituição de letra que pode refletir confusão entre sons ou entre grafias possíveis. | “A faca caiu.” → “A vaca caiu.” |
| Regra contextual | Escolha depende da posição ou das letras vizinhas, como `r/rr` e nasalização contextual. | “O carro parou.” → “O caro parou.” |
| Grafia arbitrária / irregular | A pronúncia não determina sozinha a grafia convencional, como alternativas para o som /s/ ou uso de `h`. | “A casa é azul.” → “A caza é azul.” |
| Nasalização | Omissão, acréscimo ou troca de marcas de nasalidade (`m`, `n`, `nh`, vogal nasal). | “A nuvem passou.” → “A nuve passou.” |
| Omissão | Falta uma letra ou segmento esperado. | “O gato dormiu.” → “O gto dormiu.” |
| Acréscimo | Sobra uma letra ou segmento na resposta. | “O gato dormiu.” → “O gatto dormiu.” |
| Substituição | Uma letra esperada foi trocada por outra. | “O gato dormiu.” → “O cato dormiu.” |
| Complexidade silábica | Erro relacionado a encontros consonantais ou estruturas silábicas complexas. | “O prato está limpo.” → “O pato está limpo.” |
| Hipercorreção / supergeneralização | Aplicação excessiva de uma regra ou alteração feita na tentativa de escrever de forma mais correta. | “O tecido é frágil.” → “O tecido é frágio.” |
| Acentuação | Acento obrigatório omitido, acrescentado ou colocado incorretamente. | “Ele tomou café.” → “Ele tomou cafe.” |
| Juntura / segmentação | União ou separação indevida de palavras, possivelmente influenciada pelo fluxo da fala. | “Ele foi embora.” → “Ele foi em bora.” |
| Concordância/flexão | Incompatibilidade de gênero, número, pessoa ou tempo verbal. | “As meninas chegaram.” → “As meninas chegou.” |
| Maiúsculas e pontuação | Uso diferente do esperado de maiúsculas, ponto, vírgula ou outros sinais. | “Maria chegou cedo.” → “maria chegou cedo” (ou sem ponto final). |

**Modelo conceitual do tipo de erro:**

```json
{
  "schemaVersion": 1,
  "codigo": "JUNTURA_SEGMENTACAO",
  "nome": "Juntura / segmentação",
  "descricao": "A separação em espaços da palavra digitada difere do esperado.",
  "exemploEmFrase": {
    "fraseEsperada": "Ele foi embora.",
    "respostaDoAluno": "Ele foi em bora."
  },
  "ativo": true,
  "versao": 1
}
```

O objeto conceitual guarda o nome do erro como seu tipo. Na COR-01 as regras de código cobrem os padrões delimitados acima, com Omissão, Acréscimo e Substituição como tipos separados. Transcrição da fala, Hipercorreção e demais definições sem executor ficam disponíveis como candidatos da etapa posterior, descrita no [contrato da PER-22](../../docs/epicos/cor-01-classificacao-hibrida.md).

O comparador objetivo e a nota pertencem ao código. Neste fluxo, a classificação não recebe contexto frasal: concordância/flexão só é identificada quando o próprio par de palavras corresponde a uma regra delimitada acima; sem correspondência, fica sem classificação. A classificação não altera a decisão objetiva nem substitui a resposta esperada.

**Fontes consultadas na pesquisa complementar:** [Miranda, estudo sobre erros (orto)gráficos nos anos iniciais](https://www.scielo.br/j/edur/a/Z3trLgDyBBZWB466FLHFXtz/?lang=pt); [estudo sobre regras contextuais e morfossintáticas](https://www.scielo.br/j/ptp/a/vtGPJM5CVrBPLzfvGKMJLGw/?lang=pt); [estudo sobre fonemas surdos/sonoros, juntura e segmentação em ditados](https://www.scielo.br/j/acr/a/MxLcXCHDQcPYkrjCrfJ5ryL/); [estudo sobre arbitrariedade e regras contextuais no português brasileiro](https://periodicos.ufsm.br/LeC/article/view/28546); [brochura Aprender Ortografia, Direção-Geral da Educação](https://www.dge.mec.pt/sites/default/files/EInfancia/documentos/brochura_aprender_a_escrever.pdf). A síntese dos três PDFs enviados pelo usuário inclui termos usados por Carraher (1985), Gandra e no enquadramento GEALE discutido por Saggiomo (2018); essa diversidade da literatura não implica categorias separadas no produto.

Refinamento CAT-09 em revisão: [contrato do catálogo](../../docs/epicos/catalogo-contrato.md) e [modelo ER proposto](../../docs/diagramas/catalogo-er.md). A seleção por ditado foi mantida por decisão humana; escolhas ainda pendentes constam do contrato.

## 11. Atualização de planejamento — 06/11/2026

Esta seção registra as decisões humanas consolidadas após a revisão do épico Multi-tenant e do enabler de backup. O índice [`docs/REFERENCIAL_PROJETO.md`](../../docs/REFERENCIAL_PROJETO.md) aponta para as fontes e os registros do Linear.

### 11.1 Multi-tenant

- Cada tenant é uma escola.
- Professor e Administrador da Escola ficam limitados a uma escola por conta; outra escola exige outra conta. A revisão substitui a decisão anterior de professor multi-escola.
- O cadastro é aberto: qualquer pessoa pode se cadastrar como professor e criar ditados; ao criar uma escola, torna-se seu Administrador da Escola. O Administrador Geral administra os Administradores da Escola.
- No cadastro, o professor escolhe uma escola existente ou cria uma nova; não há conta de professor sem escola.
- Uma escola deve manter ao menos um Administrador da Escola ativo; a substituição do último exige promoção ou criação do substituto pelo Administrador Geral na mesma operação.
- Alunos pertencem a uma única escola por conta. As regras de escopo e visibilidade dos ditados continuam vinculadas à escola e às turmas. A categoria pedagógica acompanha as permissões da definição de erro.
- O Administrador Geral pode editar, arquivar e restaurar erros de qualquer autor, respeitando a imutabilidade após primeira associação a ditado. O Administrador da Escola administra os erros dos professores de sua escola.
- O Administrador Geral consulta a auditoria global; o Administrador da Escola consulta apenas a auditoria da própria escola.
- Administrador Geral possui escopo global de consulta e exportação, sempre com escola ou conjunto de escolas-alvo identificados e auditoria completa.
- O papel global inclui conteúdo pedagógico, respostas, notas, relatórios, áudios, arquivos, links e Catálogo de erros privado, sem autorização adicional por formato ou escola.
- Administrador Geral e Administrador Técnico são a mesma pessoa neste projeto; a função técnica cobre servidor, banco, storage, backup e logs, enquanto a função Geral cobre emergências e administração global do produto. `Usuario.Tipo=Administrador` não recebe acesso global automaticamente.

### 11.2 Backup integral

- CAT-08/ PER-13 trata do backup e da restauração integral do banco, não apenas do catálogo.
- Baseline: cópia completa diária quando viável, três cópias completas verificadas, rotação segura, cópia protegida fora do mesmo servidor quando possível e teste periódico de restauração.
- A restauração inicial é integral e os parâmetros finais de operação serão definidos na instalação no servidor da universidade.

### 11.3 Estado do planejamento

As decisões acima são de planejamento e não autorizam implementação automática. O contrato CAT-09 continua registrando pendências próprias de refinamento; novas telas devem passar pelo UX antes do Fullstack.

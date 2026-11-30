# Primeira página de Relatórios — 30/11/2026

## Entrega

O menu **Relatórios** abre a visão geral em `/relatorios`. O menu **Início** abre `/professor` com os atalhos e ditados passados. A visão geral usa o recorte de 90 dias e segue a composição de `#relatorios` no protótipo aprovado. Inclui os quatro indicadores, evolução observada, erros por tipo do Catálogo, alunos acompanhados, ranking de palavras, feedback sob demanda e impressão do recorte visível para PDF.

A média divide os acertos pelas lacunas nas melhores tentativas concluídas no período. Cada turma e ditado com entrega válida no período conta uma vez em **Ditados realizados**. O ranking inclui todas as tentativas elegíveis. Os erros coincidentes de Código e IA contam uma vez por lacuna e tipo do Catálogo. A API aplica o escopo do professor antes de agregar e usa paginação de 20 alunos e 10 palavras.

O backend reutiliza `GET /api/Professores/painel` e oferece `POST /api/Professores/painel/feedback`. O feedback é gerado pelo Free-LLM Router, quando configurado, usando os agregados do recorte. A operação envia contagens, tipos de erro e palavras do gabarito. O frontend permite repetir a geração em caso de falha.

## Índices no MySQL

A migration `20261130120000_IndexarTentativasParaRelatorios` acrescenta dois índices em `RespostasDitados`.

| Colunas em ordem | Caminho da consulta |
| --- | --- |
| `AplicacaoDitadoId, DataRealizacao` | Aplicação confirmada e intervalo de entrega. |
| `DitadoId, AplicacaoDitadoId, DataRealizacao` | Resposta legada sem aplicação, com ditado identificado e intervalo de entrega. |

Validação no MySQL 8.0.21 usando o container local existente e um schema descartável. A fixture aplica as migrations no schema, grava apenas dados sintéticos e consulta o serviço com o provedor MySQL. A verificação em `information_schema.STATISTICS` confirmou a ordem das colunas. O schema e a conta temporários foram removidos após o teste.

## Verificações focais

- Cinco testes .NET para resumo, autorização, paginação, estados, OpenAPI e isolamento. A fixture de média verifica 6 acertos de 10 lacunas, 60% de acerto, dois ditados realizados e 12 oportunidades no ranking. A fixture de escopo verifica o mesmo ditado em duas turmas e exclui a turma de outra escola.
- Duas fixtures executadas também no MySQL, uma com atribuições legadas e uma com aplicações atuais. Para reproduzir, use uma conexão de loopback com um schema exclusivo no formato `ditado_per98_<12 dígitos hexadecimais>` em `DITADO_PER98_MYSQL_TEST_CONNECTION`. Execute somente os testes `UsaMelhorTentativaPorAtribuicaoECalculaAcertoPorLacuna` e `ContaMesmoDitadoEmTurmasDistintasEExcluiOutraEscola`. Use uma conta com permissões restritas ao schema de teste.
- `npm run build` e Playwright em preview npm com API simulada. Comparação de títulos, rótulos e ordem dos blocos com o HTML, revisão visual em 1440 e 390 px, navegação, detalhes da turma, paginação, PDF, feedback, estado vazio e nova tentativa após falha.
- O HTML usado no Playwright corresponde ao anexo **Contrato vigente — Relatórios do Ditado** da PER-98. A comparação considerou o texto integral com quebras de linha normalizadas.
- O teste HTTP de feedback exercita o cliente do Router com transporte simulado: falha 503, nova tentativa com retorno 200, recorte de outro professor sem acesso aos dados e payload sem nomes ou respostas brutas. A configuração `Llm__MaxOutputTokens=0` omite o limite no pedido, mantendo o limite técnico de leitura da resposta.

## Limites desta rodada

A rodada usou fixtures pequenas conforme a orientação de execução. Os índices foram verificados no MySQL. A medição de capacidade e a validação do plano com grandes volumes seguem no planejamento.

A PER-23 ainda prevê consulta do feedback salvo, retenção e conferência com provedor real. A primeira página gera sob demanda, com validação HTTP e de interface usando transporte simulado. O Router local na porta 4270 estava indisponível para o teste real. As fichas estatísticas de turma e aluno e os seus atalhos para histórico seguem nas PER-24, PER-99 e PER-100. As PER-101 e PER-102 já têm a visão geral implementada e ainda abrangem os demais recortes.

# PER-96 — Cobertura dos erros selecionados

Cada erro precisa ter uma publicação vigente que cubra todos os destinos do ditado. Público geral aceita somente erros públicos. Instituição aceita também erros institucionais da mesma escola. Turmas aceita ainda erros publicados para todas as turmas escolhidas. A atribuição revalida os erros na turma de destino.

O formulário permite salvar sem publicar ou escolher a visibilidade. A API recebe seleção e publicação no mesmo salvamento. Uma seleção incompatível falha antes de criar o ditado ou alterar a publicação vigente. As respostas existentes continuam a bloquear mudanças de seleção. Aplicações existentes e seus registros de correção são preservados.

## Código e testes

- API e aplicação: `DitadosController`, `TurmasController`, DTOs de criação/edição, `DitadoService`, `VisibilidadeService`, `SelecaoErrosCatalogo` e `TurmaService`.
- Frontend: `CadastroDitado.vue` e Playwright `per-96-visibilidade-ditado.e2e.js`.
- Build da API e do frontend aprovados. 40 testes focados em memória aprovados, incluindo matriz de cobertura, mudança atômica de seleção e publicação, atribuição e Swagger. Quatro falhas de exclusão de ditado da suíte ampliada foram reproduzidas no build anterior.
- Playwright no preview npm passou no caso da PER-96 e na regressão de categorias/resultados, ambos com dados sintéticos.
- MySQL local em modo somente leitura executou a consulta nova nos três níveis com erro público e confirmou rejeição de uma seleção com erro inexistente. As operações de escrita foram exercitadas em memória. Sem migration.
- Implementação nas branches locais `codex/per-96-visibilidade`. API publicada na porta `5031` e frontend na porta `5174`.

## Aceite final

- QA independente: **PASS** nos cenários Público geral, Instituição e Turmas com duas turmas-alvo, incluindo atribuições autorizadas, rejeição sem publicação e rejeição entre escolas.
- Playwright com login real passou sem erros de console.
- Backend `1023c37` e frontend `2228a81` permanecem como referências da entrega; as fixtures usadas são sintéticas e permanecem no ambiente de validação.
- A issue foi encerrada como Done. O aceite não representa homologação institucional nem produção.

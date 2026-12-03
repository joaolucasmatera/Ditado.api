# Integração local das branches do Ditado

Em 29/11/2026, a integração usou duas worktrees isoladas com a branch `codex/integracao-local`. As bases locais eram `development` em `cc56ec9` no backend e `develop` em `f246da3` no frontend.

## Histórico incorporado

| Repositório | Branches incorporadas | Evidência |
| --- | --- | --- |
| Backend | `codex/per-96-visibilidade`, incluindo os seis commits de `codex/historico-tentativas-professor` | `1721ba3` |
| Backend | `codex/resultado-aluno-dicas`, com dicas, importação de Word e sincronização de participantes | `4662808` |
| Backend | `codex/local-catalogo-exemplos` e `codex/per86-player-prototipo`, com relatórios de validação | `8ac974a` e `7cbcd9a` |
| Frontend | `codex/per-96-visibilidade`, que já contém `codex/resultado-aluno-dicas` e `codex/per86-player-prototipo` | `cf81861` |

Os conflitos do backend ficaram em `DitadoService.cs` e no changelog. A resolução combinou a validação de publicação da PER-96, a autorização com o contexto da escola e a mensagem de exclusão com acentuação correta. No frontend, `3aadfa4` preserva o proxy via `api:8080`, definido pelo Compose compartilhado. O proxy via porta 5031 do host pertencia à configuração de teste local do histórico integrado.

## Branches que podem ser arquivadas

Os históricos incorporados na tabela podem ser arquivados depois de guardar alterações de worktrees em uso. `codex/per-39-admin-cards-fix` e `codex/per69-saida-sem-teto` já estavam em `development`. `codex/per-77`, `codex/per70-categorias-pedagogicas` e `codex/player-audio-ditado` já estavam nas bases dos respectivos repositórios. No frontend, `codex/historico-tentativas-professor` e `codex/local-catalogo-exemplos` também já estavam em `develop`.

Em ambos os repositórios, `codex/catalogo-varios-exemplos` tem dois commits com patches equivalentes na base, conferidos via `git log --right-only --cherry-pick`. No frontend, `codex/local-cadastro-sem-categorias` tem o commit exclusivo `983dc7b`. A remoção das categorias, a omissão de `categoriaIds` e a preservação do vínculo legado já estão cobertas pelas mudanças posteriores da PER-70 no frontend e no E2E. O commit foi deixado de fora para evitar reaplicar a remoção.

As alterações sem commit nas worktrees originais ficam para triagem separada. Incluem código e testes de resultados, documentação e arquivos locais de configuração. Os checkouts e seus arquivos originais foram preservados. O protótipo e a implementação da PER-98 pertencem a um ciclo separado.

## Validação

- Backend. `scripts/build-api.ps1` passou com SDK 9.0.320 e cache NuGet local. A suíte teve 386 aprovações, 1 ignorado e 14 falhas. A execução dos mesmos 14 testes em `cc56ec9` reproduziu todas as falhas. Os 136 testes das classes focadas em visibilidade, catálogo, classificação, histórico, usuários e turmas passaram. O build emitiu dois avisos, sobre versões do EF Core Relational e uma variável de exceção sem uso.
- Frontend. `npm ci` e `npm run build` passaram. Dez roteiros Playwright passaram no preview local da porta 5299. Oito usaram fixtures no navegador para visibilidade, categorias, quatro cenários de login e solicitações, player e resultados. Os roteiros `per67-cadastro-alunos.e2e.js` e `turma-cadastro-manual.e2e.js` usaram o backend integrado com EF InMemory na porta 5300, incluindo importação de CSV, DOC e DOCX e criação e seleção de turma.
- `git diff --check` passou nos dois repositórios. A execução foi local, com dados sintéticos. Não houve publicação, push, migração nem validação pelo MySQL nesta rodada.

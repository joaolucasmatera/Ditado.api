# Controles de áudio do ditado · 27/11/2026

A mudança facilita acompanhar o ditado no ritmo que o aluno precisa. O mesmo botão alterna entre **Tocar áudio** e **Pausar áudio**, com ícone e nome acessível correspondentes. Ao retomar, a reprodução continua na posição da pausa. O seletor oferece **Mais devagar (0,75×)**, **Normal (1×)** e **Mais rápido (1,25×)**, com **Normal** selecionado ao abrir o ditado.

A velocidade é aplicada a `HTMLMediaElement.playbackRate`, no próprio navegador. O áudio recebido pela API é usado como fonte, e o player acompanha os eventos do elemento para manter o estado em sincronia. Ao terminar, ele volta ao início. O commit de frontend `c5df3b1` da branch `codex/player-audio-ditado` altera `src/views/RealizarDitado.vue` e acrescenta `tests/e2e/player-audio-ditado.e2e.js`.

## Validação

- `npm run build` passou com Vite 5.4.21, com avisos de depreciação da API Node em CommonJS e tamanho do bundle.
- `node tests/e2e/player-audio-ditado.e2e.js` passou no Chrome em preview isolado do frontend compilado, com viewport de 360 px. O teste gerou áudio WAV sintético e conferiu nome e foco do botão, Enter e Espaço, as três opções do seletor, a taxa real do elemento, a posição ao pausar e retomar, o fim da reprodução e os controles desativados quando falta áudio.
- A API da sessão de teste foi simulada. A publicação e a validação independente de QA seguem pendentes.

A entrega inicial foi registrada na [PER-86](https://linear.app/joaomoutinho/issue/PER-86/ditado-unificar-tocar-e-pausar-e-oferecer-tres-velocidades).

## Evolução do player

O commit `adc151a` da branch frontend `codex/per86-player-prototipo` parte de `origin/develop` em `f246da3`. `src/views/RealizarDitado.vue` reúne **Ouvir**, **Pausar** e **Ouvir de novo** na mesma ação. No desktop, os controles ficam na mesma linha. A 390 px, a barra de posição ocupa a segunda linha e os controles mantêm área de toque de 48 px. Ao terminar, a barra fica cheia e **Ouvir de novo** volta ao início.

O seletor abre um popover ancorado e oferece 0,75× a 1,25× em passos de 0,05×, com marca em 1×. O valor exibido acompanha o arraste e a velocidade do áudio muda ao soltar. Toque e setas aplicam o ajuste no mesmo ponto da reprodução. Esc fecha o popover e devolve o foco. A entrada dura 160 ms e a saída dura 120 ms. A preferência de movimento reduzido retira a transição. Após 300 ms de espera, o cartão indica o carregamento. A falha exibe **Tentar de novo** e preserva as respostas digitadas.

### Evidências

- `npm run build` passou com Vite 5.4.21 e 694 módulos compilados.
- `tests/e2e/player-audio-ditado.e2e.js` passou em Chrome no preview isolado em `127.0.0.1:5187`, usando viewport de 390 × 844 e 1280 × 900. Conferiu 1,00×, 0,75×, 1,25×, 0,95× e 1,05×, além de arraste, toque, teclado, Esc, foco, durações da transição e movimento reduzido. Também confirmou posição, pausa e retomada, fim e replay, espera, ausência de áudio e recuperação com resposta preenchida.
- O cenário usa WAV sintético tocado pelo navegador. A API, a espera e a falha de reprodução são simuladas. A evidência cobre Chrome, com validação independente e publicação pendentes.

Para repetir, execute `npm ci` e `npm run build` na worktree do frontend. Em um terminal, inicie `npm run preview -- --host 127.0.0.1 --port 5187`. Em outro, configure `$env:E2E_BASE_URL='http://127.0.0.1:5187'` e execute `node tests/e2e/player-audio-ditado.e2e.js`.

## Simplificação da tela de realização

O commit frontend `34121bd`, na branch `codex/per86-player-prototipo`, removeu **Perfis**, **Sessões** e **Resultados** do cabeçalho, além do tempo estimado de 5 a 7 minutos. **Sair** continua abrindo a confirmação quando há resposta preenchida.

O build `npm run build` e o E2E completo `node tests/e2e/player-audio-ditado.e2e.js` passaram. A demonstração em Chrome conferiu a remoção, o cancelamento da saída sem perder a resposta e o fluxo completo do player a 390 px e no desktop, incluindo reprodução, velocidade e replay. A demonstração automatizada usou áudio sintético e API simulada.

O preview foi deixado disponível em `http://127.0.0.1:5187/aluno`. A rota de realização respondeu HTTP 200 e o proxy da API retornou HTTP 401 na consulta sem sessão. O teste manual no preview requer login de aluno. A publicação e o QA independente seguem pendentes.

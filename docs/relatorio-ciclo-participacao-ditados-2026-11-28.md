# Participação nos ditados da turma

Em 28/11/2026, a Turma Teste PER77 tinha uma aluna matriculada que não constava entre os participantes das aplicações existentes. A matrícula e a lista de participantes eram atualizadas por operações diferentes.

TurmaService sincroniza os participantes dos ditados ativos dentro da transação de inclusão, remoção ou edição da lista de alunos. Preserva as tentativas e reutiliza o vínculo em caso de retorno à turma. Salvar a matrícula existente corrige divergências apenas na turma salva.

O build de release e 48 testes focados passaram. A revisão foi aplicada à API do preview 5196, no contêiner existente. A turma foi salva pela interface e a aluna foi conferida nos relatórios dos três ditados abertos.

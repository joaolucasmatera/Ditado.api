using System.Collections.Concurrent;

namespace Ditado.API.Llm;

public sealed class FeedbackProfessorGeracoes
{
    private readonly ConcurrentDictionary<int, byte> emAndamento = new();

    public bool TentarIniciar(int professorId) => emAndamento.TryAdd(professorId, 0);

    public void Concluir(int professorId) => emAndamento.TryRemove(professorId, out _);
}

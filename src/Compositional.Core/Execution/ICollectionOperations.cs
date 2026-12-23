namespace Compositional.Core.Execution;

public interface ICollectionOperations
{
    TOut[] Map<T, TOut>(T[] source, Func<T, TOut> op, CancellationToken ct);

    TOut[] FlatMap<T, TOut>(T[] source, Func<T, TOut[]> op, CancellationToken ct)
    {
        var chunks = Map(source, op, ct);
        int length = 0;
        foreach (var chunk in chunks)
        {
            ct.ThrowIfCancellationRequested();
            length = checked(length + chunk.Length);
        }

        var result = new TOut[length];
        int offset = 0;
        foreach (var chunk in chunks)
        {
            ct.ThrowIfCancellationRequested();
            chunk.CopyTo(result, offset);
            offset += chunk.Length;
        }
        return result;
    }

    T FoldAssociative<T>(T[] source, Func<T, T, T> op, CancellationToken ct);
}

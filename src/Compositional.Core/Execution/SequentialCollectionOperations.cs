namespace Compositional.Core.Execution;

public sealed class SequentialCollectionOperations : ICollectionOperations
{
    internal static readonly SequentialCollectionOperations Default = new();

    public TOut[] Map<T, TOut>(T[] source, Func<T, TOut> op, CancellationToken ct)
    {
        var result = new TOut[source.Length];
        for (int i = 0; i < source.Length; i++)
        {
            ct.ThrowIfCancellationRequested();
            result[i] = op(source[i]);
        }
        return result;
    }

    public T FoldAssociative<T>(T[] source, Func<T, T, T> op, CancellationToken ct)
        => ReduceRange(source, 0, source.Length, op, ct);

    internal static T ReduceRange<T>(T[] source, int start, int end, Func<T, T, T> op, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        
        if (start == end)
            throw new InvalidOperationException("Cannot fold an empty array without a seed.");

        var result = source[start];
        for (int i = start + 1; i < end; i++)
        {
            ct.ThrowIfCancellationRequested();
            result = op(result, source[i]);
        }
        return result;
    }
}

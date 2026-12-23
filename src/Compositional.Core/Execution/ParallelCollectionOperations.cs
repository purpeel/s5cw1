namespace Compositional.Core.Execution;

public sealed class ParallelCollectionOperations : ICollectionOperations
{
    public int MaxParallelism { get; }

    public ParallelCollectionOperations() : this(Environment.ProcessorCount) { }

    public ParallelCollectionOperations(int maxParallelism)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxParallelism);
        MaxParallelism = maxParallelism;
    }

    private ParallelOptions Options(CancellationToken ct) => new()
    {
        MaxDegreeOfParallelism = MaxParallelism,
        CancellationToken = ct
    };

    public TOut[] Map<T, TOut>(T[] source, Func<T, TOut> op, CancellationToken ct)
    {
        var result = new TOut[source.Length];
        Parallel.For(0, source.Length, Options(ct), i =>
        {
            ct.ThrowIfCancellationRequested();
            result[i] = op(source[i]);
        });
        return result;
    }

    public T FoldAssociative<T>(T[] source, Func<T, T, T> op, CancellationToken ct)
    {
        int count = Math.Min(MaxParallelism, source.Length / 2);
        if (count <= 1)
            return SequentialCollectionOperations.ReduceRange(source, 0, source.Length, op, ct);

        var partials = new T[count];
        Parallel.For(0, count, Options(ct), i =>
        {
            int start = (int)((long)i * source.Length / count);
            int end = (int)((long)(i + 1) * source.Length / count);
            partials[i] = SequentialCollectionOperations.ReduceRange(source, start, end, op, ct);
        });
        return SequentialCollectionOperations.ReduceRange(partials, 0, count, op, ct);
    }
}

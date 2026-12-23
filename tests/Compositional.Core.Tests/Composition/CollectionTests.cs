using Compositional.Core.Execution;

namespace Compositional.Core.Tests.Composition;

public class CollectionTests
{
    [Fact]
    public void Zip_StopsAtShorterInputAndUnzipPreservesTypes()
    {
        var pairs = Expression.Value(new[] { 1, 3 }, new[] { "a", "b", "c" }).Zip();
        Assert.Equal(new[] { (1, "a"), (3, "b") }, pairs.Build().Eval());

        var (numbers, letters) = pairs.Unzip().Build().Eval(new ParallelExecutor(2));
        Assert.Equal(new[] { 1, 3 }, numbers);
        Assert.Equal(new[] { "a", "b" }, letters);
    }

    [Fact]
    public void Zip_HandlesEmptyInput()
    {
        var (first, second) = Expression.Value(new[] { 1 }, Array.Empty<string>())
            .Zip().Unzip().Build().Eval();
        Assert.Empty(first);
        Assert.Empty(second);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task CollectionStrategies_PreserveOrderAndShareWork(bool parallelGraph, bool parallelData)
    {
        ICollectionOperations collections = parallelData
            ? new ParallelCollectionOperations(3)
            : new SequentialCollectionOperations();
        IExecutor executor = parallelGraph
            ? new ParallelExecutor(2, collections)
            : new SequentialExecutor(collections);

        int calls = 0;
        var computation = Expression.Variable<int[]>().Build(input =>
        {
            var strings = input.Map(x =>
            {
                Interlocked.Increment(ref calls);
                return x.ToString();
            }).FlatMap(x => x == "0" ? Array.Empty<string>() : new[] { x, "." });
            return strings.Join(strings.FoldAssociative((a, b) => a + b));
        });

        Assert.Equal(0, calls);
        var (items, text) = await computation.EvalAsync([3, 0, 2, 7, 1, 9], executor);
        Assert.Equal(new[] { "3", ".", "2", ".", "7", ".", "1", ".", "9", "." }, items);
        Assert.Equal("3.2.7.1.9.", text);
        Assert.Equal(6, calls);
    }

    [Fact]
    public void Fold_UsesStrictLeftOrderEvenOnParallelExecutor()
    {
        var input = Expression.Value(new[] { 10, 4, 3, 2 });
        var executor = new ParallelExecutor(2);
        Assert.Equal(1, input.Fold((a, b) => a - b).Build().Eval(executor));
        Assert.Equal("x10432", input.Fold("x", (s, x) => s + x).Build().Eval(executor));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EmptyAndSingletonInputs(bool parallel)
    {
        IExecutor executor = parallel ? new ParallelExecutor(3) : new SequentialExecutor();
        var empty = Expression.Value(Array.Empty<int>());
        Assert.Empty(empty.Map(x => x).FlatMap(x => new[] { x }).Build().Eval(executor));
        Assert.Equal(10, empty.Fold(10, (a, b) => a + b).Build().Eval(executor));
        Assert.Throws<InvalidOperationException>(() => empty.Fold((a, b) => a + b).Build().Eval(executor));
        Assert.Throws<InvalidOperationException>(() => empty.FoldAssociative((a, b) => a + b).Build().Eval(executor));
        Assert.Equal(7, Expression.Value(new[] { 7 }).FoldAssociative((a, b) => a + b).Build().Eval(executor));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Map_StopsOnCancellation(bool parallel)
    {
        IExecutor executor = parallel ? new ParallelExecutor(2) : new SequentialExecutor();
        using var cts = new CancellationTokenSource();
        int calls = 0;
        var computation = Expression.Value(new int[100]).Map(x =>
        {
            Interlocked.Increment(ref calls);
            cts.Cancel();
            return x;
        }).Build();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => computation.EvalAsync(executor, cts.Token));
        Assert.InRange(calls, 1, 2);
    }

    [Fact]
    public void DefaultsFollowGraphExecutor()
    {
        Assert.IsType<SequentialCollectionOperations>(new SequentialExecutor().Collections);
        var operations = Assert.IsType<ParallelCollectionOperations>(new ParallelExecutor(3).Collections);
        Assert.Equal(3, operations.MaxParallelism);
        Assert.Throws<ArgumentOutOfRangeException>(() => new ParallelCollectionOperations(0));
    }
}

using Compositional.Core.Execution;

namespace Compositional.Core.Tests.Composition;

public class TupleExtensionsTests
{
    [Fact]
    public void Then_UnpacksPairAndTripleInOrder()
    {
        var expression = Expression<(string, int)>.Value(("book", 3))
            .Then((name, count) => (name, count, 2.5m))
            .Then((name, count, price) => (name.ToUpperInvariant(), count * price));

        Assert.Equal(("BOOK", 7.5m), expression.Build().Eval());
    }

    [Fact]
    public void Every_FourBranchesShareOnePair()
    {
        int calls = 0;
        var expression = Expression.Value(2, 3)
            .Then(pair =>
            {
                calls++;
                return pair;
            })
            .Every(
                (a, b) => (a + b) / 2.0,
                (a, b) => (a - b) / 2.0,
                (a, b) => Math.Max(a, b),
                (a, b) => Math.Min(a, b))
            .Then((halfSum, halfDiff, max, min) => (halfSum + halfDiff) * min / max);

        Assert.Equal(0, calls);
        Assert.Equal(4.0 / 3, expression.Build().Eval());
        Assert.Equal(1, calls);
    }

    [Fact]
    public void JoinValues_AppendsToFlatTuple()
    {
        var result = Expression.Value("book", 3).JoinValues(2.5m, true)
            .Then((name, count, price, paid) => (name, count * price, paid));
        Assert.Equal(("book", 7.5m, true), result.Build().Eval());
        Assert.Equal((1, 2, 3, 4), Expression.Value(1, 2, 3).JoinValues(4).Build().Eval());
    }

    [Fact]
    public async Task EveryAsync_UnpacksTripleAndPreservesOrder()
    {
        var expression = Expression.Value("book", 3, 2.5m)
            .EveryAsync(
                (name, count, price) => Task.FromResult(name),
                (name, count, price) => Task.FromResult(count * price),
                (name, count, price) => Task.FromResult(count > 0))
            .ThenAsync((name, total, available) => Task.FromResult((name, total, available)));

        Assert.Equal(("book", 7.5m, true), await expression.Build().EvalAsync(new ParallelExecutor(3)));
    }

    [Fact]
    public async Task EveryAsync_ForwardsCancellationToUnpackedOperations()
    {
        using var cts = new CancellationTokenSource();
        var expression = Expression.Value(1, 2, 3, 4)
            .EveryAsync(
                (a, b, c, d, ct) => Task.FromResult((a + b, ct)),
                (a, b, c, d, ct) => Task.FromResult((c + d, ct)))
            .ThenAsync((left, right, ct) => Task.FromResult((left, right, ct)));

        Assert.Equal(((3, cts.Token), (7, cts.Token), cts.Token), await expression.Build().EvalAsync(cts.Token));
    }
}

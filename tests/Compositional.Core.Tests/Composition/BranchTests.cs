using Compositional.Core.Execution;

namespace Compositional.Core.Tests.Composition;

public class BranchTests
{
    [Fact]
    public async Task All_SharesInputAndCollectsBranchesInDeclarationOrder()
    {
        int calls = 0;
        Func<int, int>[] operations = [x => x + 3, x => x - 1, x => x * 2, x => x, x => -x];
        var computation = Expression.Value(5)
            .Then(x => x * Interlocked.Increment(ref calls))
            .All(operations)
            .Build();

        operations[0] = _ => throw new InvalidOperationException();
        Assert.Equal(0, calls);
        Assert.Equal(new[] { 8, 4, 10, 5, -5 }, await computation.EvalAsync(new ParallelExecutor(3)));
        Assert.Equal(1, calls);
        Assert.Equal(new[] { 13, 9, 20, 10, -10 }, computation.Eval());
    }

    [Fact]
    public void All_SupportsInlineFunctionsAndEmptyLists()
    {
        var source = Expression.Value(10);
        Assert.Equal(60, source.All(x => x, x => 2 * x, x => 3 * x)
            .Fold(0, (a, b) => a + b).Build().Eval());
        Assert.Empty(source.All(Array.Empty<Func<int, string>>()).Build().Eval());
    }

    [Fact]
    public void If_EvaluatesOnlySelectedBranchAtRunTime()
    {
        int checks = 0;
        var computation = Expression.Variable<int>().Build(x => x
            .If(v => { checks++; return v != 0; })
            .Then(v => 10 / v)
            .Else(v => v == 0 ? 0 : throw new InvalidOperationException())
            .Then(v => v + 1));

        Assert.Equal(0, checks);
        Assert.Equal(1, computation.Eval(0, new ParallelExecutor(2)));
        Assert.Equal(6, computation.Eval(2));
        Assert.Equal(2, checks);
    }

    [Fact]
    public void Switch_SelectsFirstMatchingCaseOrDefault()
    {
        int selections = 0;
        var computation = Expression.Variable<int>().Build(x => x
            .Switch(v => { selections++; return v % 3; })
            .Case(0, v => $"zero {v}")
            .Case(1, v => $"one {v}")
            .Case(1, _ => throw new InvalidOperationException())
            .Default(v => v % 3 == 2 ? "other" : throw new InvalidOperationException()));

        Assert.Equal(0, selections);
        Assert.Equal("zero 6", computation.Eval(6));
        Assert.Equal("one 7", computation.Eval(7, new ParallelExecutor(2)));
        Assert.Equal("other", computation.Eval(8));
        Assert.Equal(3, selections);
    }
}

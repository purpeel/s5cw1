using Compositional.Core.Execution;

namespace Compositional.Core.Tests.Execution;

public class SequentialExecutorTests
{
    [Fact]
    public void Every_EvaluatesSharedNodeOncePerRun()
    {
        int calls = 0;
        var executor = new SequentialExecutor();
        var computation = Expression<int>.Value(5)
            .Then(x => x * ++calls)
            .Every(x => x * 2, x => x.ToString())
            .Build();

        Assert.Equal(0, calls);
        Assert.Equal((10, "5"), computation.Eval(executor));
        Assert.Equal(1, calls);
        Assert.Equal((20, "10"), computation.Eval(executor));
        Assert.Equal(2, calls);
    }

    [Fact]
    public void Eval_PassesNullResultToNextNode()
    {
        var expression = Expression<string?>.Value(null).Then(x => x ?? "missing");
        Assert.Equal("missing", expression.Build().Eval());
    }
}

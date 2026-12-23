using Compositional.Core.Execution;

namespace Compositional.Core.Nodes;

internal sealed class AllNode<T>(Node<T>[] branches) : Node<T[]>
{
    public override IReadOnlyList<Node> Dependencies => branches;

    public override Task<T[]> ComputeAsync(EvaluationContext context, CancellationToken ct)
    {
        var results = new T[branches.Length];
        for (int i = 0; i < branches.Length; i++)
            results[i] = context.GetResult(branches[i]);

        return Task.FromResult(results);
    }
}

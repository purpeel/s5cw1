using Compositional.Core.Graph;
using Compositional.Core.Nodes;

namespace Compositional.Core.Execution;

// One-off execution of a manually assembled graph. Build a Computation to reuse the plan.
public static class ExecutorExtensions
{
    public static T Execute<T>(this IExecutor executor, Node<T> root, EvaluationContext? context = null)
        => executor.Execute(new ExecutionPlan<T>(root), context ?? new EvaluationContext());

    public static Task<T> ExecuteAsync<T>(this IExecutor executor, Node<T> root, CancellationToken ct = default)
        => executor.ExecuteAsync(root, new EvaluationContext(), ct);

    public static Task<T> ExecuteAsync<T>(this IExecutor executor, Node<T> root, EvaluationContext context, CancellationToken ct)
        => executor.ExecuteAsync(new ExecutionPlan<T>(root), context, ct);
}

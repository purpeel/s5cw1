using Compositional.Core.Graph;

namespace Compositional.Core.Execution;

public interface IExecutor
{
    T Execute<T>(ExecutionPlan<T> plan, EvaluationContext context);
    Task<T> ExecuteAsync<T>(ExecutionPlan<T> plan, EvaluationContext context, CancellationToken ct = default);
}

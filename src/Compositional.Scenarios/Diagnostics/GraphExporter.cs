using System.Diagnostics;
using System.Text;
using Compositional.Core.Graph;
using Compositional.Core.Nodes;

namespace Compositional.Scenarios.Diagnostics;

public static class GraphExporter
{
    public static void Write<T>(string path, ExecutionPlan<T> plan, IReadOnlyDictionary<Node, NodeTiming> timings)
    {
        var dot = new StringBuilder("digraph computation {\nrankdir=LR; node [shape=box];\n");
        for (int i = 0; i < plan.TopologicalOrder.Count; i++)
        {
            var node = plan.TopologicalOrder[i];
            var (start, end) = timings[node];
            double duration = Stopwatch.GetElapsedTime(start, end).TotalMilliseconds;
            dot.AppendLine($"n{i} [label=\"{i}. {node.GetDisplayName()}\\n{duration:F3} ms\"];");
            foreach (int next in plan.Dependents[i])
                dot.AppendLine($"n{i} -> n{next};");
        }
        File.WriteAllText(path, dot.AppendLine("}").ToString());
    }
}

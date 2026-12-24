using System.Diagnostics;
using System.Net;
using System.Text;
using Compositional.Core.Graph;
using Compositional.Core.Nodes;

namespace Compositional.Scenarios.Diagnostics;

public static class TimelineExporter
{
    public static void Write<T>(string path, ExecutionPlan<T> plan, IReadOnlyDictionary<Node, NodeTiming> timings,
        string executorName, long origin, double total)
    {
        var svg = new StringBuilder($"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 980 {70 + timings.Count * 30}">
            <rect width="100%" height="100%" fill="#101d32"/>
            <g font-family="monospace" font-size="15" fill="#ecf5ff">
            <text x="16" y="29">{executorName} · {total:F2} ms</text>
            """);
        for (int i = 0; i < plan.TopologicalOrder.Count; i++)
        {
            var node = plan.TopologicalOrder[i];
            var (start, end) = timings[node];
            double offset = Stopwatch.GetElapsedTime(origin, start).TotalMilliseconds;
            double duration = Stopwatch.GetElapsedTime(start, end).TotalMilliseconds;
            int y = 60 + 30 * i;
            int x = 210 + (int)(640 * offset / total);
            int width = Math.Max(1, (int)(640 * duration / total));
            svg.AppendLine($"""
                <text x="16" y="{y}">{i}. {WebUtility.HtmlEncode(node.GetDisplayName())}</text>
                <rect x="{x}" y="{y-13}" width="{width}" height="15" rx="3" fill="#57d6b6"/>
                <text x="960" y="{y}" text-anchor="end">{duration:F3} ms</text>
                """);
        }
        File.WriteAllText(path, svg.Append("</g></svg>").ToString());
    }
}

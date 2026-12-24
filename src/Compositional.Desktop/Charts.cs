using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Compositional.Scenarios.Commands;
using Compositional.Scenarios.Diagnostics;

namespace Compositional.Desktop;

internal static class Charts
{
    private static readonly IBrush Mint = Brush.Parse("#61E0C0");
    private static readonly IBrush Blue = Brush.Parse("#82ACFF");
    private static readonly IBrush Muted = Brush.Parse("#A5B5CB");
    private static readonly IBrush GridLine = Brush.Parse("#30415B");

    private static void Put(Canvas c, Control item, double x, double y)
    {
        Canvas.SetLeft(item, x);
        Canvas.SetTop(item, y);
        c.Children.Add(item);
    }

    private static void Label(Canvas c, string text, double x, double y, IBrush? color = null, int size = 13)
        => Put(c, new TextBlock { Text = text, Foreground = color ?? Brushes.White, FontSize = size }, x, y);

    private static void Bar(Canvas c, double x, double y, double width, IBrush color)
        => Put(c, new Border { Width = Math.Max(2, width), Height = 14, Background = color, CornerRadius = new(3) }, x, y);

    public static void Timeline(Canvas c, ExecutionTrace trace)
    {
        c.Children.Clear();
        c.Width = Math.Max(700, c.Parent is Control parent ? parent.Bounds.Width - 24 : 700);
        c.Height = 65 + trace.Steps.Length * 32;
        double width = c.Width - 264;
        double scale = width / Math.Max(trace.Total, 0.000001);
        Label(c, "УЗЕЛ", 12, 14, Muted);
        for (int i = 0; i <= 4; i++)
        {
            double x = 166 + width * i / 4;
            Label(c, $"{trace.Total * i / 4:F1}", x - 8, 14, Muted);
            Put(c, new Border { Width = 1, Height = c.Height - 45, Background = GridLine }, x, 40);
        }
        Label(c, "мс", c.Width - 42, 14, Muted);
        foreach (var step in trace.Steps)
        {
            int y = 48 + 32 * step.Id;
            Label(c, $"{step.Id:00}   {step.Name}", 12, y);
            Bar(c, 166 + step.Start * scale, y + 2, step.Duration * scale, step.Duration > trace.Total / 10 ? Mint : Blue);
            Label(c, $"{step.Duration:F3}", c.Width - 76, y, Muted);
        }
    }

    public static void Graph(Canvas c, ExecutionTrace trace)
    {
        c.Children.Clear();
        var depth = new int[trace.Steps.Length];
        foreach (var step in trace.Steps)
            foreach (int next in step.Next)
                depth[next] = Math.Max(depth[next], depth[step.Id] + 1);

        var levels = trace.Steps.GroupBy(step => depth[step.Id]).ToArray();
        c.Width = Math.Max(700, levels.Max(group => group.Count()) * 166 + 16);
        c.Height = levels.Length * 92 + 12;
        var points = new Point[depth.Length];
        foreach (var level in levels)
        {
            double x = (c.Width - (level.Count() - 1) * 166) / 2;
            foreach (var step in level)
            {
                points[step.Id] = new Point(x, 10 + level.Key * 92);
                x += 166;
            }
        }

        foreach (var step in trace.Steps)
        {
            var p = points[step.Id];
            foreach (int next in step.Next)
            {
                var q = points[next];
                c.Children.Add(new Line { StartPoint = new(p.X, p.Y + 54), EndPoint = q, Stroke = Blue, StrokeThickness = 1.5 });
            }
        }
        foreach (var step in trace.Steps)
        {
            var p = points[step.Id];
            Put(c, new Border
            {
                Width = 150, Height = 54, Background = Brush.Parse("#20314C"),
                BorderBrush = step.Duration > trace.Total / 10 ? Mint : GridLine,
                BorderThickness = new(1), CornerRadius = new(8)
            }, p.X - 75, p.Y);
            Label(c, $"{step.Id:00}   {step.Name}", p.X - 65, p.Y + 7);
            Label(c, $"{step.Duration:F3} мс", p.X - 65, p.Y + 28, Mint);
        }
    }

    public static void Comparison(Canvas c, List<Measurement> results)
    {
        c.Children.Clear();
        c.Width = 700;
        int y = 10;
        foreach (var group in results.GroupBy(row => row.Scenario))
        {
            Label(c, group.Key, 12, y, Mint, 16);
            Label(c, "Медиана, мс", 400, y, Muted);
            Label(c, "p95, мс", 505, y, Muted);
            Label(c, "Ускорение", 592, y, Muted);
            y += 34;
            double scale = 225 / Math.Max(0.001, group.Max(row => row.Median));
            foreach (var row in group)
            {
                Label(c, row.Mode, 12, y);
                Bar(c, 150, y + 2, row.Median * scale, row.Speedup > 1 ? Mint : Blue);
                Label(c, $"{row.Median:F2}", 400, y);
                Label(c, $"{row.P95:F2}", 505, y, Muted);
                Label(c, $"{row.Speedup:F2}×", 592, y, row.Speedup > 1 ? Mint : Muted);
                y += 28;
            }
            y += 18;
        }
        c.Height = y;
    }
}

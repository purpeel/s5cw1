using Avalonia.Controls;
using Avalonia.Interactivity;
using Compositional.Core;
using Compositional.Core.Execution;
using Compositional.Scenarios;
using Compositional.Scenarios.Commands;
using Compositional.Scenarios.Diagnostics;
using Compositional.Scenarios.Museum;

namespace Compositional.Desktop;

public partial class MainWindow : Window
{
    private CancellationTokenSource? _stop;
    private readonly Stand _stand = new();

    public MainWindow()
    {
        InitializeComponent();
        Scenario.SelectionChanged += (_, _) => UpdateOptions();
        UpdateOptions();
        Closed += async (_, _) =>
        {
            _stop?.Cancel();
            await _stand.DisposeAsync();
        };
    }

    private void UpdateOptions()
    {
        int index = Scenario.SelectedIndex;
        VolumeOptions.IsVisible = index == 3;
        PeriodOptions.IsVisible = index == 4;
        CompareButton.IsEnabled = index != 5;
        Hint.Text = index switch
        {
            1 => "Успешная покупка расходует одно место.",
            2 => "После отказа место вернётся в квоту.",
            3 => "Загрузка цен из БД не входит во время графа.",
            4 => "Для сверки нужны данные генератора.",
            5 => "Вычисление (2 + 3) + (2 × 3) без сети.",
            _ => "Две базы и два HTTP-запроса. Для запуска нужен Docker Compose."
        };
    }

    private void Cancel(object? sender, RoutedEventArgs e) => _stop?.Cancel();
    private async void Run(object? sender, RoutedEventArgs e) => await Execute(false, false);
    private async void Compare(object? sender, RoutedEventArgs e) => await Execute(true, sender == AllButton);

    private async Task Execute(bool benchmark, bool all)
    {
        if (_stop is not null) return;
        using var stop = new CancellationTokenSource();
        _stop = stop;
        var ct = stop.Token;
        Settings.IsEnabled = false;
        Stop.IsEnabled = Busy.IsVisible = true;
        Status.Text = "Выполнение…";
        string[] keys = ["offer", "purchase", "purchase", "analytics", "finance", "formula"];
        int index = Scenario.SelectedIndex;
        int mode = Strategy.SelectedIndex;
        int degree = (int)(Degree.Value ?? 4);
        int iterations = (int)(Iterations.Value ?? 10);
        bool sweep = Sweep.IsChecked == true;
        int days = index == 4 ? (int)(Days.Value ?? 90) : 90;
        int limit = index == 3 ? (int)(Volume.Value ?? 100000) : int.MaxValue;
        var progress = new Progress<string>(message => { if (_stop == stop) Status.Text = message; });
        try
        {
            if (benchmark)
            {
                var results = await Task.Run(() => new Benchmarks(iterations, ct, progress)
                    .Run(_stand, all ? "all" : keys[index], degree, days, limit, sweep), ct);
                Charts.Comparison(Bars, results);
                Tabs.SelectedIndex = 2;
                Output.Text = string.Join(Environment.NewLine, results);
                Metrics("Режимы", results.Count.ToString(), "Повторы", iterations.ToString(),
                    "Макс. ускорение", $"{results.Max(r => r.Speedup):F2}×");
                Directory.CreateDirectory("artifacts");
                Benchmarks.Export(results, "artifacts/samples.csv");
                Status.Text = $"Замеры сохранены: {Path.GetFullPath("artifacts/samples.csv")}";
                return;
            }

            var executor = new TraceExecutor(runner =>
            {
                ICollectionOperations ops = mode is 2 or 3
                    ? new ParallelCollectionOperations(degree) : new SequentialCollectionOperations();
                return mode is 1 or 3 ? new ParallelExecutor(degree, ops, runner) : new SequentialExecutor(ops, runner);
            });
            var text = await Task.Run(() => Evaluate(index, executor, days, limit, ct), ct);
            var trace = executor.Trace!;
            Welcome.IsVisible = false;
            Charts.Timeline(Timeline, trace);
            Charts.Graph(Graph, trace);
            Output.Text = text;
            Tabs.SelectedIndex = 0;
            int peak = trace.Steps.Max(s => trace.Steps.Count(t => t.Start <= s.Start && t.Start + t.Duration > s.Start));
            Metrics("Время графа", $"{trace.Total:F2} мс", "Узлы", trace.Steps.Length.ToString(),
                "Пик активных узлов", peak.ToString());
            Status.Text = text.Split('\n')[0];
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            Status.Text = "Запуск отменён";
        }
        catch (Exception error)
        {
            Status.Text = "Ошибка запуска. Подробности на вкладке «Результат».";
            Output.Text = error.Message + "\n\nДля сетевых сценариев: docker compose up -d --build --wait";
            Tabs.SelectedIndex = 3;
        }
        finally
        {
            _stop = null;
            Settings.IsEnabled = true;
            Stop.IsEnabled = Busy.IsVisible = false;
        }
    }

    private async Task<string> Evaluate(int index, IExecutor executor, int days, int limit, CancellationToken ct)
    {
        var scenarios = _stand.Scenarios;
        var request = Request.Sample;
        switch (index)
        {
            case 0:
                var offer = await scenarios.OfferPlan().EvalAsync(request, executor, ct);
                return $"{offer.Visit.Title} · {offer.Amount:N2} ₽ · мест: {offer.Seats}\n{offer.Visit.Visitor}";
            case 1:
            case 2:
                var receipt = await scenarios.PurchasePlan().EvalAsync(request with { Decline = index == 2 }, executor, ct);
                return $"Заказ {receipt.Status} · {receipt.Order.Offer.Amount:N2} ₽\n{receipt.Order.Id}";
            case 3:
                var prices = await _stand.Store.TicketPrices(ct, limit);
                var (sales, funds) = await MuseumScenarios.Analytics().EvalAsync(prices, executor, ct);
                return $"Билетов: {prices.Length:N0} · выручка: {sales.Gross:N2} ₽\nМаксимум: {sales.Peak:N2} ₽" +
                    $"\nРеставрация: {funds.Restoration:N2} ₽\nРабота музея: {funds.Operations:N2} ₽";
            case 4:
                var report = await scenarios.Finance().EvalAsync(Period.LastDays(days), executor, ct);
                return $"Оплачено: {report.Paid} · отказов: {report.Declined} · расхождений: {report.Mismatches}" +
                    $"\nСборы: {report.Gross:N2} ₽\nВозвраты: {report.Refunds:N2} ₽\nКомиссии: {report.Fees:N2} ₽\nИтого: {report.Net:N2} ₽";
            default:
                var plan = Expression.Value(2, 3).Every((a, b) => a + b, (a, b) => a * b)
                    .Then((sum, product) => sum + product).Build();
                return $"(2 + 3) + (2 × 3) = {await plan.EvalAsync(executor, ct)}";
        }
    }

    private void Metrics(string a, string x, string b, string y, string c, string z)
    {
        (TitleA.Text, ValueA.Text) = (a, x);
        (TitleB.Text, ValueB.Text) = (b, y);
        (TitleC.Text, ValueC.Text) = (c, z);
    }
}

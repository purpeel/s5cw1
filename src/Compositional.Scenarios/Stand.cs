using Compositional.Scenarios.Museum;
using Compositional.Scenarios.Museum.Infrastructure;
using Npgsql;

namespace Compositional.Scenarios;

public sealed class Stand : IAsyncDisposable
{
    private readonly NpgsqlDataSource _museum;
    private readonly NpgsqlDataSource _booking;
    private readonly HttpClient _payments;
    private readonly HttpClient _loyalty;

    public MuseumStore Store { get; }
    public MuseumScenarios Scenarios { get; }

    public Stand() : this(StandConfig.Load()) { }

    public Stand(StandConfig config)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(config.HttpTimeoutSeconds);
        var timeout = TimeSpan.FromSeconds(config.HttpTimeoutSeconds);
        _museum = NpgsqlDataSource.Create(config.MuseumDb);
        _booking = NpgsqlDataSource.Create(config.BookingDb);
        _payments = new HttpClient { BaseAddress = new Uri(config.PaymentsUrl), Timeout = timeout };
        _loyalty = new HttpClient { BaseAddress = new Uri(config.LoyaltyUrl), Timeout = timeout };
        Store = new(_museum, _booking);
        Scenarios = new(Store, new Services(_payments, _loyalty));
    }

    public async ValueTask DisposeAsync()
    {
        _payments.Dispose();
        _loyalty.Dispose();
        await _museum.DisposeAsync();
        await _booking.DisposeAsync();
    }
}

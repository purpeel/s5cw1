using System.Text.Json;

namespace Compositional.Scenarios;

public sealed record StandConfig(
    string MuseumDb, string BookingDb, string PaymentsUrl, string LoyaltyUrl, int HttpTimeoutSeconds)
{
    public static StandConfig Load()
    {
        var path = Environment.GetEnvironmentVariable("STAND_CONFIG")
            ?? Path.Combine(AppContext.BaseDirectory, "stand.json");
        var config = JsonSerializer.Deserialize<StandConfig>(File.ReadAllText(path))
            ?? throw new InvalidDataException($"Пустая конфигурация: {path}");

        return config with
        {
            MuseumDb = Environment.GetEnvironmentVariable("MUSEUM_DB") ?? config.MuseumDb,
            BookingDb = Environment.GetEnvironmentVariable("BOOKING_DB") ?? config.BookingDb,
            PaymentsUrl = Environment.GetEnvironmentVariable("PAYMENTS_URL") ?? config.PaymentsUrl,
            LoyaltyUrl = Environment.GetEnvironmentVariable("LOYALTY_URL") ?? config.LoyaltyUrl
        };
    }
}

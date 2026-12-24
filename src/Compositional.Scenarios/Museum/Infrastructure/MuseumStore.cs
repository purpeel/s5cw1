using Npgsql;

namespace Compositional.Scenarios.Museum.Infrastructure;

public sealed class MuseumStore(NpgsqlDataSource museum, NpgsqlDataSource booking)
{
    public Task<Entry[]> Tickets(Period period, CancellationToken ct) => ReadEntries(museum, """
        SELECT id, price, true FROM tickets WHERE session_id IS NOT NULL AND session_id <> $1
        AND price > 0 AND purchased_at >= ($2 AT TIME ZONE 'UTC') AND purchased_at < ($3 AT TIME ZONE 'UTC')
        """, period, ct);

    public Task<Entry[]> Orders(Period period, CancellationToken ct) => ReadEntries(booking, """
        SELECT id, amount, status = 'paid' FROM orders WHERE session_id <> $1
        AND status <> 'pending' AND created_at >= $2 AND created_at < $3
        """, period, ct);

    private static async Task<Entry[]> ReadEntries(NpgsqlDataSource db, string sql, Period period, CancellationToken ct)
    {
        await using var cmd = db.CreateCommand(sql);
        cmd.Parameters.AddWithValue(Request.Sample.Session);
        cmd.Parameters.AddWithValue(period.From.UtcDateTime);
        cmd.Parameters.AddWithValue(period.To.UtcDateTime);
        await using var rows = await cmd.ExecuteReaderAsync(ct);
        List<Entry> entries = [];
        while (await rows.ReadAsync(ct))
            entries.Add(new(rows.GetGuid(0), rows.GetDecimal(1), rows.GetBoolean(2)));
        return entries.ToArray();
    }

    public async Task<Visit> ReadVisit(Request request, CancellationToken ct)
    {
        await using var cmd = museum.CreateCommand("""
            SELECT e.title, e.price, v.full_name
            FROM sessions s JOIN excursions e ON e.id = s.excursion_id
            JOIN visitors v ON v.id = $1 WHERE s.id = $2
            """);
        cmd.Parameters.AddWithValue(request.Visitor);
        cmd.Parameters.AddWithValue(request.Session);

        await using var row = await cmd.ExecuteReaderAsync(ct);

        if (!await row.ReadAsync(ct))
            throw new InvalidOperationException("Посетитель или сеанс не найден.");

        return new(request, row.GetString(0), row.GetDecimal(1), row.GetString(2));
    }

    public async Task<int> ReadQuota(Request request, CancellationToken ct)
    {
        await using var cmd = booking.CreateCommand(
            """SELECT remaining FROM quota WHERE session_id = $1""");
        cmd.Parameters.AddWithValue(request.Session);

        return (int?)await cmd.ExecuteScalarAsync(ct)
            ?? throw new InvalidOperationException("Квота не найдена.");
    }

    public async Task<Order> Reserve(Offer offer, CancellationToken ct)
    {
        await using var cmd = booking.CreateCommand("""
            WITH claimed AS (
                UPDATE quota SET remaining = remaining - 1
                WHERE session_id = $1 AND remaining > 0 RETURNING session_id
            )
            INSERT INTO orders (session_id, visitor_id, amount)
            SELECT session_id, $2, $3 FROM claimed RETURNING id
            """);
        cmd.Parameters.AddWithValue(offer.Visit.Request.Session);
        cmd.Parameters.AddWithValue(offer.Visit.Request.Visitor);
        cmd.Parameters.AddWithValue(offer.Amount);

        var id = (Guid?)await cmd.ExecuteScalarAsync(ct)
            ?? throw new InvalidOperationException("Нет свободных мест.");

        return new(id, offer);
    }

    public async Task<Receipt> Finish(Receipt receipt, CancellationToken ct)
    {
        await using var cmd = booking.CreateCommand("""
            WITH changed AS (
                UPDATE orders SET status = $2 WHERE id = $1 AND status = 'pending'
                RETURNING session_id, status
            ), released AS (
                UPDATE quota q SET remaining = remaining + 1 FROM changed c
                WHERE q.session_id = c.session_id AND c.status = 'declined'
            )
            SELECT count(*) FROM changed
            """);
        cmd.Parameters.AddWithValue(receipt.Order.Id);
        cmd.Parameters.AddWithValue(receipt.Status);

        if (await cmd.ExecuteScalarAsync(ct) is not 1L)
            throw new InvalidOperationException("Заказ не найден или уже обработан.");

        return receipt;
    }

    public async Task<bool> HasHistory(Period period, CancellationToken ct)
    {
        await using var cmd = booking.CreateCommand(
            "SELECT EXISTS(SELECT FROM orders WHERE session_id <> $1 AND created_at >= $2 AND created_at < $3)");
        cmd.Parameters.AddWithValue(Request.Sample.Session);
        cmd.Parameters.AddWithValue(period.From.UtcDateTime);
        cmd.Parameters.AddWithValue(period.To.UtcDateTime);
        return await cmd.ExecuteScalarAsync(ct) is true;
    }

    public async Task<decimal[]> TicketPrices(CancellationToken ct, int limit = int.MaxValue)
    {
        await using var cmd = museum.CreateCommand(
            "SELECT price FROM tickets WHERE price IS NOT NULL ORDER BY id LIMIT $1");
        cmd.Parameters.AddWithValue(limit);
        await using var reader = await cmd.ExecuteReaderAsync(ct);

        List<decimal> prices = [];
        while (await reader.ReadAsync(ct))
            prices.Add(reader.GetDecimal(0));
            
        return prices.ToArray();
    }
}

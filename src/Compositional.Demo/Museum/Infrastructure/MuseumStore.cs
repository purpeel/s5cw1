using Npgsql;

namespace Compositional.Demo.Museum.Infrastructure;

internal sealed class MuseumStore(NpgsqlDataSource museum, NpgsqlDataSource booking)
{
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

    public async Task<decimal[]> TicketPrices(CancellationToken ct)
    {
        await using var cmd = museum.CreateCommand(
            "SELECT price FROM tickets WHERE price IS NOT NULL ORDER BY id");
        await using var reader = await cmd.ExecuteReaderAsync(ct);

        List<decimal> prices = [];
        while (await reader.ReadAsync(ct))
            prices.Add(reader.GetDecimal(0));
            
        return prices.ToArray();
    }
}

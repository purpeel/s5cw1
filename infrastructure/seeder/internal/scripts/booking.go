package scripts

import (
	"context"
	"fmt"

	"github.com/jackc/pgx/v5"
)

// The live demo manages its own 80-seat online quota.
const demoSession = "00000000-0000-0000-0000-000000000004"

// Read sessions and tickets in a single snapshot. Even free tickets occupy seats.
// The fallback capacity matches loadSessions in schedule.go.
func seedBooking(ctx context.Context, s *Seeder) error {
	rows, err := s.db.Query(ctx, `
		SELECT s.id, COALESCE(s.seats, 1000), t.id, t.visitor_id,
		       t.price, t.purchased_at AT TIME ZONE 'UTC'
		FROM sessions s LEFT JOIN tickets t ON t.session_id = s.id
		WHERE s.id <> $1
		ORDER BY s.id, t.id`, demoSession)
	if err != nil {
		return err
	}
	defer rows.Close()

	return s.booking.Transaction(ctx, func(tx pgx.Tx) error {
		_, err := tx.Exec(ctx, `
			CREATE TEMP TABLE snapshot (
				session_id uuid, capacity integer, ticket_id uuid, visitor_id uuid,
				amount numeric(10,2), purchased_at timestamptz, retry boolean
			) ON COMMIT DROP`)
		if err != nil {
			return err
		}
		columns := []string{"session_id", "capacity", "ticket_id", "visitor_id", "amount", "purchased_at", "retry"}
		n, err := tx.CopyFrom(ctx, pgx.Identifier{"snapshot"}, columns, pgx.CopyFromFunc(func() ([]any, error) {
			if !rows.Next() {
				return nil, rows.Err()
			}
			values, err := rows.Values()
			return append(values, s.chance(0.1)), err
		}))
		if err != nil {
			return fmt.Errorf("copy museum snapshot: %w", err)
		}
		if n == 0 {
			return fmt.Errorf("no generated sessions; run the museum seeder first")
		}

		// Re-importing the snapshot must never restore seats sold by the live service.
		_, err = tx.Exec(ctx, `
			INSERT INTO quota (session_id, remaining)
			SELECT session_id, capacity - count(ticket_id)
			FROM snapshot GROUP BY session_id, capacity
			ON CONFLICT (session_id) DO UPDATE
			SET remaining = EXCLUDED.remaining WHERE quota.remaining > EXCLUDED.remaining`)
		if err != nil {
			return fmt.Errorf("quota: %w", err)
		}

		// Use the ticket ID as the paid order ID. Only new sales can get a
		// preceding failed attempt, so re-running with another seed is safe.
		var paid, declined int64
		err = tx.QueryRow(ctx, `
			WITH sales AS (
				INSERT INTO orders (id, visitor_id, session_id, amount, status, created_at)
				SELECT ticket_id, visitor_id, session_id, amount, 'paid', purchased_at
				FROM snapshot WHERE amount > 0
				ON CONFLICT (id) DO NOTHING
				RETURNING *
			), failures AS (
				INSERT INTO orders (visitor_id, session_id, amount, status, created_at)
				SELECT o.visitor_id, o.session_id, o.amount, 'declined', o.created_at - interval '1 minute'
				FROM sales o JOIN snapshot s ON s.ticket_id = o.id WHERE s.retry
				RETURNING id
			)
			SELECT (SELECT count(*) FROM sales), (SELECT count(*) FROM failures)`).Scan(&paid, &declined)
		if err != nil {
			return fmt.Errorf("orders: %w", err)
		}
		fmt.Printf("booking: %d paid, %d declined\n", paid, declined)
		return nil
	})
}

package scripts

import (
	"bytes"
	"context"
	"encoding/json"
	"fmt"
	"net/http"
	"time"
)

// Import historical orders through the provider, not through its private database.
func seedPayments(ctx context.Context, s *Seeder) error {
	rows, err := s.booking.Query(ctx, `
 		SELECT json_build_object(
			'order_id', id, 'amount', amount, 'approved', status='paid',
 			'charged_at', created_at, 'refunded_at', 
			CASE 
				WHEN status='paid' AND created_at < now()-interval '1 day'
								   AND get_byte(uuid_send(id), 15) < 13 
					THEN created_at + interval '1 day' 
			END)
		FROM orders 
		WHERE session_id <> $1 AND status IN ('paid', 'declined') 
		ORDER BY id`, demoSession)
	if err != nil {
		return err
	}
	defer rows.Close()
	client := http.Client{Timeout: 30 * time.Second}
	batch := make([]json.RawMessage, 0, 1000)
	total := 0
	flush := func() error {
		if len(batch) == 0 {
			return nil
		}
		body, err := json.Marshal(batch)
		if err != nil {
			return err
		}
		req, err := http.NewRequestWithContext(ctx, "POST", s.paymentsURL+"/seed", bytes.NewReader(body))
		if err != nil {
			return err
		}
		req.Header.Set("Content-Type", "application/json")
		resp, err := client.Do(req)
		if err != nil {
			return err
		}
		defer resp.Body.Close()
		if resp.StatusCode != 200 {
			return fmt.Errorf("payments import: %s", resp.Status)
		}
		var count int
		if err := json.NewDecoder(resp.Body).Decode(&count); err != nil {
			return err
		}
		total += count
		batch = batch[:0]
		return nil
	}
	for rows.Next() {
		var sale json.RawMessage
		if err := rows.Scan(&sale); err != nil {
			return err
		}
		batch = append(batch, sale)
		if len(batch) == cap(batch) {
			if err := flush(); err != nil {
				return err
			}
		}
	}
	if err := rows.Err(); err != nil {
		return err
	}
	if err := flush(); err != nil {
		return err
	}
	fmt.Printf("payments: %d new records\n", total)
	return nil
}

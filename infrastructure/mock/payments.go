package main

import (
	"encoding/json"
	"errors"
	"log"
	"net/http"
	"regexp"
	"time"

	"github.com/jackc/pgx/v5"
	"github.com/jackc/pgx/v5/pgxpool"
)

type provider struct{ db *pgxpool.Pool }

func fail(w http.ResponseWriter, err error) {
	log.Print(err)
	http.Error(w, "database error", 500)
}

var money = regexp.MustCompile(`^(0|[1-9][0-9]{0,7})(\.[0-9]{1,2})?$`)
var orderID = regexp.MustCompile(`(?i)^[a-f0-9]{8}-([a-f0-9]{4}-){3}[a-f0-9]{12}$`)

func (p provider) charge(w http.ResponseWriter, r *http.Request) {
	var in struct {
		OrderID string
		Amount  json.Number
		Decline bool
	}
	if json.NewDecoder(r.Body).Decode(&in) != nil || !orderID.MatchString(in.OrderID) || !money.MatchString(in.Amount.String()) {
		w.WriteHeader(400)
		return
	}
	if amount, _ := in.Amount.Float64(); amount <= 0 {
		w.WriteHeader(400)
		return
	}
	var approved bool
	err := p.db.QueryRow(r.Context(), `
 INSERT INTO payments(order_id,amount,approved,charged_at) VALUES ($1,$2::text::numeric,$3,now())
 ON CONFLICT(order_id) DO UPDATE SET order_id=excluded.order_id
 WHERE payments.amount=excluded.amount AND payments.approved=excluded.approved
 RETURNING approved`, in.OrderID, in.Amount.String(), !in.Decline).Scan(&approved)
	if errors.Is(err, pgx.ErrNoRows) {
		w.WriteHeader(409)
		return
	}
	if err != nil {
		fail(w, err)
		return
	}
	json.NewEncoder(w).Encode(approved)
}

// Test fixture import. Replaying a batch cannot duplicate charges or refunds.
func (p provider) seed(w http.ResponseWriter, r *http.Request) {
	var batch json.RawMessage
	if json.NewDecoder(http.MaxBytesReader(w, r.Body, 2<<20)).Decode(&batch) != nil {
		w.WriteHeader(400)
		return
	}
	tag, err := p.db.Exec(r.Context(), `
 INSERT INTO payments(order_id,amount,approved,charged_at,refunded_at,historical)
 SELECT order_id,amount,approved,charged_at,refunded_at,true
 FROM jsonb_to_recordset($1) AS x(order_id uuid,amount numeric,approved boolean,charged_at timestamptz,refunded_at timestamptz)
 ON CONFLICT DO NOTHING`, batch)
	if err != nil {
		fail(w, err)
		return
	}
	json.NewEncoder(w).Encode(tag.RowsAffected())
}

func (p provider) refund(w http.ResponseWriter, r *http.Request) {
	id := r.PathValue("id")
	if !orderID.MatchString(id) {
		w.WriteHeader(400)
		return
	}
	tag, err := p.db.Exec(r.Context(), `UPDATE payments SET refunded_at=coalesce(refunded_at,now()) WHERE order_id=$1 AND approved`, id)
	if err != nil {
		fail(w, err)
		return
	}
	if tag.RowsAffected() == 0 {
		w.WriteHeader(409)
		return
	}
	w.WriteHeader(204)
}

// History is filtered by charge time. Refunds belong to the original sale.
func (p provider) history(w http.ResponseWriter, r *http.Request) {
	q := r.URL.Query()
	from, e1 := time.Parse(time.RFC3339, q.Get("from"))
	to, e2 := time.Parse(time.RFC3339, q.Get("to"))
	if e1 != nil || e2 != nil || !from.Before(to) {
		w.WriteHeader(400)
		return
	}
	rows, err := p.db.Query(r.Context(), `
 SELECT json_build_object('id',order_id,'amount',amount,'approved',approved,'chargedAt',charged_at,'refundedAt',refunded_at)
 FROM payments WHERE charged_at >= $1 AND charged_at < $2 AND (NOT $3 OR historical)
 ORDER BY order_id`, from, to, q.Get("historical") == "true")
	if err != nil {
		fail(w, err)
		return
	}
	defer rows.Close()
	w.Write([]byte("["))
	first := true
	for rows.Next() {
		var item json.RawMessage
		if err := rows.Scan(&item); err != nil {
			log.Print(err)
			return
		}
		if !first {
			w.Write([]byte(","))
		}
		first = false
		if _, err := w.Write(item); err != nil {
			return
		}
	}
	if rows.Err() != nil {
		log.Print(rows.Err())
		return
	}
	w.Write([]byte("]"))
}

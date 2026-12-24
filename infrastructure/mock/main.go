package main

import (
	"context"
	"encoding/json"
	"github.com/jackc/pgx/v5/pgxpool"
	"log"
	"net/http"
	"os"
	"time"
)

func main() {
	delay, err := time.ParseDuration(os.Getenv("DELAY"))
	if err != nil || delay < 0 {
		log.Fatal("invalid DELAY")
	}
	mux := http.NewServeMux()
	var db *pgxpool.Pool
	mux.HandleFunc("GET /health", func(w http.ResponseWriter, r *http.Request) {
		if db != nil && db.Ping(r.Context()) != nil {
			w.WriteHeader(503)
			return
		}
		w.WriteHeader(200)
	})
	register := func(path string, handler http.HandlerFunc) {
		mux.HandleFunc(path, func(w http.ResponseWriter, r *http.Request) {
			select {
			case <-r.Context().Done():
				return
			case <-time.After(delay):
				w.Header().Set("Content-Type", "application/json")
				handler(w, r)
			}
		})
	}
	switch os.Getenv("ROLE") {
	case "loyalty":
		register("GET /discount/{visitor}", func(w http.ResponseWriter, r *http.Request) {
			json.NewEncoder(w).Encode(10) // percent
		})
	case "payments":
		register("GET /fee", func(w http.ResponseWriter, r *http.Request) {
			json.NewEncoder(w).Encode(20) // RUB
		})
		db, err = pgxpool.New(context.Background(), os.Getenv("PAYMENT_DB"))
		if err != nil {
			log.Fatal(err)
		}
		defer db.Close()
		p := provider{db}
		register("POST /charge", p.charge)
		register("POST /refund/{id}", p.refund)
		register("GET /payments", p.history)
		mux.HandleFunc("POST /seed", p.seed)
	default:
		log.Fatal("ROLE must be loyalty or payments")
	}
	addr := os.Getenv("ADDR")
	if addr == "" {
		addr = ":8080"
	}
	server := http.Server{Addr: addr, Handler: mux, ReadHeaderTimeout: 5 * time.Second}
	log.Fatal(server.ListenAndServe())
}

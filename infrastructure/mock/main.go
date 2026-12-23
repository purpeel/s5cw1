package main

import (
	"encoding/json"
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
	mux.HandleFunc("GET /health", func(w http.ResponseWriter, r *http.Request) { w.WriteHeader(200) })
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
		register("POST /charge", func(w http.ResponseWriter, r *http.Request) {
			var payment struct {
				OrderID string
				Amount  float64
				Decline bool
			}
			if json.NewDecoder(r.Body).Decode(&payment) != nil || payment.OrderID == "" || payment.Amount <= 0 {
				w.WriteHeader(http.StatusBadRequest)
				return
			}
			json.NewEncoder(w).Encode(!payment.Decline)
		})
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

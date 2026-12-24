package main

import (
	"context"
	"flag"
	"fmt"
	"os"
	"os/signal"
	"slices"
	"strings"
	"time"

	"museum/internal/adapter/postgres"
	"museum/internal/config"
	"museum/internal/scripts"
)

func main() {
	if err := run(); err != nil {
		fmt.Fprintln(os.Stderr, "error:", err)
		os.Exit(1)
	}
}

func run() error {
	var (
		configPath = flag.String("config", config.DefaultPath, "path to the YAML config")
		tickets    = flag.Int("tickets", 10000, "number of museum tickets to generate")
		seed       = flag.Uint64("seed", uint64(time.Now().UnixNano()), "random seed (same seed, same data)")
		truncate   = flag.Bool("truncate", false, "wipe all tables before seeding")
		only       = flag.String("only", "", "comma-separated scripts to run (default: all)")
		list       = flag.Bool("list", false, "print available scripts and exit")
	)
	flag.Parse()
	if *tickets < 1 || *tickets > 1000000 {
		return fmt.Errorf("-tickets must be between 1 and 1000000")
	}

	all := scripts.All()

	if *list {
		for _, sc := range all {
			fmt.Println(sc.Name)
		}
		return nil
	}

	var selected []string
	if *only != "" {
		selected = strings.Split(*only, ",")
		for _, name := range selected {
			if !slices.ContainsFunc(all, func(sc scripts.Script) bool { return sc.Name == name }) {
				return fmt.Errorf("unknown script %q (see -list)", name)
			}
		}
	}

	ctx, stop := signal.NotifyContext(context.Background(), os.Interrupt)
	defer stop()

	cfg, err := config.Load(*configPath)
	if err != nil {
		return err
	}

	db, err := postgres.New(ctx, cfg.Postgres)
	if err != nil {
		return err
	}
	defer db.Close()

	var booking *postgres.Adapter
	if *truncate && (cfg.Booking.DSN != "" || slices.Contains(selected, "booking")) {
		return fmt.Errorf("-truncate is only supported for standalone museum databases")
	}
	wantPayments := slices.Contains(selected, "payments") || (selected == nil && cfg.PaymentsURL != "")
	if wantPayments && (cfg.PaymentsURL == "" || cfg.Booking.DSN == "") {
		return fmt.Errorf("payments requires booking.dsn and payments_url")
	}
	if selected == nil || slices.Contains(selected, "booking") || wantPayments {
		if cfg.Booking.DSN != "" {
			booking, err = postgres.New(ctx, cfg.Booking)
			if err != nil {
				return fmt.Errorf("booking: %w", err)
			}
			defer booking.Close()
		} else if selected != nil {
			return fmt.Errorf("booking.dsn is required for -only booking")
		}
	}

	if *truncate {
		if err := db.Exec(ctx, "TRUNCATE "+strings.Join(scripts.Tables, ", ")+" CASCADE"); err != nil {
			return fmt.Errorf("truncate: %w", err)
		}
		fmt.Println("tables truncated")
	}

	fmt.Println("seed:", *seed)
	seeder := scripts.NewSeeder(db, booking, cfg.PaymentsURL, *tickets, *seed)

	for _, sc := range all {
		if sc.Name == "payments" && !wantPayments {
			continue
		}
		if sc.Name == "booking" && booking == nil {
			continue
		}
		if selected != nil && !slices.Contains(selected, sc.Name) {
			continue
		}

		started := time.Now()
		if err := sc.Run(ctx, seeder); err != nil {
			return fmt.Errorf("%s: %w", sc.Name, err)
		}
		fmt.Printf("%-24s done in %s\n", sc.Name, time.Since(started).Round(time.Millisecond))
	}

	return nil
}

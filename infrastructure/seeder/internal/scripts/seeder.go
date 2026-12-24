package scripts

import (
	"context"
	"fmt"
	"math/rand/v2"
	"time"

	"github.com/google/uuid"
	"github.com/jackc/pgx/v5/pgtype"

	"museum/internal/adapter/postgres"
)

type Seeder struct {
	paymentsURL string
	ticketCount int
	db          *postgres.Adapter
	booking     *postgres.Adapter
	rng         *rand.Rand
	now         time.Time
	decks       map[string]*deck
}

type Script struct {
	Name string
	Run  func(ctx context.Context, s *Seeder) error
}

func All() []Script {
	return []Script{
		{"employees", seedEmployees},
		{"halls", seedHalls},
		{"expositions", seedExpositions},
		{"exhibits", seedExhibits},
		{"excursions", seedExcursions},
		{"visitors", seedVisitors},
		{"excursion_expositions", seedExcursionExpositions},
		{"exposition_halls", seedExpositionHalls},
		{"sessions", seedSessions},
		{"tickets", seedTickets},
		{"exhibition_items", seedExhibitionItems},
		{"shifts", seedShifts},
		{"restorations", seedRestorations},
		{"booking", seedBooking},
		{"payments", seedPayments},
	}
}

var Tables = []string{
	"restoration_employees", "restorations", "exhibition_items", "exposition_halls", "excursion_expositions",
	"shifts", "tickets", "sessions", "excursions", "exhibits", "expositions", "halls", "employees", "visitors",
}

func NewSeeder(db, booking *postgres.Adapter, paymentsURL string, ticketCount int, seed uint64) *Seeder {
	rng := rand.New(rand.NewPCG(seed, seed^0x9e3779b97f4a7c15))

	decks := make(map[string]*deck, len(pools))
	for key, items := range pools {
		decks[key] = &deck{items: append([]string(nil), items...), rng: rng}
	}

	return &Seeder{db: db, paymentsURL: paymentsURL, ticketCount: ticketCount, booking: booking, rng: rng, now: time.Now().UTC().Truncate(time.Second), decks: decks}
}

type deck struct {
	items []string
	pos   int
	rng   *rand.Rand
}

func (d *deck) next() string {
	if d.pos == 0 {
		d.rng.Shuffle(len(d.items), func(i, j int) { d.items[i], d.items[j] = d.items[j], d.items[i] })
	}
	item := d.items[d.pos]
	d.pos = (d.pos + 1) % len(d.items)

	return item
}

func (s *Seeder) pick(pool string) string {
	return s.decks[pool].next()
}

func (s *Seeder) intn(from, to int) int {
	return from + s.rng.IntN(to-from+1)
}

func (s *Seeder) chance(p float64) bool {
	return s.rng.Float64() < p
}

func (s *Seeder) maybe(p float64, v any) any {
	if s.chance(p) {
		return v
	}

	return nil
}

func (s *Seeder) timeBetween(from, to time.Time) time.Time {
	span := to.Sub(from)
	if span <= 0 {
		return from
	}

	return from.Add(time.Duration(s.rng.Int64N(int64(span) + 1))).Truncate(time.Second)
}

func (s *Seeder) days(n int) time.Duration {
	return time.Duration(n) * 24 * time.Hour
}

func (s *Seeder) price(from, to, step int) float64 {
	return float64(s.intn(from/step, to/step) * step)
}

func (s *Seeder) newID() uuid.UUID {
	id, err := uuid.NewV7()
	if err != nil {
		panic(err)
	}

	return id
}

func (s *Seeder) newIDs(n int) []uuid.UUID {
	ids := make([]uuid.UUID, n)
	for i := range ids {
		ids[i] = s.newID()
	}

	return ids
}

func (s *Seeder) randomID(ids []uuid.UUID) uuid.UUID {
	return ids[s.rng.IntN(len(ids))]
}

func (s *Seeder) distinctIDs(ids []uuid.UUID, n int) []uuid.UUID {
	perm := s.rng.Perm(len(ids))
	n = min(n, len(ids))

	out := make([]uuid.UUID, n)
	for i := range out {
		out[i] = ids[perm[i]]
	}

	return out
}

func (s *Seeder) loadIDs(ctx context.Context, sql string, args ...any) ([]uuid.UUID, error) {
	rows, err := s.db.Query(ctx, sql, args...)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var ids []uuid.UUID
	for rows.Next() {
		var id uuid.UUID
		if err := rows.Scan(&id); err != nil {
			return nil, err
		}
		ids = append(ids, id)
	}

	return ids, rows.Err()
}

func (s *Seeder) requireIDs(ctx context.Context, what, sql string, args ...any) ([]uuid.UUID, error) {
	ids, err := s.loadIDs(ctx, sql, args...)
	if err != nil {
		return nil, fmt.Errorf("load %s: %w", what, err)
	}
	if len(ids) == 0 {
		return nil, fmt.Errorf("no %s in the database, run the corresponding script first", what)
	}

	return ids, nil
}

func clockTime(hour, minute int) pgtype.Time {
	return pgtype.Time{Microseconds: (int64(hour)*60 + int64(minute)) * 60 * 1_000_000, Valid: true}
}

func translit(word string) string {
	table := map[rune]string{
		'а': "a", 'б': "b", 'в': "v", 'г': "g", 'д': "d", 'е': "e", 'ё': "e", 'ж': "zh", 'з': "z", 'и': "i",
		'й': "y", 'к': "k", 'л': "l", 'м': "m", 'н': "n", 'о': "o", 'п': "p", 'р': "r", 'с': "s", 'т': "t",
		'у': "u", 'ф': "f", 'х': "h", 'ц': "c", 'ч': "ch", 'ш': "sh", 'щ': "sch", 'ъ': "", 'ы': "y", 'ь': "",
		'э': "e", 'ю': "yu", 'я': "ya",
	}

	out := make([]byte, 0, len(word))
	for _, r := range word {
		if r >= 'А' && r <= 'Я' || r == 'Ё' {
			r += 'а' - 'А'
		}
		out = append(out, table[r]...)
	}

	return string(out)
}

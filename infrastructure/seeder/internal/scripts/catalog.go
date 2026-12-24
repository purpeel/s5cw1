package scripts

import (
	"context"
	"fmt"
	"math"
	"time"
)

func seedHalls(ctx context.Context, s *Seeder) error {
	rows := make([][]any, 0, countHalls)
	perFloor := (countHalls + 2) / 3

	for i := range countHalls {
		floor := i/perFloor + 1
		createdAt := s.now.Add(-s.days(365 * 5))
		area := math.Round(float64(s.intn(400, 4000))) / 10

		rows = append(rows, []any{
			s.newID(), createdAt, createdAt,
			fmt.Sprintf("%d%02d", floor, i%perFloor+1),
			s.maybe(0.95, floor), s.maybe(0.9, area),
		})
	}

	return s.db.Insert(ctx, "halls",
		[]string{"id", "created_at", "updated_at", "hall_number", "floor", "area"}, rows)
}

func seedExpositions(ctx context.Context, s *Seeder) error {
	count := len(pools["exposition_title"])
	rows := make([][]any, 0, count)

	for range count {
		opensAt := s.timeBetween(s.now.Add(-s.days(1000)), s.now.Add(s.days(60)))

		var closesAt any
		if s.chance(0.5) {
			closesAt = opensAt.Add(s.days(s.intn(90, 720)))
		}

		rows = append(rows, []any{
			s.newID(), opensAt, opensAt, s.pick("exposition_title"), opensAt, closesAt,
		})
	}

	return s.db.Insert(ctx, "expositions",
		[]string{"id", "created_at", "updated_at", "title", "opens_at", "closes_at"}, rows)
}

func seedExhibits(ctx context.Context, s *Seeder) error {
	rows := make([][]any, 0, countExhibits)
	invNumbers := s.rng.Perm(countExhibits)

	for i := range countExhibits {
		createdAt := s.timeBetween(s.now.Add(-s.days(1500)), s.now)

		rows = append(rows, []any{
			s.newID(), createdAt, createdAt,
			fmt.Sprintf("КП-%06d", invNumbers[i]+1),
			s.pick("exhibit_adjective") + " " + s.pick("exhibit_noun"),
			s.maybe(0.85, s.pick("exhibit_author")),
			s.maybe(0.90, s.intn(1400, 1990)),
			s.maybe(0.95, s.pick("exhibit_material")),
		})
	}

	return s.db.Insert(ctx, "exhibits",
		[]string{"id", "created_at", "updated_at", "inv_number", "title", "author", "creation_year", "material"}, rows)
}

func seedExcursions(ctx context.Context, s *Seeder) error {
	count := len(pools["excursion_title"])
	rows := make([][]any, 0, count)

	for range count {
		createdAt := s.timeBetween(s.now.Add(-s.days(800)), s.now.Add(-s.days(100)))

		rows = append(rows, []any{
			s.newID(), createdAt, createdAt, s.pick("excursion_title"),
			s.maybe(0.95, s.intn(2, 12)*15),
			s.maybe(0.95, s.price(300, 2500, 50)),
		})
	}

	return s.db.Insert(ctx, "excursions",
		[]string{"id", "created_at", "updated_at", "title", "duration_min", "price"}, rows)
}

func seedExcursionExpositions(ctx context.Context, s *Seeder) error {
	excursions, err := s.requireIDs(ctx, "excursions", "SELECT id FROM excursions")
	if err != nil {
		return err
	}
	expositions, err := s.requireIDs(ctx, "expositions", "SELECT id FROM expositions")
	if err != nil {
		return err
	}

	var rows [][]any
	for _, excursionID := range excursions {
		for _, expositionID := range s.distinctIDs(expositions, s.intn(2, 4)) {
			createdAt := s.timeBetween(s.now.Add(-s.days(100)), s.now)
			rows = append(rows, []any{s.newID(), createdAt, createdAt, excursionID, expositionID})
		}
	}

	return s.db.Insert(ctx, "excursion_expositions",
		[]string{"id", "created_at", "updated_at", "excursion_id", "exposition_id"}, rows)
}

func seedExpositionHalls(ctx context.Context, s *Seeder) error {
	expositions, err := s.requireIDs(ctx, "expositions", "SELECT id FROM expositions")
	if err != nil {
		return err
	}
	halls, err := s.requireIDs(ctx, "halls", "SELECT id FROM halls")
	if err != nil {
		return err
	}

	var rows [][]any
	for _, expositionID := range expositions {
		for _, hallID := range s.distinctIDs(halls, s.intn(1, 3)) {
			createdAt := s.timeBetween(s.now.Add(-s.days(300)), s.now)
			rows = append(rows, []any{s.newID(), createdAt, createdAt, expositionID, hallID})
		}
	}

	return s.db.Insert(ctx, "exposition_halls",
		[]string{"id", "created_at", "updated_at", "exposition_id", "hall_id"}, rows)
}

func seedExhibitionItems(ctx context.Context, s *Seeder) error {
	exhibits, err := s.requireIDs(ctx, "exhibits", "SELECT id FROM exhibits")
	if err != nil {
		return err
	}
	expositions, err := s.requireIDs(ctx, "expositions", "SELECT id FROM expositions")
	if err != nil {
		return err
	}

	showcase := func() any {
		return s.maybe(0.8, fmt.Sprintf("Витрина %d", s.intn(1, 40)))
	}

	cols := []string{"id", "created_at", "updated_at", "exhibit_id", "exposition_id", "starts_at", "ends_at", "showcase"}
	var rows [][]any

	for _, exhibitID := range exhibits {
		startsAt := s.timeBetween(s.now.Add(-s.days(1000)), s.now.Add(-s.days(30)))

		// Current display: either still on show or already taken down.
		var endsAt any
		if s.chance(0.3) {
			endsAt = startsAt.Add(s.days(s.intn(30, 400))).Truncate(time.Second)
		}
		rows = append(rows, []any{s.newID(), startsAt, startsAt, exhibitID, s.randomID(expositions), startsAt, endsAt, showcase()})

		// Some exhibits were shown earlier somewhere else.
		if s.chance(0.2) {
			prevEnds := startsAt.Add(-s.days(s.intn(1, 60)))
			prevStarts := prevEnds.Add(-s.days(s.intn(30, 365)))
			rows = append(rows, []any{s.newID(), prevStarts, prevStarts, exhibitID, s.randomID(expositions), prevStarts, prevEnds, showcase()})
		}
	}

	return s.db.Insert(ctx, "exhibition_items", cols, rows)
}

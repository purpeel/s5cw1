package scripts

import (
	"context"
	"time"
)

func seedRestorations(ctx context.Context, s *Seeder) error {
	exhibits, err := s.requireIDs(ctx, "exhibits", "SELECT id FROM exhibits")
	if err != nil {
		return err
	}
	restorers, err := s.requireIDs(ctx, "restorers", "SELECT id FROM employees WHERE position = $1", positionRestorer)
	if err != nil {
		return err
	}

	var restorations, links [][]any

	for range countRestorations {
		restorationID := s.newID()
		startsAt := s.timeBetween(s.now.Add(-s.days(730)), s.now.Add(-s.days(1)))

		// Finished works get an end date; the recent ones are still in progress.
		var endsAt any
		if end := startsAt.Add(s.days(s.intn(3, 180))); end.Before(s.now) {
			endsAt = end.Truncate(time.Second)
		}

		restorations = append(restorations, []any{
			restorationID, startsAt, startsAt,
			s.maybe(0.9, s.pick("restoration_work")),
			startsAt, endsAt, s.randomID(exhibits),
		})

		for _, employeeID := range s.distinctIDs(restorers, s.intn(1, 3)) {
			links = append(links, []any{s.newID(), startsAt, startsAt, restorationID, employeeID})
		}
	}

	if err := s.db.Insert(ctx, "restorations",
		[]string{"id", "created_at", "updated_at", "work_description", "starts_at", "ends_at", "exhibit_id"}, restorations); err != nil {
		return err
	}

	return s.db.Insert(ctx, "restoration_employees",
		[]string{"id", "created_at", "updated_at", "restoration_id", "employee_id"}, links)
}

package scripts

import (
	"context"
	"fmt"
	"time"

	"github.com/google/uuid"
)

func seedSessions(ctx context.Context, s *Seeder) error {
	excursions, err := s.requireIDs(ctx, "excursions", "SELECT id FROM excursions")
	if err != nil {
		return err
	}
	guides, err := s.requireIDs(ctx, "guides", "SELECT id FROM employees WHERE position = $1", positionGuide)
	if err != nil {
		return err
	}

	countSessions := max(1, (s.ticketCount*6+99)/100)
	rows := make([][]any, 0, countSessions)
	for range countSessions {
		startsAt := s.timeBetween(s.now.Add(-s.days(60)), s.now.Add(s.days(30)))
		startsAt = time.Date(startsAt.Year(), startsAt.Month(), startsAt.Day(), s.intn(10, 17), 0, 0, 0, time.UTC)
		createdAt := startsAt.Add(-s.days(s.intn(7, 30)))

		rows = append(rows, []any{
			s.newID(), createdAt, createdAt, startsAt,
			s.maybe(0.95, s.intn(15, 40)),
			s.randomID(excursions), s.randomID(guides),
		})
	}

	return s.db.Insert(ctx, "sessions",
		[]string{"id", "created_at", "updated_at", "starts_at", "seats", "excursion_id", "employee_id"}, rows)
}

type sessionInfo struct {
	id       uuid.UUID
	startsAt time.Time
	price    float64
	left     int // seats still free
}

func (s *Seeder) loadSessions(ctx context.Context) ([]*sessionInfo, error) {
	rows, err := s.db.Query(ctx, `
		SELECT s.id, s.starts_at, COALESCE(e.price, 0)::float8, COALESCE(s.seats, 1000)
		FROM sessions s JOIN excursions e ON e.id = s.excursion_id
		WHERE s.id <> $1`, demoSession)
	if err != nil {
		return nil, fmt.Errorf("load sessions: %w", err)
	}
	defer rows.Close()

	var sessions []*sessionInfo
	for rows.Next() {
		var si sessionInfo
		if err := rows.Scan(&si.id, &si.startsAt, &si.price, &si.left); err != nil {
			return nil, err
		}
		sessions = append(sessions, &si)
	}
	if err := rows.Err(); err != nil {
		return nil, err
	}
	if len(sessions) == 0 {
		return nil, fmt.Errorf("no sessions in the database, run the sessions script first")
	}

	return sessions, nil
}

// ticketTypes with weights and price multipliers.
var ticketTypes = []struct {
	name       string
	weight     int
	multiplier float64
}{
	{"full", 50, 1},
	{"reduced", 25, 0.5},
	{"child", 15, 0.3},
	{"free", 10, 0},
}

func (s *Seeder) randomTicketType() (name string, multiplier float64) {
	roll := s.intn(1, 100)
	for _, t := range ticketTypes {
		if roll -= t.weight; roll <= 0 {
			return t.name, t.multiplier
		}
	}

	return ticketTypes[0].name, ticketTypes[0].multiplier
}

func seedTickets(ctx context.Context, s *Seeder) error {
	visitors, err := s.requireIDs(ctx, "visitors", "SELECT id FROM visitors")
	if err != nil {
		return err
	}
	sessions, err := s.loadSessions(ctx)
	if err != nil {
		return err
	}

	numbers := s.rng.Perm(s.ticketCount)
	rows := make([][]any, 0, s.ticketCount)

	for i := range s.ticketCount {
		var (
			sessionID any
			purchased time.Time
			basePrice = baseEntryPrice
		)

		if si := s.maybeSeat(sessions); si != nil {
			sessionID, basePrice = si.id, si.price

			from, to := si.startsAt.Add(-s.days(14)), si.startsAt
			if to.After(s.now) {
				from, to = s.now.Add(-s.days(14)), s.now
			}
			purchased = s.timeBetween(from, to)
		} else {
			purchased = s.timeBetween(s.now.Add(-s.days(90)), s.now)
		}

		ticketType, multiplier := s.randomTicketType()

		rows = append(rows, []any{
			s.newID(), purchased, purchased,
			fmt.Sprintf("TK-%010d", numbers[i]+1),
			purchased,
			s.maybe(0.98, basePrice*multiplier),
			s.maybe(0.98, ticketType),
			s.randomID(visitors), sessionID,
		})
	}

	return s.db.Insert(ctx, "tickets",
		[]string{"id", "created_at", "updated_at", "ticket_number", "purchased_at", "price", "ticket_type", "visitor_id", "session_id"}, rows)
}

// maybeSeat reserves a seat for a ticket that is bound to a session, or returns
// nil for a ticket without one.
func (s *Seeder) maybeSeat(sessions []*sessionInfo) *sessionInfo {
	if !s.chance(ticketWithSessionChance) {
		return nil
	}

	return s.takeSeat(sessions)
}

// takeSeat reserves a seat in a random session that still has free places.
func (s *Seeder) takeSeat(sessions []*sessionInfo) *sessionInfo {
	for range 10 {
		if si := sessions[s.rng.IntN(len(sessions))]; si.left > 0 {
			si.left--
			return si
		}
	}

	return nil
}

func seedShifts(ctx context.Context, s *Seeder) error {
	attendants, err := s.requireIDs(ctx, "attendants", "SELECT id FROM employees WHERE position = $1", positionAttendant)
	if err != nil {
		return err
	}
	halls, err := s.requireIDs(ctx, "halls", "SELECT id FROM halls")
	if err != nil {
		return err
	}

	today := s.now.Truncate(24 * time.Hour)
	var rows [][]any

	for _, employeeID := range attendants {
		for offset := -45; offset <= 14; offset++ {
			if !s.chance(0.55) {
				continue
			}

			day := today.Add(s.days(offset))
			startHour := 8 + 6*s.intn(0, 1)
			endHour := startHour + s.intn(6, 8)

			rows = append(rows, []any{
				s.newID(), day.Add(-s.days(7)), day.Add(-s.days(7)),
				day, clockTime(startHour, 0), clockTime(endHour, 0),
				employeeID, s.randomID(halls),
			})
		}
	}

	return s.db.Insert(ctx, "shifts",
		[]string{"id", "created_at", "updated_at", "shift_date", "start_time", "end_time", "employee_id", "hall_id"}, rows)
}

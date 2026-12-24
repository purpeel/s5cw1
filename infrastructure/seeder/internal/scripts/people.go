package scripts

import (
	"context"
	"fmt"
	"strings"
	"time"
)

// person is a generated Russian full name split into parts.
type person struct {
	first, last, patronymic string
}

func (p person) fullName() string {
	return p.last + " " + p.first + " " + p.patronymic
}

func (s *Seeder) newPerson() person {
	if s.chance(0.5) {
		return person{s.pick("male_first"), s.pick("male_last"), s.pick("male_patronymic")}
	}

	return person{s.pick("female_first"), s.pick("female_last"), s.pick("female_patronymic")}
}

func (s *Seeder) phone() string {
	return fmt.Sprintf("+7%03d%07d", s.intn(900, 999), s.intn(0, 9_999_999))
}

func seedVisitors(ctx context.Context, s *Seeder) error {
	rows := make([][]any, 0, countVisitors)

	for i := range countVisitors {
		p := s.newPerson()
		email := fmt.Sprintf("%s.%s%d@%s", translit(p.last), translit(string([]rune(p.first)[:1])), i, s.pick("email_domain"))
		createdAt := s.timeBetween(s.now.Add(-s.days(730)), s.now)

		rows = append(rows, []any{
			s.newID(), createdAt, createdAt,
			s.maybe(0.95, p.fullName()),
			s.maybe(0.80, s.phone()),
			s.maybe(0.70, strings.ToLower(email)),
		})
	}

	return s.db.Insert(ctx, "visitors",
		[]string{"id", "created_at", "updated_at", "full_name", "phone", "email"}, rows)
}

func seedEmployees(ctx context.Context, s *Seeder) error {
	staff := []struct {
		position string
		count    int
	}{
		{positionGuide, countGuides},
		{positionRestorer, countRestorers},
		{positionAttendant, countAttendants},
		{positionCashier, countCashiers},
		{positionAdmin, countAdmins},
	}

	var rows [][]any
	seq := 0
	for _, group := range staff {
		for range group.count {
			seq++
			p := s.newPerson()
			hiredAt := s.timeBetween(s.now.Add(-s.days(365*12)), s.now.Add(-s.days(30))).Truncate(24 * time.Hour)

			rows = append(rows, []any{
				s.newID(), hiredAt, hiredAt,
				fmt.Sprintf("ТД-%d-%04d", hiredAt.Year(), seq),
				p.fullName(), group.position, s.maybe(0.9, s.phone()), hiredAt,
			})
		}
	}

	return s.db.Insert(ctx, "employees",
		[]string{"id", "created_at", "updated_at", "contract_number", "full_name", "position", "phone", "hired_at"}, rows)
}

INSERT INTO visitors (id, full_name, email)
VALUES ('00000000-0000-0000-0000-000000000001', 'Ирина Орлова', 'irina@example.org');
INSERT INTO employees (id, contract_number, full_name, position)
VALUES ('00000000-0000-0000-0000-000000000002', 'M-42', 'Иван Волков', 'Экскурсовод');
INSERT INTO excursions (id, title, duration_min, price)
VALUES ('00000000-0000-0000-0000-000000000003', 'История фотографии', 60, 800);
INSERT INTO sessions (id, starts_at, seats, excursion_id, employee_id)
VALUES ('00000000-0000-0000-0000-000000000004', now() + interval '30 days', 100,
        '00000000-0000-0000-0000-000000000003', '00000000-0000-0000-0000-000000000002');

INSERT INTO tickets (ticket_number, visitor_id, price, ticket_type, purchased_at)
SELECT 'T-' || i, '00000000-0000-0000-0000-000000000001',
       100 + (i * 37 % 900), 'full', now() - (1 + i % 365) * interval '1 day'
FROM generate_series(1, 100000) AS i;

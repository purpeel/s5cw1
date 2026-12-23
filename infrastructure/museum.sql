CREATE TABLE visitors (
    id uuid PRIMARY KEY DEFAULT uuidv7(),
    full_name varchar(100) NOT NULL,
    email varchar(100)
);

CREATE TABLE employees (
    id uuid PRIMARY KEY DEFAULT uuidv7(),
    contract_number varchar(50) NOT NULL UNIQUE,
    full_name varchar(100) NOT NULL,
    position varchar(100) NOT NULL
);

CREATE TABLE excursions (
    id uuid PRIMARY KEY DEFAULT uuidv7(),
    title text NOT NULL,
    duration_min int,
    price numeric(10,2) NOT NULL
);

CREATE TABLE sessions (
    id uuid PRIMARY KEY DEFAULT uuidv7(),
    starts_at timestamp NOT NULL,
    seats int,
    excursion_id uuid NOT NULL REFERENCES excursions,
    employee_id uuid NOT NULL REFERENCES employees
);

CREATE TYPE ticket_type_enum AS ENUM ('full', 'reduced', 'child', 'free');

CREATE TABLE tickets (
    id uuid PRIMARY KEY DEFAULT uuidv7(),
    ticket_number varchar(20) NOT NULL UNIQUE,
    visitor_id uuid NOT NULL REFERENCES visitors,
    session_id uuid REFERENCES sessions,
    price numeric(10,2),
    ticket_type ticket_type_enum,
    purchased_at timestamp NOT NULL DEFAULT now()
);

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

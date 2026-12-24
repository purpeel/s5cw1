-- Museum database: initial schema (PostgreSQL 18, uuidv7() is built in)

-- Types
CREATE TYPE ticket_type_enum AS ENUM ('full', 'reduced', 'child', 'free');

COMMENT ON TYPE ticket_type_enum IS 'Ticket category: full price, reduced price, child or free';


-- visitors
CREATE TABLE visitors (
    id         uuid         PRIMARY KEY DEFAULT uuidv7(),
    created_at timestamp    NOT NULL DEFAULT now(),
    updated_at timestamp    NOT NULL DEFAULT now(),

    full_name  varchar(100) NULL,
    phone      varchar(20)  NULL,
    email      varchar(100) NULL,

    CONSTRAINT chk_phone_regex CHECK (phone ~ '^(\+7|8)[0-9]{10}$'),
    CONSTRAINT chk_email_regex CHECK (email ~ '^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$')
);

COMMENT ON TABLE visitors IS 'Visitors general information';

COMMENT ON COLUMN visitors.id IS 'Visitor identifier (UUIDv7)';
COMMENT ON COLUMN visitors.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN visitors.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN visitors.full_name IS 'Provided full name';
COMMENT ON COLUMN visitors.phone IS 'Provided contact phone';
COMMENT ON COLUMN visitors.email IS 'Provided contact email';


-- employees
CREATE TABLE employees (
    id              uuid         PRIMARY KEY DEFAULT uuidv7(),
    created_at      timestamp    NOT NULL DEFAULT now(),
    updated_at      timestamp    NOT NULL DEFAULT now(),

    contract_number varchar(50)  NOT NULL,
    full_name       varchar(100) NOT NULL,
    position        varchar(100) NOT NULL,
    phone           varchar(20)  NULL,
    hired_at        timestamp    NULL
);

COMMENT ON TABLE employees IS 'Museum employees';

COMMENT ON COLUMN employees.id IS 'Employee identifier (UUIDv7)';
COMMENT ON COLUMN employees.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN employees.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN employees.contract_number IS 'Employment contract number';
COMMENT ON COLUMN employees.full_name IS 'Employee full name';
COMMENT ON COLUMN employees.position IS 'Job position';
COMMENT ON COLUMN employees.phone IS 'Employee contact phone';
COMMENT ON COLUMN employees.hired_at IS 'Timestamp when the employee was hired';

ALTER TABLE employees
    ADD CONSTRAINT employees_contract_number_key
    UNIQUE (contract_number);


-- halls
CREATE TABLE halls (
    id          uuid         PRIMARY KEY DEFAULT uuidv7(),
    created_at  timestamp    NOT NULL DEFAULT now(),
    updated_at  timestamp    NOT NULL DEFAULT now(),

    hall_number varchar(20)  NOT NULL,
    floor       integer      NULL,
    area        numeric(8,2) NULL
);

COMMENT ON TABLE halls IS 'Museum halls';

COMMENT ON COLUMN halls.id IS 'Hall identifier (UUIDv7)';
COMMENT ON COLUMN halls.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN halls.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN halls.hall_number IS 'Hall number or designation';
COMMENT ON COLUMN halls.floor IS 'Floor on which the hall is located';
COMMENT ON COLUMN halls.area IS 'Hall area in square meters';

ALTER TABLE halls
    ADD CONSTRAINT halls_hall_number_key
    UNIQUE (hall_number);


-- expositions
CREATE TABLE expositions (
    id         uuid      PRIMARY KEY DEFAULT uuidv7(),
    created_at timestamp NOT NULL DEFAULT now(),
    updated_at timestamp NOT NULL DEFAULT now(),

    title      text      NOT NULL,
    opens_at   timestamp NULL,
    closes_at  timestamp NULL
);

COMMENT ON TABLE expositions IS 'Expositions held in the museum';

COMMENT ON COLUMN expositions.id IS 'Exposition identifier (UUIDv7)';
COMMENT ON COLUMN expositions.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN expositions.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN expositions.title IS 'Exposition title';
COMMENT ON COLUMN expositions.opens_at IS 'Timestamp when the exposition opens';
COMMENT ON COLUMN expositions.closes_at IS 'Timestamp when the exposition closes';


-- exhibits
CREATE TABLE exhibits (
    id            uuid        PRIMARY KEY DEFAULT uuidv7(),
    created_at    timestamp   NOT NULL DEFAULT now(),
    updated_at    timestamp   NOT NULL DEFAULT now(),

    inv_number    varchar(50) NOT NULL,
    title         text        NOT NULL,
    author        text        NULL,
    creation_year integer     NULL,
    material      text        NULL
);

COMMENT ON TABLE exhibits IS 'Museum exhibits (items of the collection)';

COMMENT ON COLUMN exhibits.id IS 'Exhibit identifier (UUIDv7)';
COMMENT ON COLUMN exhibits.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN exhibits.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN exhibits.inv_number IS 'Inventory number';
COMMENT ON COLUMN exhibits.title IS 'Exhibit title';
COMMENT ON COLUMN exhibits.author IS 'Exhibit author';
COMMENT ON COLUMN exhibits.creation_year IS 'Year the exhibit was created';
COMMENT ON COLUMN exhibits.material IS 'Material the exhibit is made of';

ALTER TABLE exhibits
    ADD CONSTRAINT exhibits_inv_number_key
    UNIQUE (inv_number);

CREATE INDEX exhibits_creation_year_idx ON exhibits (creation_year);


-- excursions
CREATE TABLE excursions (
    id           uuid          PRIMARY KEY DEFAULT uuidv7(),
    created_at   timestamp     NOT NULL DEFAULT now(),
    updated_at   timestamp     NOT NULL DEFAULT now(),

    title        text          NOT NULL,
    duration_min integer       NULL,
    price        numeric(10,2) NULL
);

COMMENT ON TABLE excursions IS 'Excursions offered by the museum';

COMMENT ON COLUMN excursions.id IS 'Excursion identifier (UUIDv7)';
COMMENT ON COLUMN excursions.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN excursions.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN excursions.title IS 'Excursion title';
COMMENT ON COLUMN excursions.duration_min IS 'Excursion duration in minutes';
COMMENT ON COLUMN excursions.price IS 'Excursion base price';


-- sessions
CREATE TABLE sessions (
    id           uuid      PRIMARY KEY DEFAULT uuidv7(),
    created_at   timestamp NOT NULL DEFAULT now(),
    updated_at   timestamp NOT NULL DEFAULT now(),

    starts_at    timestamp NOT NULL,
    seats        integer   NULL,

    excursion_id uuid      NOT NULL REFERENCES excursions(id),
    employee_id  uuid      NOT NULL REFERENCES employees(id)
);

COMMENT ON TABLE sessions IS 'Scheduled excursion sessions led by an employee';

COMMENT ON COLUMN sessions.id IS 'Session identifier (UUIDv7)';
COMMENT ON COLUMN sessions.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN sessions.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN sessions.starts_at IS 'Timestamp when the session starts';
COMMENT ON COLUMN sessions.seats IS 'Number of available seats';
COMMENT ON COLUMN sessions.excursion_id IS 'Excursion held during the session';
COMMENT ON COLUMN sessions.employee_id IS 'Employee (guide) leading the session';

CREATE INDEX sessions_excursion_id_idx ON sessions (excursion_id);
CREATE INDEX sessions_employee_id_idx ON sessions (employee_id);


-- tickets
CREATE TABLE tickets (
    id            uuid             PRIMARY KEY DEFAULT uuidv7(),
    created_at    timestamp        NOT NULL DEFAULT now(),
    updated_at    timestamp        NOT NULL DEFAULT now(),

    ticket_number varchar(20)      NOT NULL,
    purchased_at  timestamp        NOT NULL DEFAULT now(),
    price         numeric(10,2)    NULL,
    ticket_type   ticket_type_enum NULL,

    visitor_id    uuid             NOT NULL REFERENCES visitors(id),
    session_id    uuid             NULL REFERENCES sessions(id)
);

COMMENT ON TABLE tickets IS 'Tickets purchased by visitors';

COMMENT ON COLUMN tickets.id IS 'Ticket identifier (UUIDv7)';
COMMENT ON COLUMN tickets.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN tickets.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN tickets.ticket_number IS 'Printed ticket number';
COMMENT ON COLUMN tickets.purchased_at IS 'Timestamp when the ticket was purchased';
COMMENT ON COLUMN tickets.price IS 'Price paid for the ticket';
COMMENT ON COLUMN tickets.ticket_type IS 'Ticket category';
COMMENT ON COLUMN tickets.visitor_id IS 'Visitor who owns the ticket';
COMMENT ON COLUMN tickets.session_id IS 'Excursion session the ticket is for (NULL for a plain museum entry)';

ALTER TABLE tickets
    ADD CONSTRAINT tickets_ticket_number_key
    UNIQUE (ticket_number);

CREATE INDEX tickets_visitor_id_idx ON tickets (visitor_id);
CREATE INDEX tickets_session_id_idx ON tickets (session_id);


-- excursion_expositions (excursion passes through exposition)
CREATE TABLE excursion_expositions (
    id            uuid      PRIMARY KEY DEFAULT uuidv7(),
    created_at    timestamp NOT NULL DEFAULT now(),
    updated_at    timestamp NOT NULL DEFAULT now(),

    excursion_id  uuid      NOT NULL REFERENCES excursions(id),
    exposition_id uuid      NOT NULL REFERENCES expositions(id)
);

COMMENT ON TABLE excursion_expositions IS 'Link between excursions and the expositions they pass through (many-to-many)';

COMMENT ON COLUMN excursion_expositions.id IS 'Link identifier (UUIDv7)';
COMMENT ON COLUMN excursion_expositions.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN excursion_expositions.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN excursion_expositions.excursion_id IS 'Excursion';
COMMENT ON COLUMN excursion_expositions.exposition_id IS 'Exposition visited during the excursion';

ALTER TABLE excursion_expositions
    ADD CONSTRAINT excursion_expositions_excursion_id_exposition_id_key
    UNIQUE (excursion_id, exposition_id);

CREATE INDEX excursion_expositions_exposition_id_idx ON excursion_expositions (exposition_id);


-- shifts
CREATE TABLE shifts (
    id          uuid      PRIMARY KEY DEFAULT uuidv7(),
    created_at  timestamp NOT NULL DEFAULT now(),
    updated_at  timestamp NOT NULL DEFAULT now(),

    shift_date  timestamp NOT NULL,
    start_time  time      NULL,
    end_time    time      NULL,

    employee_id uuid      NOT NULL REFERENCES employees(id),
    hall_id     uuid      NOT NULL REFERENCES halls(id)
);

COMMENT ON TABLE shifts IS 'Employee work shifts in halls';

COMMENT ON COLUMN shifts.id IS 'Shift identifier (UUIDv7)';
COMMENT ON COLUMN shifts.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN shifts.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN shifts.shift_date IS 'Date of the shift';
COMMENT ON COLUMN shifts.start_time IS 'Shift start time';
COMMENT ON COLUMN shifts.end_time IS 'Shift end time';
COMMENT ON COLUMN shifts.employee_id IS 'Employee working the shift';
COMMENT ON COLUMN shifts.hall_id IS 'Hall where the shift takes place';

ALTER TABLE shifts
    ADD CONSTRAINT shifts_employee_id_shift_date_start_time_key
    UNIQUE (employee_id, shift_date, start_time);

CREATE INDEX shifts_hall_id_idx ON shifts (hall_id);


-- exposition_halls (exposition is placed in hall)
CREATE TABLE exposition_halls (
    id            uuid      PRIMARY KEY DEFAULT uuidv7(),
    created_at    timestamp NOT NULL DEFAULT now(),
    updated_at    timestamp NOT NULL DEFAULT now(),

    exposition_id uuid      NOT NULL REFERENCES expositions(id),
    hall_id       uuid      NOT NULL REFERENCES halls(id)
);

COMMENT ON TABLE exposition_halls IS 'Link between expositions and the halls they are placed in (many-to-many)';

COMMENT ON COLUMN exposition_halls.id IS 'Link identifier (UUIDv7)';
COMMENT ON COLUMN exposition_halls.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN exposition_halls.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN exposition_halls.exposition_id IS 'Exposition';
COMMENT ON COLUMN exposition_halls.hall_id IS 'Hall hosting the exposition';

ALTER TABLE exposition_halls
    ADD CONSTRAINT exposition_halls_exposition_id_hall_id_key
    UNIQUE (exposition_id, hall_id);

CREATE INDEX exposition_halls_hall_id_idx ON exposition_halls (hall_id);


-- exhibition_items (exhibit is displayed in exposition)
CREATE TABLE exhibition_items (
    id            uuid         PRIMARY KEY DEFAULT uuidv7(),
    created_at    timestamp    NOT NULL DEFAULT now(),
    updated_at    timestamp    NOT NULL DEFAULT now(),

    starts_at     timestamp    NOT NULL,
    ends_at       timestamp    NULL,
    showcase      varchar(100) NULL,

    exhibit_id    uuid         NOT NULL REFERENCES exhibits(id),
    exposition_id uuid         NOT NULL REFERENCES expositions(id)
);

COMMENT ON TABLE exhibition_items IS 'Display of an exhibit within an exposition over a period of time';

COMMENT ON COLUMN exhibition_items.id IS 'Display record identifier (UUIDv7)';
COMMENT ON COLUMN exhibition_items.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN exhibition_items.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN exhibition_items.starts_at IS 'Timestamp when the display starts';
COMMENT ON COLUMN exhibition_items.ends_at IS 'Timestamp when the display ends (NULL if ongoing)';
COMMENT ON COLUMN exhibition_items.showcase IS 'Showcase (display case) where the exhibit is placed';
COMMENT ON COLUMN exhibition_items.exhibit_id IS 'Displayed exhibit';
COMMENT ON COLUMN exhibition_items.exposition_id IS 'Exposition in which the exhibit is displayed';

CREATE INDEX exhibition_items_exhibit_id_idx ON exhibition_items (exhibit_id);
CREATE INDEX exhibition_items_exposition_id_idx ON exhibition_items (exposition_id);


-- restorations
CREATE TABLE restorations (
    id               uuid      PRIMARY KEY DEFAULT uuidv7(),
    created_at       timestamp NOT NULL DEFAULT now(),
    updated_at       timestamp NOT NULL DEFAULT now(),

    work_description text      NULL,
    starts_at        timestamp NOT NULL,
    ends_at          timestamp NULL,

    exhibit_id       uuid      NOT NULL REFERENCES exhibits(id)
);

COMMENT ON TABLE restorations IS 'Restoration works performed on exhibits';

COMMENT ON COLUMN restorations.id IS 'Restoration identifier (UUIDv7)';
COMMENT ON COLUMN restorations.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN restorations.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN restorations.work_description IS 'Description of the performed work';
COMMENT ON COLUMN restorations.starts_at IS 'Timestamp when the restoration starts';
COMMENT ON COLUMN restorations.ends_at IS 'Timestamp when the restoration ends (NULL if ongoing)';
COMMENT ON COLUMN restorations.exhibit_id IS 'Restored exhibit';

CREATE INDEX restorations_exhibit_id_idx ON restorations (exhibit_id);


-- restoration_employees (employee performs restoration)
CREATE TABLE restoration_employees (
    id             uuid      PRIMARY KEY DEFAULT uuidv7(),
    created_at     timestamp NOT NULL DEFAULT now(),
    updated_at     timestamp NOT NULL DEFAULT now(),

    restoration_id uuid      NOT NULL REFERENCES restorations(id),
    employee_id    uuid      NOT NULL REFERENCES employees(id)
);

COMMENT ON TABLE restoration_employees IS 'Link between restorations and the employees who perform them (many-to-many)';

COMMENT ON COLUMN restoration_employees.id IS 'Link identifier (UUIDv7)';
COMMENT ON COLUMN restoration_employees.created_at IS 'Timestamp when the record was created';
COMMENT ON COLUMN restoration_employees.updated_at IS 'Timestamp when the record was last updated';
COMMENT ON COLUMN restoration_employees.restoration_id IS 'Restoration';
COMMENT ON COLUMN restoration_employees.employee_id IS 'Employee performing the restoration';

ALTER TABLE restoration_employees
    ADD CONSTRAINT restoration_employees_restoration_id_employee_id_key
    UNIQUE (restoration_id, employee_id);

CREATE INDEX restoration_employees_employee_id_idx ON restoration_employees (employee_id);


-- applied patches
CREATE TABLE applied_patches (
    patch_name text      NOT NULL,
    applied_at timestamp NOT NULL DEFAULT now()
);

COMMENT ON TABLE applied_patches IS 'Log of incremental migrations that have been applied to the database';

COMMENT ON COLUMN applied_patches.patch_name IS 'Name of the applied patch (incremental migration file)';
COMMENT ON COLUMN applied_patches.applied_at IS 'Timestamp when the patch was applied';

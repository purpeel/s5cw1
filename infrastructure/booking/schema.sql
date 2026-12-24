-- The booking service owns the online quota, not the museum's entire capacity.
CREATE TABLE quota (
    session_id uuid PRIMARY KEY,
    remaining int NOT NULL CHECK (remaining >= 0)
);
INSERT INTO quota VALUES ('00000000-0000-0000-0000-000000000004', 80);

CREATE TABLE orders (
    id uuid PRIMARY KEY DEFAULT uuidv7(),
    visitor_id uuid NOT NULL,
    session_id uuid NOT NULL REFERENCES quota,
    amount numeric(10,2) NOT NULL CHECK (amount > 0),
    status text NOT NULL DEFAULT 'pending' CHECK (status IN ('pending','paid','declined')),
    created_at timestamptz NOT NULL DEFAULT now()
);

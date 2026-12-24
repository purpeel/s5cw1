
CREATE TABLE payments (
    order_id uuid PRIMARY KEY,
    amount numeric(10,2) NOT NULL CHECK (amount > 0),
    approved boolean NOT NULL,
    charged_at timestamptz NOT NULL,
    historical boolean NOT NULL DEFAULT false,
    refunded_at timestamptz CHECK (refunded_at IS NULL OR (approved AND refunded_at >= charged_at))
);

CREATE INDEX payments_charged_at ON payments(charged_at);

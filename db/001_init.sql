BEGIN;
CREATE TABLE IF NOT EXISTS purchases (
  id UUID PRIMARY KEY,
  title VARCHAR(150) NOT NULL CHECK(length(trim(title)) > 0),
  amount NUMERIC(12,2) NOT NULL CHECK(amount > 0 AND amount <= 1000000),
  status VARCHAR(12) NOT NULL DEFAULT 'draft' CHECK(status IN ('draft','submitted','approved','rejected')),
  version INT NOT NULL DEFAULT 1 CHECK(version > 0),
  created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);
CREATE TABLE IF NOT EXISTS purchase_events (
  purchase_id UUID NOT NULL REFERENCES purchases(id),
  from_status VARCHAR(12) NOT NULL,
  to_status VARCHAR(12) NOT NULL,
  version INT NOT NULL CHECK(version > 1),
  occurred_at TIMESTAMPTZ NOT NULL DEFAULT now(),
  PRIMARY KEY(purchase_id,version),
  CHECK((from_status = 'draft' AND to_status = 'submitted') OR
        (from_status = 'submitted' AND to_status IN ('approved','rejected')))
);
COMMIT;

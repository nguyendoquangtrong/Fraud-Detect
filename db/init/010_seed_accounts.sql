-- Seed tài khoản demo
INSERT INTO accounts(number, name, balance, status, created_at)
VALUES
  ('C1231006815','Alice',170136,'ACTIVE', NOW()),
  ('C553264065','Bob',0,'ACTIVE', NOW())
ON CONFLICT DO NOTHING;

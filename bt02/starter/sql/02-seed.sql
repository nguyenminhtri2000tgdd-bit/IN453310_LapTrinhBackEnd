-- sql/02-seed.sql (starter)
-- TODO(bt02-1.3): at least 4 members, 3 courses, 6 registrations.
--   Cover all three statuses; keep at least one member with no registration.

INSERT INTO members (full_name, email) VALUES
  ('Nguyen Van A', 'a@example.com'),
  ('Tran Thi B', 'b@example.com'),
  ('Le Van C', 'c@example.com'),
  ('Pham Thi D', 'd@example.com');

INSERT INTO courses (title, capacity) VALUES
  ('Lập trình Back End', 30),
  ('Cơ sở dữ liệu', 25),
  ('Phát triển Web', 20);

INSERT INTO registrations (member_id, course_id, status) VALUES
  (1, 1, 'confirmed'),
  (2, 1, 'pending'),
  (3, 1, 'cancelled'),
  (1, 2, 'pending'),
  (2, 2, 'confirmed'),
  (3, 3, 'confirmed');
-- Member 4 (Pham Thi D) has no registration.

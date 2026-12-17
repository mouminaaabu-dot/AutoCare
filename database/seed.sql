-- AutoCare: test data
USE autocare;

-- Test passwords: admin123 / user123 (hashed with SHA-256 for testing only;
-- the Python app should use bcrypt/werkzeug when it creates real users)
INSERT INTO Users (name, email, password, role) VALUES
('Admin AutoCare', 'admin@autocare.com', SHA2('admin123',256), 'admin'),
('Abed',           'abed@example.com',   SHA2('user123',256),  'user'),
('Kholoud',        'kholoud@example.com',SHA2('user123',256),  'user');

INSERT INTO Service_Types (type_name, interval_km, interval_months) VALUES
('Oil change', 5000,  3),
('Air filter', 15000, 12),
('Brakes',     30000, 24);

INSERT INTO Vehicles (user_id, plate_number, model, year, current_km) VALUES
(2, '12-34567', 'Kia Rio',  2018, 85000),
(2, '45-11223', 'Elantra',  2015, 149600),
(3, '30-98765', 'Corolla',  2012, 201000);

-- Oil change: next_due_km = km_at_service + 5000 | next_due_date = +3 months
INSERT INTO Maintenance
(vehicle_id, type_id, service_date, km_at_service, cost, next_due_km, next_due_date) VALUES
(1, 1, '2026-12-02',  85000, 25.00,  90000, '2027-03-02'),  -- OK
(2, 1, '2026-10-20', 145000, 28.00, 150000, '2027-01-20'),  -- due soon (400 km left)
(3, 1, '2026-06-01', 193000, 22.50, 198000, '2026-09-01'),  -- late
(3, 2, '2026-03-15', 190000, 15.00, 205000, '2027-03-15');  -- air filter

-- Quick check: late / upcoming services (NFR-5 + admin report)
-- SELECT v.plate_number, s.type_name, m.next_due_km, m.next_due_date
-- FROM Maintenance m JOIN Vehicles v USING(vehicle_id) JOIN Service_Types s USING(type_id)
-- WHERE v.current_km >= m.next_due_km - 500 OR m.next_due_date <= CURDATE() + INTERVAL 7 DAY;

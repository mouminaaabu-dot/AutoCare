-- AutoCare test data (PostgreSQL)
-- The same data that the app adds by itself on first run (Data/SeedData.cs).
-- Run it after schema.sql, on empty tables. Running it is optional.

-- pgcrypto gives crypt(): the passwords are saved as BCrypt hashes, like the app does (NFR-3).
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Test accounts: admin@autocare.com / admin123 and abed@autocare.com / 1234
INSERT INTO "Users" ("Name", "Email", "Password", "Role") VALUES
('Admin', 'admin@autocare.com', crypt('admin123', gen_salt('bf')), 'Admin'),
('Abed',  'abed@autocare.com',  crypt('1234',     gen_salt('bf')), 'User');

INSERT INTO "Service_Types" ("TypeName", "IntervalKm", "IntervalMonths") VALUES
('Oil change', 5000,  3),
('Air filter', 15000, 12),
('Brakes',     30000, 24);

-- Abed's vehicles
INSERT INTO "Vehicles" ("UserId", "PlateNumber", "Model", "Year", "CurrentKm")
SELECT u."UserId", v.plate, v.model, v.year, v.km
FROM "Users" u,
     (VALUES ('12-34567', 'Toyota Corolla',  2018,  85000),
             ('56-78901', 'Hyundai Elantra', 2020,  42000),
             ('78-12345', 'Kia Rio',         2016, 120000)) AS v(plate, model, year, km)
WHERE u."Email" = 'abed@autocare.com';

-- Services: next due km = km at service + interval km, next due date = service date + interval months.
--   12-34567: no records                        -> No records
--   56-78901: oil change due at 42,400 km       -> Due soon (400 km left)
--   78-12345: brakes were due at 119,000 km     -> Late
INSERT INTO "Maintenance" ("VehicleId", "TypeId", "ServiceDate", "KmAtService", "Cost", "NextDueKm", "NextDueDate")
SELECT v."VehicleId", t."TypeId", m.service_date, m.km, m.cost,
       m.km + t."IntervalKm",
       (m.service_date + make_interval(months => t."IntervalMonths"))::date
FROM (VALUES ('56-78901', 'Oil change', (CURRENT_DATE - INTERVAL '1 month')::date,   37400,  25.00),
             ('56-78901', 'Air filter', (CURRENT_DATE - INTERVAL '4 months')::date,  35000,  15.00),
             ('78-12345', 'Oil change', (CURRENT_DATE - INTERVAL '20 days')::date,  118500,  25.00),
             ('78-12345', 'Brakes',     (CURRENT_DATE - INTERVAL '18 months')::date, 89000, 120.00))
     AS m(plate, type_name, service_date, km, cost)
JOIN "Vehicles" v      ON v."PlateNumber" = m.plate
JOIN "Service_Types" t ON t."TypeName" = m.type_name;

-- Quick check: the late and upcoming services (NFR-5 and the admin report)
-- SELECT v."PlateNumber", t."TypeName", m."NextDueKm", m."NextDueDate"
-- FROM "Maintenance" m
-- JOIN "Vehicles" v ON v."VehicleId" = m."VehicleId"
-- JOIN "Service_Types" t ON t."TypeId" = m."TypeId"
-- WHERE v."CurrentKm" > m."NextDueKm" - 500 OR m."NextDueDate" < CURRENT_DATE + 7;

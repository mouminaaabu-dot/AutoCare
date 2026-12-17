-- AutoCare: Vehicle Maintenance & Oil Change Reminder System
-- Stage 2 - Database schema (MySQL / MariaDB in XAMPP)

DROP DATABASE IF EXISTS autocare;
CREATE DATABASE autocare CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE autocare;

-- 1) Users
CREATE TABLE Users (
    user_id  INT AUTO_INCREMENT PRIMARY KEY,
    name     VARCHAR(100) NOT NULL,
    email    VARCHAR(150) NOT NULL UNIQUE,
    password VARCHAR(255) NOT NULL,              -- hashed (NFR-3)
    role     ENUM('user','admin') NOT NULL DEFAULT 'user'
) ENGINE=InnoDB;

-- 2) Vehicles (Users 1:N Vehicles)
CREATE TABLE Vehicles (
    vehicle_id  INT AUTO_INCREMENT PRIMARY KEY,
    user_id  INT NOT NULL,
    plate_number VARCHAR(20) NOT NULL UNIQUE,
    model VARCHAR(100) NOT NULL,
    year INT NOT NULL,
    current_km   INT NOT NULL DEFAULT 0,
    CONSTRAINT chk_vehicle_km   CHECK (current_km >= 0),       -- NFR-4
    CONSTRAINT chk_vehicle_year CHECK (year BETWEEN 1950 AND 2100),
    CONSTRAINT fk_vehicle_user FOREIGN KEY (user_id)
        REFERENCES Users(user_id) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB;

-- 3) Service_Types
CREATE TABLE Service_Types (
    type_id  INT AUTO_INCREMENT PRIMARY KEY,
    type_name VARCHAR(100) NOT NULL UNIQUE,
    interval_km INT NOT NULL,
    interval_months INT NOT NULL,
    CONSTRAINT chk_interval_km     CHECK (interval_km > 0),
    CONSTRAINT chk_interval_months CHECK (interval_months > 0)
) ENGINE=InnoDB;

-- 4) Maintenance (Vehicles 1:N Maintenance, Service_Types 1:N Maintenance)
CREATE TABLE Maintenance (
    record_id INT AUTO_INCREMENT PRIMARY KEY,
    vehicle_id INT NOT NULL,
    type_id INT NOT NULL,
    service_date  DATE NOT NULL,
    km_at_service INT NOT NULL,
    cost DECIMAL(8,2) NOT NULL DEFAULT 0,   -- JD
    next_due_km   INT NOT NULL,                      -- km_at_service + interval_km
    next_due_date DATE NOT NULL,                     -- service_date + interval_months
    CONSTRAINT chk_maint_km   CHECK (km_at_service >= 0),
    CONSTRAINT chk_maint_cost CHECK (cost >= 0),
    CONSTRAINT fk_maint_vehicle FOREIGN KEY (vehicle_id)
        REFERENCES Vehicles(vehicle_id) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT fk_maint_type FOREIGN KEY (type_id)
        REFERENCES Service_Types(type_id) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB;

-- Indexes for fast search (NFR-2)
CREATE INDEX idx_maint_date ON Maintenance(service_date);
CREATE INDEX idx_maint_vehicle ON Maintenance(vehicle_id);

CREATE DATABASE IF NOT EXISTS beauty_salon;
USE beauty_salon;

CREATE TABLE IF NOT EXISTS users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    username VARCHAR(100) NOT NULL UNIQUE,
    password VARCHAR(255) NOT NULL
);

CREATE TABLE IF NOT EXISTS roles (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(50) NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS user_roles (
    user_id INT NOT NULL,
    role_id INT NOT NULL,
    PRIMARY KEY (user_id, role_id),
    CONSTRAINT fk_user_roles_user FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE,
    CONSTRAINT fk_user_roles_role FOREIGN KEY (role_id) REFERENCES roles(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS services (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(120) NOT NULL,
    description TEXT,
    price DECIMAL(10,2) NOT NULL
);

CREATE TABLE IF NOT EXISTS appointments (
    id INT AUTO_INCREMENT PRIMARY KEY,
    user_id INT NOT NULL,
    service_id INT NOT NULL,
    appointment_date DATETIME NOT NULL,
    status VARCHAR(32) NOT NULL DEFAULT 'Новая',
    payment_status VARCHAR(32) NOT NULL DEFAULT 'Не оплачено',
    paid_amount DECIMAL(10,2) NOT NULL DEFAULT 0,
    CONSTRAINT fk_appointments_user FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE,
    CONSTRAINT fk_appointments_service FOREIGN KEY (service_id) REFERENCES services(id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS client_notes (
    user_id INT PRIMARY KEY,
    note TEXT,
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_client_notes_user FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
);

ALTER TABLE appointments ADD COLUMN IF NOT EXISTS status VARCHAR(32) NOT NULL DEFAULT 'Новая';
ALTER TABLE appointments ADD COLUMN IF NOT EXISTS payment_status VARCHAR(32) NOT NULL DEFAULT 'Не оплачено';
ALTER TABLE appointments ADD COLUMN IF NOT EXISTS paid_amount DECIMAL(10,2) NOT NULL DEFAULT 0;

INSERT IGNORE INTO roles(name) VALUES ('Client'), ('Administrator'), ('Manager');

INSERT INTO users(username, password)
SELECT 'admin', 'admin123'
WHERE NOT EXISTS (SELECT 1 FROM users WHERE username = 'admin');

INSERT INTO users(username, password)
SELECT 'client', 'client123'
WHERE NOT EXISTS (SELECT 1 FROM users WHERE username = 'client');

INSERT IGNORE INTO user_roles(user_id, role_id)
SELECT u.id, r.id
FROM users u
JOIN roles r ON r.name = 'Administrator'
WHERE u.username = 'admin';

INSERT IGNORE INTO user_roles(user_id, role_id)
SELECT u.id, r.id
FROM users u
JOIN roles r ON r.name = 'Client'
WHERE u.username = 'client';

INSERT INTO services(name, description, price)
SELECT 'Стрижка', 'Женская стрижка с укладкой', 2500.00
WHERE NOT EXISTS (SELECT 1 FROM services WHERE name = 'Стрижка');

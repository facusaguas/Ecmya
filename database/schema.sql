-- ============================================================
-- EMCYA - Script de base de datos PostgreSQL
-- ============================================================

-- Ejecutar conectado a postgres para crear la base de datos:
-- CREATE DATABASE emcya_db;
-- \c emcya_db

-- ============================================================
-- TABLA: roles
-- ============================================================
CREATE TABLE IF NOT EXISTS roles (
    id          SERIAL PRIMARY KEY,
    name        VARCHAR(50)  NOT NULL UNIQUE,
    description VARCHAR(200) NOT NULL DEFAULT '',
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at  TIMESTAMPTZ
);

INSERT INTO roles (id, name, description, created_at) VALUES
    (1, 'Admin',       'Administrador del sistema',   NOW()),
    (2, 'Colaborador', 'Colaborador de la empresa',   NOW()),
    (3, 'Cliente',     'Cliente con acceso limitado', NOW())
ON CONFLICT (id) DO NOTHING;

-- ============================================================
-- TABLA: users  (Admin y Colaboradores)
-- ============================================================
CREATE TABLE IF NOT EXISTS users (
    id            SERIAL PRIMARY KEY,
    first_name    VARCHAR(100) NOT NULL,
    last_name     VARCHAR(100) NOT NULL,
    email         VARCHAR(200) NOT NULL UNIQUE,
    password_hash TEXT         NOT NULL,
    is_active     BOOLEAN      NOT NULL DEFAULT TRUE,
    last_login_at TIMESTAMPTZ,
    role_id       INT          NOT NULL REFERENCES roles(id) ON DELETE RESTRICT,
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at    TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS ix_users_email   ON users(email);
CREATE INDEX IF NOT EXISTS ix_users_role_id ON users(role_id);

-- ============================================================
-- TABLA: clients  (Clientes con acceso limitado)
-- ============================================================
CREATE TABLE IF NOT EXISTS clients (
    id            SERIAL PRIMARY KEY,
    first_name    VARCHAR(100) NOT NULL,
    last_name     VARCHAR(100) NOT NULL,
    email         VARCHAR(200) NOT NULL UNIQUE,
    password_hash TEXT         NOT NULL,
    phone         VARCHAR(30),
    company       VARCHAR(200),
    is_active     BOOLEAN      NOT NULL DEFAULT TRUE,
    last_login_at TIMESTAMPTZ,
    role_id       INT          NOT NULL REFERENCES roles(id) ON DELETE RESTRICT,
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at    TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS ix_clients_email   ON clients(email);
CREATE INDEX IF NOT EXISTS ix_clients_role_id ON clients(role_id);

-- ============================================================
-- Usuarios de ejemplo con hashes BCrypt reales
-- Admin@1234 / Colaborador@1234 / Cliente@1234
-- ============================================================
INSERT INTO users ("FirstName", "LastName", "Email", "PasswordHash", "IsActive", "RoleId", "CreatedAt") VALUES
    ('Admin',      'EMCYA',    'admin@emcya.com',        '$2a$11$A7Tqmwa/2J5TzD6VvSZECeltSrp7w5af0iTNq/hpmBP9neUzxFVwG', TRUE, 1, NOW()),
    ('Juan',       'Pérez',    'colaborador@emcya.com',  '$2a$11$7mVaztJW6qTt3NpKUrvBGu5ZM1v3dHfDZhICZdg6vsOTdeu5Bf.DK', TRUE, 2, NOW())
ON CONFLICT ("Email") DO NOTHING;

INSERT INTO clients ("FirstName", "LastName", "Email", "PasswordHash", "IsActive", "RoleId", "CreatedAt") VALUES
    ('María', 'García', 'cliente@emcya.com', '$2a$11$/2VpAV9bqsrA69MifCjl9eLRRZXILupkztZRggt1nbutv5gX1FBiC', TRUE, 3, NOW())
ON CONFLICT ("Email") DO NOTHING;

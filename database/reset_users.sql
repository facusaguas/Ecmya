-- ============================================================
-- Ejecutar en pgAdmin o psql conectado a emcya_db
-- Limpia registros con hashes inválidos y recrea los usuarios
-- ============================================================

-- Limpiar tablas (respeta el orden por FK)
TRUNCATE TABLE clients RESTART IDENTITY CASCADE;
TRUNCATE TABLE users   RESTART IDENTITY CASCADE;

-- Usuarios con hashes BCrypt válidos (workFactor=11)
-- Admin@1234
INSERT INTO users ("FirstName", "LastName", "Email", "PasswordHash", "IsActive", "RoleId", "CreatedAt")
VALUES ('Admin', 'EMCYA', 'admin@emcya.com',
        '$2a$11$A7Tqmwa/2J5TzD6VvSZECeltSrp7w5af0iTNq/hpmBP9neUzxFVwG',
        TRUE, 1, NOW());

-- Colaborador@1234
INSERT INTO users ("FirstName", "LastName", "Email", "PasswordHash", "IsActive", "RoleId", "CreatedAt")
VALUES ('Juan', 'Pérez', 'colaborador@emcya.com',
        '$2a$11$7mVaztJW6qTt3NpKUrvBGu5ZM1v3dHfDZhICZdg6vsOTdeu5Bf.DK',
        TRUE, 2, NOW());

-- Cliente@1234
INSERT INTO clients ("FirstName", "LastName", "Email", "PasswordHash", "IsActive", "RoleId", "CreatedAt")
VALUES ('María', 'García', 'cliente@emcya.com',
        '$2a$11$/2VpAV9bqsrA69MifCjl9eLRRZXILupkztZRggt1nbutv5gX1FBiC',
        TRUE, 3, NOW());

-- Verificar
SELECT 'users' as tabla, id, "Email", LEFT("PasswordHash", 7) as hash_inicio FROM users
UNION ALL
SELECT 'clients', id, "Email", LEFT("PasswordHash", 7) FROM clients;

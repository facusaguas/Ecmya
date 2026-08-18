-- ============================================================
-- Script para poblar la tabla provinces con todas las provincias de Argentina
-- ============================================================

-- Insertar las 23 provincias argentinas + CABA
INSERT INTO provinces ("Name", "CreatedAt") VALUES
    ('Buenos Aires', NOW()),
    ('Ciudad Autónoma de Buenos Aires', NOW()),
    ('Catamarca', NOW()),
    ('Chaco', NOW()),
    ('Chubut', NOW()),
    ('Córdoba', NOW()),
    ('Corrientes', NOW()),
    ('Entre Ríos', NOW()),
    ('Formosa', NOW()),
    ('Jujuy', NOW()),
    ('La Pampa', NOW()),
    ('La Rioja', NOW()),
    ('Mendoza', NOW()),
    ('Misiones', NOW()),
    ('Neuquén', NOW()),
    ('Río Negro', NOW()),
    ('Salta', NOW()),
    ('San Juan', NOW()),
    ('San Luis', NOW()),
    ('Santa Cruz', NOW()),
    ('Santa Fe', NOW()),
    ('Santiago del Estero', NOW()),
    ('Tierra del Fuego', NOW()),
    ('Tucumán', NOW())
ON CONFLICT ("Name") DO NOTHING;

-- Verificar la inserción
SELECT COUNT(*) as total_provinces FROM provinces;
SELECT * FROM provinces ORDER BY "Name";

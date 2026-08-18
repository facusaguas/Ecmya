-- ============================================================
-- Script para poblar la tabla cities con las ciudades más importantes de cada provincia de Argentina
-- ============================================================
-- NOTA: Este script asume que la tabla provinces ya está poblada

-- Buenos Aires
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'La Plata', id, NOW() FROM provinces WHERE "Name" = 'Buenos Aires'
UNION ALL
SELECT 'Mar del Plata', id, NOW() FROM provinces WHERE "Name" = 'Buenos Aires'
UNION ALL
SELECT 'Bahía Blanca', id, NOW() FROM provinces WHERE "Name" = 'Buenos Aires'
UNION ALL
SELECT 'San Nicolás de los Arroyos', id, NOW() FROM provinces WHERE "Name" = 'Buenos Aires'
UNION ALL
SELECT 'Tandil', id, NOW() FROM provinces WHERE "Name" = 'Buenos Aires'
UNION ALL
SELECT 'Olavarría', id, NOW() FROM provinces WHERE "Name" = 'Buenos Aires'
UNION ALL
SELECT 'Pergamino', id, NOW() FROM provinces WHERE "Name" = 'Buenos Aires'
UNION ALL
SELECT 'Junín', id, NOW() FROM provinces WHERE "Name" = 'Buenos Aires'
UNION ALL
SELECT 'Luján', id, NOW() FROM provinces WHERE "Name" = 'Buenos Aires'
UNION ALL
SELECT 'Azul', id, NOW() FROM provinces WHERE "Name" = 'Buenos Aires'
ON CONFLICT DO NOTHING;

-- Ciudad Autónoma de Buenos Aires
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Ciudad Autónoma de Buenos Aires', id, NOW() FROM provinces WHERE "Name" = 'Ciudad Autónoma de Buenos Aires'
ON CONFLICT DO NOTHING;

-- Catamarca
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'San Fernando del Valle de Catamarca', id, NOW() FROM provinces WHERE "Name" = 'Catamarca'
UNION ALL
SELECT 'Andalgalá', id, NOW() FROM provinces WHERE "Name" = 'Catamarca'
UNION ALL
SELECT 'Belén', id, NOW() FROM provinces WHERE "Name" = 'Catamarca'
UNION ALL
SELECT 'Santa María', id, NOW() FROM provinces WHERE "Name" = 'Catamarca'
ON CONFLICT DO NOTHING;

-- Chaco
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Resistencia', id, NOW() FROM provinces WHERE "Name" = 'Chaco'
UNION ALL
SELECT 'Presidencia Roque Sáenz Peña', id, NOW() FROM provinces WHERE "Name" = 'Chaco'
UNION ALL
SELECT 'Villa Ángela', id, NOW() FROM provinces WHERE "Name" = 'Chaco'
UNION ALL
SELECT 'Barranqueras', id, NOW() FROM provinces WHERE "Name" = 'Chaco'
UNION ALL
SELECT 'General José de San Martín', id, NOW() FROM provinces WHERE "Name" = 'Chaco'
ON CONFLICT DO NOTHING;

-- Chubut
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Rawson', id, NOW() FROM provinces WHERE "Name" = 'Chubut'
UNION ALL
SELECT 'Comodoro Rivadavia', id, NOW() FROM provinces WHERE "Name" = 'Chubut'
UNION ALL
SELECT 'Puerto Madryn', id, NOW() FROM provinces WHERE "Name" = 'Chubut'
UNION ALL
SELECT 'Trelew', id, NOW() FROM provinces WHERE "Name" = 'Chubut'
UNION ALL
SELECT 'Esquel', id, NOW() FROM provinces WHERE "Name" = 'Chubut'
ON CONFLICT DO NOTHING;

-- Córdoba
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Córdoba', id, NOW() FROM provinces WHERE "Name" = 'Córdoba'
UNION ALL
SELECT 'Villa María', id, NOW() FROM provinces WHERE "Name" = 'Córdoba'
UNION ALL
SELECT 'Río Cuarto', id, NOW() FROM provinces WHERE "Name" = 'Córdoba'
UNION ALL
SELECT 'San Francisco', id, NOW() FROM provinces WHERE "Name" = 'Córdoba'
UNION ALL
SELECT 'Villa Carlos Paz', id, NOW() FROM provinces WHERE "Name" = 'Córdoba'
UNION ALL
SELECT 'Alta Gracia', id, NOW() FROM provinces WHERE "Name" = 'Córdoba'
UNION ALL
SELECT 'Río Tercero', id, NOW() FROM provinces WHERE "Name" = 'Córdoba'
UNION ALL
SELECT 'Bell Ville', id, NOW() FROM provinces WHERE "Name" = 'Córdoba'
ON CONFLICT DO NOTHING;

-- Corrientes
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Corrientes', id, NOW() FROM provinces WHERE "Name" = 'Corrientes'
UNION ALL
SELECT 'Goya', id, NOW() FROM provinces WHERE "Name" = 'Corrientes'
UNION ALL
SELECT 'Curuzú Cuatiá', id, NOW() FROM provinces WHERE "Name" = 'Corrientes'
UNION ALL
SELECT 'Mercedes', id, NOW() FROM provinces WHERE "Name" = 'Corrientes'
UNION ALL
SELECT 'Paso de los Libres', id, NOW() FROM provinces WHERE "Name" = 'Corrientes'
ON CONFLICT DO NOTHING;

-- Entre Ríos
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Paraná', id, NOW() FROM provinces WHERE "Name" = 'Entre Ríos'
UNION ALL
SELECT 'Concordia', id, NOW() FROM provinces WHERE "Name" = 'Entre Ríos'
UNION ALL
SELECT 'Gualeguaychú', id, NOW() FROM provinces WHERE "Name" = 'Entre Ríos'
UNION ALL
SELECT 'Concepción del Uruguay', id, NOW() FROM provinces WHERE "Name" = 'Entre Ríos'
UNION ALL
SELECT 'Gualeguay', id, NOW() FROM provinces WHERE "Name" = 'Entre Ríos'
ON CONFLICT DO NOTHING;

-- Formosa
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Formosa', id, NOW() FROM provinces WHERE "Name" = 'Formosa'
UNION ALL
SELECT 'Clorinda', id, NOW() FROM provinces WHERE "Name" = 'Formosa'
UNION ALL
SELECT 'Pirané', id, NOW() FROM provinces WHERE "Name" = 'Formosa'
UNION ALL
SELECT 'El Colorado', id, NOW() FROM provinces WHERE "Name" = 'Formosa'
ON CONFLICT DO NOTHING;

-- Jujuy
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'San Salvador de Jujuy', id, NOW() FROM provinces WHERE "Name" = 'Jujuy'
UNION ALL
SELECT 'Palpalá', id, NOW() FROM provinces WHERE "Name" = 'Jujuy'
UNION ALL
SELECT 'Libertador General San Martín', id, NOW() FROM provinces WHERE "Name" = 'Jujuy'
UNION ALL
SELECT 'San Pedro', id, NOW() FROM provinces WHERE "Name" = 'Jujuy'
UNION ALL
SELECT 'La Quiaca', id, NOW() FROM provinces WHERE "Name" = 'Jujuy'
ON CONFLICT DO NOTHING;

-- La Pampa
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Santa Rosa', id, NOW() FROM provinces WHERE "Name" = 'La Pampa'
UNION ALL
SELECT 'General Pico', id, NOW() FROM provinces WHERE "Name" = 'La Pampa'
UNION ALL
SELECT 'General Acha', id, NOW() FROM provinces WHERE "Name" = 'La Pampa'
UNION ALL
SELECT 'Eduardo Castex', id, NOW() FROM provinces WHERE "Name" = 'La Pampa'
ON CONFLICT DO NOTHING;

-- La Rioja
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'La Rioja', id, NOW() FROM provinces WHERE "Name" = 'La Rioja'
UNION ALL
SELECT 'Chilecito', id, NOW() FROM provinces WHERE "Name" = 'La Rioja'
UNION ALL
SELECT 'Arauco', id, NOW() FROM provinces WHERE "Name" = 'La Rioja'
UNION ALL
SELECT 'Chamical', id, NOW() FROM provinces WHERE "Name" = 'La Rioja'
ON CONFLICT DO NOTHING;

-- Mendoza
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Mendoza', id, NOW() FROM provinces WHERE "Name" = 'Mendoza'
UNION ALL
SELECT 'San Rafael', id, NOW() FROM provinces WHERE "Name" = 'Mendoza'
UNION ALL
SELECT 'Godoy Cruz', id, NOW() FROM provinces WHERE "Name" = 'Mendoza'
UNION ALL
SELECT 'Maipú', id, NOW() FROM provinces WHERE "Name" = 'Mendoza'
UNION ALL
SELECT 'Luján de Cuyo', id, NOW() FROM provinces WHERE "Name" = 'Mendoza'
UNION ALL
SELECT 'San Martín', id, NOW() FROM provinces WHERE "Name" = 'Mendoza'
UNION ALL
SELECT 'Rivadavia', id, NOW() FROM provinces WHERE "Name" = 'Mendoza'
ON CONFLICT DO NOTHING;

-- Misiones
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Posadas', id, NOW() FROM provinces WHERE "Name" = 'Misiones'
UNION ALL
SELECT 'Oberá', id, NOW() FROM provinces WHERE "Name" = 'Misiones'
UNION ALL
SELECT 'Eldorado', id, NOW() FROM provinces WHERE "Name" = 'Misiones'
UNION ALL
SELECT 'Puerto Iguazú', id, NOW() FROM provinces WHERE "Name" = 'Misiones'
UNION ALL
SELECT 'Apóstoles', id, NOW() FROM provinces WHERE "Name" = 'Misiones'
ON CONFLICT DO NOTHING;

-- Neuquén
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Neuquén', id, NOW() FROM provinces WHERE "Name" = 'Neuquén'
UNION ALL
SELECT 'San Martín de los Andes', id, NOW() FROM provinces WHERE "Name" = 'Neuquén'
UNION ALL
SELECT 'Cutral Có', id, NOW() FROM provinces WHERE "Name" = 'Neuquén'
UNION ALL
SELECT 'Zapala', id, NOW() FROM provinces WHERE "Name" = 'Neuquén'
UNION ALL
SELECT 'Centenario', id, NOW() FROM provinces WHERE "Name" = 'Neuquén'
ON CONFLICT DO NOTHING;

-- Río Negro
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Viedma', id, NOW() FROM provinces WHERE "Name" = 'Río Negro'
UNION ALL
SELECT 'San Carlos de Bariloche', id, NOW() FROM provinces WHERE "Name" = 'Río Negro'
UNION ALL
SELECT 'General Roca', id, NOW() FROM provinces WHERE "Name" = 'Río Negro'
UNION ALL
SELECT 'Cipolletti', id, NOW() FROM provinces WHERE "Name" = 'Río Negro'
UNION ALL
SELECT 'Villa Regina', id, NOW() FROM provinces WHERE "Name" = 'Río Negro'
ON CONFLICT DO NOTHING;

-- Salta
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Salta', id, NOW() FROM provinces WHERE "Name" = 'Salta'
UNION ALL
SELECT 'San Ramón de la Nueva Orán', id, NOW() FROM provinces WHERE "Name" = 'Salta'
UNION ALL
SELECT 'Tartagal', id, NOW() FROM provinces WHERE "Name" = 'Salta'
UNION ALL
SELECT 'Metán', id, NOW() FROM provinces WHERE "Name" = 'Salta'
UNION ALL
SELECT 'General Güemes', id, NOW() FROM provinces WHERE "Name" = 'Salta'
ON CONFLICT DO NOTHING;

-- San Juan
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'San Juan', id, NOW() FROM provinces WHERE "Name" = 'San Juan'
UNION ALL
SELECT 'Chimbas', id, NOW() FROM provinces WHERE "Name" = 'San Juan'
UNION ALL
SELECT 'Rawson', id, NOW() FROM provinces WHERE "Name" = 'San Juan'
UNION ALL
SELECT 'Rivadavia', id, NOW() FROM provinces WHERE "Name" = 'San Juan'
UNION ALL
SELECT 'Caucete', id, NOW() FROM provinces WHERE "Name" = 'San Juan'
ON CONFLICT DO NOTHING;

-- San Luis
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'San Luis', id, NOW() FROM provinces WHERE "Name" = 'San Luis'
UNION ALL
SELECT 'Villa Mercedes', id, NOW() FROM provinces WHERE "Name" = 'San Luis'
UNION ALL
SELECT 'Merlo', id, NOW() FROM provinces WHERE "Name" = 'San Luis'
UNION ALL
SELECT 'La Punta', id, NOW() FROM provinces WHERE "Name" = 'San Luis'
ON CONFLICT DO NOTHING;

-- Santa Cruz
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Río Gallegos', id, NOW() FROM provinces WHERE "Name" = 'Santa Cruz'
UNION ALL
SELECT 'Caleta Olivia', id, NOW() FROM provinces WHERE "Name" = 'Santa Cruz'
UNION ALL
SELECT 'Pico Truncado', id, NOW() FROM provinces WHERE "Name" = 'Santa Cruz'
UNION ALL
SELECT 'Puerto Deseado', id, NOW() FROM provinces WHERE "Name" = 'Santa Cruz'
UNION ALL
SELECT 'El Calafate', id, NOW() FROM provinces WHERE "Name" = 'Santa Cruz'
ON CONFLICT DO NOTHING;

-- Santa Fe
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Santa Fe', id, NOW() FROM provinces WHERE "Name" = 'Santa Fe'
UNION ALL
SELECT 'Rosario', id, NOW() FROM provinces WHERE "Name" = 'Santa Fe'
UNION ALL
SELECT 'Rafaela', id, NOW() FROM provinces WHERE "Name" = 'Santa Fe'
UNION ALL
SELECT 'Reconquista', id, NOW() FROM provinces WHERE "Name" = 'Santa Fe'
UNION ALL
SELECT 'Venado Tuerto', id, NOW() FROM provinces WHERE "Name" = 'Santa Fe'
UNION ALL
SELECT 'Villa Constitución', id, NOW() FROM provinces WHERE "Name" = 'Santa Fe'
UNION ALL
SELECT 'Casilda', id, NOW() FROM provinces WHERE "Name" = 'Santa Fe'
ON CONFLICT DO NOTHING;

-- Santiago del Estero
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Santiago del Estero', id, NOW() FROM provinces WHERE "Name" = 'Santiago del Estero'
UNION ALL
SELECT 'La Banda', id, NOW() FROM provinces WHERE "Name" = 'Santiago del Estero'
UNION ALL
SELECT 'Termas de Río Hondo', id, NOW() FROM provinces WHERE "Name" = 'Santiago del Estero'
UNION ALL
SELECT 'Añatuya', id, NOW() FROM provinces WHERE "Name" = 'Santiago del Estero'
UNION ALL
SELECT 'Frías', id, NOW() FROM provinces WHERE "Name" = 'Santiago del Estero'
ON CONFLICT DO NOTHING;

-- Tierra del Fuego
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'Ushuaia', id, NOW() FROM provinces WHERE "Name" = 'Tierra del Fuego'
UNION ALL
SELECT 'Río Grande', id, NOW() FROM provinces WHERE "Name" = 'Tierra del Fuego'
UNION ALL
SELECT 'Tolhuin', id, NOW() FROM provinces WHERE "Name" = 'Tierra del Fuego'
ON CONFLICT DO NOTHING;

-- Tucumán
INSERT INTO cities ("Name", "ProvinceId", "CreatedAt")
SELECT 'San Miguel de Tucumán', id, NOW() FROM provinces WHERE "Name" = 'Tucumán'
UNION ALL
SELECT 'Yerba Buena', id, NOW() FROM provinces WHERE "Name" = 'Tucumán'
UNION ALL
SELECT 'Tafí Viejo', id, NOW() FROM provinces WHERE "Name" = 'Tucumán'
UNION ALL
SELECT 'Concepción', id, NOW() FROM provinces WHERE "Name" = 'Tucumán'
UNION ALL
SELECT 'Banda del Río Salí', id, NOW() FROM provinces WHERE "Name" = 'Tucumán'
UNION ALL
SELECT 'Monteros', id, NOW() FROM provinces WHERE "Name" = 'Tucumán'
ON CONFLICT DO NOTHING;

-- Verificar la inserción
SELECT COUNT(*) as total_cities FROM cities;
SELECT 
    p."Name" as provincia, 
    COUNT(c."Id") as cantidad_ciudades
FROM provinces p
LEFT JOIN cities c ON c."ProvinceId" = p."Id"
GROUP BY p."Name"
ORDER BY p."Name";

-- Ver todas las ciudades por provincia
SELECT 
    p."Name" as provincia, 
    c."Name" as ciudad
FROM provinces p
INNER JOIN cities c ON c."ProvinceId" = p."Id"
ORDER BY p."Name", c."Name";

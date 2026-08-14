# Cómo Crear una Foreign Key Constraint

## Escenarios Comunes

### Escenario 1: Tabla Ya Existe (Sin Constraint) ✅

Si la tabla `reports` ya existe pero no tiene la constraint:

```sql
ALTER TABLE reports
ADD CONSTRAINT fk_reports_clients 
FOREIGN KEY (client_id) 
REFERENCES clients(id) 
ON DELETE CASCADE;
```

**Explicación:**
- `fk_reports_clients` - Nombre de la constraint
- `client_id` - Columna en tabla `reports`
- `clients(id)` - Columna referenciada en tabla `clients`
- `ON DELETE CASCADE` - Si eliminas un cliente, se eliminan sus reportes

---

### Escenario 2: Crear Tabla con Constraint Incluida

Cuando creas la tabla desde cero:

```sql
CREATE TABLE reports (
    id          SERIAL PRIMARY KEY,
    client_id   INT NOT NULL,
    -- ... otras columnas ...
    
    -- Constraint dentro de CREATE TABLE
    CONSTRAINT fk_reports_clients 
        FOREIGN KEY (client_id) 
        REFERENCES clients(id) 
        ON DELETE CASCADE
);
```

---

### Escenario 3: La Constraint Ya Existe

Para verificar si existe:

```sql
SELECT constraint_name 
FROM information_schema.table_constraints 
WHERE table_name = 'reports' 
AND constraint_type = 'FOREIGN KEY';
```

Si existe y quieres recrearla:

```sql
-- 1. Eliminarla
ALTER TABLE reports 
DROP CONSTRAINT fk_reports_clients;

-- 2. Recrearla
ALTER TABLE reports
ADD CONSTRAINT fk_reports_clients 
FOREIGN KEY (client_id) 
REFERENCES clients(id) 
ON DELETE CASCADE;
```

---

## Opciones de ON DELETE

```sql
-- OPCIÓN 1: CASCADE (Borra en cascada)
ON DELETE CASCADE
-- Si borras un cliente, se borran todos sus reportes

-- OPCIÓN 2: RESTRICT (Previene borrado)
ON DELETE RESTRICT
-- No puedes borrar un cliente si tiene reportes

-- OPCIÓN 3: SET NULL (Pone NULL)
ON DELETE SET NULL
-- Si borras un cliente, client_id se pone NULL
-- (requiere que client_id permita NULL)

-- OPCIÓN 4: NO ACTION (Sin acción)
ON DELETE NO ACTION
-- Similar a RESTRICT
```

---

## Opciones de ON UPDATE

```sql
-- Si cambias el id del cliente
ON UPDATE CASCADE    -- Actualiza client_id en reports
ON UPDATE RESTRICT   -- Previene el cambio
ON UPDATE SET NULL   -- Pone NULL
ON UPDATE NO ACTION  -- Sin acción
```

**Ejemplo completo:**
```sql
CONSTRAINT fk_reports_clients 
    FOREIGN KEY (client_id) 
    REFERENCES clients(id) 
    ON DELETE CASCADE
    ON UPDATE CASCADE
```

---

## Requisitos Previos

Antes de crear la foreign key, asegúrate de:

1. ✅ La tabla `clients` existe
2. ✅ La columna `clients.id` existe
3. ✅ La tabla `reports` existe
4. ✅ La columna `reports.client_id` existe
5. ✅ Los tipos de datos coinciden:
   - `reports.client_id` debe ser del mismo tipo que `clients.id`
   - Generalmente ambos son `INT` o `INTEGER`

---

## Verificar Constraint Existente

```sql
-- Ver todas las foreign keys de reports
SELECT 
    tc.constraint_name,
    kcu.column_name,
    ccu.table_name AS foreign_table,
    ccu.column_name AS foreign_column,
    rc.delete_rule,
    rc.update_rule
FROM information_schema.table_constraints tc
JOIN information_schema.key_column_usage kcu 
    ON tc.constraint_name = kcu.constraint_name
JOIN information_schema.constraint_column_usage ccu 
    ON ccu.constraint_name = tc.constraint_name
JOIN information_schema.referential_constraints rc 
    ON rc.constraint_name = tc.constraint_name
WHERE tc.table_name = 'reports' 
AND tc.constraint_type = 'FOREIGN KEY';
```

---

## Script Automatizado

Ejecuta este archivo que ya creé:

```bash
# En pgAdmin
database/add_foreign_key_constraint.sql
```

Este script:
- ✅ Verifica si la constraint ya existe
- ✅ Solo la crea si no existe
- ✅ Muestra el resultado
- ✅ Es seguro ejecutarlo múltiples veces

---

## Errores Comunes

### Error: "relation clients does not exist"
**Solución:** Crea la tabla `clients` primero
```sql
-- Ver si existe
SELECT * FROM clients LIMIT 1;
```

### Error: "column client_id does not exist"
**Solución:** Agrega la columna a reports
```sql
ALTER TABLE reports 
ADD COLUMN client_id INT NOT NULL;
```

### Error: "foreign key constraint violation"
**Solución:** Hay datos en `reports` con `client_id` que no existe en `clients`

Encuentra los registros problemáticos:
```sql
SELECT DISTINCT r.client_id 
FROM reports r
LEFT JOIN clients c ON r.client_id = c.id
WHERE c.id IS NULL;
```

Opciones:
1. Elimina esos reportes
2. Crea los clientes faltantes
3. Corrige los client_id

---

## Ejemplo Completo en tu Caso

Para tu proyecto EMCYA:

```sql
-- 1. Verificar que clients existe
SELECT COUNT(*) FROM clients;

-- 2. Verificar que reports existe
SELECT COUNT(*) FROM reports;

-- 3. Agregar la constraint
ALTER TABLE reports
ADD CONSTRAINT fk_reports_clients 
FOREIGN KEY (client_id) 
REFERENCES clients(id) 
ON DELETE CASCADE;

-- 4. Verificar que funciona
SELECT * FROM information_schema.table_constraints 
WHERE constraint_name = 'fk_reports_clients';
```

---

## Testing

Para probar que funciona:

```sql
-- 1. Crear un cliente de prueba
INSERT INTO clients (first_name, last_name, email, password_hash, role_id)
VALUES ('Test', 'User', 'test@test.com', 'hash', 3)
RETURNING id;

-- 2. Crear un reporte para ese cliente (usa el id del paso 1)
INSERT INTO reports (client_id, report_type, month, year, status)
VALUES (123, 'MONTHLY', 1, 2026, 'Pending');

-- 3. Intentar insertar con client_id inválido (debe fallar)
INSERT INTO reports (client_id, report_type, month, year, status)
VALUES (99999, 'MONTHLY', 1, 2026, 'Pending');
-- ERROR: insert or update on table "reports" violates foreign key constraint

-- 4. Eliminar el cliente (debe eliminar el reporte también)
DELETE FROM clients WHERE email = 'test@test.com';
-- El reporte asociado se eliminó automáticamente por CASCADE
```

---

## Resumen Rápido

```sql
-- Para agregar la constraint si la tabla ya existe:
ALTER TABLE reports
ADD CONSTRAINT fk_reports_clients 
FOREIGN KEY (client_id) 
REFERENCES clients(id) 
ON DELETE CASCADE;
```

**Eso es todo!** 🎉

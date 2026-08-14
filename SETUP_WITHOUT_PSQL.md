# Setup Database - Sin psql (Sin línea de comandos)

Si no tienes `psql` en tu PATH, puedes usar pgAdmin (la interfaz gráfica de PostgreSQL).

---

## Método 1: Usando pgAdmin (RECOMENDADO) 🎯

### Paso 1: Abrir pgAdmin
1. Busca "pgAdmin" en el menú inicio de Windows
2. Ábrelo
3. Ingresa tu contraseña maestra de pgAdmin si te la pide

### Paso 2: Conectar a tu servidor
1. En el panel izquierdo, expande "Servers"
2. Haz clic en "PostgreSQL" (o el nombre de tu servidor)
3. Ingresa la contraseña: `sa`

### Paso 3: Abrir Query Tool
1. En el panel izquierdo, expande tu servidor
2. Expande "Databases"
3. Haz clic derecho en `emcya_db`
4. Selecciona **"Query Tool"** (o presiona Alt+Shift+Q)

### Paso 4: Ejecutar el Script
1. Abre el archivo: `database/EXECUTE_IN_PGADMIN.sql`
2. Copia **TODO** el contenido
3. Pégalo en la ventana Query Tool de pgAdmin
4. Haz clic en el botón **"Execute"** (▶️) o presiona F5

### Paso 5: Verificar
Deberías ver mensajes como:
```
DATABASE SETUP COMPLETE!
Table "roles" has 3 records
Table "users" has 2 records
Table "clients" has 1 records
Table "reports" has 0 records
Table "report_files" has 0 records
```

✅ ¡Listo! Ahora puedes ejecutar tu aplicación.

---

## Método 2: Encontrar psql en tu Sistema

Si tienes PostgreSQL instalado pero `psql` no está en el PATH:

### Opción A: Buscar psql.exe

1. Abre el Explorador de Archivos
2. Ve a `C:\Program Files\PostgreSQL\` (o donde instalaste PostgreSQL)
3. Busca la carpeta de tu versión, ejemplo: `C:\Program Files\PostgreSQL\15\bin\`
4. Ahí encontrarás `psql.exe`

### Opción B: Usar la ruta completa

En PowerShell, ejecuta:
```powershell
# Reemplaza "15" con tu versión de PostgreSQL
cd "C:\Program Files\PostgreSQL\15\bin"
.\psql.exe -h localhost -p 5432 -U postgres -d emcya_db -f "C:\Proyectos\EMCYA_Git\Ecmya\database\EXECUTE_IN_PGADMIN.sql"
```

### Opción C: Agregar psql al PATH (permanente)

1. Busca "Variables de entorno" en Windows
2. Haz clic en "Variables de entorno"
3. En "Variables del sistema", busca "Path"
4. Haz clic en "Editar"
5. Haz clic en "Nuevo"
6. Agrega: `C:\Program Files\PostgreSQL\15\bin` (ajusta la versión)
7. Haz clic en "Aceptar" en todas las ventanas
8. **IMPORTANTE:** Cierra y reabre PowerShell
9. Ahora `psql` debería funcionar

---

## Método 3: Instalar PostgreSQL

Si no tienes PostgreSQL instalado:

1. Descarga desde: https://www.postgresql.org/download/windows/
2. Ejecuta el instalador
3. Durante la instalación:
   - Usuario: `postgres`
   - Contraseña: `sa` (o la que prefieras)
   - Puerto: `5432`
   - Marca la opción "pgAdmin 4"
   - Marca la opción "Command Line Tools"
4. Después de instalar, sigue el **Método 1** con pgAdmin

---

## Verificación después de ejecutar el script

### En pgAdmin:

1. En el panel izquierdo, actualiza la base de datos (botón de refrescar)
2. Expande `emcya_db` → `Schemas` → `public` → `Tables`
3. Deberías ver:
   - ✅ clients
   - ✅ report_files
   - ✅ reports
   - ✅ roles
   - ✅ users

### Consulta SQL para verificar:

```sql
SELECT table_name 
FROM information_schema.tables 
WHERE table_schema = 'public'
ORDER BY table_name;
```

---

## Credenciales por defecto creadas

El script crea estos usuarios de prueba:

| Email | Contraseña | Rol |
|-------|------------|-----|
| admin@emcya.com | Admin@1234 | Admin |
| colaborador@emcya.com | Colaborador@1234 | Colaborador |
| cliente@emcya.com | Cliente@1234 | Cliente |

**Nota:** Las contraseñas están hasheadas en la base de datos.

---

## Siguiente Paso

Una vez que el script se ejecute exitosamente:

1. Compila el proyecto:
   ```bash
   dotnet build
   ```

2. Ejecuta la aplicación:
   ```bash
   dotnet run --project src/EMCYA.Web
   ```

3. Abre tu navegador en: `https://localhost:5001` (o el puerto que indique)

4. Inicia sesión con: `admin@emcya.com` / `Admin@1234`

5. Ve a la sección de Reportes y prueba crear uno

---

## Problemas Comunes

### "database emcya_db does not exist"

**Solución:** Crea la base de datos primero:

1. En pgAdmin, haz clic derecho en "Databases"
2. Selecciona "Create" → "Database"
3. Nombre: `emcya_db`
4. Owner: `postgres`
5. Haz clic en "Save"
6. Ahora ejecuta el script

### "relation already exists"

**Solución:** Esto es normal. Significa que la tabla ya existe y el script la saltó. No es un error.

### "permission denied"

**Solución:** Asegúrate de estar conectado como usuario `postgres` en pgAdmin.

---

## Alternativa: DBeaver (Otro Cliente)

Si prefieres otro cliente SQL:

1. Descarga DBeaver: https://dbeaver.io/download/
2. Conéctate a PostgreSQL
3. Abre `database/EXECUTE_IN_PGADMIN.sql`
4. Ejecuta el script

---

## ¿Necesitas ayuda?

Si sigues teniendo problemas:

1. Toma una captura de pantalla del error en pgAdmin
2. Verifica que PostgreSQL esté corriendo:
   - Abre "Servicios" en Windows
   - Busca "postgresql"
   - Debe decir "En ejecución"

---

**¡Eso es todo!** Una vez ejecutado el script en pgAdmin, tu aplicación debería funcionar correctamente. 🎉

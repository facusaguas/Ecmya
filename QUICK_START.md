# 🚀 Quick Start - 3 Pasos

## ¿Tienes el error: "psql no se reconoce"?

### ✅ Solución Rápida (5 minutos)

---

## Paso 1: Abre pgAdmin

1. Busca **"pgAdmin"** en el menú inicio
2. Ábrelo
3. Conecta a tu servidor PostgreSQL
4. Expande `Databases` → Haz clic derecho en `emcya_db`

Si no existe `emcya_db`:
- Clic derecho en "Databases" → Create → Database
- Nombre: `emcya_db`
- Save

---

## Paso 2: Ejecuta el Script

1. Haz clic derecho en `emcya_db`
2. Selecciona **"Query Tool"**
3. Abre el archivo: `database/EXECUTE_IN_PGADMIN.sql`
4. Copia **TODO** el contenido
5. Pega en Query Tool
6. Click en botón **"Execute" (▶️)** o presiona **F5**

---

## Paso 3: Verifica y Corre la App

Si ves este mensaje:
```
DATABASE SETUP COMPLETE!
```

¡Perfecto! Ahora ejecuta:

```bash
dotnet run --project src/EMCYA.Web
```

---

## 🎉 ¡Listo!

Abre tu navegador y entra a tu aplicación.

- Email: `admin@emcya.com`
- Password: `Admin@1234`

---

## ❌ ¿Sigues con problemas?

Lee la guía completa: `SETUP_WITHOUT_PSQL.md`

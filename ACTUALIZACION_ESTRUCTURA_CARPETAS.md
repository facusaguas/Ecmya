# Actualización: Estructura de Carpetas con Tipo de Reporte

## 🔄 Cambio Implementado

Se agregó el **tipo de reporte** a la estructura de carpetas para mejor organización.

### Estructura ANTERIOR:
```
{clientId}/{year}/{month}/archivo.pdf
```

### Estructura NUEVA:
```
{clientId}/{year}/{month}/{reportType}/archivo.pdf
```

---

## 📁 Ejemplos de Rutas

### Desarrollo Local (wwwroot)
```
src/EMCYA.Web/wwwroot/uploads/reports/
├── 2/                          # Cliente ID 2
│   └── 2026/                   # Año
│       ├── 01/                 # Mes: Enero
│       │   ├── MONTHLY/        # Tipo: Reporte Mensual
│       │   │   ├── F621-BOLETA_20260115120000_abc123.pdf
│       │   │   └── F621-ACUSE_20260115120500_def456.pdf
│       │   ├── BONUS/          # Tipo: Bonos
│       │   │   └── bonus_ene_20260120140000_xyz789.pdf
│       │   └── OVERTIME/       # Tipo: Horas Extra
│       │       └── overtime_20260125160000_ghi012.pdf
│       └── 02/                 # Mes: Febrero
│           └── MONTHLY/
│               └── ...
├── 5/                          # Cliente ID 5
│   └── 2026/
│       └── 08/
│           ├── MONTHLY/
│           ├── VACATION/       # Tipo: Vacaciones
│           └── SICK_LEAVE/     # Tipo: Licencia Médica
```

### Producción Docker (VPS)
```
/docker/storage/clientes/reportes/
├── 2/
│   └── 2026/
│       └── 08/
│           ├── MONTHLY/
│           │   ├── F621-BOLETA_20260817214414_abc.pdf
│           │   ├── F621-ACUSE_20260817214414_def.pdf
│           │   └── F621-DJ_20260817214414_ghi.pdf
│           ├── BONUS/
│           │   └── bonus_agosto_20260820100000_jkl.pdf
│           └── SETTLEMENT/
│               └── finiquito_20260825140000_mno.pdf
```

---

## 🗄️ Rutas en Base de Datos

### Formato Antiguo (sin tipo de reporte):
```
/uploads/reports/2/2026/08/archivo.pdf
```

### Formato Nuevo (con tipo de reporte):
```
/uploads/reports/2/2026/08/MONTHLY/archivo.pdf
/uploads/reports/2/2026/08/BONUS/bonus_archivo.pdf
/reportes/2/2026/08/SETTLEMENT/finiquito.pdf  (Docker)
```

---

## 📊 Tipos de Reporte Disponibles

Según la base de datos, los tipos de reporte son:

| Código | Descripción | Carpeta |
|--------|-------------|---------|
| `MONTHLY` | Monthly Report | `/MONTHLY/` |
| `BONUS` | Bonus | `/BONUS/` |
| `OVERTIME` | Overtime | `/OVERTIME/` |
| `SETTLEMENT` | Final Settlement | `/SETTLEMENT/` |
| `VACATION` | Vacation | `/VACATION/` |
| `SICK_LEAVE` | Sick Leave | `/SICK_LEAVE/` |
| `OTHER` | Other | `/OTHER/` |

---

## ✅ Beneficios de Este Cambio

### 1. **Mejor Organización**
- Archivos agrupados por tipo de reporte
- Fácil encontrar todos los reportes mensuales de un cliente
- Estructura lógica y predecible

### 2. **Facilita Búsquedas**
```bash
# Buscar todos los reportes mensuales del cliente 2 en 2026
ls /docker/storage/clientes/reportes/2/2026/*/MONTHLY/

# Buscar todos los finiquitos
find /docker/storage/clientes/reportes -path "*/SETTLEMENT/*"

# Contar bonos por mes
ls /docker/storage/clientes/reportes/2/2026/*/BONUS/ | wc -l
```

### 3. **Migración Sencilla**
Si decides cambiar la estructura en el futuro, sabes exactamente qué archivos son de qué tipo.

### 4. **Integración con FileBrowser**
FileBrowser mostrará la jerarquía completa:
```
📁 2 (Cliente)
  └── 📁 2026
      └── 📁 08 (Agosto)
          ├── 📁 MONTHLY
          │   ├── 📄 F621-BOLETA.pdf
          │   └── 📄 F621-ACUSE.pdf
          ├── 📁 BONUS
          │   └── 📄 bonus_agosto.pdf
          └── 📁 OVERTIME
              └── 📄 horas_extra_agosto.pdf
```

---

## 🔄 Migración de Archivos Existentes

Si ya tienes archivos guardados con la estructura antigua, aquí está cómo migrarlos:

### Script de Migración (Bash)

```bash
#!/bin/bash

# Script para migrar archivos existentes a la nueva estructura
# IMPORTANTE: Hacer backup antes de ejecutar

BASE_PATH="/docker/storage/clientes/reportes"

# Función para detectar tipo de reporte por nombre de archivo
detect_report_type() {
    local filename=$1
    
    if [[ $filename == *"BOLETA"* ]] || [[ $filename == *"MENSUAL"* ]]; then
        echo "MONTHLY"
    elif [[ $filename == *"BONUS"* ]] || [[ $filename == *"BONO"* ]]; then
        echo "BONUS"
    elif [[ $filename == *"FINIQUITO"* ]] || [[ $filename == *"SETTLEMENT"* ]]; then
        echo "SETTLEMENT"
    elif [[ $filename == *"HORAS"* ]] || [[ $filename == *"OVERTIME"* ]]; then
        echo "OVERTIME"
    elif [[ $filename == *"VACACION"* ]] || [[ $filename == *"VACATION"* ]]; then
        echo "VACATION"
    elif [[ $filename == *"LICENCIA"* ]] || [[ $filename == *"SICK"* ]]; then
        echo "SICK_LEAVE"
    else
        echo "OTHER"
    fi
}

# Recorrer todos los archivos
find "$BASE_PATH" -type f -name "*.pdf" | while read file; do
    # Extraer partes de la ruta
    dir=$(dirname "$file")
    filename=$(basename "$file")
    
    # Detectar tipo de reporte
    report_type=$(detect_report_type "$filename")
    
    # Crear nueva carpeta
    new_dir="${dir}/${report_type}"
    mkdir -p "$new_dir"
    
    # Mover archivo
    mv "$file" "$new_dir/"
    
    echo "Movido: $filename -> $new_dir/"
done

echo "Migración completada!"
```

### Actualizar Base de Datos

Después de mover los archivos físicamente, actualiza las rutas en la BD:

```sql
-- Backup de la tabla
CREATE TABLE report_files_backup AS SELECT * FROM report_files;

-- Obtener el ReportType para cada archivo
WITH report_types AS (
    SELECT 
        rf.id,
        r.report_type,
        rf.file_path
    FROM report_files rf
    JOIN reports r ON rf.report_id = r.id
)
UPDATE report_files rf
SET file_path = CONCAT(
    SUBSTRING(rt.file_path FROM 1 FOR LENGTH(rt.file_path) - LENGTH(SUBSTRING_INDEX(rt.file_path, '/', -1))),
    rt.report_type,
    '/',
    SUBSTRING_INDEX(rt.file_path, '/', -1)
)
FROM report_types rt
WHERE rf.id = rt.id;

-- Verificar cambios
SELECT id, file_path FROM report_files LIMIT 10;

-- Si todo está bien, eliminar backup
-- DROP TABLE report_files_backup;
```

### Migración Manual (Si prefieres hacerlo gradualmente)

```bash
# 1. Listar archivos sin migrar
find /docker/storage/clientes/reportes -maxdepth 4 -type f

# 2. Migrar cliente por cliente
CLIENT_ID=2
YEAR=2026
MONTH=08

cd /docker/storage/clientes/reportes/$CLIENT_ID/$YEAR/$MONTH

# 3. Crear carpetas
mkdir -p MONTHLY BONUS OVERTIME SETTLEMENT VACATION SICK_LEAVE OTHER

# 4. Mover archivos manualmente según su tipo
mv *BOLETA* MONTHLY/
mv *ACUSE* MONTHLY/
mv *DJ* MONTHLY/
mv *BONUS* BONUS/
# etc...
```

---

## 🧪 Testing

### Verificar Estructura Después de Crear Reporte

```bash
# 1. Crear un reporte tipo MONTHLY para cliente 2, Agosto 2026
# (Desde la aplicación)

# 2. Verificar estructura en VPS
ssh root@tu-vps
tree /docker/storage/clientes/reportes/2/2026/08/

# Debería mostrar:
# 08/
# └── MONTHLY/
#     ├── archivo1_timestamp_guid.pdf
#     └── archivo2_timestamp_guid.pdf
```

### Verificar en Base de Datos

```sql
SELECT 
    rf.id,
    r.client_id,
    r.year,
    r.month,
    r.report_type,
    rf.file_name,
    rf.file_path
FROM report_files rf
JOIN reports r ON rf.report_id = r.id
ORDER BY rf.uploaded_at DESC
LIMIT 5;
```

Resultado esperado:
```
id | client_id | year | month | report_type | file_name | file_path
---+-----------+------+-------+-------------+-----------+----------------------------------
1  | 2         | 2026 | 8     | MONTHLY     | F621...   | /reportes/2/2026/08/MONTHLY/F621...
```

---

## 📝 Actualización de Documentación

Los siguientes archivos de documentación reflejan la nueva estructura:

- ✅ `FILE_UPLOAD_SYSTEM.md` - Actualizado
- ✅ `DESPLIEGUE_DOCKER_VPS.md` - Actualizado
- ✅ `DIAGNOSTICO_ARCHIVOS.md` - Actualizado
- ✅ `RESUMEN_CAMBIOS_DOCKER.md` - Actualizado

---

## 🔍 Comandos Útiles

### Listar por tipo de reporte
```bash
# Ver todos los reportes mensuales
find /docker/storage/clientes/reportes -path "*/MONTHLY/*" -type f

# Contar bonos
find /docker/storage/clientes/reportes -path "*/BONUS/*" -type f | wc -l

# Ver reportes de un cliente específico
ls -R /docker/storage/clientes/reportes/2/
```

### Calcular espacio por tipo
```bash
# Espacio usado por reportes mensuales
du -sh /docker/storage/clientes/reportes/*/*/*/MONTHLY/

# Espacio total por tipo de reporte
for type in MONTHLY BONUS OVERTIME SETTLEMENT VACATION SICK_LEAVE OTHER; do
    size=$(find /docker/storage/clientes/reportes -path "*/$type/*" -type f -exec du -b {} + | awk '{sum+=$1} END {print sum/1024/1024 " MB"}')
    echo "$type: $size"
done
```

### Buscar archivo específico
```bash
# Por nombre parcial
find /docker/storage/clientes/reportes -name "*F621*"

# Por cliente y tipo
find /docker/storage/clientes/reportes/2 -path "*/BONUS/*" -name "*.pdf"
```

---

## ⚙️ Configuración FileBrowser

Para aprovechar mejor la nueva estructura en FileBrowser, puedes:

1. **Configurar búsqueda por carpetas**
2. **Crear bookmarks** para tipos comunes:
   - `/srv/reportes/*/MONTHLY/` → Todos los mensuales
   - `/srv/reportes/2/` → Todos los reportes del cliente 2

3. **Configurar permisos** diferentes por tipo:
   - Usuarios regulares: solo lectura en `MONTHLY`
   - Managers: lectura/escritura en todos

---

## 🎯 Resumen

### Cambios en el Código:
1. ✅ `IReportFileService.SaveFilesAsync()` - Agregado parámetro `reportType`
2. ✅ `ReportFileService.SaveFilesAsync()` - Incluye `reportType` en ruta
3. ✅ `ReportService.CreateAsync()` - Pasa `dto.ReportType` al file service
4. ✅ `ReportService.UpdateAsync()` - Pasa `report.ReportType` al file service

### Nueva Estructura:
```
{clientId}/{year}/{month}/{reportType}/archivo.pdf
```

### Ejemplo Completo:
```
Local:  wwwroot/uploads/reports/2/2026/08/MONTHLY/F621_20260817214414_abc.pdf
Docker: /docker/storage/clientes/reportes/2/2026/08/MONTHLY/F621_20260817214414_abc.pdf
BD:     /reportes/2/2026/08/MONTHLY/F621_20260817214414_abc.pdf
```

---

**¡La estructura actualizada está lista para usar!** 🎉

Los nuevos archivos se guardarán automáticamente con la nueva estructura.
Para archivos existentes, ejecuta el script de migración proporcionado.

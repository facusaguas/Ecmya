# 📋 CILI - Circuito de Información y Liquidación Impositiva

## Descripción

**CILI** es el módulo integral para la gestión de información y liquidación de impuestos en EMCYA. Permite administrar declaraciones, liquidaciones, procesos y reportes impositivos de forma centralizada.

---

## 🎯 Características Principales

### 1. **Dashboard Principal**
- Vista resumen con estadísticas clave
- Clientes activos
- Declaraciones generadas
- Pendientes de aprobación
- Liquidaciones del mes
- Acciones rápidas
- Últimas actividades

### 2. **Configuración**
- Parámetros generales del sistema
- Año fiscal activo
- Períodos de liquidación
- Selección de impuestos a liquidar:
  - IVA
  - Ganancias
  - Ingresos Brutos
  - Autónomos
  - Monotributo
  - Bienes Personales
- Notificaciones automáticas
- Formato de exportación
- Integración con AFIP

### 3. **Procesos de Liquidación**
- Nuevo proceso de liquidación
- Procesos en ejecución con barra de progreso
- Historial de procesos completados
- Cancelación de procesos en ejecución
- Visualización de errores

### 4. **Informes y Reportes**
- Generación de informes personalizados
- Informes predefinidos:
  - Vencimientos del mes
  - Estadísticas anuales
  - Estado por cliente
  - Pendientes y alertas
- Exportación en múltiples formatos (PDF, Excel, CSV)
- Visualización y descarga de informes históricos

### 5. **Liquidaciones**
- Listado completo de liquidaciones
- Filtros avanzados:
  - Por cliente
  - Por tipo de impuesto
  - Por período
  - Por estado
- Creación de nueva liquidación
- Estados:
  - Pendiente
  - En Proceso
  - Completado
- Acciones:
  - Ver detalle
  - Descargar
  - Imprimir
  - Editar
  - Eliminar

---

## 📁 Estructura de Archivos

```
src/EMCYA.Web/
├── Controllers/
│   └── CiliController.cs          # Controlador principal
├── Views/
│   └── Cili/
│       ├── _CiliSidebar.cshtml    # Sidebar de navegación
│       ├── Index.cshtml            # Dashboard principal
│       ├── Configuracion.cshtml    # Configuración del sistema
│       ├── Procesos.cshtml         # Gestión de procesos
│       ├── Informes.cshtml         # Generación de informes
│       └── Liquidaciones.cshtml    # ABM de liquidaciones
```

---

## 🚀 Acceso al Módulo

### Desde el Menú Principal

El módulo CILI está disponible en el menú lateral bajo la sección **"Informes"**:

```
Informes
  └── CILI
```

### URL Directa

```
https://localhost:5001/Cili
```

### Permisos

- **Rol requerido**: Admin
- El módulo está protegido con `[Authorize(Roles = "Admin")]`

---

## 🎨 Diseño y UX

### Layout
- Formato de settings con sidebar lateral
- Navegación contextual entre secciones
- Breadcrumbs claros
- Cards para acciones rápidas
- Tablas responsivas con DataTables

### Sidebar de Navegación
El sidebar incluye:
- **Gestión Impositiva**
  - Dashboard
  - Configuración
  - Procesos
- **Información y Reportes**
  - Informes
  - Liquidaciones
- **Acciones Rápidas**
  - Generar Informe
  - Exportar Datos

### Colores y Estados
- **Azul** (Primary): IVA, acciones principales
- **Verde** (Success): Completado, confirmaciones
- **Amarillo** (Warning): En proceso, advertencias
- **Rojo** (Danger): Pendiente, errores
- **Gris** (Secondary): IIBB, acciones secundarias
- **Celeste** (Info): Ganancias, información

---

## 🔧 Funcionalidades por Vista

### 1. Dashboard (`/Cili`)
**Componentes:**
- 4 cards de estadísticas con iconos
- 4 cards de acciones rápidas (hover effect)
- Tabla de últimas actividades
- Botones de actualización y configuración

**Datos mostrados:**
- Clientes activos
- Declaraciones generadas
- Pendientes de aprobación
- Liquidaciones del mes

### 2. Configuración (`/Cili/Configuracion`)
**Secciones:**
- Parámetros generales (año fiscal, período)
- Impuestos a liquidar (checkboxes)
- Notificaciones (switches)
- Formato de exportación
- Integración con AFIP

**Acciones:**
- Guardar configuración
- Probar conexión con AFIP
- Cancelar cambios

### 3. Procesos (`/Cili/Procesos`)
**Funcionalidades:**
- Iniciar nuevo proceso
- Ver procesos en ejecución (con progreso)
- Cancelar procesos
- Historial de procesos completados
- Ver detalles de errores

**Estados:**
- En Proceso (con barra de progreso)
- Completado
- Error

### 4. Informes (`/Cili/Informes`)
**Tipos de informes:**
- Resumen mensual
- Detalle por cliente
- Comparativo anual
- Próximos vencimientos

**Formatos de exportación:**
- PDF
- Excel (XLSX)
- CSV

**Informes predefinidos:**
- Vencimientos del mes
- Estadísticas anuales
- Estado por cliente
- Pendientes y alertas

### 5. Liquidaciones (`/Cili/Liquidaciones`)
**Funcionalidades:**
- Listado con filtros avanzados
- Crear nueva liquidación (modal)
- Ver detalle de liquidación
- Descargar liquidación
- Imprimir liquidación
- Editar liquidación
- Eliminar liquidación

**Filtros disponibles:**
- Cliente
- Tipo de impuesto
- Período
- Estado

---

## 💡 Próximas Mejoras

### Corto Plazo
1. **Integración real con AFIP**
   - Autenticación con certificado digital
   - Envío automático de declaraciones
   - Consulta de estado de presentaciones

2. **Cálculos automáticos**
   - Liquidación de IVA
   - Retenciones y percepciones
   - Anticipos de Ganancias

3. **Validaciones**
   - Validación de CUIT
   - Validación de fechas de vencimiento
   - Validación de montos

### Mediano Plazo
4. **Firma digital**
   - Firma de liquidaciones con certificado
   - Trazabilidad de firmas
   - Auditoría de cambios

5. **Calendario de vencimientos**
   - Vista de calendario con vencimientos
   - Recordatorios automáticos
   - Alertas tempranas

6. **Importación de datos**
   - Importar desde Excel
   - Importar desde sistemas contables
   - Mapeo de columnas

### Largo Plazo
7. **Dashboard analytics**
   - Gráficos de tendencias
   - Comparativas año a año
   - KPIs impositivos

8. **API REST**
   - Endpoints para integración externa
   - Webhook para notificaciones
   - Documentación OpenAPI

9. **Reportes avanzados**
   - Report builder visual
   - Plantillas personalizables
   - Exportación a PowerBI

---

## 🔐 Seguridad

- **Autenticación**: Requerida (ASP.NET Core Identity)
- **Autorización**: Solo rol Admin
- **Anti-forgery tokens**: Habilitado en formularios
- **HTTPS**: Requerido en producción
- **Validación de entrada**: En todos los formularios

---

## 🧪 Testing

### Datos de Prueba

El sistema incluye datos de prueba para demostración:
- 5 clientes ficticios
- Liquidaciones de ejemplo
- Procesos históricos
- Informes generados

### Flujo de Prueba Recomendado

1. **Acceder al Dashboard**
   - Verificar cards de estadísticas
   - Probar acciones rápidas

2. **Configurar Sistema**
   - Seleccionar impuestos
   - Configurar notificaciones
   - Guardar configuración

3. **Crear Proceso**
   - Seleccionar cliente y impuesto
   - Iniciar proceso
   - Ver progreso

4. **Generar Informe**
   - Seleccionar tipo de informe
   - Elegir período
   - Generar y descargar

5. **Crear Liquidación**
   - Abrir modal de nueva liquidación
   - Completar formulario
   - Guardar

---

## 📞 Soporte

Para consultas o problemas con el módulo CILI:
- Revisar la documentación técnica
- Verificar logs de la aplicación
- Consultar con el equipo de desarrollo

---

## 📝 Notas Técnicas

### Dependencias
- ASP.NET Core 10.0
- Bootstrap 5
- jQuery
- DataTables
- Feather Icons
- Select2

### Compatibilidad
- Navegadores modernos (Chrome, Firefox, Edge, Safari)
- Responsive design (mobile, tablet, desktop)
- Optimizado para performance

### Rendimiento
- Lazy loading de tablas grandes
- Paginación del lado del servidor
- Cache de configuración
- Compresión de respuestas

---

**Versión**: 1.0  
**Última actualización**: Enero 2026  
**Desarrollado por**: EMCYA Soft

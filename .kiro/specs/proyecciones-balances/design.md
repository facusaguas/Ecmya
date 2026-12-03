# Diseño: Módulo de Proyecciones y Balances en EMCYA

Estado: **BORRADOR para aprobar**. No hay código escrito. Los requisitos están en `requirements.md` (R1 a R10) y los puntos pendientes en su lista AC-1 a AC-23. Las respuestas del estudio ya están incorporadas.

---

## 1. Hallazgos del repositorio EMCYA

| Tema | Lo que hay hoy | Consecuencia para el módulo |
|---|---|---|
| Solución | `EMCYA.slnx` con 4 proyectos: `Domain`, `Application`, `Infrastructure`, `Web`. No hay proyecto de pruebas. | Hay que crear un proyecto de pruebas xUnit. |
| Versión | **net10.0** en todos los `.csproj`. `Dockerfile` con `sdk:10.0` y `aspnet:10.0` (Debian). El prompt dice .NET 8. | El módulo va en net10.0 (AC-2, resuelto). |
| ORM y base | EF Core 10.0.10 + Npgsql 10.0.3 (PostgreSQL). Un solo `AppDbContext` con una `IEntityTypeConfiguration` por entidad. Tablas en snake_case (`clients`, `report_files`). `DateTimeInterceptor` convierte los `DateTime` a UTC. | Tablas nuevas `proy_*`. Para períodos y fechas de documento se usa `DateOnly`, que el interceptor no toca. |
| Migraciones | 3 migraciones (`InitialCreate`, `AddProvincesCitiesArcaAccess`, `AddClientEmails`). **No hay `Migrate()` al arrancar.** En `database/` hay scripts SQL manuales y `setup-*.ps1`. | La migración del módulo se aplica a mano. Se entrega también un script SQL idempotente (AC-17). |
| Capas | `Application` referencia a `Infrastructure` y sus servicios usan `AppDbContext` directo. Registro con `AddInfrastructure` y `AddApplication`. | El módulo no se apoya en `Application`. Tiene su propia extensión `AddProyecciones`. |
| Cliente | `Client` (tabla `clients`) es un **usuario del portal**: `FirstName`, `LastName`, `Email` (único), `PasswordHash`, `RoleId` (3 = Cliente). Razón social en `Company` (200). CUIT en `Arca` (13 caracteres, con guiones). Ciudad por `CityId`. No tiene mes de cierre ni alias. | Los clientes del módulo se leen de `clients` (activos) y se emparejan por `Arca` (AC-5 y AC-6, resueltos). El mes de cierre va en `proy_clientes_config`. |
| Accesos ARCA | `arca_accesses`: `Cuit`, `PasswordHash`, `TaxRegistrationType`, por cliente. | El módulo no la usa (R9.10). |
| Reportes existentes | `reports` / `report_files` (F.931, SP, IIBB, TEM leídos con Gemini). Archivos en `wwwroot/uploads/reports` o en el volumen `/app/archivos_clientes/reportes`. | Posible solapamiento (AC-20). El módulo guarda en su propia carpeta del volumen. |
| Autenticación | Cookie (`CookieAuthenticationDefaults`), 8 h. `AuthService` busca en `users` y, si no, en `clients`. Claims: `NameIdentifier`, `Name`, `Email`, `Role` (Admin, Colaborador, Cliente). | Un mismo `NameIdentifier` puede ser un `users.id` o un `clients.id`. Se registra también el email. |
| Autorización | Todos los controladores usan `[Authorize]` **sin roles**. Un usuario con rol Cliente puede entrar a cualquier pantalla. Hangfire dashboard abierto a cualquier autenticado. | El módulo exige rol Admin o Colaborador con una política propia (AC-19). |
| Segundo plano | Hangfire (PostgreSQL), 5 workers, colas `vouchers` y `default`. | Las tareas largas (OCR) van a la cola `default` sin tocar `Program.cs`. |
| Layout | `Views/Shared/_Layout.cshtml`: plantilla admin con Bootstrap, Feather y FontAwesome, DataTables, Select2, Notyf (CDN). Menú escrito a mano; los submenús usan `<li class="submenu">` (como "Impuestos" y "Laboral") y el ítem activo se marca con `ViewData["ActiveMenu"]`. El layout expone `@RenderSection("Styles")` y `@RenderSection("Scripts")`. Tema "formal" gris. Sin Areas. | El módulo usa este mismo layout y agrega el submenú "Proyecciones" (AC-1b). El CSS de las capturas se carga con la sección `Styles` y se aplica solo dentro de un contenedor `.proy` (AC-1). |
| Subida de archivos | Límite global de 20 MB en Kestrel y `FormOptions`. | Se sube un archivo por request (R10.4). |
| Docker | `Dockerfile` copia cada `.csproj` antes de `dotnet restore`. Instala `libgdiplus`, fontconfig, etc. para SkiaSharp y Docnet.Core (PDFium). | Hay que agregar el `.csproj` nuevo al `Dockerfile`. Para OCR hay que instalar Tesseract. |
| Paquetes ya presentes | EPPlus 7.5.4, itext7 8.0.5, Docnet.Core 2.6.0, SkiaSharp, BCrypt. | EPPlus 5 en adelante y iText 7 tienen licencias que conviene revisar para uso comercial (EPPlus: Polyform Noncommercial; iText: AGPL). El módulo usa ClosedXML (MIT). |
| Carpeta huérfana | `src/EMCYA.Proyecciones/` solo con `bin/` y `obj/` (net10.0), sin `.csproj`, fuera del `.slnx`, ignorada por git. Sus paquetes restaurados: ClosedXML 0.104.2, PdfPig 0.1.9, ExcelDataReader 3.7.0, PDFtoImage 4.1.1. | **No se toca** (AC-4, resuelto). La biblioteca nueva usa otro nombre: `EMCYA.Modulos.Proyecciones`. |
| Borrador C# previo | `sistema_proyecciones_MVC/` (net8.0, ~500 KB de `Motor/` y `Procesos/`). **Nunca se compiló** (lo dice su LEEME). Guarda todo en Excel y carpetas, usa `Rutas` estáticas y un candado global. | Sirve de borrador de traducción para los lectores y de base de la estética. No se integra tal cual (D4). |
| Seguridad | `appsettings.json` versionado con claves y contraseña SMTP. | Fuera de alcance, se informa (AC-18). |

## 2. Decisiones de arquitectura

| ID | Decisión | Alternativas | Por qué |
|---|---|---|---|
| D1 | **La base de datos es la fuente de verdad** (Cliente ↔ Ejercicio ↔ celdas del mes). Excel es solo exportación. | A) Seguir con un `.xlsx` por cliente y ejercicio, como en Python. | En la web hay varios usuarios a la vez; el tablero, las versiones, el reproceso por hash y la auditoría son consultas, no lectura de carpetas. Es lo que pide el prompt (modelo Cliente ↔ Ejercicio ↔ Proyección). Costo: el motor de balance deja de depender de fórmulas de Excel (D2). |
| D2 | **Motor de balance en C# puro** (`MotorBalance.Calcular(entrada, opciones) → resultado`) y un exportador que escribe el Excel **con valores**, sin fórmulas vivas. | A) Generar un libro con fórmulas vivas como `balance.py` (2.262 líneas) y evaluarlo. | **Confirmado por el estudio (AC-9).** Las pruebas "Para verificar" comparan importes y con el motor en C# se prueban directo. Costo: al cambiar un dato hay que volver a generar el balance, no se recalcula solo en Excel. |
| D3 | **`ProyeccionesDbContext` propio**, misma base, historial de migraciones propio (`__proy_migrations`). `Client` se mapea con `ExcludeFromMigrations()` solo para tener la clave foránea. | A) Agregar los `DbSet` a `AppDbContext` y generar una migración común. | No toca `AppDbContext`, ni su snapshot, ni las migraciones existentes. La migración del módulo se puede aplicar, revisar y revertir sola. Costo: dos contextos. |
| D4 | **El borrador `Motor/*.cs` se usa como punto de partida de los lectores**, compilando y probando cada uno contra los fixtures. Se reescribe la persistencia y la orquestación. | A) Integrarlo tal cual. B) Traducir de nuevo desde Python. | Los lectores (regex y reglas por banco) son la parte más cara y no dependen de Excel. `Escritor`, `Xl`, `Rutas`, `Ejecutor` y `CargarProyeccion` están atados a celdas y carpetas. |
| D5 | **Biblioteca nueva `EMCYA.Modulos.Proyecciones`** (motores y persistencia) + **Area `Proyecciones` en `EMCYA.Web`** (controladores y vistas) + **`tests/EMCYA.Modulos.Proyecciones.Tests`**. | A) Todo dentro de `Application`. B) Reusar el nombre `EMCYA.Proyecciones`. | Mantiene lo nuevo separado y se puede probar sin la web. Dependencias: `Web → Modulos.Proyecciones → Domain`. El nombre `EMCYA.Proyecciones` no se usa porque esa carpeta ya existe con restos de compilación y el estudio pidió no tocarla. |
| D6 | **Reglas de lectura como archivos JSON embebidos** (`Reglas/documentos.json`, `conceptos.json`, `columnas.json`, `parametros.json`), generados una vez desde `configuracion.xlsx`. | A) Tablas en la base con pantalla de edición. B) Regex en el código. | Quedan versionadas en git y las prueban los xUnit. Cambiar una regla es un despliegue (AC-15). |
| D7 | **Subida de a un archivo por request**, con procesamiento síncrono y candado por cliente. El OCR corre como trabajo de Hangfire (cola `default`). | A) Todo en segundo plano. B) Subir lotes grandes en un POST. | El usuario ve el resultado de cada archivo al instante. Un lote grande no choca con el límite de 20 MB. |
| D8 | **Archivos en el volumen de datos, fuera de `wwwroot`**, con almacenamiento por contenido: `{StoragePath}/proyecciones/{clienteId}/{sha256[0..2]}/{sha256}{ext}`. El nombre estándar vive en la base. | A) Mover y renombrar archivos como en Python (`_BORRADOS`, `_reemplazados`). | Un archivo nunca se pisa ni se pierde. "Borrar", "reemplazar" y "fuera de período" son estados en la base. |
| D9 | **Los clientes salen de `clients`** (activos). `proy_clientes_config` guarda solo lo que falta (mes de cierre, alias) y se crea al primer uso. | A) Copiar los clientes a una tabla propia. B) Importar la lista del Python. | Una sola fuente de clientes. Un alta o baja en EMCYA se ve en el módulo sin sincronizar nada. |

## 3. Estructura de proyectos y carpetas

```
Ecmya/
├─ EMCYA.slnx                              + EMCYA.Modulos.Proyecciones, EMCYA.Modulos.Proyecciones.Tests
├─ Dockerfile                              + COPY del .csproj nuevo + Tesseract
├─ src/
│  ├─ EMCYA.Modulos.Proyecciones/          (biblioteca, net10.0)
│  │  ├─ Dominio/                          entidades y enums del módulo
│  │  ├─ Persistencia/                     ProyeccionesDbContext, configuraciones, Migraciones/
│  │  ├─ Documentos/                       almacenamiento, hash, TextoExtractor, caché de texto, OCR
│  │  ├─ Clasificacion/                    ClasificadorDocumentos, ResolutorCliente, ResolutorPeriodo
│  │  ├─ Lectores/                         un lector por tipo (F931, LibroIva, Iibb, Bancos/*, …)
│  │  ├─ Proyeccion/                       MotorProyeccion, Ejercicios, Versiones, Control
│  │  ├─ Balance/                          EntradaBalance, MotorBalance, ImportadorBalanceAnterior
│  │  ├─ Exportacion/                      ExportadorProyeccionExcel, ExportadorBalanceExcel, TableroExcel
│  │  ├─ Tablero/                          CalculadorTablero
│  │  ├─ Reglas/                           documentos.json, conceptos.json, columnas.json, parametros.json
│  │  ├─ Comun/                            NumeroAr (formatos AR y EN), Texto (sin acentos), Periodo
│  │  └─ ProyeccionesServiceExtensions.cs  AddProyecciones(configuration)
│  ├─ EMCYA.Proyecciones/                  (carpeta existente con bin/obj: NO SE TOCA)
│  └─ EMCYA.Web/
│     ├─ Areas/Proyecciones/
│     │  ├─ Controllers/                   Inicio, Clientes, Documentos, Balance, Tablero, Indices
│     │  └─ Views/                         _ViewStart (usa ~/Views/Shared/_Layout.cshtml), _ViewImports, Inicio, Clientes, Balance, Tablero, Indices
│     └─ wwwroot/proyecciones/             css/proyecciones.css, js/*.js
└─ tests/
   └─ EMCYA.Modulos.Proyecciones.Tests/    xUnit; carpetas Lectores, Proyeccion, Balance, Tablero, Integracion, Paridad
```

**Enganches en código existente (todo lo demás es nuevo):**

| Archivo | Cambio |
|---|---|
| `EMCYA.slnx` | Dos proyectos nuevos. |
| `EMCYA.Web.csproj` | `ProjectReference` a `EMCYA.Modulos.Proyecciones`. |
| `Dockerfile` | `COPY` del `.csproj` nuevo antes de `dotnet restore`. |
| `Program.cs` | `builder.Services.AddProyecciones(builder.Configuration);` |
| `Views/Shared/_Layout.cshtml` | Un `<li class="submenu">` "Proyecciones" (ícono `fe fe-trending-up`) con "Cargar documentos", "Clientes", "Tablero de faltantes" e "Índices FACPCE", visible solo para Admin y Colaborador (`User.IsInRole`). Unas 20 líneas, sin tocar los ítems existentes. |
| `Views/Clients/Index.cshtml` | Un ícono de acción "Proyecciones" por fila (enlace a la ficha del módulo). |

## 4. Modelo de datos

Prefijo `proy_`, snake_case, `numeric(18,2)` para importes, `DateOnly` para períodos (primer día del mes), enums como texto. Todas las claves a `clients` son `ON DELETE RESTRICT`.

```mermaid
erDiagram
  clients ||--o| proy_clientes_config : "1 a 1"
  clients ||--o{ proy_ejercicios : tiene
  clients ||--o{ proy_documentos : sube
  clients ||--o{ proy_cuentas_bancarias : tiene
  proy_ejercicios ||--o{ proy_celdas : "renglon del mes"
  proy_ejercicios ||--o{ proy_saldos : "saldos al cierre"
  proy_ejercicios ||--o{ proy_retenciones : tiene
  proy_ejercicios ||--o{ proy_planes_pago : tiene
  proy_planes_pago ||--o{ proy_plan_cuotas : tiene
  proy_ejercicios ||--o{ proy_prestamos : tiene
  proy_prestamos ||--o{ proy_prestamo_cuotas : tiene
  proy_ejercicios ||--o{ proy_inversiones : tiene
  proy_ejercicios ||--o{ proy_bienes_uso_mov : "altas y bajas"
  proy_ejercicios ||--o{ proy_datos_balance : "clave y valor"
  proy_ejercicios ||--o{ proy_balances : genera
  proy_ejercicios ||--o{ proy_versiones : "copias"
  proy_ejercicios ||--o{ proy_cargas : historial
  proy_documentos ||--o{ proy_celdas : "origen"
  proy_cuentas_bancarias ||--o{ proy_banco_meses : tiene
  proy_cuentas_bancarias ||--o{ proy_banco_movimientos : tiene
  proy_documentos }o--|| proy_textos_documento : "hash y version"
```

### 4.1 Tablas

| Tabla | Columnas principales | Notas |
|---|---|---|
| `proy_clientes_config` | `client_id` (PK, FK `clients`), `mes_cierre` (1–12), `alias_carpeta` (60), `creado_en`, `actualizado_en` | Lo que `clients` no tiene. Se crea al primer uso (R9.3). La lista de clientes sale de `clients`. |
| `proy_ejercicios` | `id`, `client_id`, `anio_cierre`, `mes_cierre` (copia), `nombre`, `estado` (Abierto/Cerrado), `cerrado_en`, `cerrado_por` | Único `(client_id, anio_cierre)`. Los 12 meses se calculan, no se guardan. |
| `proy_celdas` | `id`, `ejercicio_id`, `periodo`, `columna` (código lógico), `importe`, `origen` (Documento/Manual), `documento_id` (FK null), `cuenta` (texto de la fórmula usada), `aviso` | Único `(ejercicio_id, periodo, columna)`. Reemplaza las celdas y el comentario de la planilla. Los totales (O, P) se calculan. |
| `proy_documentos` | `id`, `client_id`, `ejercicio_id` (null), `tipo`, `periodo`, `sha256` (64), `nombre_original`, `nombre_estandar`, `ruta`, `bytes`, `secuencia` (rectificativa), `estado` (Cargado, SinClasificar, FueraDePeriodo, Reemplazado, Borrado), `motivo`, `usuario_email`, `subido_en`, `procesado_en`, `resumen` (jsonb) | Índice único parcial `(client_id, sha256)` donde `estado <> 'Borrado'`. |
| `proy_textos_documento` | `sha256`, `version_extractor`, `texto`, `paginas`, `usa_ocr`, `creado_en` | PK `(sha256, version_extractor)`. Es la caché del punto 7. |
| `proy_cargas` | `id`, `client_id`, `ejercicio_id`, `periodo`, `resultado`, `celdas_escritas`, `avisos` (jsonb), `control`, `informe` (texto), `documentos` (jsonb), `version_id`, `usuario_email`, `fecha` | Reemplaza `HISTORIAL_CARGAS.csv` y `informe_AAAA-MM.txt`. |
| `proy_versiones` | `id`, `client_id`, `ejercicio_id` (null), `tipo`, `descripcion`, `contenido` (bytea, JSON comprimido), `usuario_email`, `creado_en` | Después de cada alta se borran las más viejas hasta dejar 10 (AC-12). |
| `proy_cuentas_bancarias` | `id`, `client_id`, `banco`, `cbu` (22), `moneda` (ARS/USD), `titulo_bloque` | Único `(client_id, cbu)`. |
| `proy_banco_meses` | `id`, `cuenta_id`, `periodo`, `debitos_25413`, `creditos_25413`, `comisiones`, `intereses`, `intereses_ganados`, `saldo_final` (null), `documento_id` | Único `(cuenta_id, periodo)`. |
| `proy_banco_movimientos` | `id`, `cuenta_id`, `fecha`, `concepto`, `importe`, `categoria` (Comision, Interes, InteresGanado, Prestamo), `huella` (hash de la línea) | Solo los movimientos que importan. Sirve para el punto 11 (comparar renglón por renglón) y para las cuotas de préstamos. |
| `proy_retenciones` | `id`, `ejercicio_id`, `fecha`, `impuesto`, `tipo`, `regimen`, `cuit_agente`, `nro_certificado`, `comprobante`, `nro_comprobante`, `fecha_comprobante`, `importe`, `documento_id` | Único `(ejercicio_id, cuit_agente, nro_certificado, importe)`. |
| `proy_planes_pago` | `id`, `ejercicio_id`, `nro_plan`, `consolidacion`, `situacion_arca`, `estado_usuario`, `deuda_consolidada`, `cuotas`, `cuotas_pagas_al_cierre`, `cuotas_vencidas_impagas`, `capital_corriente`, `capital_no_corriente`, `interes_financiero`, `interes_resarcitorio`, `posible_caduco`, `documento_id` | `estado_usuario` se conserva entre cargas. |
| `proy_plan_cuotas` | `id`, `plan_id`, `nro_cuota`, `vencimiento`, `capital`, `interes`, `fecha_pago`, `importe_pagado` | Para recalcular la deuda con la fecha de cierre. |
| `proy_prestamos` | `id`, `ejercicio_id`, `banco`, `nro_prestamo`, `fecha_alta`, `monto`, `tasa`, `capital_corriente`, `capital_no_corriente`, `intereses_pagados`, `cuotas_vencidas_impagas`, `carga_manual` (bool), `documento_id` | Los campos completados a mano no se pisan al recargar (R2.7.4). |
| `proy_prestamo_cuotas` | `id`, `prestamo_id`, `nro_cuota`, `vencimiento`, `capital`, `interes`, `pagada` | Del cronograma. |
| `proy_inversiones` | `id`, `ejercicio_id`, `entidad`, `cuenta`, `fondo`, `cuotapartes`, `valor_cuotaparte`, `importe`, `documento_id`, `manual` (bool) | FCI de Santander y BBVA del mes de cierre. Un plazo fijo se agrega a mano. |
| `proy_saldos` | `id`, `ejercicio_id`, `tipo` (Proveedor, Cliente, Tarjeta, ChequeCobrar, ChequePagar, Anticipo), `cuit`, `codigo`, `nombre`, `importe`, `fecha`, `fecha_pago`, `orden`, `documento_id` | Una tabla para todos los listados. Al recargar un listado se reemplazan todas sus filas (punto 13). |
| `proy_bienes_uso_mov` | `id`, `ejercicio_id`, `periodo`, `rubro`, `tipo` (Alta/Baja), `importe` | Reemplaza la hoja BS USO (carga a mano). |
| `proy_datos_balance` | `id`, `ejercicio_id`, `clave`, `valor` (texto), `origen`, `actualizado_en` | Único `(ejercicio_id, clave)`. Es la hoja `DATOS_BALANCE.xlsx` (unas 100 claves: `razon`, `cuit`, `responsable`, `pct_dyc_gasto`, `bienes_cambio`, `efectivo`, cifras del balance anterior…). |
| `proy_indices_facpce` | `periodo` (PK), `indice` (numeric(18,6)), `actualizado_por`, `actualizado_en` | Global, no por cliente. |
| `proy_balances` | `id`, `ejercicio_id`, `unidad` (Ajustado/Nominal), `ruta`, `huella_entradas`, `avisos` (jsonb), `controles` (jsonb), `generado_en`, `generado_por` | `huella_entradas` permite saber si el balance "quedó viejo". |

Cada tabla tiene `id` serial como las existentes. Los códigos de `proy_celdas.columna` se corresponden con las letras de la planilla:

| Código | Col. | Cuenta (códigos de concepto) | Documento |
|---|---|---|---|
| `VTA_GRAVADAS` | B | suma de `VTA_NETO_*` (incluye 0 %) | Libro IVA |
| `VTA_EXENTAS` | C | `VTA_EXENTO + VTA_NO_GRAV` | Libro IVA |
| `CPA_21`, `CPA_105`, `CPA_27`, `CPA_0` | D, E, F, G | `CPA_NETO_21`, `CPA_NETO_105 − altas de bienes de uso`, `CPA_NETO_27`, `CPA_NETO_0` | Libro IVA |
| `CPA_FAC_C` | H | `CPA_EXENTAS − CPA_EXENTAS_NC + CPA_NO_CF` | Libro IVA |
| `BRUTO` | I | `F931_REM1` | F.931 |
| `NO_REM` | J | `F931_NO_REM` | F.931 borrador |
| `CONTRIB` | K | `351 + 352 + 360 + 312 + 028` | F.931 |
| `SP` | L | `SP_TOTAL` | F.621 |
| `IIBB` | M | `IIBB_DETERMINADO` | F.611 / CM03 |
| `TEM_THYS` | N | `TEM_TOTAL` | DDJJ municipal |
| `DTO_814` | R | `CPA_DTO814 + CPA_DTO814_2001` | Libro IVA |
| `CIERRE_301/351/302/352/312/028/360/935` | D22–D29 | `F931_nnn` | F.931 del mes de cierre |
| `IIBB_A_FAVOR`, `IVA_SALDO`, `IVA_LIBRE_DISP` | D36, D33, D34 | `IIBB_A_FAVOR`, `IVA_SALDO_TECNICO_*`, `IVA_SALDO_LIBRE_DISP` | CM03 / F.2051 de cierre |

Las columnas de bancos (25.413, comisiones, intereses) no se guardan en `proy_celdas`: la vista de la proyección las suma desde `proy_banco_meses`. La lista exacta de cuentas sale de la hoja COLUMNAS de `configuracion.xlsx`, que se convierte a `columnas.json`.

### 4.2 Migración
- Una migración inicial `Proyecciones_Inicial` en el contexto propio. Crea solo tablas `proy_*`.
- Se entrega `dotnet ef migrations script --idempotent -c ProyeccionesDbContext` para aplicarla en producción.
- `Client` se declara en el contexto con `ToTable("clients", t => t.ExcludeFromMigrations())`.
- Antes de aplicar en producción: hacer copia de la base (el repo no aplica migraciones solo).

## 5. Flujo de carga de un documento

```mermaid
sequenceDiagram
  participant U as Usuario
  participant C as DocumentosController
  participant S as ServicioCarga
  participant X as TextoExtractor
  participant K as Clasificador
  participant L as Lector por tipo
  participant M as MotorProyeccion
  participant DB as PostgreSQL
  U->>C: POST un archivo (cliente, ejercicio elegido)
  C->>S: Procesar(archivo, clienteId, ejercicioElegido)
  S->>S: validar extensión, firma y tamaño; calcular SHA-256
  S->>X: ObtenerTexto(sha256, versionExtractor)
  X->>DB: buscar en proy_textos_documento
  X-->>S: texto (PdfPig u OCR si no hay texto)
  S->>K: Clasificar(texto, nombre) → tipo, período, CUIT/CBU
  S->>S: ResolverCliente y ValidarPeriodo (R4.8)
  S->>DB: BEGIN + pg_advisory_xact_lock(cliente)
  S->>DB: guardar versión (R1.5)
  S->>L: Leer(texto) → conceptos con valor
  L-->>S: lista de (código, importe, fuente)
  S->>M: AplicarMes(ejercicio, período, conceptos)
  M->>DB: upsert proy_celdas, tablas auxiliares
  S->>S: control de totales (releer y comparar)
  S->>DB: guardar documento, carga e informe + COMMIT
  S-->>C: ResultadoCarga (estado, avisos, control)
  C-->>U: JSON para la pantalla
```

Reglas del flujo:
- El orden de reconocimiento es: bancos, retenciones, F.931, Libro IVA, IIBB, SP, TEM, F.2051, planillas de saldos, constancia, registral (R1.2). Cada tipo tiene su reconocedor en `documentos.json` (texto del nombre, texto del contenido, obligatorio mensual).
- Se compara siempre **sin acentos y en minúsculas**. Una función `Texto.Normalizar` hace la conversión una sola vez.
- Los importes pasan por `NumeroAr.Parsear(texto, formato)`. El formato (argentino, inglés) lo decide el lector. Nunca se infiere por el valor.
- Si algo falla dentro de la transacción, no se escribe nada y el documento queda con estado "Error" y el motivo.
- Un archivo repetido (mismo hash del mismo cliente) no crea otro registro y vuelve a ejecutar el paso "AplicarMes" con los documentos del mes (R1.3).
- Un documento que trae varios meses (Mis Retenciones) se asigna al mes de su última retención.
- El cliente se resuelve así: primero el elegido por el usuario; si no hay, el CUIT del documento contra `clients.arca` (solo dígitos); si no, el CBU contra `proy_cuentas_bancarias`.

## 6. Lectura de documentos

| Tipo | Entrada | Lector | Lo que produce |
|---|---|---|---|
| F.931 (borrador e impreso) | PDF, HTML | `LectorF931` | `F931_REM1`, `_REM9`, `_REM10`, `_NO_REM`, `_301/302/351/352/360/312/028/935`, secuencia |
| Libro IVA Digital | ZIP (CSV + XML) | `LectorLibroIva` | `VTA_*`, `CPA_*`, `CPA_DTO814*` |
| IIBB F.611 | PDF | `LectorIibbTucuman` | `IIBB_DETERMINADO` (renglón de dos importes), saldo a favor |
| IIBB CM03 | PDF | `LectorIibbCm03` | `IIBB_DETERMINADO` (fila TOTALES), `IIBB_A_FAVOR` |
| IIBB Catamarca F.5563 | PDF | `LectorIibbCatamarca` | igual que arriba |
| Salud Pública F.621 | PDF | `LectorSaludPublica` | `SP_TOTAL` (renglón X) |
| TEM / THYS | PDF | `LectorTem` | `TEM_TOTAL`, período |
| DDJJ IVA F.2051 | PDF | `LectorIvaDdjj` | `IVA_SALDO_*`, `IVA_SALDO_LIBRE_DISP` |
| Mis Retenciones | PDF, CSV, XLS, XLSX | `LectorRetenciones` | filas de `proy_retenciones` |
| Extractos (8 bancos) | PDF (texto u OCR) | `Bancos/LectorBbva`, `…Galicia`, `…Santander`, `…Macro`, `…Nacion`, `…Credicoop`, `…Supervielle`, `…Hipotecario` sobre una base `LectorBancoBase` | `proy_banco_meses` y `proy_banco_movimientos` |
| Planes de pago | PDF (plan de cuotas y detalle de pagos) | `LectorPlanesPago` | `proy_planes_pago` y `proy_plan_cuotas` |
| Proveedores, clientes, tarjetas, cheques, anticipos | XLSX, XLS | `LectorSaldos` | `proy_saldos` |
| Cronograma y alta de préstamos | PDF, XLSX | `LectorPrestamos` | `proy_prestamos` y `proy_prestamo_cuotas` |
| FCI (Santander, BBVA) | PDF | `LectorFci` | `proy_inversiones` |
| Constancia de inscripción | PDF | `LectorConstancia` | razón social, CUIT, mes de cierre |
| Resumen registral | PDF con posiciones | `LectorRegistral` | datos de la sociedad |
| Balance anterior | XLSX, XLS, PDF (texto u OCR) | `ImportadorBalanceAnterior` | claves de `proy_datos_balance` + informe |

Contrato común: `ILectorDocumento { TipoDocumento Tipo; ResultadoLectura Leer(DocumentoTexto doc, ContextoLectura ctx); }`. `ResultadoLectura` lleva los conceptos (`Codigo`, `Importe`, `Fuente`, `Aviso`), filas de las tablas auxiliares y avisos. Los lectores **no acceden a la base**: reciben texto y devuelven datos. Por eso se prueban solos.

`DocumentoTexto` guarda el texto línea por línea **y** las palabras con posición (x, y, página). Para armar las líneas se usa una tolerancia vertical de 3 pt (igual que el borrador MVC) y se valida contra el texto de pdfplumber (sección 12).

## 7. Motores

### 7.1 Motor de proyección
`MotorProyeccion.AplicarMes(ejercicio, periodo, resultados)`:
1. Evalúa cada cuenta de `columnas.json` sobre los conceptos leídos (solo `+ − * /` y paréntesis, como `calculos.py`). Un evaluador propio con prueba de que rechaza cualquier otra cosa.
2. Hace `upsert` de la celda `(ejercicio, periodo, columna)`. Si la celda es `Manual`, no la pisa (R1.15, AC-9b).
3. Guarda por celda el documento de origen y la cuenta usada.
4. Las columnas "solo en mes de cierre" se escriben únicamente si el período es el mes de cierre.
5. Una columna sin documento queda vacía con aviso, nunca en cero estimado (R1.8.2).

### 7.2 Ejercicios y períodos
Funciones puras en `Comun/Periodo.cs`:
- `AnioCierre(periodo, mesCierre) = periodo.Year` si `periodo.Month <= mesCierre`, y `periodo.Year + 1` si no.
- `MesesDelEjercicio(anioCierre, mesCierre)` devuelve los 12 meses.
- `ValidadorPeriodo.Validar(ejercicios, periodoDocumento, ejercicioElegido)` devuelve `Aceptado(ejercicio)` o `Rechazado(motivo)`. Motivos: `PeriodoNoEmpezado`, `AnteriorAlPrimero`, `DistintoDelElegido`.
- `EjercicioService.EmpezarSiguiente(cliente)` solo crea el siguiente al último y solo si el último tiene al menos una celda.

### 7.3 Versiones
`ServicioVersiones.Guardar(ejercicio, tipo, descripcion)` serializa celdas y tablas del ejercicio a JSON, lo comprime y lo guarda. Luego borra las más viejas hasta dejar 10. `Restaurar(versionId)` guarda primero una versión nueva y reemplaza el estado en una transacción.

### 7.4 Anexo VIII: cuadro estándar (punto 32)
Porcentajes por defecto. Se guardan en `parametros.json` y se pueden cambiar por cliente en `proy_datos_balance`.

| Renglón | Origen | Explot. | Comerc. | Adm. | Financ. |
|---|---|---|---|---|---|
| Sueldos y jornales | proyección (bruto + no rem.) | 50 % | 20 % | 30 % | – |
| Cargas sociales | proyección (contribuciones) | 50 % | 20 % | 30 % | – |
| Honorarios | a mano / comparativo | 50 % | 30 % | 20 % | – |
| Amortizaciones | Anexo III | 50 % | 20 % | 30 % | – |
| Salud pública | proyección (SP) | 50 % | 20 % | 30 % | – |
| Viáticos del personal | a mano / comparativo | 50 % | 30 % | 20 % | – |
| Compras y gastos varios | compras × (1 − % al costo) | 50 % | 30 % | 20 % | – |
| Combustibles varios | a mano / comparativo | 50 % | 30 % | 20 % | – |
| Gastos y comisiones de venta | a mano / comparativo | 50 % | 30 % | 20 % | – |
| Intereses y comisiones financieras | intereses bancarios | – | – | – | 100 % |
| Gastos varios de administración | a mano / comparativo | 50 % | 30 % | 20 % | – |
| Sindicato | a mano / comparativo | 50 % | 30 % | 20 % | – |
| Seguro – A.R.T. | a mano / comparativo | 50 % | 30 % | 20 % | – |
| Gastos bancarios | comisiones bancarias | – | – | – | 100 % |
| Imp. débitos y créditos (parte a gasto) | proyección × % a gasto | 50 % | 30 % | 20 % | – |
| Ingresos brutos | proyección (IIBB) | 50 % | 30 % | 20 % | – |
| Impuestos municipales | proyección (TEM/THYS) | 50 % | 30 % | 20 % | – |

### 7.5 Motor de balance
- **Entrada**: `ConstructorEntradaBalance` arma `EntradaBalance` desde la base: celdas del ejercicio, bancos, saldos, planes, préstamos, inversiones, bienes de uso, datos del balance, índices FACPCE y el comparativo (claves del balance anterior).
- **Motor**: `MotorBalance.Calcular(EntradaBalance, OpcionesBalance)` devuelve `ResultadoBalance` con ESP, ER, EEPN, flujo, notas, anexos III, VII y VIII, RECPAM, controles y avisos. No usa base de datos, ni Excel, ni reloj.
- **Opciones**: unidad (Ajustado o Nominal), % de compras al costo, bienes de cambio y efectivo al cierre.
- **Coeficientes**: `Coeficiente = índice(cierre) / índice(cierre anterior)`. Si faltan índices, 1. En ajustado, cada mes se reexpresa con su coeficiente (hoja PROYECC AJUSTADA).
- **Huella**: `huella_entradas` es el SHA-256 de la entrada serializada. Si cambia respecto de la guardada en `proy_balances`, el paso 6 muestra "quedó viejo".
- **Cierre**: `CerradorEjercicio` marca el ejercicio como Cerrado, y con los datos del balance ajustado (si hay los dos, el ajustado) crea las claves "ejercicio anterior" del ejercicio siguiente. Antes guarda versión. Se cierra en orden (R4.13).
- **Importador**: `ImportadorBalanceAnterior` convierte Excel o PDF a un modelo común (`BalanceLeido`) y de ahí a las claves de `proy_datos_balance`, con los controles de R6.
- **Inventario previo**: antes de portar, se hace una lista de qué calcula cada estado y anexo en `balance.py` y en `Motor/Balance.cs` del borrador. Esa lista corta las tareas de la fase 7.

### 7.6 Exportación a Excel
`ClosedXML`. Tres exportadores, todos devuelven un `Stream`:
- `ExportadorProyeccionExcel`: hojas PROYECCION (meses × columnas, totales como fórmulas `SUM`), BANCOS, RETENCIONES, PLAN DE PAGO, PROVEEDORES, CLIENTES Y CHEQUES, PRESTAMOS, INVERSIONES, BS USO. Cada celda con su comentario (documento y cuenta).
- `ExportadorBalanceExcel`: carátula, ESP, ER, EEPN, flujo, notas, anexos, CONTROL, RECPAM. **Solo valores calculados por el motor** (AC-9). Nombre `Balance <año> - <razón>.xlsx` (y `(nominal)`).
- `ExportadorTableroExcel`.
- Todo texto que viene de un documento (nombres de proveedores, etc.) que empieza con `=`, `+`, `-` o `@` se escribe como texto para evitar inyección de fórmulas.
- Formato de número `#.##0,00` con cultura `es-AR`. Letra de importes mínimo 12, columnas autoajustadas (parámetro `LETRA_NUMEROS`).

### 7.7 Tablero
`CalculadorTablero.Calcular(clientes, desde, hasta)` es una función pura sobre un modelo `(cliente, mes) → documentos presentes`. Reglas de R8. El controlador arma el modelo con **una sola consulta** sobre `clients`, `proy_documentos` y `proy_cargas` para todos los clientes.

## 8. Controladores y vistas

Todos con `[Area("Proyecciones")]`, `[Authorize(Policy = "Proyecciones")]` (Admin y Colaborador), `[AutoValidateAntiforgeryToken]` y rutas por atributo bajo `/proyecciones`. Un `BaseProyeccionesController` define `ViewData["ActiveMenu"] = "Proyecciones"` (para que el layout de EMCYA marque el submenú) y `ViewData["ActiveSub"]` con la opción activa. Todas las vistas usan el `_Layout.cshtml` de EMCYA.

| Pantalla | Ruta | Controlador | Vista | Equivale a (captura) |
|---|---|---|---|---|
| Cargar documentos | `GET /proyecciones` | `Inicio` | `Inicio/Index` | Pantalla principal: zona de arrastre, selector de cliente ("Que el sistema lo detecte solo (por CUIT, CBU o nombre)"), tarjetas "N clientes con meses pendientes", "N clientes en el sistema, M todavía sin documentos" y "Próximos cierres", y debajo la lista de clientes. |
| Clientes | `GET /proyecciones/clientes` | `Clientes` | `Clientes/Index` | Lista con buscador, orden, filtros (Todos, Con pendientes, Sin documentos), CUIT con "Copiar", barra de 12 meses del cierre, estado, última carga y archivos. Sale de `clients`. |
| Ficha del cliente | `GET /proyecciones/clientes/{id}?ejercicio=` | `Clientes` | `Clientes/Ficha` | Encabezado (CUIT con "Copiar", cierre, carpeta), pestaña por período, tarjeta "Cargar documentos de este cliente", tarjeta "Balance" (8 pasos), "Corregir o rehacer", "Archivos del cliente". |
| Acciones de la ficha | `POST …/nuevo-periodo`, `…/mes-cierre`, `…/meses/{aaaa-mm}/recargar`, `…/meses/{aaaa-mm}/borrar`, `…/versiones/{id}/restaurar` | `Clientes` | modales | "Corregir o rehacer". |
| Subir un archivo | `POST /proyecciones/documentos/subir` | `Documentos` | JSON | Zona de arrastre. Un archivo por request. |
| Descargar o borrar documento | `GET …/documentos/{id}/descargar`, `POST …/documentos/{id}/borrar` | `Documentos` | — | Lista "Archivos del cliente". |
| Estado de planes, bienes de uso, préstamos e inversiones | `POST …/planes/{id}/estado`, `POST …/bienes-uso`, `POST …/prestamos/{id}`, `POST …/inversiones` | `Clientes` | modal o grilla | Hojas PLAN DE PAGO, BS USO, PRESTAMOS e INVERSIONES. |
| Balance paso a paso | `GET /proyecciones/clientes/{id}/balance?ejercicio=` | `Balance` | `Balance/Pasos` | Los 8 pasos con anclas. |
| Pasos del balance | `POST …/balance/indice`, `…/datos`, `…/anterior`, `…/generar`, `…/cerrar`, `GET …/balance/descargar` | `Balance` | formularios | Pasos 3 a 8. |
| Índices FACPCE | `GET /proyecciones/indices` | `Indices` | `Indices/Index` | Tabla global de índices. |
| Tablero | `GET /proyecciones/tablero?hasta=&meses=`, `GET …/tablero/excel` | `Tablero` | `Tablero/Index` | Cuadrícula cliente × mes, barra de navegación, "Descargar en Excel", "Actualizar". |

Los controladores solo validan la entrada, llaman a servicios del módulo y devuelven un modelo. No contienen reglas de negocio.

## 9. Estética

Decisiones del estudio: el módulo usa **el mismo `_Layout.cshtml` de EMCYA** con un ítem nuevo en el menú (AC-1b), y **la estética de las capturas dentro del área de contenido** (AC-1).

**Marco (de EMCYA, sin cambios):**
- Encabezado, menú lateral, buscador del encabezado, usuario y "Logout" son los de EMCYA.
- `Areas/Proyecciones/Views/_ViewStart.cshtml` apunta a `~/Views/Shared/_Layout.cshtml`.
- Submenú nuevo en el menú lateral, debajo de "Laboral", con el mismo marcado `<li class="submenu">`:

```
Proyecciones  (fe fe-trending-up)
  ├─ Cargar documentos
  ├─ Clientes
  ├─ Tablero de faltantes
  └─ Índices FACPCE
```

- El menú lateral propio de las capturas (sello, secciones Cargas / Clientes / Control, pie "Funciona solo en esta computadora") y su barra superior **no se usan**. El buscador "Buscar cliente o CUIT" pasa al encabezado de la página "Clientes" del módulo.

**Contenido (de las capturas):**
- Cada vista envuelve su contenido en `<div class="proy">` y carga `~/proyecciones/css/proyecciones.css` con `@section Styles`. Todas las reglas del CSS empiezan con `.proy`, así no tocan el menú ni las otras pantallas, y las de EMCYA (Bootstrap y `style.css`) no las pisan.
- `proyecciones.css` sale de juntar `site.css`, `inicio.css`, `cliente.css` y `tablero.css` del borrador MVC, **sin** las reglas del marco (`.lateral`, `.marca`, `.contenido`, `.barra-sup`, `.menu-btn`, `.usuario`, `body`).
- **Paleta (de `site.css`)** como variables dentro de `.proy`: carmín `#C0263F` (acento, mes de cierre, ítem activo), carmín oscuro `#7A1014`, pizarra `#3B4A5C` (botones principales como "Procesar" y "Actualizar"), texto `#566A7F`, líneas `#E7E9ED`, fondo claro `#F3F4F7`, éxito `#1E9E5A` / `#E5F7EC`, aviso `#B26B00` / `#FFF4E0`, error `#D63A3A` / `#FDECEC`, radio 8 px.
- **Tipografía:** Public Sans solo dentro de `.proy`, servida desde `wwwroot/proyecciones/fonts/` (no desde Google Fonts, para no depender de internet ni de un CDN externo). El menú de EMCYA conserva su fuente.
- **Componentes de las capturas:**
  - Aviso amarillo superior ("Antes de procesar…"): se reemplaza el texto por avisos que tienen sentido en la web (por ejemplo, el período elegido).
  - Zona de arrastre "Arrastrá los archivos acá o hacé clic para elegirlos", selector de cliente "Que el sistema lo detecte solo (por CUIT, CBU o nombre)" y botón "Procesar".
  - Tarjetas de resumen: "N clientes con meses pendientes", "N clientes en el sistema, M todavía sin documentos", "Próximos cierres".
  - Lista de clientes: buscador, "Ordenar por", filtros Todos / Con pendientes / Sin documentos con contador, CUIT con "Copiar", barra de 12 casilleros con el mes de cierre en carmín, insignias "Sin documentos" (gris), "N meses con pendientes" (amarillo), "Al día" (verde), última carga y cantidad de archivos.
  - Ficha del cliente: migas ("Clientes / RAZÓN SOCIAL"), etiquetas CUIT / cierre / carpeta, botones "Ver en el tablero" y "Volver", tarjeta "Cargar documentos de este cliente", tarjeta "Balance" con los 8 pasos (✓, !, ○, ·) y el botón "Armar el balance paso a paso (X de 8 listos)", bloque plegable "Corregir o rehacer", "Archivos del cliente" con buscador.
  - Tablero: barra « 12 meses antes / ‹ Mes anterior / Hasta / Mostrar / Ver / Mes siguiente › / Hoy, filtros con contadores, leyenda de colores, cuadrícula cliente × mes con celdas Cargado (verde), Falta documentación (amarillo), Hay documentos sin cargar (borde punteado), Revisar control (rosa) y triángulo carmín del mes de cierre, y columna "Pendientes" con círculo carmín.
- **Íconos:** dentro del contenido, los SVG en línea del borrador (igual que las capturas). En el menú, Feather como el resto de EMCYA.
- **Scripts:** `lista-clientes.js`, `tablero.js` y `archivos.js` del borrador, adaptados a las rutas nuevas y cargados con `@section Scripts`. No usan jQuery. El `site.js` del borrador (abre y cierra su menú lateral) no se usa.
- **Mensajes:** el resultado de cada acción usa Notyf, que ya carga el layout de EMCYA.
- **Textos:** rioplatense. Ejemplos: "Arrastrá los archivos acá o hacé clic para elegirlos", "Elegí el período", "Revisá la hoja CONTROL", "Tocá un mes para ver el detalle".
- **Lo único que se toca de EMCYA:** el submenú en `_Layout.cshtml` y un ícono en la lista de clientes.

## 10. Librerías

| Necesidad | Librería | Por qué | Alternativa descartada |
|---|---|---|---|
| Texto de PDF con posición de palabras | **UglyToad.PdfPig** (Apache-2.0, solo .NET) | Da cada palabra con su caja. Hace falta para el resumen registral y el balance anterior en PDF. Corre igual en Windows y Linux, sin librerías nativas. | iText7 (AGPL, ya en el repo). `Docnet.Core` solo da texto plano. |
| Leer y escribir `.xlsx` | **ClosedXML** (MIT) | Lee y escribe con formato y comentarios. Cumple lo que hacía openpyxl. | EPPlus 7.5.4 (ya en el repo): licencia Polyform Noncommercial desde la v5, hay que verificar si el estudio tiene licencia. |
| Leer `.xls` (Mis Retenciones) | **ExcelDataReader** (MIT) | Lee el formato viejo sin Excel instalado. Necesita `System.Text.Encoding.CodePages`. | Convertir con Excel (no hay Excel en el servidor). |
| OCR | **Tesseract** (programa) invocado con `Process`, idioma `spa` | Igual que `pytesseract` (que también llama al programa). Evita los problemas de los *wrappers* nativos en Linux. Se instala en la imagen con `apt-get install tesseract-ocr tesseract-ocr-spa`. | Paquete NuGet `Tesseract` (binarios nativos). |
| PDF a imagen (para OCR) | **Docnet.Core 2.6.0** (ya usada en `Application`) | Ya está en la imagen, no suma otro PDFium. | `PDFtoImage` (trae otro PDFium: dos librerías nativas iguales). |
| HTML del F.931 guardado | **HtmlAgilityPack** (MIT) o AngleSharp (MIT) | Extrae el texto sin regex sobre HTML. | Regex. |
| ZIP del Libro IVA | `System.IO.Compression` | Ya viene en .NET. Se limita cantidad y tamaño de entradas. | — |
| Pruebas | **xUnit** + asserts propios (`AssertImporte(esperado, real, 0,01m)`) | FluentAssertions es comercial desde la v8. | — |
| Pruebas con base | **Testcontainers.PostgreSql** (MIT) | Prueba contra PostgreSQL real (índices parciales, jsonb). EF InMemory no los respeta. Requiere Docker en la PC de desarrollo (AC-17). | InMemory, SQLite. |

Todos los importes son `decimal`. El Python usa `float`: las pruebas comparan con tolerancia de 0,01. Redondeo `MidpointRounding.AwayFromZero` a 2 decimales al guardar **[a confirmar con el estudio si el Python redondea de otra forma]**.

## 11. Seguridad, concurrencia y despliegue

- **Acceso:** política `Proyecciones` = rol Admin o Colaborador. Se registra en `AddProyecciones` con `AddAuthorization`, sin tocar la configuración de autenticación existente. Un rol Cliente recibe acceso denegado.
- **Identidad en la auditoría:** se guarda el email del claim, no solo el `NameIdentifier` (puede ser un `users.id` o un `clients.id`).
- **Archivos subidos:** lista blanca de extensiones (`.pdf .xlsx .xls .xlsm .csv .zip .htm .html`), verificación de la firma (magic bytes), nombre normalizado (nunca se usa el nombre original en la ruta), límite de 20 MB. El ZIP se lee en memoria con tope de entradas y tamaño descomprimido.
- **Fuera de `wwwroot`:** `{FileUpload:StoragePath}/proyecciones/…`. En producción es `/app/archivos_clientes/…`.
- **Concurrencia:** `pg_advisory_xact_lock(hashtext('proy:' || client_id))` al inicio de la transacción de cada carga. Dos cargas del mismo cliente se hacen una después de la otra. Clientes distintos van en paralelo.
- **Datos personales:** los logs llevan ids y tipos de documento, no importes ni nombres de proveedores.
- **Imagen Docker:** agregar el `COPY` del `.csproj` y `apt-get install tesseract-ocr tesseract-ocr-spa`. Comprobar que `new CultureInfo("es-AR")` funciona en el contenedor (ICU presente, `InvariantGlobalization` desactivado).
- **Eliminar un cliente:** las claves a `clients` son `RESTRICT`. Si se elimina desde la pantalla Clientes un cliente con proyecciones, la base lo rechaza (AC-23).
- **Carpeta de pruebas:** `/srv/emcya/pruebas-proyecciones/`, no montada en el contenedor web, con permisos de lectura solo para quien corre las pruebas (12.1). Contiene datos reales de clientes.

## 12. Estrategia de pruebas

Cada punto con "Para verificar" tiene una clase de prueba. Los importes esperados están en `requirements.md` y se copian a las pruebas.

| Punto | Requisito | Prueba | Fixture |
|---|---|---|---|
| 1 | R1.8 | `SaludPublicaTests` (ROJOFA ago-26 = 154.054,97) | F.621 ROJOFA |
| 2 | R1.9 | `IibbTucumanTests` (13 meses de ROJOFA) | F.611 ROJOFA |
| 3 | R1.6 | `F931ImpresoTests` (12 meses + total 27.368.601) | F.931 ROJOFA |
| 4 | R1.10 | `TemTests` (DEL RIO FERNANDO 01/2026) | TEM DEL RIO |
| 5 | R1.3 | `ReprocesoPorHashTests` (no duplica importes) | cualquiera |
| 6 | R1.2 | `ClasificadorTests` (9 extractos Hipotecario de STAMP) | extractos STAMP |
| 7 | R1.4 | `CacheTextoTests` (segunda lectura < 1 s) | extractos ROJOFA |
| 8 | R1.5 | `VersionesTests` (queda 10) | — |
| 9 | R2.2 | `BbvaVariasCuentasTests` | extracto BBVA ROJOFA |
| 10 | R2.3 | `ComisionesTests` (12 meses + intereses 09/25) | extractos BBVA ROJOFA |
| 11 | R2.4 | `CargosMesAnteriorTests` (ene-26 = 99.600) | extractos BBVA ROJOFA |
| 12 | R2.5 | `HipotecarioTests` (10 meses) | extractos STAMP |
| 13 | R3.2 | `ProveedoresTests` (ROJOFA 15 / STAMP 38) | planillas |
| 14 | R3.4 | `TarjetasTests` (4.818.990) | planilla ROJOFA |
| 15, 16 | R3.5 | `ListadosSinCuitTests` (STAMP 12 y 38) | planillas STAMP |
| 17 | R3.7 | `PlanesPagoTests` (116.842.659,52) | planes STAMP |
| 18 | R5.1 | `PasosBalanceTests` | datos en base |
| 19 | R5.2 | `IndiceFacpceTests` (12.790,5 sí; 1.279.050 no) | — |
| 20 | R5.3 | `UnidadMedidaTests` (33.126.023,98 / 44.236.880,96) | ROJOFA |
| 21 | R5.4 | `ComprasAlCostoTests` | ROJOFA |
| 22, 23 | R5.5 | `BienesCambioEfectivoTests` | STAMP |
| 24 | R5.6 | `DocumentosBalanceTests` (borrado y `../`) | — |
| 25, 26, 27 | R6 | `BalanceAnteriorExcelTests`, `…PdfTests` | balance anterior ROJOFA, STAMP |
| 28 | R7.2 | `ComparativosTests` (coef. 1,3354) | ROJOFA |
| 29 | R7.3 | `AnexoIIITests` | ROJOFA |
| 30, 31 | R7.4, R7.5 | `AnexoVIITests` | ROJOFA |
| 32 | R7.6 | `AnexoVIIITests` | ROJOFA |
| 33 | R7.7 | `RemuneracionesNetasTests` | STAMP |
| 36, 37 | R8 | `TableroTests` | datos en base |
| — | R4 | `EjerciciosTests` (año de cierre, rechazos, siguiente período) | — |
| — | R2.7 | `PrestamosTests` (hoja PRESTAMOS), `FciTests` (hoja INVERSIONES) | préstamo BBVA de FD DIAGNOSTICS; FCI de JRB LOGISTICA al 30-04-2026 |
| — | R1.1.2 | `IibbCatamarcaTests` (contra su proyección de referencia) | F.5563 de COMISA |
| — | R1.7 | `LibroIvaTests` (columnas B a H y R, contra la proyección de referencia) | Libro IVA ROJOFA y STAMP |

Capas de prueba:
1. **Unitarias**: lectores, normalización, evaluador de cuentas, período. Corren con texto de fixtures, sin base ni PDF.
2. **Texto de referencia (*golden*)**: un script Python de una sola vez guarda el texto que da pdfplumber para cada PDF de la carpeta de pruebas, en `referencia_texto/`. Una prueba compara las líneas de PdfPig con ese texto y falla si cambia un importe o un título. Es la protección contra el mayor riesgo del cambio de librería. La caché `salida/_texto_cache` del Python (956 archivos) no sirve para esto: su clave es `sha1(pdf + versión de pdfplumber)` y se armó con otra versión que la instalada (0.11.11); ninguno de los 267 PDF de ROJOFA, STAMP, DEL RIO FERNANDO y JRB coincide.
3. **Integración**: carga de punta a punta contra PostgreSQL (Testcontainers) con un cliente y un documento.
4. **Paridad**: reprocesa los documentos de ROJOFA, STAMP, DEL RIO (5 clientes) y JRB LOGISTICA y compara cada celda con las proyecciones y balances de referencia (valores). JRB no tiene "Para verificar" propio (el documento parte10 se descartó, AC-3), así que su único control es esta comparación. Solo se ejecuta si existe `EMCYA_FIXTURES_DIR`.
5. **Sintéticas**: documentos inventados (como `crear_documentos_prueba.py`) dentro del repo para que cualquier desarrollador pueda correr lo básico sin la carpeta del servidor.

### 12.1 Carpeta de pruebas en el servidor (AC-16)

**Ruta:** `/srv/emcya/pruebas-proyecciones/` en el servidor de EMCYA (fuera de los volúmenes que usa la aplicación). Variable: `EMCYA_FIXTURES_DIR=/srv/emcya/pruebas-proyecciones`.

**Estructura:** copia la de `entrada/` y `salida/` del sistema Python, así el estudio solo copia carpetas.

```
/srv/emcya/pruebas-proyecciones/
├─ LEEME.txt                         qué hay, de dónde salió y cómo actualizarlo
├─ VERSION.txt                       fecha de la última actualización y quién la hizo
├─ entrada/                          documentos originales (sin _BORRADOS ni _reemplazados)
│  ├─ ROJOFA/AAAA-MM/…
│  ├─ STAMP/AAAA-MM/…                incluye STAMP/BALANCE_ANTERIOR/Balance 2025.xlsx
│  ├─ DELRIOFEDERICO/ DELRIOFERNANDO/ DELRIOJAVIER/ DELRIOJAVIEREDUARDO/ DELRIOMLAURA/
│  ├─ JRB_LOGISTICA/AAAA-MM/…        incluye los PDF de FCI de 2026-04 y BALANCE_ANTERIOR/
│  ├─ COMISA/AAAA-MM/…               F.5563 de IIBB Catamarca
│  └─ FD_DIAGNOSTICS/2026-05/…       alta, detalle de cuotas y planilla del préstamo BBVA
├─ balance_anterior/
│  ├─ ROJOFA/                        balance anterior en PDF y en Excel
│  └─ STAMP/                         balance anterior en PDF (el Excel ya está en entrada/)
├─ datos_balance/<CLIENTE>/          DATOS_BALANCE*.xlsx de cada cliente
├─ salida/<CLIENTE>/                 Proyeccion <año> - <EMPRESA>.xlsx y Balance <año> - <EMPRESA>.xlsx de referencia
├─ plantillas/                       configuracion.xlsx, indices_facpce.xlsx
└─ referencia_texto/<sha256>.txt     texto de pdfplumber (lo genera la tarea 0.5)
```

Volumen aproximado de `entrada/` medido en esta PC: ROJOFA 12 MB, STAMP 24 MB, los 5 DEL RIO 38 MB, JRB 4 MB, COMISA 7 MB, FD DIAGNOSTICS menos de 16 MB. Total cerca de 100 MB.

**Quién la mantiene y quién la lee:**

| Rol | Quién | Permiso | Cómo |
|---|---|---|---|
| Mantiene | El estudio (quien arma las reglas y las planillas de referencia) | escritura | SFTP con una cuenta propia, `pruebas-proy-carga`. Actualiza `VERSION.txt` en cada cambio. |
| Lee | La cuenta del servidor que corre las pruebas (el desarrollador) | solo lectura | `docker run --rm -v /srv/emcya/pruebas-proyecciones:/fixtures:ro -e EMCYA_FIXTURES_DIR=/fixtures … mcr.microsoft.com/dotnet/sdk:10.0 dotnet test` |
| Aplicación web | Contenedor de EMCYA | **ninguno** | La carpeta no se monta en el contenedor web. |

- Permisos en el servidor: grupo `emcya-pruebas`; carpetas `2750`, archivos `0640`; dueño la cuenta de carga.
- Los documentos no salen del servidor. Una copia en una PC de desarrollo solo con autorización del estudio, y se borra al terminar.
- La carpeta no entra en git (datos reales de clientes).
- La primera vez se arma desde esta PC con un script (tarea 0.4) que copia los clientes elegidos de `sistema_proyecciones/` a la estructura de arriba y la sube por SFTP.

**Pendientes de esa carpeta:** el estudio tiene que agregar el balance anterior en PDF de ROJOFA y de STAMP, y el balance anterior de ROJOFA en Excel (en esta PC no está en `entrada/ROJOFA/`).

## 13. Riesgos

| Riesgo | Efecto | Qué se hace |
|---|---|---|
| PdfPig arma las líneas distinto que pdfplumber | Reglas por línea fallan en silencio | Pruebas *golden* de texto (sección 12) antes de portar cada lector. |
| Motor de balance (~2.300 líneas Python, ~130 KB de C# sin compilar) | Es lo más grande y lo que más se verifica | Se porta por anexos, con la prueba de cada punto primero, a partir del inventario de 7.5. |
| Balance solo con valores | Cambiar un dato exige volver a generar | El paso 6 muestra "quedó viejo" por la huella de la entrada. |
| Diferencia de débitos y créditos de ROJOFA (3,1 M contra 2,25 M) | La prueba de paridad no puede cerrar para ese renglón | Queda marcada como "a confirmar" (AC-10). No se fuerza el importe. |
| El histórico queda en Excel | Dos fuentes de datos mientras dure la transición | Importador y prueba de paridad (AC-8). |
| Migraciones manuales y scripts SQL sueltos en el repo | Desfase entre esquema real y EF | Contexto propio, script idempotente y copia de la base antes de aplicar. |
| Cultura `es-AR` en Linux | Formatos y `CultureInfo` fallan en el contenedor | Prueba en la imagen Docker desde la primera tarea. |
| OCR en Linux | Extractos escaneados sin lectura | Instalar Tesseract en la imagen. Si no se puede, el sistema los rechaza con mensaje claro (R2.6). |
| Clientes de `clients` sin CUIT en `Arca` o con otro formato | No se detectan solos | La lista los marca y se eligen a mano. |
| Roles sin control en el resto de EMCYA | Un usuario Cliente ve otras pantallas | Fuera del módulo. Se informa (AC-19). |
| Borrar un cliente con proyecciones | Error de clave foránea en la pantalla Clientes | Se informa y se decide si se agrega un mensaje claro (AC-23). |
| Float de Python contra decimal de C# | Diferencias de centavos | Tolerancia de 0,01 en pruebas y regla de redondeo explícita. |
| Datos reales de clientes en la carpeta de pruebas del servidor | Fuga de datos | No se monta en el contenedor web, permisos mínimos y pruebas en un contenedor que la monta solo lectura (12.1). |
| CSS de las capturas dentro del layout de EMCYA | Bootstrap y `style.css` de EMCYA pisan estilos del módulo, o el módulo cambia el menú | Todas las reglas bajo `.proy` y una revisión visual de cada pantalla contra su captura (tarea 2.9). |

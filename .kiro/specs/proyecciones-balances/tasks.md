# Tareas: Módulo de Proyecciones y Balances en EMCYA

Estado: **BORRADOR para aprobar**. No se ejecuta ninguna tarea hasta que apruebes `requirements.md` y `design.md`. Las respuestas del estudio a AC-1, 1b, 2, 3, 4, 5, 6, 7, 7b, 9 y 16 ya están incorporadas.

Reglas de trabajo:
- Cada tarea es chica (medio día o menos) y deja la solución compilando con las pruebas en verde.
- Las pruebas de cada tarea se escriben **antes** que el código, con los importes de `requirements.md`.
- Una tarea que depende de un punto "a confirmar" (AC-n) no se empieza hasta tener la respuesta.
- No se modifica código existente salvo los enganches de la sección 3 del diseño (tareas 0.2, 2.10 y 9.2).

---

## Fase 0. Preparación

- [ ] 0.1 Resolver los puntos que siguen abiertos antes de las fases que los usan. Ya respondidos: AC-1, AC-1b, AC-2, AC-3, AC-4, AC-5, AC-6, AC-7, AC-7b, AC-9 y AC-16. Faltan:
  - Antes de la fase 2: AC-24 (supuesto: la pantalla "Cargar documentos" para varios clientes entra).
  - Antes de la fase 5: AC-9b, AC-12, AC-13, AC-14.
  - Antes de la fase 7: AC-10, AC-11.
  - Antes de la fase 9: AC-8, AC-17, AC-20, AC-23.
  - Hecho cuando: cada AC tiene respuesta escrita en `requirements.md`.
- [ ] 0.2 Crear `src/EMCYA.Modulos.Proyecciones` y `tests/EMCYA.Modulos.Proyecciones.Tests` (net10.0, `Nullable` habilitado). **No tocar** `src/EMCYA.Proyecciones/`. Agregarlos a `EMCYA.slnx`, referenciar la biblioteca desde `EMCYA.Web.csproj` y agregar el `COPY` del `.csproj` al `Dockerfile`.
  - Hecho cuando: `dotnet build` de la solución y `docker build` terminan sin errores, y `git status` no muestra cambios en `src/EMCYA.Proyecciones/`.
  - _Requisitos: R9.1_
- [ ] 0.3 Comprobar `new CultureInfo("es-AR")` dentro de la imagen Docker (ICU presente) con una prueba mínima que formatea `1234567,89`.
  - Hecho cuando: la prueba da `1.234.567,89` en la imagen.
  - _Requisitos: R9.9, R10.11_
- [ ] 0.4 Generar la carpeta de pruebas `/srv/emcya/pruebas-proyecciones/` (`design.md` 12.1):
  - 0.4.1 Script `tools/pruebas/armar_carpeta_pruebas.ps1` (en el repo, sin datos): copia de `sistema_proyecciones/` los clientes ROJOFA, STAMP, los 5 DEL RIO, JRB_LOGISTICA, COMISA y FD_DIAGNOSTICS (`entrada/` sin `_BORRADOS` ni `_reemplazados`, `salida/` sin `_copias` ni cachés, `DATOS_BALANCE*.xlsx`, `configuracion.xlsx`, `indices_facpce.xlsx`) a una carpeta local con la estructura de 12.1, y escribe `LEEME.txt` y `VERSION.txt`. Muestra antes qué va a copiar.
  - 0.4.2 Script `tools/pruebas/preparar_servidor.sh`: crea la carpeta, el grupo `emcya-pruebas`, la cuenta de carga y los permisos (`2750` / `0640`). Lo corre quien administra el servidor, con confirmación.
  - 0.4.3 Subir la carpeta por SFTP y pedirle al estudio los PDF del balance anterior de ROJOFA y STAMP y el Excel del balance anterior de ROJOFA (`balance_anterior/`).
  - 0.4.4 Atributo de prueba `[ConDocumentosReales]` que se saltea si falta `EMCYA_FIXTURES_DIR`, y script `tools/pruebas/correr_pruebas.sh` que corre `dotnet test` en un contenedor del SDK con la carpeta montada solo lectura.
  - Hecho cuando: en el servidor, una prueba lista los archivos de `entrada/ROJOFA/` y el contenedor web no ve la carpeta.
  - _Requisitos: R10.8_
- [ ] 0.5 Script Python `tools/pruebas/exportar_texto_referencia.py` (una sola vez, en el servidor o en esta PC antes de subir): guarda el texto de pdfplumber de cada PDF de la carpeta de pruebas en `referencia_texto/<sha256>.txt`. La caché `_texto_cache` del Python no sirve (otra versión de pdfplumber, ninguna clave coincide).
  - Hecho cuando: existe el texto de referencia del F.621 de ROJOFA ago-2026.

## Fase 1. Modelo de datos

- [ ] 1.1 Comunes con pruebas: `NumeroAr.Parsear` (formato argentino `1.234.567,89`, inglés `601,283.65`, negativos con paréntesis, `9875650,50`, `9.875.650,50`, `9875650.50`), `Texto.Normalizar` (sin acentos, minúsculas) y `Periodo.AnioCierre` / `MesesDelEjercicio`.
  - Hecho cuando: pasan los casos de R4.15 y los de formato de R5.5.2.
  - _Requisitos: R4.2, R4.3, R5.5_
- [ ] 1.2 Entidades y enums del módulo (`Dominio/`): `ClienteConfig`, `Ejercicio`, `Celda`, `Documento`, `TextoDocumento`, `Carga`, `Version`, `CuentaBancaria`, `BancoMes`, `BancoMovimiento`, `Retencion`, `PlanPago`, `PlanCuota`, `Prestamo`, `PrestamoCuota`, `Inversion`, `Saldo`, `BienUsoMov`, `DatoBalance`, `IndiceFacpce`, `BalanceGenerado`.
- [ ] 1.3 `ProyeccionesDbContext` con una configuración por entidad (snake_case, prefijo `proy_`, `DateOnly`, `numeric(18,2)`, índices únicos de `design.md` 4.1) y `Client` con `ExcludeFromMigrations`. Historial de migraciones propio.
  - _Requisitos: R9.2, R9.5_
- [ ] 1.4 Migración `Proyecciones_Inicial` y script SQL idempotente. Probar con Testcontainers: se crean las tablas, las claves a `clients` son `RESTRICT` y los índices únicos funcionan.
  - Hecho cuando: la prueba de integración crea el esquema desde cero y rechaza una celda duplicada.
- [ ] 1.5 `ClienteProyeccionService`: lista de clientes activos leída de `clients`, mes de cierre y alias en `proy_clientes_config` (se crea al primer uso), búsqueda por CUIT (`Arca` solo dígitos) y por CBU. Un cliente sin mes de cierre sale con el aviso "Falta el mes de cierre".
  - Hecho cuando: la prueba encuentra un cliente por `30-71847321-3` y por `30718473213`, y lista un cliente sin configuración con el aviso.
  - _Requisitos: R1.1.4, R9.2 a R9.4_

## Fase 2. Un documento de punta a punta: Salud Pública F.621

- [ ] 2.1 `AlmacenArchivos`: validar extensión y firma, calcular SHA-256, guardar en `{StoragePath}/proyecciones/{cliente}/{hash2}/{hash}{ext}`, rechazar `..` y nombres raros.
  - _Requisitos: R10.3, R10.5_
- [ ] 2.2 `TextoExtractor` con PdfPig (líneas con tolerancia vertical de 3 pt y palabras con posición) y caché en `proy_textos_documento` (clave hash + versión).
  - Hecho cuando: el texto del F.621 de ROJOFA coincide con el de referencia de la tarea 0.5 y la segunda lectura sale de la caché.
  - _Requisitos: R1.4_
- [ ] 2.3 Reglas JSON: generar `documentos.json`, `conceptos.json` y `columnas.json` desde `configuracion.xlsx` solo para `SALUD_PUBLICA` y cargarlos. `EvaluadorCuentas` (solo `+ − * /` y paréntesis).
  - Hecho cuando: una cuenta con `__import__` o un nombre desconocido es rechazada.
  - _Requisitos: R7.1_
- [ ] 2.4 `ClasificadorDocumentos` con un solo reconocedor (F.621) y "sin clasificar" para el resto. `ResolutorCliente` (CUIT, CBU, o el elegido) y `ResolutorPeriodo`.
  - _Requisitos: R1.1_
- [ ] 2.5 `LectorSaludPublica`.
  - Hecho cuando: ROJOFA ago-2026 da **154.054,97** y un mes sin F.621 deja la columna vacía con aviso "sin documento este mes".
  - _Requisitos: R1.8_
- [ ] 2.6 `EjercicioService` y `ValidadorPeriodo`: crear el primero solo, aceptar y rechazar (no empezado, anterior al primero, distinto del elegido), empezar el siguiente solo si el último tiene datos.
  - Hecho cuando: pasan los casos de R4.15.
  - _Requisitos: R4.1 a R4.8_
- [ ] 2.7 `MotorProyeccion.AplicarMes`: upsert de celdas con documento y cuenta de origen, columnas "solo en cierre" y celdas manuales sin pisar.
  - _Requisitos: R1.14.4, R1.15_
- [ ] 2.8 `ServicioCarga`: orquesta el flujo de `design.md` sección 5 con candado por cliente, transacción, versión, control de totales, informe e historial. Reproceso por mismo hash. Tope de 10 versiones.
  - Hecho cuando: la prueba de integración sube dos veces el mismo F.621 y hay una sola fila de documento, una sola celda con 154.054,97 y 2 versiones. Una falla a mitad de camino no deja nada escrito.
  - _Requisitos: R1.3, R1.5, R1.14, R10.1, R10.2_
- [ ] 2.9 Estética de las capturas dentro del layout de EMCYA: armar `wwwroot/proyecciones/css/proyecciones.css` juntando `site.css`, `inicio.css`, `cliente.css` y `tablero.css` del borrador, **sin** las reglas del marco (`.lateral`, `.barra-sup`, `.contenido`, `body`) y con todas las reglas bajo `.proy`. Servir Public Sans desde `wwwroot/proyecciones/fonts/`.
  - Hecho cuando: la ficha del cliente, dentro del layout de EMCYA, se ve como la captura "SERVICIOS AGRICOLAS PACLIN" (revisión visual con el estudio) y el menú y las pantallas existentes de EMCYA se ven igual que antes.
  - _Requisitos: R9.6, R9.7_
- [ ] 2.10 Web mínima: `AddProyecciones`, política `Proyecciones`, `Area` con `_ViewStart` apuntando a `~/Views/Shared/_Layout.cshtml`, `BaseProyeccionesController` (`ActiveMenu = "Proyecciones"`), `DocumentosController.Subir`, vista `Clientes/Ficha` con zona de arrastre y lista de archivos, y el submenú "Proyecciones" en `_Layout.cshtml` (enganche de `design.md` sección 3).
  - Hecho cuando: un usuario Colaborador entra por el menú "Proyecciones", sube el F.621 de ROJOFA desde la ficha y ve el resultado; un usuario con rol Cliente no ve el submenú y recibe acceso denegado si entra por la URL (prueba de autorización).
  - _Requisitos: R9.1, R9.6, R9.10, R9.12_
- [ ] 2.11 **Hito 1:** probar a mano con el estudio. Subir el F.621 de ROJOFA, ver el importe, volver a subirlo, ver que no se duplica.

## Fase 3. Documentos mensuales de ARCA

- [ ] 3.1 `LectorF931` (borrador, impreso, secuencia de rectificativa, subtotales). Elegir el de secuencia más alta.
  - Hecho cuando: la columna K de ROJOFA da los 12 meses del punto 3 y el total 27.368.601.
  - _Requisitos: R1.6_
- [ ] 3.2 `LectorLibroIva` (ZIP en memoria con tope de entradas) y columnas B a H y R. Aviso al cargar altas de bienes de uso después de procesar el mes.
  - _Requisitos: R1.7_
- [ ] 3.3 `LectorIibbTucuman` (F.611) y `LectorIibbCm03`.
  - Hecho cuando: los 13 meses de ROJOFA coinciden con el punto 2.
  - _Requisitos: R1.9_
- [ ] 3.3b `LectorIibbCatamarca` (F.5563). La prueba compara contra la planilla de `salida/` del cliente que lo usa (COMISA).
  - _Requisitos: R1.1.2_
- [ ] 3.4 `LectorTem`.
  - Hecho cuando: DEL RIO FERNANDO 01/2026 da 601.283,65 y el período 1/2026.
  - _Requisitos: R1.10_
- [ ] 3.5 `LectorRetenciones` (PDF, CSV, XLS, XLSX), mes de la última retención, duplicados por CUIT + certificado + importe.
  - _Requisitos: R1.11_
- [ ] 3.6 `LectorIvaDdjj` (F.2051) y `LectorConstancia` (mes de cierre). La constancia no dispara reproceso.
  - _Requisitos: R1.12, R1.13_
- [ ] 3.7 Vista de la proyección del ejercicio (meses × columnas, totales, comentario de cada celda con documento y cuenta) dentro de la pestaña del período.
  - _Requisitos: R1.14.4, R4.9_
- [ ] 3.8 `ExportadorProyeccionExcel` con ClosedXML (hojas, fórmulas de totales, comentarios, anti inyección de fórmulas).
  - _Requisitos: R10.5_
- [ ] 3.9 Prueba de paridad parcial: reprocesar ROJOFA y comparar las columnas B a N y R con `salida/ROJOFA/*.xlsx`.
  - _Requisitos: R7.12_

## Fase 4. Bancos

- [ ] 4.1 `LectorBancoBase` y modelo común (`proy_cuentas_bancarias`, `proy_banco_meses`, `proy_banco_movimientos`). Alta automática de la cuenta por CBU, pesos y dólares por separado.
  - _Requisitos: R2.1_
- [ ] 4.2 `LectorBbva` con varias cuentas por extracto y patrón de comisiones.
  - Hecho cuando: ROJOFA oct-2025 da débitos 177.595,41 y ago-2026 da saldo 14.092.628,40, y las 12 comisiones dan 1.194.100.
  - _Requisitos: R2.2, R2.3_
- [ ] 4.3 Cargos del mes que están en el extracto del mes anterior (misma cuenta, sin duplicar).
  - Hecho cuando: ROJOFA ene-2026 da comisiones 99.600.
  - _Requisitos: R2.4_
- [ ] 4.4 `LectorHipotecario` (formato inglés, CBU con guiones) y orden del clasificador (bancos antes que retenciones e IIBB).
  - Hecho cuando: la tabla de STAMP del punto 12 coincide y los 9 extractos guardados como "IIBB CM03" se clasifican como Hipotecario.
  - _Requisitos: R1.2, R2.5_
- [ ] 4.5 `LectorGalicia`.
- [ ] 4.6 `LectorSantander`.
- [ ] 4.7 `LectorMacro`.
- [ ] 4.8 `LectorNacion`.
- [ ] 4.9 `LectorCredicoop`.
- [ ] 4.10 `LectorSupervielle`.
  - Para 4.5 a 4.10: la prueba compara contra la planilla de `salida/` del cliente que usa ese banco.
- [ ] 4.11 OCR para extractos escaneados: Docnet.Core a imagen y Tesseract por `Process` como trabajo de Hangfire. Aviso en el informe. Si no hay Tesseract, rechazo con mensaje claro. Instalar Tesseract en la imagen.
  - _Requisitos: R2.6, R10.10_

## Fase 5. Períodos, versiones y corrección

- [ ] 5.1 Botón "Empezar un nuevo período" con confirmación.
  - _Requisitos: R4.6_
- [ ] 5.2 Selector "Período de estos documentos" al subir y pestañas por período en la ficha (la más nueva por defecto).
  - _Requisitos: R4.7, R4.9_
- [ ] 5.3 Pantalla de resultado con documentos "Fuera de período" y su motivo.
  - _Requisitos: R4.8_
- [ ] 5.4 "Volver a cargar un mes" y "Borrar un mes" (con aviso de hojas a revisar).
  - _Requisitos: R4.10, R4.11_
- [ ] 5.5 Lista de versiones y "Restaurar".
  - _Requisitos: R1.5.3_
- [ ] 5.6 Cambiar el mes de cierre (según AC-14).
  - _Requisitos: R4.12_
- [ ] 5.7 Celdas manuales: editar una celda de la proyección y bloquearla (según AC-9b).
  - _Requisitos: R1.15_

## Fase 6. Saldos al cierre

- [ ] 6.1 `LectorSaldos`: proveedores y clientes (con CUIT, con código, hoja Resumen y Detalle, columna de saldo de más a la derecha). Reemplazo total del cuadro anterior.
  - Hecho cuando: ROJOFA 15 / $ 32.125.790,62, STAMP proveedores 38 / $ 45.054.432,89 y clientes 12 / $ 369.740,75.
  - _Requisitos: R3.1 a R3.3, R3.5_
- [ ] 6.2 Tarjetas a cobrar (bloque en proveedores o planilla aparte).
  - Hecho cuando: ROJOFA da 4.818.990.
  - _Requisitos: R3.4_
- [ ] 6.3 Cheques a cobrar y a pagar pendientes al cierre, y anticipos.
  - _Requisitos: R3.6_
- [ ] 6.4 `LectorPlanesPago` con deuda al cierre, corriente y no corriente, e intereses pagados.
  - _Requisitos: R3.7_
- [ ] 6.5 Estado de cada plan elegido por el usuario, aviso "Posible caduco".
  - Hecho cuando: STAMP al 30/06/2026 con los 5 planes caducos da 116.842.659,52 (84.173.501,92 corriente y 32.669.157,60 no corriente) y W367523 no entra.
  - _Requisitos: R3.7.4 a R3.7.8_
- [ ] 6.6 Grilla de altas y bajas de bienes de uso (`proy_bienes_uso_mov`).
- [ ] 6.7 Préstamos: cuotas y acreditaciones desde los extractos, `LectorPrestamos` (cronograma y comprobante de alta), cálculo de capital corriente y no corriente, intereses pagados y cuotas vencidas impagas, y campos manuales que no se pisan.
  - Hecho cuando: el préstamo BBVA de FD DIAGNOSTICS (2026-05) da los mismos importes que la hoja PRESTAMOS de su proyección de referencia.
  - _Requisitos: R2.7.1 a R2.7.4_
- [ ] 6.8 FCI de Santander (saldos y movimientos) y BBVA (resumen mensual) del mes de cierre, y plazo fijo a mano.
  - Hecho cuando: JRB LOGISTICA al 30-04-2026 da el mismo total que la hoja INVERSIONES de su proyección de referencia.
  - _Requisitos: R2.7.5, R2.7.6_

## Fase 7. Balance

- [ ] 7.0 Inventario del balance: listar, por estado y anexo, qué calcula `balance.py` y `Motor/Balance.cs` del borrador, con sus entradas y sus importes de control. El motor se escribe en C# con valores (D2, AC-9 resuelto).
  - Hecho cuando: hay una tabla "estado o anexo → entradas → regla → prueba" que corta las tareas 7.9 a 7.16.
- [ ] 7.1 Claves de datos del balance (`proy_datos_balance`) con servicio de lectura y escritura. Importar las claves de `DATOS_BALANCE.xlsx`.
  - _Requisitos: R5.1_
- [ ] 7.2 Índices FACPCE: pantalla global y formulario del paso 3 con validación del 90 % al 130 % y versión previa.
  - Hecho cuando: 10/2026 = 12.790,5 se acepta y 11/2026 = 1.279.050 se rechaza.
  - _Requisitos: R5.2_
- [ ] 7.3 Paso 4: datos de la sociedad y firmantes (obligatorios y avisos).
  - _Requisitos: R5.1_
- [ ] 7.4 `ImportadorBalanceAnterior` desde **Excel**: ESP, ER, EEPN, bienes de uso, gastos, datos de la entidad; reglas de "solo vacíos", ceros, CUIT distinto; punto 26 (EEPN) y punto 27 (formato STAMP).
  - Hecho cuando: ROJOFA da los tres controles en 0 y resultados no asignados 24.144.179,35; STAMP da resultado 32.107.332,11.
  - _Requisitos: R6.1 a R6.16_
- [ ] 7.5 Importador desde **PDF con texto** (columnas por posición horizontal, renglones en varias líneas, paréntesis).
  - Hecho cuando: los PDF de ROJOFA y STAMP (carpeta `balance_anterior/`, tarea 0.4.3) dan los mismos importes que el Excel.
  - _Requisitos: R6.4, R6.6, R6.17_
- [ ] 7.6 Importador desde **PDF escaneado** con OCR y controles de cierre.
  - _Requisitos: R6.5_
- [ ] 7.7 `LectorRegistral` y datos de la constancia.
  - _Requisitos: R6.8_
- [ ] 7.8 Lista de documentos del balance con descarga y borrado (sin salir de la carpeta del cliente).
  - _Requisitos: R5.6_
- [ ] 7.9 `ConstructorEntradaBalance` y `EntradaBalance`.
- [ ] 7.10 Motor: coeficientes y comparativos reexpresados.
  - Hecho cuando: ROJOFA con coeficiente 1,3354 da ventas 2025 675.892.549 y resultado 2025 20.221.554.
  - _Requisitos: R7.2_
- [ ] 7.11 Motor: Anexo III.
  - Hecho cuando: el total de ROJOFA da 63.754.533,90 / 5.785.330 / 57.969.203.
  - _Requisitos: R7.3_
- [ ] 7.12 Motor: Anexo VIII y % de compras al costo.
  - Hecho cuando: ROJOFA al 60 % da los importes del punto 32; al 70 % da costo 255.964.057,59 y gastos 109.698.881,82; 150 % se rechaza.
  - _Requisitos: R5.4, R7.6_
- [ ] 7.13 Motor: Anexo VII (existencia final en positivo, existencia inicial reexpresada, resultado por tenencia).
  - Hecho cuando: ROJOFA nominal con existencia final 9.500.000 da existencia inicial 13.188.059, costo 362.023.356 y tenencia +3.312.409.
  - _Requisitos: R7.4, R7.5_
- [ ] 7.14 Motor: ER, ESP, EEPN, flujo de efectivo, notas, RECPAM, tarjetas, remuneraciones netas y cargas sociales a pagar.
  - Hecho cuando: STAMP junio 2026 da remuneraciones a pagar 24.678.505,43.
  - _Requisitos: R7.1, R7.7 a R7.9_
- [ ] 7.15 Controles y avisos (hoja de control, reparto de compras, aportes sin detalle, diferencias del EEPN, falta de existencia final).
  - _Requisitos: R5.7_
- [ ] 7.16 Débitos y créditos con % a gasto (según AC-10).
  - _Requisitos: R7.10_
- [ ] 7.17 `ExportadorBalanceExcel` (ajustado y nominal, dos archivos, solo valores).
  - _Requisitos: R5.3_
- [ ] 7.18 Página "Armar el balance paso a paso": 8 pasos con estados, anclas, bienes de cambio y efectivo, unidad de medida, generar y "quedó viejo".
  - Hecho cuando: STAMP guarda efectivo 15.000.000 y mercaderías 652.000 y "abc" se rechaza.
  - _Requisitos: R5.1, R5.3, R5.5_
- [ ] 7.19 Cerrar el ejercicio: orden de cierre, pasa el balance ajustado al año siguiente, versión previa, nuevo cierre de un año ya cerrado.
  - _Requisitos: R4.13, R4.14, R5.3_
- [ ] 7.20 Prueba de paridad del balance de ROJOFA, STAMP, DEL RIO y JRB LOGISTICA contra los balances de `salida/`. Los renglones con diferencia se anotan como "a confirmar".
  - _Requisitos: R7.12_

## Fase 8. Tablero

- [ ] 8.1 `CalculadorTablero`: documentos mensuales (2 o más meses), meses vacíos, mes de cierre, pasa a FALTA.
  - Hecho cuando: ventana nov-2025 a oct-2026: ROJOFA ago-26 falta "Saldos de clientes al cierre" y sep-26 falta "Banco BBVA".
  - _Requisitos: R8.2 a R8.6, R8.12_
- [ ] 8.2 Vista con cuadrícula, filtros, buscador, contadores y barra de navegación.
  - _Requisitos: R8.1, R8.7, R8.8, R8.10, R8.11_
- [ ] 8.3 "Actualizar" y "Descargar en Excel" con el período elegido.
  - _Requisitos: R8.9_

## Fase 9. Cierre del trabajo

- [ ] 9.1 Pantalla de inicio y lista de clientes (leídos de `clients`): tarjetas de clientes con pendientes, sin documentos y próximos cierres; lista con la barra de cierre, buscador por nombre o CUIT, filtros y "Copiar" CUIT.
  - _Requisitos: R9.2, R9.3_
- [ ] 9.2 Enlace "Proyecciones" en `Views/Clients/Index.cshtml` (enganche mínimo) y decisión sobre AC-23.
  - _Requisitos: R9.1_
- [ ] 9.3 Importar el histórico (según AC-8): reprocesar `entrada/`, importar `DATOS_BALANCE*.xlsx` y `BS USO`, y comparar contra `salida/*.xlsx`.
- [ ] 9.4 Revisión de seguridad del módulo: roles, anti-falsificación, rutas, tamaño de archivos, logs sin datos de clientes.
  - _Requisitos: R10.5, R10.6_
- [ ] 9.5 Documento de operación: cómo aplicar la migración en producción, copia de seguridad, instalar Tesseract y variables.
- [ ] 9.6 Prueba de aceptación con el estudio sobre 4 clientes (ROJOFA, STAMP, DEL RIO, JRB LOGISTICA) y registro de diferencias.

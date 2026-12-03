# Requisitos: Módulo de Proyecciones y Balances en EMCYA

Estado: **BORRADOR para aprobar**. No hay código escrito.
Fuentes: `prompt_kiro_sistema_proyecciones.md`, `cambios_para_facundo_CSharp_06-11_al_19-11-2026.md` (puntos 1 a 37), `LEEME.md` del sistema Python y el código Python en `sistema_proyecciones/`.

Convenciones:
- Formato EARS en español: **CUANDO** (evento), **MIENTRAS** (estado), **SI … ENTONCES** (situación no deseada), **DONDE** (característica opcional). Sin disparador, el requisito rige siempre.
- "El sistema" es el módulo nuevo dentro de EMCYA.
- `Punto N` remite al documento de cambios. Los importes de "Para verificar" son criterios de aceptación y se convierten en pruebas xUnit.
- **[A confirmar AC-n]** marca lo que no está claro. La lista completa está al final.
- La especificación son los puntos 1 a 37 del documento de cambios. El documento `cambios_para_facundo_2026-12-01_parte10.md` y el punto 38 se descartan (AC-3).

## Glosario

| Término | Significado |
|---|---|
| Cliente | Fila de la tabla existente `clients` (razón social en `Company`, CUIT en `Arca`). |
| Ejercicio | Una proyección por cliente y año de cierre. |
| Renglón del mes | Los valores de las columnas de la proyección para un mes. |
| Documento | Archivo subido (PDF, XLSX, XLS, CSV, ZIP, HTML). |
| Mes de cierre | Mes (1 a 12) en que cierra el ejercicio del cliente. |
| Período | Mes calendario `AAAA-MM`. |
| Versión | Copia de seguridad del estado de un ejercicio antes de modificarlo. |

---

## R1. Lectura de documentos y proyección mensual (puntos 1 a 8)

**Historia:** Como contador del estudio, quiero subir los archivos del cliente y que el sistema complete el renglón del mes, para no cargar los importes a mano.

### R1.1 Subida y reconocimiento
1. CUANDO el usuario sube archivos desde la ficha del cliente o desde "Cargar documentos", EL SISTEMA DEBE reconocer el tipo de cada archivo por su contenido y no por su nombre. "Cargar documentos" acepta archivos de varios clientes en la misma subida, como en la captura; no es el procesamiento de una carpeta "bandeja" del servidor, que queda fuera (supuesto AC-24).
2. EL SISTEMA DEBE reconocer estos tipos: F.931 (impreso y borrador), Libro IVA Digital (ZIP) / Mis Comprobantes **[AC-22]**, DDJJ de IVA (F.2051), IIBB Tucumán F.611, IIBB Convenio Multilateral CM03, IIBB Catamarca F.5563, Salud Pública F.621, TEM/THYS municipal, Mis Retenciones (PDF, CSV, XLS, XLSX), extractos bancarios (BBVA, Galicia, Santander, Macro, Nación, Credicoop, Supervielle, Hipotecario), planes de pago de Mis Facilidades, saldos de proveedores, clientes, tarjetas y cheques al cierre, Constancia de Inscripción de ARCA y Resumen del Sistema Registral de ARCA.
3. EL SISTEMA DEBE detectar el mes del documento a partir de su contenido.
4. EL SISTEMA DEBE detectar el cliente por CUIT (comparado con `clients.arca`, solo dígitos) o por CBU (comparado con las cuentas bancarias del cliente).
5. SI el documento no trae CUIT ni CBU (Libro IVA ZIP, listados de clientes, proveedores y cheques, Mis Retenciones), ENTONCES EL SISTEMA DEBE usar el cliente elegido por el usuario y pedirlo cuando falte.
6. SI el CUIT del documento no coincide con el cliente de cuya ficha se sube, ENTONCES EL SISTEMA DEBE **[A confirmar AC-13: rechazar o avisar]**.
7. SI un archivo no se puede clasificar, ENTONCES EL SISTEMA DEBE guardarlo como "Sin clasificar", informar el motivo y no tocar la proyección.
8. EL SISTEMA DEBE guardar cada documento con el nombre estándar `CLIENTE Documento AAAA-MM.ext`, con el número de rectificativa cuando corresponda. Las planillas de clientes, cheques, proveedores y préstamos conservan su nombre original porque el sistema lee datos de él.
9. EL SISTEMA DEBE conservar siempre el archivo original subido. Nunca borra archivos: los "borrados" se marcan y quedan guardados.

### R1.2 Orden de reconocimiento (punto 6)
1. CUANDO el contenido de un archivo cumple todas las condiciones de un extracto bancario, EL SISTEMA DEBE clasificarlo como extracto aunque el nombre diga otro tipo (por ejemplo "IIBB CM03").
2. EL SISTEMA DEBE evaluar los bancos antes que retenciones e IIBB.
3. Para verificar: nueve extractos del Hipotecario de STAMP guardados como "IIBB CM03" se clasifican como extractos del Hipotecario.

### R1.3 Archivo repetido y reproceso (punto 5)
1. CUANDO se sube un archivo con el mismo hash (SHA-256) que uno ya guardado del mismo cliente, EL SISTEMA DEBE no guardarlo dos veces y volver a procesar el mes que le corresponde.
2. CUANDO se reprocesa un mes, EL SISTEMA DEBE reescribir los importes del mes y no sumarlos a los anteriores.
3. EL SISTEMA DEBE guardar una versión antes de reprocesar.
4. DONDE el documento es una Constancia de Inscripción, EL SISTEMA DEBE no disparar el reproceso.

### R1.4 Texto extraído (punto 7)
1. CUANDO se lee un PDF por primera vez, EL SISTEMA DEBE guardar el texto extraído con clave = hash del contenido + versión del extractor.
2. CUANDO se vuelve a necesitar el texto con la misma clave, EL SISTEMA DEBE usar el guardado y no leer el PDF otra vez.
3. CUANDO cambia la versión del extractor, EL SISTEMA DEBE volver a extraer el texto.
4. Para verificar: referencia de rendimiento. Los 12 extractos de ROJOFA pasaron de 54 s a 0,17 s con el texto guardado. La prueba exige una mejora del mismo orden y no un valor exacto.

### R1.5 Versiones de la proyección (punto 8)
1. ANTES de cada carga, borrado de mes, subida de datos del balance, cambio de índice FACPCE o cambio del mes de cierre, EL SISTEMA DEBE guardar una versión.
2. EL SISTEMA DEBE conservar solo las 10 más recientes, contando todos los tipos. **[A confirmar AC-12: por cliente, o por cliente y ejercicio]**.
3. EL SISTEMA DEBE permitir ver la lista de versiones y restaurar una.

### R1.6 F.931
1. EL SISTEMA DEBE leer el borrador de la DDJJ y el F.931 impreso, y reconocer cada uno.
2. EL SISTEMA DEBE leer la secuencia de rectificativa dentro del documento ("Secuencia:1 - Rectificativa" en el borrador, "Orig. (0) - Rect. (1/9): 1" en el impreso).
3. CUANDO hay varios F.931 en el mes, EL SISTEMA DEBE usar el de secuencia más alta y no sumarlos. Entre dos de la misma secuencia, manda el borrador. El informe dice cuál se usó.
4. SI no se puede leer la secuencia de algún F.931, ENTONCES EL SISTEMA DEBE avisar que hay que verificarlo a mano.
5. EL SISTEMA DEBE tomar 301, 302, 351 y 352 buscando primero el subtotal ("Total de aportes S.S.", "Total de aportes O.S.", "Subtotal contribuciones S.S.", "Subtotal contribuciones O.S.") y, si no está, el renglón numerado (punto 3).
6. EL SISTEMA DEBE calcular la columna K como 351 + 352 + 360 (RENATRE) + 312 (ART) + 028 (SVO).
7. EL SISTEMA DEBE calcular "No rem" como Rem. Total − Rem. 1 con el borrador. SI solo está el impreso, ENTONCES EL SISTEMA DEBE estimarlo como Rem. 9 − Rem. 1 y decirlo en el informe.
8. Para verificar (ROJOFA, columna K): 09/25 1.711.426,72; 10/25 2.065.048,03; 11/25 1.794.116,47; 12/25 2.656.905,91; 01/26 2.597.491,23; 02/26 2.748.238,62; 03/26 2.120.986,59; 04/26 2.167.074,70; 05/26 2.062.961,16; 06/26 3.171.540,05; 07/26 2.165.187,95; 08/26 2.107.623,57. Total 27.368.601.

### R1.7 Libro IVA
1. EL SISTEMA DEBE leer el ZIP del Libro IVA Digital (CSV de compras y ventas y XML) sin descomprimirlo en disco.
2. EL SISTEMA DEBE calcular las columnas según la tabla de columnas del diseño: ventas gravadas (incluye 0 %), ventas exentas y no gravadas, compras 21 %, 10,5 %, 27 % y 0 %, Fac C (exentas − NC exentas + no generan crédito fiscal) y Dto. 814 (Art. 91 Ley 27.467 + Dto. 814/2001).
3. EL SISTEMA DEBE restar de Compras 10,5 % las altas de bienes de uso del mes. CUANDO se cargan altas de bienes de uso después de procesar el mes, EL SISTEMA DEBE avisar que hay que reprocesarlo.
4. Para verificar: el documento de cambios no trae importes del Libro IVA. Se comparan las columnas B a H y R contra las planillas de referencia de ROJOFA y STAMP (prueba de paridad).

### R1.8 Salud Pública F.621 (punto 1)
1. EL SISTEMA DEBE tomar la columna SP del importe final de la DDJJ F.621 (renglón "X"). No la calcula como Rem. 1 × 2,5 %.
2. SI ese mes no se subió el F.621, ENTONCES EL SISTEMA DEBE dejar la columna vacía y avisar "sin documento este mes". No la estima.
3. Para verificar (ROJOFA, ago-2026): 154.054,97 (el cálculo anterior daba 182.299,97 y estaba mal).

### R1.9 Ingresos Brutos (punto 2)
1. EL SISTEMA DEBE tomar, en el F.611, el total del impuesto determinado: el renglón que tiene solo dos importes (base imponible total e impuesto total) y se toma el segundo. No suma las actividades.
2. EL SISTEMA DEBE tomar, en el CM03, la fila TOTALES (impuesto determinado), y en el mes de cierre el "a favor contribuyente".
3. Para verificar (ROJOFA, total DDJJ): sep-25 1.680.525,12; oct-25 1.835.864,10; nov-25 1.696.938,50; dic-25 2.401.566,65; ene-26 1.657.952,62; feb-26 1.541.551,96; mar-26 1.605.696,10; abr-26 1.669.311,93; may-26 1.142.665,37; jun-26 716.295,87; jul-26 495.904,47; ago-26 943.488,55 (= 336.077,61 + 587.655,50 + 19.755,44); sep-26 757.549,62.

### R1.10 TEM / THYS municipal (punto 4)
1. EL SISTEMA DEBE leer el período con el patrón `periodo y ano\s*(\d{1,2})\s*/\s*(20\d{2})` (mes de 1 a 12).
2. EL SISTEMA DEBE tomar "Total Tributo" para la columna TEM/THYS, no el saldo a pagar. Retenciones y percepciones son solo informativas.
3. EL SISTEMA DEBE leer los importes de esta DDJJ en formato inglés (`601,283.65`).
4. Para verificar (DEL RIO FERNANDO, 01/2026, CUIT 20-25026048-3): Total Tributo 601.283,65 (108.661,18 de panadería + 492.622,47 de bares). Retenciones y percepciones 161.973,51, que no van a la columna.

### R1.11 Mis Retenciones
1. EL SISTEMA DEBE aceptar el archivo tal cual lo baja ARCA (PDF impreso, CSV, XLS, XLSX), incluso con varios meses.
2. EL SISTEMA DEBE guardarlo en el mes de la última retención y tomar solo las retenciones del ejercicio.
3. EL SISTEMA DEBE identificar cada retención por CUIT del agente + N° de certificado + importe, para no duplicar.
4. EL SISTEMA DEBE dejar como crédito al cierre solo las de Ganancias. Las de IVA e IIBB ya se computaron mes a mes y no se suman otra vez.
5. EL SISTEMA DEBE mostrar `total del archivo = del ejercicio + de otros ejercicios` en el control de totales.

### R1.12 DDJJ de IVA F.2051 (mes de cierre)
1. EL SISTEMA DEBE leer el F.2051 / IVA Simple solo para el mes de cierre.
2. EL SISTEMA DEBE tomar el "saldo de impuesto a favor de ARCA" (ya neto de libre disponibilidad y pagos a cuenta) y, si no figura, el saldo técnico. El título indica "a pagar" o "a favor" según el signo.
3. EL SISTEMA DEBE tomar el saldo de libre disponibilidad del período (no el del período anterior).

### R1.13 Constancia de Inscripción y Resumen Registral
1. CUANDO se sube una Constancia de Inscripción, EL SISTEMA DEBE leer razón social, CUIT y "Mes de cierre ejercicio comercial", y guardar el mes de cierre del cliente. Para personas humanas, diciembre.
2. SI no hay constancia, ENTONCES EL SISTEMA DEBE usar el mes de cierre cargado a mano y decirlo en el informe.
3. CUANDO se sube un Resumen del Sistema Registral, EL SISTEMA DEBE completar los datos de la sociedad según el punto 25 (ver R6).

### R1.14 Control e informe de cada carga
1. DESPUÉS de cada carga, EL SISTEMA DEBE releer lo guardado y compararlo con lo leído del documento ("control de totales"). SI hay diferencia, ENTONCES EL SISTEMA DEBE mostrar el aviso "Control: …" y marcar el mes como "Revisar".
2. EL SISTEMA DEBE generar un informe por mes con documentos usados, celdas escritas, avisos y control.
3. EL SISTEMA DEBE registrar cada carga: fecha, usuario, cliente, período, resultado, celdas escritas, avisos, documentos y versión guardada. También registra las que fallaron.
4. EL SISTEMA DEBE guardar, por cada celda escrita, el documento de origen y la cuenta usada. Eso se muestra como comentario de la celda en pantalla y en el Excel exportado.

### R1.15 Edición manual de la proyección
1. **[A confirmar AC-9b]** DONDE el contador corrige una celda a mano, EL SISTEMA DEBE marcarla como "manual" y no pisarla al reprocesar, salvo que el usuario lo pida.

---

## R2. Bancos (puntos 9 a 12)

**Historia:** Como contador, quiero que los extractos de todos los bancos completen impuesto 25.413, comisiones, intereses y saldos, para armar la proyección y el balance.

### R2.1 Cuentas y bloques
1. EL SISTEMA DEBE reconocer cada banco por el contenido del extracto.
2. EL SISTEMA DEBE identificar cada cuenta por CBU. SI el cliente no tiene esa cuenta, ENTONCES EL SISTEMA DEBE crearla sola con el CBU leído, sin configuración por cliente.
3. EL SISTEMA DEBE tratar por separado las cuentas en pesos y en dólares y no sumar saldos de monedas distintas.
4. EL SISTEMA DEBE guardar por cuenta y mes: débitos 25.413, créditos 25.413, comisiones sin IVA, intereses, intereses ganados y, en el mes de cierre, saldo final.
5. EL SISTEMA DEBE mostrar en la proyección solo el resumen "Saldo banco al cierre" (un renglón por banco y el total).

### R2.2 BBVA con varias cuentas (punto 9)
1. SI el título "Movimientos del mes: <mes> <año>" aparece más de una vez, ENTONCES EL SISTEMA DEBE sumar los importes del 25.413 de todas las tablas y sumar los saldos de todas las cuentas.
2. EL SISTEMA DEBE poder mostrar el CBU de la primera cuenta aunque los importes sean la suma.
3. Para verificar (ROJOFA): débitos oct-2025 = 177.595,41 (136.080,02 + 41.515,39). Saldo ago-2026 = 14.092.628,40 (13.486.819,97 + 605.808,43).

### R2.3 Comisiones e intereses (punto 10)
1. EL SISTEMA DEBE incluir en comisiones las comisiones, las abreviadas "COMI" y el mantenimiento de cuenta, sin IVA ("IVA TASA GENERAL", "DEBITO FISCAL IVA").
2. EL SISTEMA DEBE usar el patrón BBVA `comision|\bcomi\b|mantenimiento de cuenta` y agregar `mantenimiento` a los patrones de Galicia, Santander, Macro, Nación, Credicoop y Supervielle.
3. EL SISTEMA DEBE llevar los intereses bancarios al balance como gastos de financiación (renglón "Intereses y comisiones financieras" del Anexo VIII).
4. Para verificar (ROJOFA, BBVA, comisiones): 09/25 75.700; 10/25 85.400; 11/25 83.600; 12/25 83.600; 01/26 99.600; 02/26 102.900; 03/26 103.800; 04/26 102.600; 05/26 102.900; 06/26 116.750; 07/26 120.050; 08/26 117.200. Total 1.194.100. Intereses 09/25: 11.554,25.

### R2.4 Cargos del extracto anterior (punto 11)
1. AL sumar comisiones e intereses de un mes, EL SISTEMA DEBE incluir los movimientos con fecha de ese mes que figuran en el extracto del mes anterior de la misma cuenta (mismo CBU).
2. EL SISTEMA DEBE comparar renglón por renglón para no duplicar los que aparecen en los dos extractos.
3. EL SISTEMA DEBE no aplicar esta regla al impuesto 25.413 ni al saldo.
4. Para verificar (ROJOFA, enero 2026): comisiones = 99.600 (95.700 de mantenimiento + 3.900). Sin la regla da 3.600.

### R2.5 Banco Hipotecario (punto 12)
1. EL SISTEMA DEBE reconocerlo cuando contiene "banco hipotecario" y ("detalle de movimientos" o "clave bancaria uniforme").
2. EL SISTEMA DEBE convertir los importes de formato inglés (`83,041.14`, y los chicos sin separador de miles `256.68`) sin tocar fechas, CUIT ni números de comprobante.
3. EL SISTEMA DEBE sacar los guiones del CBU (22 dígitos) para asignar el cliente.
4. EL SISTEMA DEBE usar para el Hipotecario: débitos 25.413 = "IMPUESTO LEY 25413 SOBRE DEBITOS" (resumen al pie, primer importe); créditos = "… SOBRE CREDITOS"; comisiones = `comision|mantenimiento`; intereses = `^(?!.*ganad).*?(?:inter\.|interes)`; intereses ganados = `intereses? ganados?`; saldo = "SALDO FINAL AL DIA" (último). CUIT del banco 30-50001107-2.
5. Para verificar (STAMP SRL):

| Mes | Débitos | Créditos | Comisiones | Intereses | Saldo |
|---|---|---|---|---|---|
| 02/25 | 5.609,46 | 5.689,50 | 0 | 0 | 2.040,08 |
| 03/25 | 10.150,93 | 10.762,45 | 0 | 0 | 83.041,14 |
| 04/25 | 3.561,29 | 3.438,38 | 0 | 0 | 55.554,86 |
| 05/25 | 0,91 | 60,67 | 0 | 0 | 65.451,77 |
| 06/25 | 0 | 0 | 0 | 0 | 65.451,77 |
| 07/25 | 31,23 | 2.049,29 | 0 | 0 | 49.716,71 |
| 08/25 | 1.015,56 | 1.549,59 | 0 | 0 | 136.155,55 |
| 10/25 | 461,47 | 523,27 | 550,00 | 4,22 | 8.889,87 |
| 11/25 | 2,17 | 206,18 | 0 | 14,92 | 42.683,74 |
| 12/25 | 241,45 | 828,59 | 0 | 0 | 139.469,61 |

6. EL SISTEMA DEBE poner el extracto "30-09-2025" (CBU 0440037040000398548720, otra cuenta) en una cuenta aparte.

### R2.6 Extractos escaneados
1. SI un PDF no tiene texto, ENTONCES EL SISTEMA DEBE leerlo con OCR y avisar en el informe que hay que controlar los importes.
2. SI el OCR no está disponible en el servidor, ENTONCES EL SISTEMA DEBE rechazar el archivo con un mensaje claro y no cargar nada.

### R2.7 Préstamos y fondos comunes de inversión (incluidos, AC-7)
1. AL cargar un extracto, EL SISTEMA DEBE anotar las cuotas debitadas y las acreditaciones de préstamos, y armar un renglón por préstamo.
2. CUANDO se sube el cronograma o detalle de cuotas de un préstamo (PDF del home banking o Excel con cuota, vencimiento, capital e interés), EL SISTEMA DEBE calcular el capital pendiente al cierre (corriente y no corriente), los intereses de las cuotas pagadas y las cuotas vencidas impagas.
3. CUANDO se sube el comprobante de alta de un préstamo (número, fecha, monto y tasa), EL SISTEMA DEBE usarlo para unir el cronograma con su préstamo (el cronograma del BBVA no trae número ni CUIT).
4. EL SISTEMA DEBE conservar lo que el usuario completó a mano (capital pendiente e intereses pagados) al volver a cargar.
5. CUANDO se suben los resúmenes de FCI del mes de cierre (Santander: Consulta de Saldos y Consulta de Movimientos; BBVA: resumen mensual de la cuenta custodia), EL SISTEMA DEBE armar un renglón por fondo (cuenta, cuotapartes, valor, importe y documento de origen) y el renglón "INVERSIONES (FCI y plazos fijos)" de la proyección. SI el saldo está valuado con una cuotaparte posterior al cierre, ENTONCES EL SISTEMA DEBE usar el saldo final del resumen de movimientos. EL SISTEMA DEBE ignorar los resúmenes de otros meses.
6. EL SISTEMA DEBE permitir agregar a mano un plazo fijo.
7. Para verificar: el documento de cambios no trae importes de préstamos ni de FCI. Préstamos: FD DIAGNOSTICS (alta, detalle de cuotas y planilla del préstamo BBVA de 2026-05) contra la hoja PRESTAMOS de su proyección de referencia. FCI: JRB LOGISTICA (consultas de saldos y movimientos y resumen mensual al 30-04-2026) contra la hoja INVERSIONES de la suya.

---

## R3. Saldos al cierre (puntos 13 a 17)

**Historia:** Como contador, quiero subir las planillas de proveedores, clientes, tarjetas, cheques y planes de pago del cierre para que el balance las tome.

### R3.1 Detección y período
1. EL SISTEMA DEBE reconocer estas planillas por su contenido.
2. EL SISTEMA DEBE tomar el período de la fecha escrita en el nombre o en el título (ej. `Cheques_31-12-2025.xlsx`). SI no hay fecha, ENTONCES EL SISTEMA DEBE usar el mes de cierre del último ejercicio.

### R3.2 Proveedores (punto 13)
1. EL SISTEMA DEBE completar el detalle de proveedores y el cuadro PROVEEDORES (nombre, CUIT, saldo y un renglón TOTAL).
2. SI la razón social viene vacía o con "—", ENTONCES EL SISTEMA DEBE usar el nombre de la columna "Proveedor".
3. AL rehacer el cuadro, EL SISTEMA DEBE reemplazar todos los renglones del cuadro anterior y no solo la cantidad que va a escribir.
4. Un bloque "ANTICIPO A PROVEEDORES" va a Anticipos (activo).
5. Para verificar: ROJOFA al 31/08/2026, 15 proveedores, $ 32.125.790,62. STAMP al 30/06/2026, 38 proveedores, $ 45.054.432,89.

### R3.3 Clientes
1. EL SISTEMA DEBE llevar los saldos deudores a "Deudores por ventas".
2. EL SISTEMA DEBE llevar los saldos acreedores (cobrado de más) al pasivo como anticipos de clientes, sin restar de deudores.

### R3.4 Tarjetas a cobrar (puntos 14 y 34)
1. EL SISTEMA DEBE leer las tarjetas desde un bloque de la planilla de proveedores (título con "tarjeta", por ejemplo "SALDOS DE TARJETAS A COBRAR AL 31/08/2026", hasta TOTAL o un renglón vacío) o desde una planilla aparte ("tarjeta" + "cobrar", "saldo", "liquidación" o "pendiente" en el título o nombre).
2. SI vienen en los dos lugares, ENTONCES EL SISTEMA DEBE sumarlas y avisar que hay que subirlas en uno solo.
3. EL SISTEMA DEBE mostrar el detalle y un renglón "Tarjetas a cobrar" en el cuadro de clientes y cheques, y en el balance en Créditos por ventas, "Tarjetas de crédito y débito a cobrar" (entre Deudores por ventas y Deudores morosos), en el ESP, la nota de créditos por ventas y el flujo de efectivo.
4. Para verificar (ROJOFA): VISA 3.301.510 + MASTERCARD 637.480 + NARANJA 880.000 = 4.818.990.

### R3.5 Listados sin CUIT y con hojas Resumen y Detalle (puntos 15 y 16)
1. EL SISTEMA DEBE aceptar listados con "Código" interno en lugar de CUIT (reconocidos por ("cuit" o "código") + "saldo"), y mostrar la razón social.
2. SI hay varias columnas "Saldo…", ENTONCES EL SISTEMA DEBE tomar la de más a la derecha.
3. SI la planilla tiene una hoja "Detalle" y otra más, ENTONCES EL SISTEMA DEBE leer solo la otra, con o sin CUIT.
4. Para verificar (STAMP al 30/06/2026): clientes 12 / $ 369.740,75; proveedores 38 / $ 45.054.432,89. Leyendo las dos hojas daba 360 renglones / $ 37,2 M y 263 / $ 90,1 M.

### R3.6 Cheques
1. EL SISTEMA DEBE tomar solo los cheques pendientes al cierre (emitidos hasta el cierre y con fecha de pago posterior). Los a cobrar van a "Cheques de cobro diferido" y los a pagar a "Cheques de pago diferido".
2. EL SISTEMA DEBE listar los demás sin sumarlos.

### R3.7 Planes de pago (punto 17)
1. EL SISTEMA DEBE leer el plan de cuotas y el detalle de pagos de cada plan de Mis Facilidades.
2. EL SISTEMA DEBE calcular la deuda como capital − capital cancelado, contando solo las cuotas pagadas hasta la fecha de cierre, y separarla en corriente (vence en los 12 meses siguientes o ya vencida impaga) y no corriente.
3. EL SISTEMA DEBE calcular los intereses financiero y resarcitorio pagados en el ejercicio, según la fecha de pago.
4. EL SISTEMA DEBE dejar que el usuario elija el estado de cada plan: Vigente, Caduco, Anulado, Reformulado, No vigente o Rechazado, y conservarlo entre cargas.
5. EL SISTEMA DEBE contar para un plan no vigente deuda 0 (corriente y no corriente) y sí sus intereses pagados.
6. EL SISTEMA DEBE mostrar "Posible caduco – verificar" como aviso, sin tratarlo como marca del usuario y sin mostrarlo en planes ya marcados.
7. EL SISTEMA DEBE no incluir los planes presentados después del cierre (hecho posterior).
8. Para verificar (STAMP al 30/06/2026): con S397296, U397558, U621903, U919325 y V197673 marcados como caducos, deuda = 116.842.659,52 (corriente 84.173.501,92; no corriente 32.669.157,60). W150164 (04/06/2026) es deuda al cierre. W367523 (23/07/2026) es posterior y no va.

---

## R4. Ejercicios y períodos

**Historia:** Como contador, quiero que cada cliente tenga una proyección por ejercicio y que un documento no caiga en el período equivocado.

1. EL SISTEMA DEBE mantener una proyección por cliente y año de cierre.
2. EL SISTEMA DEBE calcular el año de cierre de un período como `año` si `mes <= mes_cierre`, y `año + 1` si no.
3. EL SISTEMA DEBE armar los 12 meses del ejercicio según el mes de cierre del cliente (cierre en junio: julio a junio).
4. EL SISTEMA DEBE nombrar la proyección `Proyeccion <año del último mes> - <EMPRESA>`. El ejercicio se lee de los 12 meses y no del nombre.
5. CUANDO el cliente no tiene ninguna proyección y se sube el primer documento, EL SISTEMA DEBE crear la primera sola.
6. CUANDO el usuario toca "Empezar un nuevo período" y confirma, EL SISTEMA DEBE crear la proyección vacía del período siguiente al último. Solo se puede si el último ya tiene datos. Nunca se empieza un período solo.
7. CUANDO el usuario sube documentos, EL SISTEMA DEBE pedirle el período ("Período de estos documentos") con el más nuevo por defecto.
8. SI el documento es de un período no empezado, de un período anterior al primero o de un período distinto del elegido, ENTONCES EL SISTEMA DEBE no cargar nada, guardar el archivo aparte con estado "Fuera de período" e informar el motivo. Si era correcto, el usuario empieza o elige el período y lo vuelve a subir.
9. EL SISTEMA DEBE mostrar en la ficha del cliente una pestaña por período, con el más nuevo por defecto.
10. CUANDO el usuario pide "Volver a cargar un mes", EL SISTEMA DEBE reprocesar los documentos ya guardados de ese mes sin subirlos de nuevo.
11. CUANDO el usuario pide "Borrar un mes" y confirma, EL SISTEMA DEBE guardar una versión, dejar el mes como estaba antes de cargarlo, sacar las cuotas de préstamos de ese mes y marcar los documentos como "Borrados" (siguen guardados). EL SISTEMA DEBE avisar qué hojas armadas con documentos del cierre hay que revisar (planes, retenciones, inversiones, clientes y cheques).
12. CUANDO el usuario cambia el mes de cierre, EL SISTEMA DEBE guardar una versión y, si la proyección tenía datos de otro ejercicio, armar una nueva al reprocesar. **[A confirmar AC-14]**
13. EL SISTEMA DEBE cerrar los ejercicios en orden y no permitir generar el balance de un ejercicio posterior al abierto. El balance del ejercicio nuevo se habilita cuando se cierra el anterior; mientras tanto se pueden seguir cargando meses.
14. DONDE se cierra de nuevo un ejercicio ya cerrado (corrección de un balance cerrado), EL SISTEMA DEBE guardar antes una copia de los datos del año siguiente.
15. Para verificar: cierre en junio, período 2026-06 → ejercicio 2026; período 2026-07 → ejercicio 2027. Cierre en diciembre, período 2026-12 → ejercicio 2026. Un documento de 2027-03 sin período 2027 empezado se rechaza y no escribe ninguna celda.

---

## R5. Balance paso a paso (puntos 18 a 24)

**Historia:** Como contador, quiero una página guiada que me diga qué falta para armar el balance y me deje generarlo y cerrarlo.

### R5.1 Tarjeta y página de pasos (punto 18)
1. EL SISTEMA DEBE mostrar en la ficha del cliente una tarjeta "Balance" con los 8 pasos y su estado (✓ listo, ! falta, ○ opcional, · más adelante) y el botón "Armar el balance paso a paso (X de 8 listos)".
2. EL SISTEMA DEBE dar a cada paso un ancla `#paso-N` para volver directo después de una acción.
3. EL SISTEMA DEBE trabajar con el ejercicio elegido, con botones "Ejercicio: 2027 / 2026".

| Paso | Qué se revisa |
|---|---|
| 1. Proyección: los 12 meses | Meses con datos. Lista los que faltan. |
| 2. Saldos al cierre (opcional) | Proveedores, clientes, tarjetas y cheques cargados, por listado. |
| 3. Índices FACPCE | Los 12 meses del ejercicio y el cierre anterior (en nominal, solo el cierre y el cierre anterior). |
| 4. Datos de la sociedad y firmantes | Obligatorios: razón social, CUIT, domicilio, actividad, N° de ejercicio, responsable y cargo. Avisa sin frenar: auditor, matrícula, fecha del informe. |
| 5. Balance anterior (comparativo) | Cuántos importes del comparativo hay cargados. Si es el primer ejercicio, queda vacío. |
| 6. Generar el balance | Si existe y si quedó viejo (cambió la proyección o los datos después). |
| 7. Revisar la hoja de control | Controles OK / REVISAR y avisos al generar. |
| 8. Cerrar el ejercicio | Botón con confirmación, habilitado cuando existe el balance. |

### R5.2 Índices FACPCE (punto 19)
1. EL SISTEMA DEBE mostrar un formulario con mes (propone el primer mes que falta o el siguiente al último cargado), índice (acepta coma o punto decimal) y "Guardar índice", y mostrar el último índice cargado.
2. EL SISTEMA DEBE rechazar un mes inválido, un índice ≤ 0 y un índice menor al 90 % o mayor al 130 % del mes anterior.
3. SI el mes ya existía, ENTONCES EL SISTEMA DEBE corregirlo y guardar antes una versión.
4. Para verificar: 10/2026 = 12.790,5 se acepta; 11/2026 = 1.279.050 se rechaza.

### R5.3 Unidad de medida (punto 20)
1. EL SISTEMA DEBE ofrecer al generar "Ajustado por inflación (RT 54)" o "Nominal", con la última elegida por el cliente y "Ajustado" si no hay.
2. EL SISTEMA DEBE guardar los dos balances por separado: "Balance <año> - <razón>" y "Balance <año> - <razón> (nominal)".
3. AL cerrar el ejercicio, SI están los dos, EL SISTEMA DEBE pasar el ajustado al año siguiente.
4. Para verificar (ROJOFA): resultado del ejercicio anterior 33.126.023,98 (nominal, igual al balance 2025 presentado) y 44.236.880,96 reexpresado.

### R5.4 % de compras al costo (punto 21)
1. EL SISTEMA DEBE mostrar "Compras al costo de lo vendido (Anexo VII): __ %" de 0 a 100, con valor inicial 70 o el último usado. El resto va a "Compras y gastos varios" del Anexo VIII.
2. EL SISTEMA DEBE rechazar un valor fuera de 0 a 100.
3. AL generar, EL SISTEMA DEBE avisar: "CONTROLAR – Anexo VII: las compras se repartieron X% / Y% entre costo y gastos. Revisar que corresponda a este cliente".
4. Para verificar (ROJOFA, 70 %): compras 365.662.939,41 → costo 255.964.057,59 y gastos 109.698.881,82. Con 150 % se rechaza.

### R5.5 Bienes de cambio y efectivo (puntos 22 y 23)
1. EL SISTEMA DEBE mostrar los campos "Bienes de cambio al cierre (inventario final): $" y "Efectivo en caja al cierre (arqueo): $", completados con lo último guardado.
2. EL SISTEMA DEBE aceptar `9875650,50`, `9.875.650,50` y `9875650.50`, y rechazar negativos y texto.
3. EL SISTEMA DEBE guardarlos en los datos del cliente. Los bienes de cambio van al ESP y a la existencia final del Anexo VII. El efectivo va a Caja y bancos, renglón "Efectivo", y no sale de ningún documento.
4. Para verificar (STAMP): efectivo 15.000.000 y mercaderías 652.000 quedan cargados. "abc" se rechaza.

### R5.6 Documentos subidos para el balance (punto 24)
1. EL SISTEMA DEBE listar en el paso 5 los documentos subidos (balance anterior, resumen registral, constancia), del más nuevo al más viejo, con nombre descargable, fecha y hora, y botón "Borrar" con confirmación.
2. CUANDO el usuario borra, EL SISTEMA DEBE marcar el documento como borrado con la fecha y no eliminar el archivo.
3. EL SISTEMA DEBE validar que el archivo pertenece al cliente (sin salir de su carpeta con `../`).
4. EL SISTEMA DEBE aclarar en la confirmación que los datos ya tomados de ese documento no se borran.

### R5.7 Hoja de control y avisos (punto 35)
1. EL SISTEMA DEBE mostrar al generar, en pantalla y en la hoja de control: el reparto de compras entre costo y gastos, las remuneraciones sin detalle de aportes, las diferencias del EEPN imputadas a resultados no asignados y la falta de existencia final si no se cargó.
2. EL SISTEMA DEBE mostrar los controles OK / "⚠ REVISAR" con la diferencia, entre ellos: activo = pasivo + PN, resultado del EERR = resultado del EEPN y RECPAM mes a mes = RECPAM por diferencia patrimonial. SI no coinciden, ENTONCES EL SISTEMA DEBE avisar cuánto y no forzar el cierre.

---

## R6. Balance anterior y datos de la sociedad (puntos 25 a 27)

**Historia:** Como contador, quiero subir el balance anterior en PDF o Excel y que el sistema complete el comparativo y los datos de la sociedad.

1. EL SISTEMA DEBE reconocer por contenido: Resumen del Sistema Registral ("SISTEMA REGISTRAL" / "REFLEJO DE DATOS REGISTRADOS"), Constancia de Inscripción y Balance anterior (secciones "situación patrimonial", "estado de resultados", "evolución del patrimonio", anexo con "acumuladas al cierre").
2. EL SISTEMA DEBE leer el balance anterior en `.pdf`, `.xls`, `.xlsx` y `.xlsm`, con las mismas reglas.
3. EN Excel, EL SISTEMA DEBE reconocer cada estado o anexo por su contenido, no por el nombre de la hoja.
4. EN PDF con texto, EL SISTEMA DEBE extraer el texto con la posición de cada palabra, reconocer cada estado por su título y armar las columnas por la posición horizontal de los títulos de columna (fechas del ejercicio y del comparativo). Un renglón puede ocupar varias líneas: se unen las de la descripción y se toman los importes de la línea que los tiene.
5. EN PDF escaneado, EL SISTEMA DEBE aplicar OCR y seguir igual, y correr los controles (ESP: activo = pasivo + PN; ER: los renglones suman el resultado; EEPN: las columnas suman el total). SI alguno no cierra, ENTONCES EL SISTEMA DEBE mostrar el aviso y dejar los datos para revisar antes de usarlos.
6. EL SISTEMA DEBE aceptar importes en formato argentino (`1.234.567,89`) y negativos entre paréntesis.
7. EL SISTEMA DEBE tomar del balance anterior:
   - ESP: cada rubro a la columna comparativo (fecha más nueva) y al inicio del ejercicio anterior, separando corriente y no corriente.
   - Estado de resultados: ventas, costo, comercialización, administración, financiación, RECPAM y resultados financieros (con signo), Dto. 814, ganancias y resultado. Controla que los renglones sumen el resultado.
   - EEPN: saldo al inicio y total, aportes y distribuciones.
   - Anexo de bienes de uso: por rubro, valor de origen, amortización acumulada y tasa = amortización del ejercicio / valor de origen, sin redondear.
   - Anexo de gastos: total de cada renglón y columna de explotación.
   - Datos de la entidad: firmante, cargo, auditor, título y matrícula, N° de ejercicio + 1, capital (cantidad y VN, solo si cantidad × VN = capital del EEPN) y socios. Domicilio, inscripción y duración solo si la denominación coincide con el cliente.
8. EL SISTEMA DEBE tomar del Resumen Registral: domicilio legal (si no hay, el fiscal), actividades 1 y 2, inscripción en el organismo de control y clasificación PyME (Ley 25.300).
9. EL SISTEMA DEBE completar solo datos vacíos. SI ya hay un dato distinto, ENTONCES EL SISTEMA DEBE no cambiarlo e informarlo.
10. EL SISTEMA DEBE tratar un dato en 0 como vacío si el documento trae un importe distinto de 0.
11. SI el CUIT del documento no es el del cliente, ENTONCES EL SISTEMA DEBE no cargar nada.
12. EL SISTEMA DEBE dejar todo lo leído y las diferencias en un informe.
13. **Punto 26 (EEPN).** EL SISTEMA DEBE comparar la suma de las columnas (capital, ajuste, aportes irrevocables, reservas, resultados no asignados) con la columna total del PN (la primera titulada "Patrimonio neto…" o "Total", no la del comparativo), en el saldo al inicio y en el total. SI no coinciden, ENTONCES EL SISTEMA DEBE imputar la diferencia a resultados no asignados y avisar.
14. **Punto 27 (formato STAMP).** EL SISTEMA DEBE aceptar fechas de columna como texto ("30/06/2025") si es la celda entera; una hoja de datos en formato etiqueta | valor ("Número de ejercicio", "Capital social", "Socio Gerente", "Contador / Auditor", "Inscripción RPC" (primera = inscripción, segunda = modificación), "Duración de la sociedad"); anexo de bienes de uso con "Amort. acum. al cierre" y "Amort. del ejercicio"; "Resultados financieros y por tenencia, incl. RECPAM" como renglón (no subtotal); "Ingresos y egresos" y "Venta (de) bienes de uso" en otros resultados; e ignorar renglones que empiezan con "Control".
15. Para verificar (ROJOFA, Excel): los tres controles del comparativo (activo = pasivo + PN, resultado anterior, PN anterior) dan 0. Resultados no asignados al cierre anterior 24.144.179,35 (antes 15.142.561,28), al inicio 9.001.618,08, PN total 25.223.418, control del comparativo 0 (antes ~12 M).
16. Para verificar (STAMP, ejercicio anterior): ventas 1.165.861.980,83; costo 553.161.961,22; comercialización 439.036.462,59; administración 75.167.850,03; financiación 20.303.260,65; resultados financieros −46.085.114,23; resultado 32.107.332,11. Ejercicio N° 25. Capital 30.000 cuotas de VN $1. Firma Daniel O. Bellos, Socio Gerente.
17. Para verificar el PDF: la lectura en PDF no se probó con datos reales. EL SISTEMA DEBE dar los mismos importes que la versión Excel al subir el balance anterior de ROJOFA y el de STAMP en PDF. El estudio sube esos PDF a la carpeta de pruebas (`balance_anterior/ROJOFA/` y `balance_anterior/STAMP/`, R10.8).

---

## R7. Balance: cálculos y anexos (puntos 28 a 35)

**Historia:** Como contador, quiero que el balance salga con los mismos importes que mi planilla, ajustado o nominal, con comparativos reexpresados.

1. EL SISTEMA DEBE generar ESP, estado de resultados, EEPN, flujo de efectivo, notas y los anexos III (bienes de uso), VII (costo de lo vendido) y VIII (gastos), con los nombres del modelo CENCyA N° 27 (RT 54), más la carátula y la hoja de control.
2. **Punto 28.** EL SISTEMA DEBE reexpresar siempre la columna comparativa a moneda de cierre con el coeficiente FACPCE (índice al cierre / índice al cierre anterior), también en el nominal. SI faltan los índices, ENTONCES EL SISTEMA DEBE usar coeficiente 1. Aplica a ESP, ER, EEPN, flujo, notas y anexos III, VII y VIII. En el nominal, el ejercicio actual va en pesos históricos y los textos dicen que los comparativos están reexpresados.
   Para verificar (ROJOFA, coeficiente 1,3354): ventas 2025 = 675.892.549 y resultado 2025 = 20.221.554, iguales en nominal y ajustado.
3. **Punto 29 (Anexo III).** "Al inicio" = valor residual del cierre anterior (valor de incorporación − amortización acumulada) × coeficiente. Amortización acumulada al inicio = 0. Amortización del ejercicio = (valor de incorporación × coeficiente + altas) × tasa, con tope en el residual. Comparativo = el mismo residual.
   Para verificar (ROJOFA, nominal): Instalaciones inicio 14.610.517,21, del ejercicio 1.325.814, neto al cierre 13.284.703. Muebles y útiles 49.144.016,69, 4.459.516, 44.684.500. Total 63.754.533,90, 5.785.330, 57.969.203.
4. **Punto 30 (Anexo VII).** EL SISTEMA DEBE armar: existencia inicial + compras × % al costo + gastos de explotación (columna de explotación del Anexo VIII) = subtotal; menos existencia final (mostrada en positivo y restada) = costo de lo vendido. En el comparativo, compras = costo − existencia inicial + existencia final.
5. **Punto 31.** EL SISTEMA DEBE reexpresar la existencia inicial con el coeficiente del comparativo (también en el nominal), para que coincida con la existencia final del comparativo, y reconocer la diferencia con la histórica como resultado por tenencia en "Resultados financieros y por tenencia". En el ajustado esa diferencia es 0.
   Para verificar (ROJOFA, nominal, existencia final de prueba 9.500.000): existencia inicial 13.188.059 (= 9.875.650 × 1,3354); costo 362.023.356; resultado por tenencia +3.312.409; resultado del ejercicio sin cambios (−109.961.522).
6. **Punto 32 (Anexo VIII).** EL SISTEMA DEBE armar el cuadro estándar para todos los clientes, con las columnas Explotación / Comercialización / Administración / Financiación / Total / Comparativo, los renglones y los porcentajes por defecto de la tabla del diseño (sección 7.4). Los porcentajes se pueden cambiar por cliente. El renglón del ER "Otros gastos operativos" pasa a "Gastos de financiación". El comparativo sale renglón por renglón del anexo del balance anterior, reexpresado. El comparativo de gastos de explotación es la columna de explotación del anexo anterior, no el costo de lo vendido.
   Para verificar (ROJOFA, nominal, 60 % al costo): sueldos 97,3 M (48,6 / 19,5 / 29,2); amortizaciones 5.785.330; SP 1.874.123; compras y gastos varios 146,3 M (73,1 / 43,9 / 29,3); IIBB 17.387.761; compras al costo 219,4 M. Comparativo 2025 en moneda de 2025: 304.053.670.
7. **Punto 33.** EL SISTEMA DEBE calcular remuneraciones a pagar = sueldos del último mes (bruto + no remunerativo) − aportes del empleado (301 + 302). SI no hay detalle de aportes, ENTONCES EL SISTEMA DEBE dejar el bruto y avisar que se revise.
   Para verificar (STAMP, junio 2026): 29.319.707,58 − 4.641.202,15 = 24.678.505,43.
8. EL SISTEMA DEBE calcular las cargas sociales a pagar como el total del detalle de contribuciones del F.931 del mes de cierre.
9. EL SISTEMA DEBE calcular RECPAM mes a mes sobre la posición monetaria y como control por diferencia patrimonial.
10. EL SISTEMA DEBE aplicar el impuesto a los débitos y créditos con un % a gasto parametrizable por cliente, y el resto como crédito fiscal. **[A confirmar AC-10: valor por defecto y diferencia de ROJOFA]**
11. El ajuste por inflación impositivo (Título VI, hoja API IMPOSITIVO del Python) queda **fuera de esta versión** (AC-7b).
12. EL SISTEMA DEBE dar los mismos importes que el sistema Python para ROJOFA, STAMP, DEL RIO y JRB LOGISTICA. Cualquier diferencia se resuelve contra el documento de reglas (puntos 1 a 37), no contra el código Python. JRB LOGISTICA no tiene "Para verificar" propio: se compara solo contra sus planillas de referencia.

---

## R8. Tablero de pendientes (puntos 36 y 37)

**Historia:** Como responsable del estudio, quiero ver por cliente y por mes qué falta cargar, para reclamarlo.

1. EL SISTEMA DEBE mostrar una fila por cliente y una columna por mes, con el estado de cada celda: Cargado sin avisos, Cargado con avisos, Falta documentación (con el detalle de lo que falta), Hay documentos sin cargar, Revisar (el control dio diferencia), Sin documentos y marca de mes de cierre.
2. EL SISTEMA DEBE avisar además de F.931, Libro IVA e IIBB: bancos (por banco), Salud Pública, TEM, IIBB Tucumán, retenciones y DDJJ de IVA.
3. EL SISTEMA DEBE considerar "mensual" un documento que aparece en 2 o más meses de la ventana, y reclamarlo desde el primer mes en que apareció.
4. EL SISTEMA DEBE marcar los meses vacíos en medio del período como "todo el mes".
5. EN el mes de cierre del cliente, EL SISTEMA DEBE pedir saldos de proveedores, saldos de clientes, balance anterior (si no se subió ninguno) e índice FACPCE del cierre.
6. CUANDO un mes estaba completo y deja de estarlo, EL SISTEMA DEBE pasarlo a FALTA con los nombres de lo que falta.
7. EL SISTEMA DEBE aceptar el mes "hasta" y la cantidad de meses (6, 12, 18, 24 o 36), por defecto 12 meses hasta el mes pasado.
8. EL SISTEMA DEBE mostrar la barra: « N meses antes, ‹ mes anterior, selector de mes y cantidad con "Ver", mes siguiente › y N meses después » (sin pasar del mes pasado), y "Hoy".
9. EL SISTEMA DEBE tener "Actualizar" y "Descargar en Excel", los dos respetando el período elegido.
10. EL SISTEMA DEBE permitir filtrar: Todos, Con pendientes, Al día, Sin documentos, y buscar por nombre o CUIT.
11. EL SISTEMA DEBE mostrar cuántos clientes tienen pendientes y cuántos todavía no tienen documentos.
12. Para verificar (ventana nov-2025 a oct-2026): ROJOFA ago-26 falta "Saldos de clientes al cierre"; ROJOFA sep-26 falta "Banco BBVA".

---

## R9. Integración con EMCYA

1. EL SISTEMA DEBE no modificar código existente salvo el enganche mínimo: (a) un ítem "Proyecciones" en el menú de `_Layout.cshtml`, (b) una línea en `Program.cs`, (c) la referencia al proyecto nuevo en `.slnx`, `EMCYA.Web.csproj` y `Dockerfile`, y (d) un enlace en la lista de clientes.
2. EL SISTEMA DEBE leer los clientes del módulo **desde la tabla existente `clients`** (clientes activos): razón social = `Company`, CUIT = `Arca`. No se importa ninguna lista de clientes del sistema Python. EL SISTEMA DEBE guardar lo que falta (mes de cierre, alias de carpeta) en una tabla nueva, sin alterar `clients`.
3. CUANDO un cliente de `clients` todavía no tiene mes de cierre en el módulo, EL SISTEMA DEBE mostrarlo en la lista con el aviso "Falta el mes de cierre" y pedirlo al subir el primer documento (o tomarlo de la Constancia de Inscripción). Un cliente sin CUIT en `Arca` se puede usar eligiéndolo a mano, y la lista avisa que no se detecta solo.
4. EL SISTEMA DEBE emparejar los documentos con los clientes **solo por el CUIT de `clients.arca`** (comparando dígitos) o por el CBU de sus cuentas. Un cliente tiene un solo CUIT (AC-6).
5. EL SISTEMA DEBE crear tablas nuevas con prefijo `proy_`, con migraciones propias.
6. EL SISTEMA DEBE usar **el mismo `_Layout.cshtml` de EMCYA** (encabezado, menú lateral y pie). EL SISTEMA DEBE agregar al menú un ítem "Proyecciones" con el mismo formato de submenú que "Impuestos" y "Laboral", con las opciones "Cargar documentos", "Clientes", "Tablero de faltantes" e "Índices FACPCE", marcado como activo en las pantallas del módulo (AC-1b).
7. DENTRO del área de contenido, EL SISTEMA DEBE usar **la estética de las capturas del sistema de proyecciones** (AC-1): tarjetas blancas, acento carmín, botones pizarra, zona de arrastre, barra de 12 meses del cierre, insignias de estado y tablero de colores. Estos estilos se aplican solo dentro del contenedor del módulo y no cambian el encabezado, el menú ni las demás pantallas de EMCYA.
8. EL SISTEMA DEBE escribir los textos de pantalla en español rioplatense ("subí", "tocá", "revisá", "arrastrá", "elegí").
9. EL SISTEMA DEBE mostrar los importes con `CultureInfo("es-AR")` (`1.234.567,89`) y las fechas como `dd/MM/yyyy`. EL SISTEMA DEBE aceptar importes tipeados con coma o punto.
10. EL SISTEMA DEBE permitir el acceso solo a los roles Admin y Colaborador. SI entra un usuario con rol Cliente, ENTONCES EL SISTEMA DEBE responder "acceso denegado".
11. EL SISTEMA DEBE no usar la clave fiscal ni la tabla `arca_accesses` (no lee ni `PasswordHash` ni `Cuit`). Trabaja solo con los archivos subidos.
12. EL SISTEMA DEBE mostrar el menú del módulo solo a los roles permitidos.

---

## R10. Requisitos no funcionales

1. **Concurrencia.** EL SISTEMA DEBE serializar las cargas del mismo cliente (dos usuarios no escriben el mismo ejercicio a la vez) y permitir cargas de clientes distintos en paralelo. Reemplaza el candado global del sistema Python.
2. **Atomicidad.** CADA carga de un mes DEBE hacerse en una transacción: o se escribe todo o no se escribe nada.
3. **Archivos.** EL SISTEMA DEBE guardar los documentos fuera de `wwwroot`, en el volumen de datos configurado (`FileUpload:StoragePath`), con una carpeta por cliente y período.
4. **Tamaño.** EL SISTEMA DEBE aceptar archivos de hasta 20 MB por archivo (extractos de ~40 páginas) y mostrar el avance de cada uno cuando se suben varios. **[A confirmar AC-17: límite del proxy]**
5. **Seguridad de entrada.** EL SISTEMA DEBE validar extensión y firma del archivo, normalizar el nombre y rechazar rutas con `..`. Los POST llevan token antifalsificación.
6. **Auditoría.** EL SISTEMA DEBE guardar quién y cuándo subió, borró, reprocesó, cerró y generó. Los datos de clientes no se escriben en logs.
7. **Determinismo.** EL SISTEMA DEBE no usar IA generativa (Gemini) para leer estos documentos. La lectura es por reglas, para dar siempre el mismo importe.
8. **Pruebas.** CADA punto del documento de cambios con "Para verificar" DEBE tener una prueba xUnit que usa los importes de este documento. Las pruebas con documentos reales leen los archivos de la **carpeta de pruebas del servidor** `/srv/emcya/pruebas-proyecciones/` (variable `EMCYA_FIXTURES_DIR`), definida en `design.md` sección 12.1. Esa carpeta está fuera del repositorio, fuera de `wwwroot` y **no se monta en el contenedor web**. Las pruebas se corren en un contenedor del SDK que la monta solo lectura, así los documentos no salen del servidor.
   - **Mantiene:** el estudio. Sube y reemplaza los documentos por SFTP, y actualiza las planillas de referencia cuando cambia una regla.
   - **Lee:** solo la cuenta del servidor que corre las pruebas (el desarrollador), con permiso de lectura.
   - **Clientes:** ROJOFA, STAMP, los 5 DEL RIO y JRB LOGISTICA (pedidos en el prompt), COMISA (IIBB Catamarca), FD DIAGNOSTICS (préstamos) y JRB LOGISTICA (FCI), con los PDF del balance anterior de ROJOFA y STAMP.
9. **Rendimiento.** EL SISTEMA DEBE procesar un documento de ~40 páginas con texto en la caché en menos de 1 s, y mostrar el tablero de 55 clientes × 12 meses en menos de 3 s.
10. **Despliegue.** EL SISTEMA DEBE funcionar en la imagen Docker de Linux de EMCYA. SI se usa OCR, ENTONCES la imagen DEBE incluir Tesseract con idioma español.
11. **Cultura.** EL SISTEMA DEBE funcionar con `es-AR` en el contenedor (hay que comprobar que ICU esté disponible).

---

## Alcance

| Incluido | Fuera de esta versión |
|---|---|
| R1 a R10, incluidos préstamos, FCI e IIBB Catamarca. La pantalla "Cargar documentos" de las capturas, donde se suben archivos de varios clientes y el sistema detecta cada uno (R1.1.1, supuesto AC-24). | Ajuste por inflación impositivo (API IMPOSITIVO). Comparar contra una planilla cargada a mano (como pantalla; la comparación queda solo como prueba automática de paridad). Pasar una planilla vieja al formato nuevo. Procesamiento de una carpeta "bandeja" en el servidor. Renombrar documentos ya guardados. Cualquier uso de CUIT y clave fiscal para bajar datos de ARCA. Reescribir módulos existentes (Salarios, Impuestos, Comprobantes). |

---

## Lista de puntos "A confirmar con el estudio"

| ID | Pregunta | Por qué importa |
|---|---|---|
| AC-1 | **RESUELTO:** dentro del contenido se usa la estética de las capturas (carmín #C0263F, tarjetas, tablero de colores). | Ver R9.7. |
| AC-1b | **RESUELTO:** se usa el mismo `_Layout.cshtml` de EMCYA y se agrega el ítem "Proyecciones" al menú. No hay layout propio del módulo. | Ver R9.6. |
| AC-2 | **RESUELTO:** el módulo va en net10.0. | — |
| AC-3 | **RESUELTO:** se descarta `cambios_para_facundo_2026-12-01_parte10.md` y el punto 38. La especificación son los puntos 1 a 37. JRB LOGISTICA se prueba solo contra sus planillas de referencia. | — |
| AC-4 | **RESUELTO:** no se toca `src/EMCYA.Proyecciones/`. La biblioteca nueva se llama `EMCYA.Modulos.Proyecciones` para no mezclarse con esa carpeta. | — |
| AC-5 | **RESUELTO:** los clientes se leen de la tabla `clients` y se emparejan por CUIT (`Arca`). No se importa la lista del Python. Pendiente menor: los clientes sin CUIT en `Arca` se usan eligiéndolos a mano (R9.3). | — |
| AC-6 | **RESUELTO:** un cliente, un CUIT (`clients.arca`). | — |
| AC-7 | **RESUELTO:** entran préstamos, FCI e IIBB Catamarca (R1.1.2, R2.7). | — |
| AC-7b | **RESUELTO:** no entran API impositivo, comparar planilla (como pantalla), pasar planilla vieja, bandeja ni renombrar documentos viejos. | Ver "Alcance". |
| AC-8 | ¿Se migra el histórico (reprocesar `entrada/` y comparar con `salida/*.xlsx`) o se empieza de cero? | Define la tarea de importación. |
| AC-9 | **RESUELTO:** el balance se exporta con valores, sin fórmulas vivas. Queda confirmado D2 (motor en C#). | — |
| AC-9b | ¿Se editan celdas de la proyección a mano? Hoy se hace en Excel. | Define si hace falta pantalla de edición. |
| AC-10 | Débitos y créditos (parte a gasto): el sistema da 3,1 M y el balance del estudio 2,25 M (ROJOFA). ¿Qué % y qué base usa el estudio? El LEEME dice 67 % a gasto y 33 % crédito fiscal. | Pendiente conocido. |
| AC-11 | El LEEME dice gastos 70/20/10 y el punto 32 define otros porcentajes por renglón. ¿Rige el punto 32? | Contradicción. |
| AC-12 | Versiones: ¿10 por cliente o 10 por cliente y ejercicio? El prompt dice por cliente, el punto 8 dice "por cliente y planilla". | Retención. |
| AC-13 | Si el CUIT del documento no es el del cliente de la ficha: ¿se rechaza o se avisa? | Evita cargar datos en el cliente equivocado. |
| AC-14 | Cambiar el mes de cierre con datos cargados: ¿se rearma el ejercicio o se bloquea? | Datos existentes. |
| AC-15 | Las reglas (regex y columnas) hoy se editan en `configuracion.xlsx` sin tocar código. ¿Pueden pasar a archivos JSON versionados en el repositorio (cambio = despliegue)? | Define si hace falta pantalla de reglas. |
| AC-16 | **RESUELTO:** carpeta `/srv/emcya/pruebas-proyecciones/` en el servidor, no montada en el contenedor web. La mantiene el estudio (SFTP) y la lee solo la cuenta que corre las pruebas. Estructura en `design.md` 12.1. | — |
| AC-17 | Infraestructura: ¿hay proxy con límite de subida (nginx)? ¿Se puede instalar Tesseract en la imagen? ¿Quién aplica las migraciones en producción (no hay `Migrate()` al arrancar)? ¿Hay copia de seguridad del volumen de archivos? | Despliegue. |
| AC-18 | `appsettings.json` está versionado en git con valores en `Encryption:Key`, `Gemini:ApiKey`, `AIService:ApiKey` y `EmailSettings:SmtpPassword`. | Hallazgo de seguridad fuera del alcance. Conviene rotarlas. |
| AC-19 | Todos los controladores usan `[Authorize]` sin roles y los usuarios con rol Cliente pueden iniciar sesión por la misma cookie. El panel de Hangfire acepta a cualquier usuario autenticado. | Hallazgo existente. El módulo se protege solo, pero el resto sigue abierto. |
| AC-20 | El módulo actual de Salarios/Impuestos (`reports`, Gemini) ya guarda F.931, SP, IIBB y TEM por cliente y mes. ¿Conviven? ¿Se reutilizan esos archivos? | Posible dato duplicado. |
| AC-21 | ¿Quiénes usan el módulo y cuántos a la vez? | Concurrencia. |
| AC-22 | "Mis Comprobantes" figura en el prompt, pero el Python solo lee el ZIP del Libro IVA Digital. ¿Hay que leer Mis Comprobantes (CSV/Excel de ARCA)? | Tipo de documento sin regla. |
| AC-23 | La pantalla Clientes elimina clientes de verdad. Las tablas del módulo apuntan a `clients` con `RESTRICT`, así que eliminar un cliente con proyecciones va a fallar con error de base. ¿Se agrega un mensaje claro en esa pantalla (cambio mínimo en código existente) o se pasa a baja lógica? | Evita perder datos contables sin querer. |
| AC-24 | **Supuesto:** "bandeja" (fuera de alcance) es el procesamiento en lote de una carpeta del servidor. La pantalla "Cargar documentos" de la captura, que recibe archivos de varios clientes y detecta cada uno por CUIT o CBU, **sí** entra. Si también querés sacarla, los documentos se suben solo desde la ficha de cada cliente. | Cambia la pantalla de inicio del módulo. |

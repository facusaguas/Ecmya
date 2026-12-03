"""Pasa las reglas de configuracion.xlsx (sistema Python) a los JSON del módulo C#.

Uso:
    py tools/proyecciones/exportar_reglas.py "<ruta>/configuracion.xlsx"

Escribe en src/EMCYA.Modulos.Proyecciones/Reglas/:
    documentos.json   hoja DOCUMENTOS (cómo se reconoce cada tipo por nombre y por contenido)
    conceptos.json    hoja CONCEPTOS  (qué renglón se busca en cada documento y qué importe se toma)
    columnas.json     hoja COLUMNAS   (con qué cuenta se arma cada columna de la proyección)
    parametros.json   hoja PARAMETROS (valores numéricos que se pueden usar en las cuentas)

No lee datos de clientes (la hoja CLIENTES no se exporta).
Avisa si un patrón tiene un escape en mayúscula (\\D, \\S, \\W, \\B): el Python pasa el patrón a minúsculas
y lo cambia sin querer; el C# lo respeta, así que en esos patrones los dos sistemas pueden dar distinto.
"""
import json
import re
import sys
from pathlib import Path

import openpyxl

DESTINO = Path(__file__).resolve().parents[2] / "src" / "EMCYA.Modulos.Proyecciones" / "Reglas"

# Código lógico de cada columna de la proyección (design.md 4.1). La letra es la de la planilla Excel.
CODIGOS = {
    "B": "VTA_GRAVADAS", "C": "VTA_EXENTAS", "D": "CPA_21", "E": "CPA_105", "F": "CPA_27", "G": "CPA_0",
    "H": "CPA_FAC_C", "I": "BRUTO", "J": "NO_REM", "K": "CONTRIB", "L": "SP", "M": "IIBB", "N": "TEM_THYS",
    "R": "DTO_814",
    "D22": "CIERRE_301", "D23": "CIERRE_351", "D24": "CIERRE_302", "D25": "CIERRE_352", "D26": "CIERRE_312",
    "D27": "CIERRE_028", "D28": "CIERRE_360", "D29": "CIERRE_935",
    "D33": "IVA_SALDO", "D34": "IVA_LIBRE_DISP", "D36": "IIBB_A_FAVOR",
}


def filas(ws, desde=5):
    for r in ws.iter_rows(min_row=desde, values_only=True):
        if r and r[0] not in (None, ""):
            yield [("" if v is None else v) for v in r]


def texto(v):
    return str(v).strip() if v is not None else ""


def si(v):
    return texto(v).upper() == "SI"


def main(ruta_config: str) -> int:
    wb = openpyxl.load_workbook(ruta_config, data_only=True, read_only=True)
    avisos = []

    documentos = []
    for r in filas(wb["DOCUMENTOS"]):
        grupos = [[alt.strip() for alt in g.split("|") if alt.strip()] for g in texto(r[2]).split(";") if g.strip()]
        documentos.append({
            "tipo": texto(r[0]),
            "prefijos": [p.strip() for p in texto(r[1]).split("|") if p.strip()],
            "grupos": grupos,
            "descripcion": texto(r[3]),
            "obligatorio": si(r[4]),
        })

    conceptos = []
    for r in filas(wb["CONCEPTOS"]):
        patron = texto(r[3])
        if re.search(r"\\[DSWB]", patron):
            avisos.append(f"CONCEPTOS {texto(r[1])}: el patrón tiene un escape en mayúscula: {patron}")
        conceptos.append({
            "documento": texto(r[0]),
            "codigo": texto(r[1]),
            "descripcion": texto(r[2]),
            "patron": patron,
            "toma": texto(r[4]).lower() or "primero",
            "obligatorio": si(r[5]),
            "estado": texto(r[6]),
        })

    columnas = []
    for r in filas(wb["COLUMNAS"]):
        destino = texto(r[0])
        if destino not in CODIGOS:
            avisos.append(f"COLUMNAS: el destino {destino} no tiene código lógico (agregarlo a CODIGOS)")
            continue
        columnas.append({
            "codigo": CODIGOS[destino],
            "destino": destino,
            "titulo": texto(r[1]),
            "cuenta": texto(r[2]),
            "ajuste": texto(r[3]),
            "soloCierre": si(r[4]),
            "nota": texto(r[5]),
            "estado": texto(r[6]),
        })

    parametros = {}
    for r in filas(wb["PARAMETROS"]):
        try:
            parametros[texto(r[0])] = float(r[1])
        except (TypeError, ValueError):
            avisos.append(f"PARAMETROS {texto(r[0])}: el valor no es un número ({r[1]!r}), no se exporta")

    DESTINO.mkdir(parents=True, exist_ok=True)
    for nombre, datos in (("documentos", documentos), ("conceptos", conceptos),
                          ("columnas", columnas), ("parametros", parametros)):
        (DESTINO / f"{nombre}.json").write_text(json.dumps(datos, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(f"{nombre}.json: {len(datos)} reglas")
    for a in avisos:
        print("AVISO:", a)
    return 0


if __name__ == "__main__":
    if len(sys.argv) != 2:
        print(__doc__)
        sys.exit(2)
    sys.exit(main(sys.argv[1]))

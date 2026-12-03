"""Texto de referencia de pdfplumber para las pruebas de PdfPig (tarea 0.5 del spec).

Uso:
    py tools/pruebas/exportar_texto_referencia.py <carpeta_entrada> <carpeta_salida> [patron_nombre]

Recorre los PDF de <carpeta_entrada> (sin _BORRADOS ni _reemplazados) y guarda, para cada uno,
    <carpeta_salida>/<sha256>.txt    el texto de pdfplumber.extract_text(), un renglón por línea, todas las páginas
y un índice <carpeta_salida>/indice.tsv con: sha256, ruta relativa, cantidad de renglones.

El texto es el mismo que usaban las reglas del sistema Python (motor/lectores.py, _texto_pdf).
Si <carpeta_salida> está dentro del repositorio, se crea un .gitignore para que no se suba (son datos de clientes).
"""
import hashlib
import sys
from pathlib import Path

import pdfplumber


def main(entrada: Path, salida: Path, patron: str | None) -> int:
    salida.mkdir(parents=True, exist_ok=True)
    (salida / ".gitignore").write_text("*\n", encoding="utf-8")
    indice = []
    errores = 0
    for ruta in sorted(entrada.rglob("*.pdf")):
        partes = {p.lower() for p in ruta.parts}
        if "_borrados" in partes or "_reemplazados" in partes or "bandeja" in partes:
            continue
        if patron and patron.lower() not in ruta.name.lower():
            continue
        datos = ruta.read_bytes()
        sha = hashlib.sha256(datos).hexdigest()
        destino = salida / f"{sha}.txt"
        try:
            if not destino.exists():
                lineas = []
                with pdfplumber.open(ruta) as pdf:
                    for pagina in pdf.pages:
                        lineas.extend((pagina.extract_text() or "").splitlines())
                destino.write_text("\n".join(lineas), encoding="utf-8")
            n = len(destino.read_text(encoding="utf-8").split("\n"))
            indice.append(f"{sha}\t{ruta.relative_to(entrada).as_posix()}\t{n}")
        except Exception as e:  # un PDF dañado no frena el resto
            errores += 1
            print(f"ERROR {ruta}: {e}")
    (salida / "indice.tsv").write_text("\n".join(indice) + "\n", encoding="utf-8")
    print(f"{len(indice)} PDF con texto de referencia en {salida} (pdfplumber {pdfplumber.__version__}); {errores} errores")
    return 0 if errores == 0 else 1


if __name__ == "__main__":
    if len(sys.argv) not in (3, 4):
        print(__doc__)
        sys.exit(2)
    sys.exit(main(Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3] if len(sys.argv) == 4 else None))

"""Genera las 3 hojas QR de TalentAR (Laberinto, Pac-Man, Colapso).

Salida en Tools/qr/out/:
  - <juego>_150mm_300dpi.png  -> para imprimir (150 x 150 mm exactos a 300 dpi)
  - <juego>_vuforia.jpg       -> para subir al Vuforia Target Manager (1200 px, < 2 MB)
  - TalentAR_hojas_QR_A4.pdf  -> 3 paginas A4, una hoja de 150 mm por pagina

Uso:  python3 generar_qr.py      (requiere: pip install qrcode pillow)

El QR central solo identifica la hoja; Vuforia rastrea la hoja completa como
Image Target, por eso el fondo lleva detalle irregular y de alto contraste
(sin patrones repetidos) para obtener 4-5 estrellas de "augmentability".
"""
import math
import random
from pathlib import Path

import qrcode
from PIL import Image, ImageDraw, ImageFont

DPI = 300
MM = DPI / 25.4
SIZE = round(150 * MM)  # 1772 px = 150 mm
OUT = Path(__file__).parent / "out"

JUEGOS = {
    "laberinto": {
        "titulo": "LABERINTO",
        "payload": "TALENTAR:LABERINTO:v1",
        "lema": "Tilt and reach the goal",
        "header": (30, 64, 175),
        "fondo": (232, 240, 255),
        "seed": 11,
    },
    "pacman": {
        "titulo": "PAC-MAN",
        "payload": "TALENTAR:PACMAN:v1",
        "lema": "Eat them all!",
        "header": (20, 20, 60),
        "fondo": (10, 10, 40),
        "seed": 22,
    },
    "colapso": {
        "titulo": "COLAPSO",
        "payload": "TALENTAR:COLAPSO:v1",
        "lema": "Reach the center!",
        "header": (190, 30, 45),
        "fondo": (253, 243, 228),
        "seed": 33,
    },
}


def fuente(px, bold=True):
    nombres = (
        ["Arial Bold.ttf", "Arial-BoldMT.ttf", "DejaVuSans-Bold.ttf"]
        if bold
        else ["Arial.ttf", "DejaVuSans.ttf"]
    )
    rutas = ["/System/Library/Fonts/Supplemental/", "/Library/Fonts/", "/usr/share/fonts/truetype/dejavu/", ""]
    for r in rutas:
        for n in nombres:
            try:
                return ImageFont.truetype(r + n, px)
            except OSError:
                pass
    return ImageFont.load_default(px)


def centrar(d, cx, y, texto, f, color):
    w = d.textlength(texto, font=f)
    d.text((cx - w / 2, y), texto, font=f, fill=color)


def generar_qr(payload, lado):
    q = qrcode.QRCode(error_correction=qrcode.constants.ERROR_CORRECT_H, box_size=10, border=2)
    q.add_data(payload)
    q.make(fit=True)
    return q.make_image(fill_color="black", back_color="white").convert("RGB").resize((lado, lado), Image.NEAREST)


# ---------- fondos ----------

def fondo_laberinto(d, rnd, area, color):
    """Laberinto DFS como textura (no repetitiva)."""
    x0, y0, x1, y1 = area
    cols, rows = 22, 20
    cw, ch = (x1 - x0) / cols, (y1 - y0) / rows
    vis = [[False] * cols for _ in range(rows)]
    walls = {}
    stack = [(0, 0)]
    vis[0][0] = True
    while stack:
        c, r = stack[-1]
        vec = [(c + dc, r + dr) for dc, dr in ((1, 0), (-1, 0), (0, 1), (0, -1))
               if 0 <= c + dc < cols and 0 <= r + dr < rows and not vis[r + dr][c + dc]]
        if not vec:
            stack.pop()
            continue
        n = rnd.choice(vec)
        walls[frozenset({(c, r), n})] = True
        vis[n[1]][n[0]] = True
        stack.append(n)
    lw = 7
    for r in range(rows):
        for c in range(cols):
            px, py = x0 + c * cw, y0 + r * ch
            if c + 1 < cols and frozenset({(c, r), (c + 1, r)}) not in walls:
                d.line([(px + cw, py), (px + cw, py + ch)], fill=color, width=lw)
            if r + 1 < rows and frozenset({(c, r), (c, r + 1)}) not in walls:
                d.line([(px, py + ch), (px + cw, py + ch)], fill=color, width=lw)
    d.rectangle(area, outline=color, width=lw + 4)
    # inicio (naranja, abajo-izq) y meta (verde, arriba-der)
    d.ellipse([x0 + 15, y1 - cw + 5, x0 + cw - 5, y1 - 15], fill=(245, 158, 11), outline=(120, 60, 0), width=4)
    d.rectangle([x1 - cw + 8, y0 + 8, x1 - 8, y0 + ch - 8], fill=(34, 197, 94), outline=(10, 80, 30), width=4)


def fondo_pacman(d, rnd, area):
    x0, y0, x1, y1 = area
    azul = (40, 60, 255)
    # pasillos de borde
    for i in range(4):
        m = 18 + i * 55
        d.rounded_rectangle([x0 + m, y0 + m, x1 - m, y1 - m], radius=30, outline=azul, width=8)
    # bloques interiores irregulares en la franja exterior
    for _ in range(26):
        w, h = rnd.randint(40, 120), rnd.randint(30, 90)
        lado = rnd.choice("NSEW")
        if lado in "NS":
            x = rnd.randint(x0 + 30, x1 - w - 30)
            y = rnd.randint(y0 + 30, y0 + 170) if lado == "N" else rnd.randint(y1 - 170 - h, y1 - 30 - h)
        else:
            y = rnd.randint(y0 + 30, y1 - h - 30)
            x = rnd.randint(x0 + 30, x0 + 170) if lado == "W" else rnd.randint(x1 - 170 - w, x1 - 30 - w)
        d.rounded_rectangle([x, y, x + w, y + h], radius=12, outline=azul, width=6)
    # bolitas
    for _ in range(260):
        x, y = rnd.randint(x0 + 20, x1 - 20), rnd.randint(y0 + 20, y1 - 20)
        r = rnd.choice([5, 6, 7, 14])
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 230, 180))
    # fantasmas
    colores = [(255, 0, 0), (255, 184, 255), (0, 255, 255), (255, 184, 82)]
    pos = [(x0 + 90, y0 + 120), (x1 - 150, y0 + 260), (x0 + 120, y1 - 260), (x1 - 180, y1 - 150)]
    for (gx, gy), col in zip(pos, colores):
        d.pieslice([gx, gy, gx + 90, gy + 90], 180, 360, fill=col)
        d.rectangle([gx, gy + 45, gx + 90, gy + 95], fill=col)
        for k in range(3):
            d.polygon([(gx + k * 30, gy + 95), (gx + k * 30 + 15, gy + 80), (gx + k * 30 + 30, gy + 95)], fill=(10, 10, 40))
        for ex in (22, 56):
            d.ellipse([gx + ex - 10, gy + 30, gx + ex + 12, gy + 54], fill="white")
            d.ellipse([gx + ex - 2, gy + 38, gx + ex + 8, gy + 50], fill=(20, 20, 160))
    # pac-man
    px, py = x1 - 200, y1 - 330
    d.pieslice([px, py, px + 110, py + 110], 35, 325, fill=(255, 230, 0))


def fondo_colapso(d, rnd, area):
    x0, y0, x1, y1 = area
    cols = [(190, 30, 45), (20, 20, 20), (240, 120, 30), (120, 60, 20)]
    for _ in range(420):
        x, y = rnd.randint(x0, x1), rnd.randint(y0, y1)
        s = rnd.randint(10, 40)
        c = rnd.choice(cols)
        t = rnd.random()
        if t < 0.45:
            a = rnd.random() * math.tau
            pts = [(x + s * math.cos(a + k * math.tau / 3), y + s * math.sin(a + k * math.tau / 3)) for k in range(3)]
            d.polygon(pts, fill=c)
        elif t < 0.8:
            d.ellipse([x - s / 2, y - s / 2, x + s / 2, y + s / 2], fill=c)
        else:
            d.rectangle([x - s / 2, y - s / 3, x + s / 2, y + s / 3], fill=c)
    # anillos que "caen"
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    for i, rr in enumerate(range(760, 380, -95)):
        d.rectangle([cx - rr, cy - rr, cx + rr, cy + rr], outline=cols[i % 2], width=5)


def hoja(clave, cfg):
    rnd = random.Random(cfg["seed"])
    img = Image.new("RGB", (SIZE, SIZE), cfg["fondo"])
    d = ImageDraw.Draw(img)
    hdr = 230
    d.rectangle([0, 0, SIZE, hdr], fill=cfg["header"])
    color_txt = (255, 220, 0) if clave == "pacman" else "white"
    centrar(d, SIZE / 2, 28, "TalentAR", fuente(60), "white")
    centrar(d, SIZE / 2, 95, cfg["titulo"], fuente(110), color_txt)

    area = (40, hdr + 40, SIZE - 40, SIZE - 40)
    if clave == "laberinto":
        fondo_laberinto(d, rnd, area, cfg["header"])
    elif clave == "pacman":
        fondo_pacman(d, rnd, area)
    else:
        fondo_colapso(d, rnd, area)

    # caja central con QR
    lado = 640
    cx, cy = SIZE // 2, (hdr + SIZE) // 2 - 20
    marco = 30
    bx0, by0 = cx - lado // 2 - marco, cy - lado // 2 - marco
    bx1, by1 = cx + lado // 2 + marco, cy + lado // 2 + marco + 90
    d.rectangle([bx0, by0, bx1, by1], fill="white", outline=cfg["header"] if clave != "pacman" else (255, 220, 0), width=14)
    img.paste(generar_qr(cfg["payload"], lado), (cx - lado // 2, cy - lado // 2))
    lema_bg = cfg["header"] if clave != "pacman" else (40, 60, 255)
    d.rectangle([bx0 + 14, by1 - 90, bx1 - 14, by1 - 14], fill=lema_bg)
    centrar(d, cx, by1 - 82, cfg["lema"], fuente(50), "white")
    # marca de orientacion (esquina) para que el target no sea simetrico
    d.polygon([(SIZE - 10, SIZE - 10), (SIZE - 110, SIZE - 10), (SIZE - 10, SIZE - 110)], fill=(0, 0, 0))
    return img


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    paginas = []
    for clave, cfg in JUEGOS.items():
        img = hoja(clave, cfg)
        img.save(OUT / f"{clave}_150mm_300dpi.png", dpi=(DPI, DPI))
        img.resize((1200, 1200), Image.LANCZOS).save(OUT / f"{clave}_vuforia.jpg", quality=92)
        a4 = Image.new("RGB", (round(210 * MM), round(297 * MM)), "white")
        ox, oy = (a4.width - SIZE) // 2, round(30 * MM)
        a4.paste(img, (ox, oy))
        da = ImageDraw.Draw(a4)
        da.rectangle([ox - 2, oy - 2, ox + SIZE + 2, oy + SIZE + 2], outline=(160, 160, 160), width=2)
        da.text((ox, oy + SIZE + 40), f"Cut along the grey line - 150 x 150 mm - print at 100 % (no scaling) - {cfg['payload']}",
                font=fuente(32, bold=False), fill=(90, 90, 90))
        paginas.append(a4)
        print("ok", clave)
    paginas[0].save(OUT / "TalentAR_hojas_QR_A4.pdf", save_all=True, append_images=paginas[1:], resolution=DPI)


if __name__ == "__main__":
    main()

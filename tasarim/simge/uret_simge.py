# Relios Ara uygulama simgesi: koyu kare zemin (Relios paleti), mavi büyüteç (halka + sap), merceğin içi soluk vurgu.
# Her boyut ayrı çizilir (küçük boyutlarda çizgiler kalın kalsın). Kullanım: python3 uret_simge.py <çıktı.ico>
import math
import sys
from PIL import Image, ImageDraw

KART = (0x15, 0x1A, 0x21, 255)
KENAR = (0x2A, 0x30, 0x3A, 255)
VURGU = (0x90, 0xAF, 0xFF, 255)
MERCEK = (0x26, 0x2F, 0x40, 255)  # vurgu, kart zemininde (%14)


def ciz(s):
    k = 8  # 8 kat büyük çizip küçült (yumuşak kenar)
    S = s * k
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    u = S / 256.0
    pay = 0 if s <= 32 else round(9 * u)
    kose = round(52 * u) if s > 32 else round(S * 0.2)
    d.rounded_rectangle([pay, pay, S - 1 - pay, S - 1 - pay], radius=kose, fill=KART, outline=KENAR, width=max(k, round(2 * u)))
    # mercek: merkez ve yarıçap; küçük boyutlarda halka kalınlaşır
    cx, cy = 105 * u, 105 * u
    r = 58 * u if s > 24 else 62 * u
    kal = max(2.2 * k if s <= 20 else 1.6 * k, 18 * u)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=MERCEK, outline=VURGU, width=round(kal))
    # sap: 45 derece, yuvarlak uçlu
    a = math.radians(45)
    x0 = cx + (r - kal * 0.2) * math.cos(a)
    y0 = cy + (r - kal * 0.2) * math.sin(a)
    x1 = 197 * u
    y1 = 197 * u
    sap = max(kal * 1.25, 26 * u)
    d.line([x0, y0, x1, y1], fill=VURGU, width=round(sap))
    d.ellipse([x1 - sap / 2, y1 - sap / 2, x1 + sap / 2, y1 + sap / 2], fill=VURGU)
    return im.resize((s, s), Image.LANCZOS)


boyutlar = [16, 20, 24, 32, 40, 48, 64, 128, 256]
resimler = [ciz(s) for s in boyutlar]
resimler[-1].save(sys.argv[1], format="ICO", sizes=[(s, s) for s in boyutlar], append_images=resimler[:-1])
if len(sys.argv) > 2:
    # önizleme: her boyut 4 kat büyütülmüş yan yana
    en = sum(s * 4 + 16 for s in boyutlar[:5]) + 256 + 16
    on = Image.new("RGBA", (en, 300), (14, 17, 24, 255))
    x = 8
    for s, im in zip(boyutlar[:5], resimler[:5]):
        on.paste(im.resize((s * 4, s * 4), Image.NEAREST), (x, 8), im.resize((s * 4, s * 4), Image.NEAREST))
        x += s * 4 + 16
    on.paste(resimler[-1], (x, 8), resimler[-1])
    on.save(sys.argv[2])
print("ok", sys.argv[1])

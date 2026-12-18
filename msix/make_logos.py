import sys
from PIL import Image
ico, out = sys.argv[1], sys.argv[2]
im = Image.open(ico)
sizes = im.info.get("sizes") or {im.size}
im.size = max(sizes)
src = im.convert("RGBA")
for name, s in [("Square44x44Logo", 44), ("Square150x150Logo", 150), ("StoreLogo", 50)]:
    src.resize((s, s), Image.LANCZOS).save(f"{out}/{name}.png")

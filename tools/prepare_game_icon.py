"""Prepare installation icons from the committed, user-supplied Evergrove artwork."""
from pathlib import Path
from PIL import Image, ImageOps

root = Path(__file__).resolve().parents[1] / "store-art"
source = root / "icon.webp"
output = root / "icon.png"
# A higher-resolution approved PNG can be supplied later without code changes.
with Image.open(output if output.exists() else source) as original:
    original.load()
    if original.width != original.height or original.width < 256:
        raise ValueError("Evergrove icon must be a square at least 256 pixels wide")
    icon = original.convert("RGB")
    if not output.exists():
        icon.save(output, "PNG")
# Keep the original composition centered in the adaptive icon's visible area.
# Extend its edge pixels into the overscan area rather than redesigning the art.
size, inset = 576, 96
inner = size - 2 * inset
art = ImageOps.fit(icon, (inner, inner), Image.Resampling.LANCZOS)
background = Image.new("RGB", (size, size))
background.paste(art, (inset, inset))
background.paste(art.crop((0, 0, 1, inner)).resize((inset, inner)), (0, inset))
background.paste(art.crop((inner-1, 0, inner, inner)).resize((inset, inner)), (inset+inner, inset))
background.paste(background.crop((0, inset, size, inset+1)).resize((size, inset)), (0, 0))
background.paste(background.crop((0, inset+inner-1, size, inset+inner)).resize((size, inset)), (0, inset+inner))
background.save(root / "adaptive-background.png")
Image.new("RGBA", (size, size), (0, 0, 0, 0)).save(root / "adaptive-foreground.png")
for name in ("icon.png", "adaptive-background.png", "adaptive-foreground.png"):
    with Image.open(root / name) as check:
        check.verify()
print("Evergrove installation icon assets generated successfully")

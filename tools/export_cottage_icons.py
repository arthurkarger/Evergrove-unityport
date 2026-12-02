from pathlib import Path
import cairosvg
root=Path(__file__).resolve().parents[1]
out=root/"Assets/Resources/CottageIcons";out.mkdir(parents=True,exist_ok=True)
for source in sorted((root/"tools/cottage_icons").glob("*.svg")):
    cairosvg.svg2png(url=str(source),write_to=str(out/(source.stem+".bytes")),output_width=96,output_height=96)

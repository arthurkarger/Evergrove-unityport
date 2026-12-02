from pathlib import Path
import cairosvg, json, os
root=Path(__file__).resolve().parents[1]
out=root/"Assets/Resources/CottageIcons";out.mkdir(parents=True,exist_ok=True)
catalog=json.loads((root/"tools/cottagecore_catalog.json").read_text())
batch=os.environ.get("COTTAGE_BATCH","all")
assert batch in ("all","1","2")
if batch!="all":catalog=catalog[:26] if batch=="1" else catalog[26:]
for item in catalog:
    source=root/"tools/cottage_icons"/("cottage_"+item["id"]+".svg")
    cairosvg.svg2png(url=str(source),write_to=str(out/(source.stem+".bytes")),output_width=96,output_height=96)

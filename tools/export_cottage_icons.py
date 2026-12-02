from pathlib import Path
import cairosvg, json, os
root=Path(__file__).resolve().parents[1]
out=root/"Assets/Resources/CottageIcons";out.mkdir(parents=True,exist_ok=True)
catalog=json.loads((root/"tools/cottagecore_catalog.json").read_text())
batch=os.environ.get("COTTAGE_BATCH","all")
assert batch in ("all","1","2")
if batch!="all":catalog=catalog[:26] if batch=="1" else catalog[26:]
item_id=os.environ.get("COTTAGE_ITEM")
if item_id:
    catalog=[item for item in catalog if item["id"]==item_id]
    assert len(catalog)==1,item_id
for item in catalog:
    source=root/"tools/cottage_icons"/("cottage_"+item["id"]+".svg")
    target=out/(source.stem+".bytes")
    tmp=out/(source.stem+".tmp")
    try:
        cairosvg.svg2png(url=str(source),write_to=str(tmp),output_width=96,output_height=96)
        assert tmp.stat().st_size>100 and tmp.read_bytes().startswith(bytes.fromhex("89504e470d0a1a0a"))
        tmp.replace(target)
    finally:
        if tmp.exists():tmp.unlink()

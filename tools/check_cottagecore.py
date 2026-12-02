"""Check individual cottagecore assets and exact content fingerprints."""
import hashlib,json,os,sys
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
ART=ROOT/"Assets/Resources/CottageArt"
ICONS=ROOT/"Assets/Resources/CottageIcons"
CAT=json.loads((ROOT/"tools/cottagecore_catalog.json").read_text())
assert len(CAT)==51 and len({i["id"] for i in CAT})==51
def selected():
    batch=os.environ.get("COTTAGE_BATCH","all")
    assert batch in ("all","1","2")
    items=CAT if batch=="all" else CAT[:26] if batch=="1" else CAT[26:]
    key=os.environ.get("COTTAGE_ITEM")
    if key:
        items=[i for i in items if i["id"]==key];assert len(items)==1
    return items
def paths(item):
    key=item["id"]
    return ART/("cottage_"+key+".fbx"),ICONS/("cottage_"+key+".bytes"),ART/"Audit"/(key+".json")
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def fingerprint(item):
    h=hashlib.sha256(json.dumps(item,sort_keys=True).encode())
    for p in (ROOT/"tools/blender_cottagecore.py",ROOT/"tools/export_cottage_icons.py",ROOT/"tools/cottage_icons"/("cottage_"+item["id"]+".svg")):h.update(p.read_bytes())
    if item["id"] in ("hedge","cherry_bonsai"):h.update((ROOT/"tools/blender_reference_decor.py").read_bytes())
    return h.hexdigest()
def valid(item):
    model,icon,record=paths(item)
    try:
        a=json.loads(record.read_text())
        return (0<a["triangles"]<=18000 and a["materials"]>0 and
                model.stat().st_size>100 and model.read_bytes().startswith(b"Kaydara FBX Binary") and
                icon.stat().st_size>100 and icon.read_bytes().startswith(bytes.fromhex("89504e470d0a1a0a")) and
                a["model_sha256"]==digest(model) and a["icon_sha256"]==digest(icon) and a["source_sha256"]==fingerprint(item))
    except (OSError,ValueError,KeyError,TypeError):return False
if __name__=="__main__":
    items=selected()
    missing=[i["id"] for i in items if not valid(i)]
    print("Verified",len(items)-len(missing),"/",len(items),"models and icons")
    if missing:print("Pending:",", ".join(missing));sys.exit(1)

"""Verify the exact catalog assets, by batch or as a whole."""
from pathlib import Path
import json,os,sys
root=Path(__file__).resolve().parents[1]
catalog=json.loads((root/"tools/cottagecore_catalog.json").read_text())
batch=os.environ.get("COTTAGE_BATCH","all")
assert batch in ("all","1","2") and len(catalog)==51
if batch!="all":catalog=catalog[:26] if batch=="1" else catalog[26:]
art=root/"Assets/Resources/CottageArt"
icons=root/"Assets/Resources/CottageIcons"
missing=[]
for item in catalog:
    for path in (art/("cottage_"+item["id"]+".fbx"),icons/("cottage_"+item["id"]+".bytes")):
        if not path.is_file() or path.stat().st_size==0:missing.append(str(path))
if missing:
    print("Missing assets:",*missing,sep="\n")
    sys.exit(1)
if batch!="all":
    audit=json.loads((art/("audit_batch_"+batch+".json")).read_text())
    assert set(audit)=={item["id"] for item in catalog}
    assert all(0<x["triangles"]<=6500 for x in audit.values())
print("Verified",len(catalog),"models and icons in batch",batch)

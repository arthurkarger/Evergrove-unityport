"""Export one furniture item per Blender process, verify and publish checkpoints."""
import json,os,subprocess,sys,time
from check_cottagecore import ROOT,ART,selected,paths,digest,fingerprint,valid
publish="--publish" in sys.argv
def run(*args,env=None,check=True):
    return subprocess.run(args,cwd=ROOT,env=env,check=check)
def checkpoint(item):
    # Stage only this verified item and deterministic shared textures.
    files=[str(p.relative_to(ROOT)) for p in paths(item)]
    files+=["Assets/Resources/CottageArt/Textures"]
    run("git","add","-f","--",*files)
    if run("git","diff","--cached","--quiet",check=False).returncode==0:return
    run("git","commit","-m","Publish cottagecore "+item["id"])
    for attempt in range(5):
        run("git","pull","--rebase","origin","main")
        if not valid(item):raise RuntimeError("Source changed during export; restart from current main")
        if run("git","push","origin","HEAD:main",check=False).returncode==0:return
        time.sleep(2)
    raise RuntimeError("Could not publish verified item")
failed=[]
items=selected()
for item in items:
    key=item["id"]
    if valid(item):
        print("SKIP already verified",key,flush=True)
        continue
    env=dict(os.environ,COTTAGE_ITEM=key)
    try:
        run("blender","-b","-t","4","--python-exit-code","1","--python","tools/blender_reference_decor.py" if key in ("hedge","cherry_bonsai") else "tools/blender_cottagecore.py",env=env)
        run(sys.executable,"tools/export_cottage_icons.py",env=env)
        model,icon,record=paths(item)
        audit=json.loads(record.read_text())
        audit.update(icon_sha256=digest(icon),source_sha256=fingerprint(item))
        record.write_text(json.dumps(audit,indent=2)+"\n")
        if not valid(item):raise RuntimeError("Verification failed for "+key)
    except Exception as exc:
        print("FAILED",key,repr(exc),flush=True);failed.append(key)
        continue
    print("VERIFIED",key,audit["triangles"],"triangles",flush=True)
    # Publish immediately, so completed work survives cancellation and other item failures.
    # A git error is infrastructure failure: stop rather than mixing staged items.
    if publish:checkpoint(item)
print("Batch result:",len(items)-len(failed),"of",len(items),"items ready; failed:",failed,flush=True)
sys.exit(1 if failed or not all(valid(item) for item in items) else 0)

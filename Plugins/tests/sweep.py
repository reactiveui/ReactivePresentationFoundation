"""Renders every sample XAML through the designer host and reports pass/fail.

usage: python sweep.py <host-dir> <repo-root> <out-dir> [dotnet]
"""
import base64, json, os, subprocess, sys

host, repo, out = sys.argv[1:4]
dotnet = sys.argv[4] if len(sys.argv) > 4 else "dotnet"
os.makedirs(out, exist_ok=True)

def project_dir(path):
    d = os.path.dirname(path)
    while d.startswith(repo):
        if any(f.endswith(".csproj") for f in os.listdir(d)):
            return d
        d = os.path.dirname(d)
    return os.path.dirname(path)

files = []
for root, dirs, names in os.walk(os.path.join(repo, "samples")):
    dirs[:] = [d for d in dirs if d not in ("bin", "obj") and not d.startswith(".")]
    files += [os.path.join(root, n) for n in names if n.endswith(".xaml")]
files.sort()

proc = subprocess.Popen([dotnet, os.path.join(host, "RPF.Designer.Host.dll")], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True, encoding="utf8")
proc.stdout.readline()
results = []
for i, f in enumerate(files, 1):
    req = {"id": i, "command": "render", "xaml": open(f, encoding="utf8").read(), "filePath": f,
           "projectDirectory": project_dir(f), "width": 800, "height": 600, "scale": 1}
    proc.stdin.write(json.dumps(req) + "\n"); proc.stdin.flush()
    r = json.loads(proc.stdout.readline())
    name = os.path.relpath(f, repo).replace(os.sep, "_").replace("/", "_")
    if r.get("png"):
        open(os.path.join(out, name + ".png"), "wb").write(base64.b64decode(r["png"]))
    status = "OK  " if r["ok"] else "FAIL"
    msg = "" if r["ok"] else r["diagnostics"][0]["message"][:700]
    print(f"{status} {os.path.relpath(f, repo)} elements={len(r['elements'])} {msg}")
    results.append(r["ok"])
proc.stdin.write('{"command":"shutdown"}\n'); proc.stdin.flush()
print(f"{sum(results)}/{len(results)} rendered")

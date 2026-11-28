"""Split levels_w*.txt bundles into individual .cflevel files under Resources/Levels/W<n>/."""
import os, re, sys, glob
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Colorfall", "Resources", "Levels")
for bundle in sorted(glob.glob(os.path.join(os.path.dirname(__file__), "levels_w*.txt"))):
    world = re.match(r"levels_w(\d+)", os.path.basename(bundle)).group(1)  # levels_w1.txt, levels_w1_gen.txt, ...
    d = os.path.join(OUT, "W" + world)
    os.makedirs(d, exist_ok=True)
    name, lines = None, []
    def flush():
        if name:
            open(os.path.join(d, name + ".cflevel"), "w", encoding="utf8", newline="\n").write("\n".join(lines).strip() + "\n")
    for line in open(bundle, encoding="utf8").read().splitlines():
        if line.startswith("=== "):
            flush(); name, lines = line[4:].strip(), []
        elif not line.startswith("%"):
            lines.append(line)
    flush()
print("ok")

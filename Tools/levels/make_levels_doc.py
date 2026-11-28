"""Regenerates Docs/LEVELS.md from the .cflevel files (single source of truth)."""
import glob, os, re
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
rows = []
for f in sorted(glob.glob(os.path.join(ROOT, "Assets/_Colorfall/Resources/Levels/W*/*.cflevel"))):
    kv, grid, sources, dests = {}, [], [], []
    mode = None
    for line in open(f, encoding="utf8").read().splitlines():
        if line.strip() in ("grid:", "solution:"):
            mode = line.strip()[:-1]; continue
        m = re.match(r"^(\w+):\s*(.*)$", line)
        if m and ":" in line:
            k, v = m.group(1), m.group(2)
            if re.match(r"^S\d$", k): sources.append(f"{v.split()[0]} {v.split()[1]}")
            elif re.match(r"^D\d$", k): dests.append(f"{v.split()[0]} {v.split()[1]}")
            else: kv[k] = v
            mode = None
        elif mode == "grid" and line.strip():
            grid.append(line.split())
    w, h = (len(grid[0]), len(grid)) if grid else (0, 0)
    g = (int(kv.get("world", 1)) - 1) * 20 + int(kv.get("number", 1))
    rows.append((g, kv.get("name", ""), f"{w}×{h}", ", ".join(sources), ", ".join(dests), kv.get("inventory", ""), kv.get("intro", "")))
out = ["# Colorfall — Level Plan", "",
       "Generated from `Assets/_Colorfall/Resources/Levels` by `Tools/levels/make_levels_doc.py`. Every level has a recorded",
       "3-star solution that is verified automatically (see `SIMULATION_RULES.md`).", "",
       "500 levels in four worlds of 125: **The Glass Garden** (1–125), **The Brass Workshop** (126–250), **The Crystal Caverns** (251–375, Orange and Violet) and **The Floating Isles** (376–500). Each world opens after 40 levels of the previous one. The first 20 levels of Worlds 1–3 are handcrafted (`levels_w*.txt`); the rest come from the generator (`levels_w*_gen.txt`).", "",
       "| # | Name | Grid | Sources | Destinations | Tray | Teaches / tip |", "|---|---|---|---|---|---|---|"]
for r in rows:
    out.append("| " + " | ".join(str(x) for x in r) + " |")
open(os.path.join(ROOT, "Docs", "LEVELS.md"), "w", encoding="utf8", newline="\n").write("\n".join(out) + "\n")
print(len(rows), "levels documented")

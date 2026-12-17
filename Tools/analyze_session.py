"""
Summarizes a recorded play session (Tools/_sessions/<name>/state.jsonl):
speeds, sprint and stamina use, jumps and landings, crouching, leaning,
health changes, and moments where movement keys were held but the player
did not move (stuck on geometry).

Usage: python analyze_session.py [session_folder]   (default: latest)
"""
import glob, json, os, sys

folder = sys.argv[1] if len(sys.argv) > 1 else sorted(glob.glob(os.path.join(os.path.dirname(os.path.abspath(__file__)), "_sessions", "*")))[-1]
rows = [json.loads(l) for l in open(os.path.join(folder, "state.jsonl"), encoding="utf-8")]
print(folder, len(rows), "samples,", f"{rows[-1]['t'] - rows[0]['t']:.0f} s")

speeds = [r["speed"] for r in rows]
print(f"speed: max {max(speeds):.0f}, mean while moving {sum(s for s in speeds if s > 5) / max(1, sum(1 for s in speeds if s > 5)):.0f}")
print(f"walk/run speeds seen: walk {sorted(set(round(r['walk']) for r in rows))}, run {min(r['run'] for r in rows):.0f}..{max(r['run'] for r in rows):.0f}")

sprint = [r for r in rows if r["sprint"]]
print(f"sprint samples {len(sprint)}, run key held {sum(r['runKey'] for r in rows)}, stamina min {min(r['stamina'] for r in rows):.2f}")
backrun = [r for r in rows if r["runKey"] and r["fwd"] < 0.5 and r["speed"] > 5]
print(f"run key held without moving forward: {len(backrun)}")

jumps, lands, prev = 0, [], None
for r in rows:
    if prev and prev["ground"] and not r["ground"] and r["vz"] > 50: jumps += 1
    if prev and not prev["ground"] and r["ground"]: lands.append((r["t"], prev["vz"], r["health"] - prev["health"]))
    prev = r
print(f"jumps {jumps}, landings {len(lands)}; hardest fall vz {min((l[1] for l in lands), default=0):.0f}; fall damage events {[round(l[2]) for l in lands if l[2] < 0]}")
print(f"jump key presses (held samples) {sum(r['jumpKey'] for r in rows)}, max z {max(r['z'] for r in rows):.0f}")

print(f"duck samples {sum(r['duck'] for r in rows)}, duck key {sum(r['duckKey'] for r in rows)}")
print(f"lean: max {max(abs(r['lean']) for r in rows):.2f}, samples leaning {sum(abs(r['lean']) > 0.1 for r in rows)}")
print(f"health: min {min(r['health'] for r in rows):.0f}, trauma max {max(r['trauma'] for r in rows):.2f}")
print(f"pitch range {min(r['pitch'] for r in rows):.0f}..{max(r['pitch'] for r in rows):.0f}")

stuck = [r for r in rows if (abs(r["fwd"]) > 0.5 or abs(r["side"]) > 0.5) and r["speed"] < 15 and r["ground"]]
print(f"keys held but not moving (ground): {len(stuck)}")
for r in stuck[:12]:
    print(f"   t {r['t']:.1f} pos {r['x']:.0f},{r['y']:.0f},{r['z']:.0f} fwd {r['fwd']:.1f} side {r['side']:.1f} duck {r['duck']}")

# Rough trace of where the player went (lane by Y band of the gym map)
lanes = [(512, 704, "A steps"), (256, 448, "B ledges"), (0, 192, "C gaps"), (-192, -32, "D tunnels"), (-448, -256, "E corridors"), (-704, -512, "F ramps/stairs/door")]
visited = {}
for r in rows:
    for y0, y1, name in lanes:
        if y0 - 16 <= r["y"] <= y1 + 16 and r["x"] > 200:
            visited.setdefault(name, []).append(r)
for name, rs in visited.items():
    print(f"lane {name}: {len(rs)} samples, max x {max(r['x'] for r in rs):.0f}, max z {max(r['z'] for r in rs):.0f}")

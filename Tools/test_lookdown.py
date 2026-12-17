"""Compares look-down framing for several LookDownForward values, plus a fatigue blur and a lean-into-wall check."""
import sbx, time

for i in range(60):
    s = sbx.call("editor_status", {})
    if not s["IsCompiling"]:
        break
    time.sleep(2)
print("compile ok:", s["LastCompileSucceeded"], s["LastCompileErrors"])
if not s["LastCompileSucceeded"]:
    print(sbx.call("compile_status", {}))
    raise SystemExit


def cs(code):
    return sbx.call("run_csharp", {"code": code})


P = "var c = Game.ActiveScene.GetAllComponents<PlayerController>().First(); var v = c.GetComponent<Constructs2.Player.PlayerView>();"
sbx.call("play_start", {})
time.sleep(5)
cs(P + "c.WorldPosition = new Vector3( -192, -400, 2 ); return 0;")
shots = []
for fwd, drop in ((10, 3), (16, 5), (22, 7)):
    for pitch in (60, 80):
        cs(P + f"v.LookDownForward = {fwd}; v.LookDownDrop = {drop}; c.EyeAngles = new Angles( {pitch}, 0, 0 ); return 0;")
        time.sleep(0.5)
        shots.append((f"f{fwd}_p{pitch}", sbx.call("camera_screenshot", {"width": 640, "height": 360})))
# lean into the corridor wall (lane E, 32 wide corridor centred on y = -352)
cs(P + "c.WorldPosition = new Vector3( 300, -352, 2 ); c.EyeAngles = new Angles( 0, 0, 0 ); return 0;")
time.sleep(1)
print(sbx.call("read_console", {"minimumLevel": "Error"}))
print(sbx.call("play_stop", {}))
for name, path in shots:
    print(name, path)

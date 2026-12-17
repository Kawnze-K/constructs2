"""Leans right in the open and against a wall (32-unit corridor of lane E) and prints the lean amount."""
import sbx, time

time.sleep(3)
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


P = "var c = Game.ActiveScene.GetAllComponents<PlayerController>().First(); var l = c.GetComponent<Constructs2.Player.PlayerLean>();"
sbx.call("play_start", {})
time.sleep(5)
res = {}
for name, pos, yaw in (("open", "-192, -400, 2", 0), ("wall", "330, -352, 2", 0)):
    cs(P + f"Constructs2.Player.PlayerLean.ForceLean = 0; c.WorldPosition = new Vector3( {pos} ); c.EyeAngles = new Angles( 0, {yaw}, 0 ); return 0;")
    time.sleep(1)
    cs("Constructs2.Player.PlayerLean.ForceLean = 1; return 0;")
    time.sleep(1.2)
    res[name] = cs(P + "return l.Amount;")
    res[name + "_shot"] = sbx.call("camera_screenshot", {"width": 640, "height": 360})
cs("Constructs2.Player.PlayerLean.ForceLean = 0; return 0;")
print(res)
print(sbx.call("play_stop", {}))

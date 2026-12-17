"""Applies the current view/lean values to the gym player, then checks look-down, fatigue blur and leaning into a wall."""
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

pid = {o["Name"]: o["Id"] for o in sbx.call("scene_tree", {})["Objects"]}["Player Controller"]
sbx.call("set_component", {"id": pid, "type": "PlayerView", "properties": {
    "LookDownForward": 16, "LookDownDrop": 5, "CameraRadius": 8,
    "FatigueBlur": 14, "FatigueFocusDistance": 250, "FatigueFocusRange": 1200}})
sbx.call("set_component", {"id": pid, "type": "PlayerLean", "properties": {"HeadRadius": 12}})
print(sbx.call("save_scene", {}))


def cs(code):
    return sbx.call("run_csharp", {"code": code})


P = "var c = Game.ActiveScene.GetAllComponents<PlayerController>().First();"
sbx.call("play_start", {})
time.sleep(5)
shots = {}
cs(P + "c.WorldPosition = new Vector3( -192, -400, 2 ); c.EyeAngles = new Angles( 82, 0, 0 ); return 0;")
time.sleep(0.8)
shots["down82"] = sbx.call("camera_screenshot", {"width": 960, "height": 540})
cs(P + "c.WorldPosition = new Vector3( -192, 0, 2 ); c.EyeAngles = new Angles( 3, 0, 0 ); Constructs2.Debug.PlayerDebug.StaminaSet( 0 ); return 0;")
time.sleep(2.5)
shots["tired"] = sbx.call("camera_screenshot", {"width": 960, "height": 540})
print(shots)
print(sbx.call("play_stop", {}))

"""Applies the tuned view/lean values to the gym player, then checks them in play mode with screenshots."""
import sbx, time

for i in range(60):
    s = sbx.call("editor_status", {})
    if not s["IsCompiling"]:
        break
    time.sleep(2)
print("compile ok:", s["LastCompileSucceeded"], s["LastCompileErrors"])

pid = {o["Name"]: o["Id"] for o in sbx.call("scene_tree", {})["Objects"]}["Player Controller"]
sbx.call("set_component", {"id": pid, "type": "PlayerView", "properties": {
    "BaseVignette": 0.12, "Tunnel": 0.22, "LookDownForward": 10, "LookDownDrop": 3}})
sbx.call("set_component", {"id": pid, "type": "PlayerLean", "properties": {"HeadRadius": 12}})
print(sbx.call("save_scene", {}))


def cs(code):
    return sbx.call("run_csharp", {"code": code})


sbx.call("play_start", {})
time.sleep(5)
shots = {}
for pitch in (60, 85):
    cs(f"Game.ActiveScene.GetAllComponents<PlayerController>().First().EyeAngles = new Angles( {pitch}, 0, 0 ); return 0;")
    time.sleep(0.6)
    shots[f"down{pitch}"] = sbx.call("camera_screenshot", {"width": 960, "height": 540})
cs("Constructs2.Debug.PlayerDebug.StaminaSet( 0 ); var c = Game.ActiveScene.GetAllComponents<PlayerController>().First(); c.EyeAngles = new Angles( 5, 0, 0 ); return 0;")
time.sleep(3)
shots["tired"] = sbx.call("camera_screenshot", {"width": 960, "height": 540})
print(shots)
print(sbx.call("play_stop", {}))

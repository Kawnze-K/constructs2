"""Test du joueur dans la scene gym : captures (devant, en bas, apres degats) et console."""
import sbx, time

def cs(code):
    return sbx.call("run_csharp", {"code": code})

print(sbx.call("play_start", {}))
time.sleep(5)
cs("Game.ActiveScene.GetAllComponents<PlayerController>().First().EyeAngles = new Angles( 10, 0, 0 ); return 0;")
time.sleep(1)
print("devant", sbx.call("camera_screenshot", {"width": 1280, "height": 720, "includeUi": True}))
cs("Game.ActiveScene.GetAllComponents<PlayerController>().First().EyeAngles = new Angles( 80, 20, 0 ); return 0;")
time.sleep(1)
print("bas", sbx.call("camera_screenshot", {"width": 1280, "height": 720, "includeUi": True}))
cs("Constructs2.Debug.PlayerDebug.Hurt( 30 ); Constructs2.Debug.PlayerDebug.ShowPlayer = true; "
   "Game.ActiveScene.GetAllComponents<PlayerController>().First().EyeAngles = new Angles( 5, -30, 0 ); return 0;")
time.sleep(0.15)
print("degats", sbx.call("camera_screenshot", {"width": 1280, "height": 720, "includeUi": True}))
time.sleep(1)
print(cs("var h = Game.ActiveScene.GetAllComponents<Constructs2.Player.PlayerHealth>().First(); return h.Health;"))
print(sbx.call("read_console", {"minimumLevel": "Warn"}))
print(sbx.call("play_stop", {}))

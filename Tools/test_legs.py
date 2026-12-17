"""Looks straight down with different first-person body settings, to find what hides the legs."""
import sbx, time


def cs(code):
    return sbx.call("run_csharp", {"code": code})


P = "var c = Game.ActiveScene.GetAllComponents<PlayerController>().First();"
sbx.call("play_start", {})
time.sleep(5)
cs(P + "c.WorldPosition = new Vector3( -192, -400, 2 ); return 0;")
shots = []
for name, props in (("default", ""),
                    ("no_fp_anim", "c.UseFirstPersonAnimation = false;"),
                    ("arms", "c.UseFirstPersonAnimation = true; c.ShowArmsInFirstPerson = true;")):
    cs(P + props + "c.EyeAngles = new Angles( 80, 0, 0 ); return 0;")
    time.sleep(0.8)
    shots.append((name, sbx.call("camera_screenshot", {"width": 640, "height": 360})))
info = cs(P + "var r = c.Renderer; return new { model = r?.Model?.ResourcePath, groups = r?.Model?.Parts?.All?.Select( p => p.Name ).ToArray(), "
             "children = c.GameObject.GetAllObjects( true ).Select( g => g.Name + ':' + string.Join( ',', g.Tags ) ).ToArray() };")
print(info)
print(sbx.call("play_stop", {}))
for n, p in shots:
    print(n, p)

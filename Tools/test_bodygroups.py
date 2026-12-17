"""Prints the body model's part (bodygroup) state in play mode, then forces every part on and looks down."""
import sbx, time


def cs(code):
    return sbx.call("run_csharp", {"code": code})


R = "var c = Game.ActiveScene.GetAllComponents<PlayerController>().First(); var r = c.Renderer;"
sbx.call("play_start", {})
time.sleep(5)
print(cs(R + "return new { r.BodyGroups, parts = r.Model.Parts.All.Select( p => p.Name + '=' + r.GetBodyGroup( p.Name ) + '/' + p.Choices.Count ).ToArray(), "
            "children = r.GameObject.Children.Select( g => g.Name ).ToArray() };"))
cs(R + "foreach ( var p in r.Model.Parts.All ) r.SetBodyGroup( p.Name, 0 ); c.WorldPosition = new Vector3( -192, -400, 2 ); c.EyeAngles = new Angles( 80, 0, 0 ); return 0;")
time.sleep(0.8)
print(cs(R + "return r.Model.Parts.All.Select( p => p.Name + '=' + r.GetBodyGroup( p.Name ) ).ToArray();"))
print(sbx.call("camera_screenshot", {"width": 640, "height": 360}))
print(sbx.call("play_stop", {}))

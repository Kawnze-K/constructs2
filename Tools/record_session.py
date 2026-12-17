"""
Records a play session in the editor: player state every 0.25 s and a camera
screenshot every 2 s, until play mode stops. Output in Tools/_sessions/<date>/.

Usage (from Tools/): python record_session.py [max_minutes]
Start it, then press Play in the editor. It waits for play mode to begin.
"""
import json, os, shutil, sys, time
import sbx

STATE = r"""
var c = Game.ActiveScene.GetAllComponents<PlayerController>().FirstOrDefault();
if ( c is null ) return null;
var s = c.GetComponent<Constructs2.Player.PlayerStamina>();
var h = c.GetComponent<Constructs2.Player.PlayerHealth>();
var l = c.GetComponent<Constructs2.Player.PlayerLean>();
var v = c.GetComponent<Constructs2.Player.PlayerView>();
var p = c.WorldPosition;
var e = c.EyeAngles;
return new {
	t = Time.Now,
	x = p.x, y = p.y, z = p.z,
	speed = c.Velocity.WithZ( 0 ).Length, vz = c.Velocity.z,
	ground = c.IsOnGround, duck = c.IsDucking,
	pitch = e.pitch, yaw = e.yaw,
	walk = c.WalkSpeed, run = c.RunSpeed, jump = c.JumpSpeed,
	stamina = s?.Value ?? 1f, sprint = s?.IsSprinting ?? false,
	health = h?.Health ?? 0f, lean = l?.Amount ?? 0f, trauma = v?.Trauma ?? 0f,
	fwd = Input.AnalogMove.x, side = Input.AnalogMove.y,
	jumpKey = Input.Down( "Jump" ), runKey = Input.Down( "Run" ), duckKey = Input.Down( "Duck" ),
};
"""


def main():
    max_minutes = float(sys.argv[1]) if len(sys.argv) > 1 else 15
    start = time.time()
    # Records every play session (Play ... Stop) until the time limit.
    while time.time() - start < max_minutes * 60:
        record_one(start, max_minutes)


def playing():
    try:
        return sbx.call("editor_status", {}).get("IsPlaying")
    except Exception:
        return False


def record_one(start, max_minutes):
    print("waiting for play mode...", flush=True)
    while not playing():
        if time.time() - start > max_minutes * 60:
            return
        time.sleep(1)

    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "_sessions", time.strftime("%Y%m%d-%H%M%S"))
    os.makedirs(out, exist_ok=True)
    print("recording", out, flush=True)
    rows, last_shot, shots = [], 0.0, 0
    with open(os.path.join(out, "state.jsonl"), "w", encoding="utf-8") as f:
        while time.time() - start < max_minutes * 60:
            try:
                st = sbx.call("run_csharp", {"code": STATE}, timeout=20)
            except Exception:
                if not playing():
                    break
                continue
            if st is None and not playing():
                break
            if isinstance(st, dict):
                st["wall"] = round(time.time() - start, 2)
                f.write(json.dumps(st) + "\n")
                f.flush()
                rows.append(st)
            if time.time() - last_shot > 2.0:
                last_shot = time.time()
                try:
                    path = sbx.call("camera_screenshot", {"width": 960, "height": 540, "includeUi": True}, timeout=20)
                    if isinstance(path, str) and os.path.exists(path.strip()):
                        shots += 1
                        shutil.copy(path.strip(), os.path.join(out, f"shot_{shots:03d}_{st.get('t', 0) if isinstance(st, dict) else 0:.1f}.png"))
                except Exception:
                    pass
            time.sleep(0.25)
    print(f"done: {len(rows)} samples, {shots} screenshots -> {out}", flush=True)


if __name__ == "__main__":
    main()

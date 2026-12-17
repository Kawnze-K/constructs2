"""Joueur de la scene gym : composants du jeu, 1re personne avec le corps visible, barre de vie."""
import sbx

st = sbx.call("editor_status", {})
if st["ActiveScenePath"] != "scenes/gym.scene":
    sbx.call("open_scene", {"path": "scenes/gym.scene"})

objs = {o["Name"]: o for o in sbx.call("scene_tree", {})["Objects"]}
pid = objs["Player Controller"]["Id"]
have = set(objs["Player Controller"]["Components"])

for comp in ("PlayerStamina", "PlayerMovement", "PlayerLean", "PlayerView", "PlayerHealth"):
    if comp not in have:
        sbx.call("add_component", {"id": pid, "type": comp})

# Premiere personne facon CS2 : jambes visibles, buste/tete caches, ombre du corps entier
sbx.call("set_component", {"id": pid, "type": "PlayerController", "properties": {
    "ThirdPerson": False,
    "HideBodyInFirstPerson": False,
    "ShowArmsInFirstPerson": False,
    "UseFirstPersonAnimation": True,
    "CastShadowsInFirstPerson": True,
    "ToggleCameraModeButton": "",
    "EnableJumpBoost": False,
}})

if "HUD" not in objs:
    hud = sbx.call("create_game_object", {"name": "HUD", "components": "ScreenPanel,HealthHud"})

print(sbx.call("save_scene", {}))
for o in sbx.call("scene_tree", {})["Objects"]:
    print(o["Name"], o["Components"])

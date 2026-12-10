"""Scene scenes/gym.scene : la map gym (MapInstance) + la camera + le joueur du modele."""
import sbx

t = sbx.call("scene_tree", {})
assert t["ResourcePath"] == "scenes/gym.scene", t["ResourcePath"]
ids = {o["Name"]: o["Id"] for o in t["Objects"]}

# sol plat, panneaux d'explication du modele et lumiere : remplaces par la map (soleil + ciel)
for name in ("Plane", "Information", "Directional Light"):
    if name in ids:
        sbx.call("delete_game_object", {"id": ids[name]})

m = sbx.call("create_game_object", {"name": "Map", "components": "MapInstance"})
mid = m["Id"] if isinstance(m, dict) else m
sbx.call("set_component", {"id": mid, "type": "MapInstance",
                           "properties": {"MapName": "maps/gym/gym.vmap", "EnableCollision": True}})

# joueur sur le point d'apparition de la map, tourne vers +X
sbx.call("set_game_object", {"id": ids["Player Controller"], "position": "-192,0,8", "angles": "0,0,0"})
print(sbx.call("save_scene", {}))
for o in sbx.call("scene_tree", {})["Objects"]:
    print(o["Name"], o["Components"])

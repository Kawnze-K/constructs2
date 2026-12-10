"""Construit la map d'essai maps/gym/gym.vmap dans Hammer (ouvert), via sbox-cli.
Axes Source : +X devant, +Y a gauche, +Z en haut ; 1 unite = 1 pouce. Joueur 32 x 32 x 72 (36 accroupi).
Couloirs d'essai le long de +X (un par bande de Y) :
  A  y  512..704  marches  4..32
  B  y  256..448  rebords  24..72 (saut)
  C  y    0..192  trous    64..192 (longueur de saut), plateformes a 64
  D  y -192..-32  tunnels  40..80 de haut (s'accroupir)
  E  y -448..-256 couloirs 32..96 de large
  F  y -704..-512 rampes 15..50 deg, escalier standard (8 x 12), porte 56 x 112
"""
import sbx

FLOOR = "materials/dev/dev_measuregeneric01b.vmat"
WALL = "materials/dev/dev_measurewall_128x112.vmat"
TEST = "materials/dev/dev_measuregeneric01.vmat"
ALT = "materials/dev/dev_nonmetal_rough50.vmat"

made = []


def box(x0, y0, z0, x1, y1, z1, mat=TEST):
    r = sbx.call("hammer_create_primitive", {"mins": f"{x0},{y0},{z0}", "maxs": f"{x1},{y1},{z1}", "material": mat})
    made.append(r)
    return r


def ramp(x0, x1, y0, y1, h, mat=TEST):
    """coin montant vers +X : 0 a x0, h a x1 ; faces orientees vers l'exterieur automatiquement"""
    v = [(x0, y0, 0), (x1, y0, 0), (x1, y1, 0), (x0, y1, 0), (x1, y0, h), (x1, y1, h)]
    faces = [[0, 1, 2, 3], [1, 4, 5, 2], [0, 4, 1], [3, 2, 5], [0, 3, 5, 4]]
    c = [sum(p[i] for p in v) / len(v) for i in range(3)]

    def orient(f):
        a, b, d = (v[i] for i in f[:3])
        u = [b[i] - a[i] for i in range(3)]
        w = [d[i] - a[i] for i in range(3)]
        n = [u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]]
        fc = [sum(v[i][k] for i in f) / len(f) for k in range(3)]
        out = [fc[k] - c[k] for k in range(3)]
        return f if sum(n[k] * out[k] for k in range(3)) > 0 else list(reversed(f))

    r = sbx.call("hammer_create_mesh", {"vertices": [f"{x},{y},{z}" for x, y, z in v],
                                         "faces": [{"Indices": orient(f)} for f in faces], "material": mat})
    made.append(r)


def main():
    # nettoyage du modele : sol d'exemple et points d'apparition en trop
    nodes = sbx.call("hammer_find_nodes", {})["Nodes"]
    starts = [n["Id"] for n in nodes if n["ClassName"] == "info_player_start"]
    meshes = [n["Id"] for n in nodes if n["Kind"] == "Mesh"]
    sbx.call("hammer_delete_nodes", {"ids": meshes + starts[1:]})
    sbx.call("hammer_set_node", {"id": starts[0], "position": "-192,0,4", "angles": "0,0,0"})

    # sol et murs (pas de plafond : le soleil eclaire tout)
    box(-320, -832, -16, 2368, 832, 0, FLOOR)
    box(-336, -848, -16, -320, 848, 256, WALL)
    box(2368, -848, -16, 2384, 848, 256, WALL)
    box(-320, -848, -16, 2368, -832, 256, WALL)
    box(-320, 832, -16, 2368, 848, 256, WALL)

    # A : marches (montee sans sauter)
    for i, h in enumerate([4, 8, 12, 16, 18, 20, 24, 32]):
        x = 256 + i * 224
        box(x, 512, 0, x + 128, 704, h, TEST if i % 2 == 0 else ALT)

    # B : rebords (hauteur de saut)
    for i, h in enumerate([24, 32, 40, 48, 56, 64, 72]):
        x = 256 + i * 256
        box(x, 256, 0, x + 160, 448, h, TEST if i % 2 == 0 else ALT)

    # C : escalier jusqu'a 64, puis plateformes separees par des trous de plus en plus longs
    for s in range(8):
        box(-32 + s * 16, 0, 0, -16 + s * 16, 192, (s + 1) * 8, ALT)
    x = 96
    box(x, 0, 0, 448, 192, 64)
    x = 448
    for g in [64, 96, 128, 160, 192]:
        x += g
        box(x, 0, 0, x + 192, 192, 64)
        x += 192

    # D : tunnels bas (hauteur libre 40 a 80) ; accroupi = 36
    for i, c in enumerate([40, 48, 56, 64, 72, 80]):
        x = 256 + i * 288
        box(x, -176, 0, x + 192, -144, c, ALT)
        box(x, -80, 0, x + 192, -48, c, ALT)
        box(x, -176, c, x + 192, -48, c + 16, TEST)

    # E : couloirs de plus en plus larges (32 = la largeur du joueur)
    for i, w in enumerate([32, 40, 48, 64, 96]):
        x = 256 + i * 352
        yc = -352
        box(x, yc - w / 2 - 16, 0, x + 192, yc - w / 2, 128, ALT)
        box(x, yc + w / 2, 0, x + 192, yc + w / 2 + 16, 128, ALT)

    # F : rampes de 64 de haut (15, 30, 45, 50 deg), escalier 8 x 12 jusqu'a 128, porte 56 x 112
    import math
    x = 256
    for a in [15, 30, 45, 50]:
        L = round(64 / math.tan(math.radians(a)))
        ramp(x, x + L, -688, -528, 64)
        box(x + L, -688, 0, x + L + 96, -528, 64)
        x += L + 96 + 160
    x0 = 1536
    for s in range(16):
        box(x0 + s * 12, -688, 0, x0 + s * 12 + 12, -528, (s + 1) * 8, TEST if s % 2 == 0 else ALT)
    box(x0 + 192, -688, 0, x0 + 320, -528, 128)
    sbx.call("hammer_create_primitive", {"mins": "2160,-720,0", "maxs": "2176,-496,160", "type": "Doorway",
                                          "material": WALL, "options": {"AlignToCamera": False}})

    # sondes de lumiere sur toute la salle
    probe = [n["Id"] for n in nodes if n["ClassName"] == "env_combined_light_probe_volume"]
    if probe:
        sbx.call("hammer_set_node", {"id": probe[0], "position": "1024,0,128",
                                     "keyValues": {"box_mins": "-1360 -864 -160", "box_maxs": "1376 864 256"}})
    print("blocs :", len(made))
    print(sbx.call("hammer_save", {}))


if __name__ == "__main__":
    main()

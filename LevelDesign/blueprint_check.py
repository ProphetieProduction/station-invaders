#!/usr/bin/env python3
"""blueprint_check — valide un blueprint de tableau de Station Invaders avant toute modélisation.

Usage :
  python3 LevelDesign/blueprint_check.py LevelDesign/tableau-01/level.blueprint.json [--rapport fichier.json]
  python3 LevelDesign/blueprint_check.py <blueprint> --kit <kit.catalogue.json>

Contrôles :
  1. Schéma grok.level.blueprint/1 (LevelDesign/schema/level.blueprint.schema.json).
  2. Grilles par couche (structural 1 m, architectural 25 cm, dressing 1 cm), sauf pièces « off_grid » justifiées.
  3. Nomenclature SM_SI_<Struct|Archi|Dress>_…_NN, couche cohérente, ids uniques, aucun « perchoir ».
  4. Catalogue du kit : prefab connu, couche identique, budget triangles de la zone.
  5. Liaisons de sockets déclarées : pièce et socket connus.
  6. Passages : walk ≥ gabarit entier (6 cm), squeeze entre gabarit aplati (2 cm) et gabarit entier ;
     mesure géométrique sous les poignées IVA (dégagement réel entre sol/paroi et dessous de la barre).
  7. Voies de la glue, lignes de lancer, refuge biologique, patrouille du robot nettoyeur, signal de Pip.
  8. Chevauchements entre pièces (> 5 mm) : erreur ; échelle glue.
  9. Zéro marque tierce, aucun chemin interne, aucun numéro de tâche interne, nom du jeu respecté.

Code de sortie : 0 = PASS, 1 = FAIL, 2 = usage. Dépendance : jsonschema.
"""
import json
import math
import os
import re
import sys

try:
    import jsonschema
except ImportError:  # pragma: no cover
    print("jsonschema manquant : pip install jsonschema")
    sys.exit(2)

HERE = os.path.dirname(os.path.abspath(__file__))
SCHEMA = os.path.join(HERE, "schema", "level.blueprint.schema.json")

# Marques et noms tiers interdits dans le contenu (liste non exhaustive, complétée au besoin).
BANNED = ["roo" + "mba", "irobot", "dyson", "kirby", "nintendo", "mario", "playstation", "xbox", "meta quest",
          "oculus", "lego", "ikea", "coca", "pepsi", "nespresso", "spacex", "blue origin"]
INTERNAL = [re.compile(r"pico[-_ ]space[-_ ]program", re.I), re.compile(r"\bT-\d{6}\b"),
            re.compile(r"grok[_ ]engine", re.I), re.compile(r"Tools/Shared", re.I)]

errors, warnings, info = [], [], []
E = errors.append
W = warnings.append
def I(m): info.append(m)


def load(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def is_vec3(v):
    return isinstance(v, list) and len(v) == 3 and all(isinstance(c, (int, float)) for c in v)


def on_grid(v, step):
    return abs(v / step - round(v / step)) < 1e-6


def rot_matrix(rx, ry, rz):
    """R = Rz·Ry·Rx, angles en degrés."""
    ax, ay, az = map(math.radians, (rx, ry, rz))
    cx, sx, cy, sy, cz, sz = math.cos(ax), math.sin(ax), math.cos(ay), math.sin(ay), math.cos(az), math.sin(az)
    Rx = [[1, 0, 0], [0, cx, -sx], [0, sx, cx]]
    Ry = [[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]
    Rz = [[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]
    def mul(A, B):
        return [[sum(A[i][k] * B[k][j] for k in range(3)) for j in range(3)] for i in range(3)]
    return mul(Rz, mul(Ry, Rx))


def apply(R, v):
    return [sum(R[i][k] * v[k] for k in range(3)) for i in range(3)]


def world_aabb(piece, cat):
    fp = cat["footprint"]
    R = rot_matrix(*piece.get("rot", [0, 0, 0]))
    corners = []
    for x in (fp["min"][0], fp["max"][0]):
        for y in (fp["min"][1], fp["max"][1]):
            for z in (fp["min"][2], fp["max"][2]):
                w = apply(R, [x, y, z])
                corners.append([w[i] + piece["pos"][i] for i in range(3)])
    mn = [min(c[i] for c in corners) for i in range(3)]
    mx = [max(c[i] for c in corners) for i in range(3)]
    return mn, mx


def overlap_depth(a, b):
    d = [min(a[1][i], b[1][i]) - max(a[0][i], b[0][i]) for i in range(3)]
    return min(d)


def main(argv):
    if not argv or argv[0] in ("-h", "--help"):
        print(__doc__)
        return 2
    path = argv[0]
    kit_path = argv[argv.index("--kit") + 1] if "--kit" in argv else os.path.join(os.path.dirname(os.path.abspath(path)), "kit.catalogue.json")
    rapport = argv[argv.index("--rapport") + 1] if "--rapport" in argv else None

    raw = open(path, encoding="utf-8").read()
    try:
        bp = json.loads(raw)
    except json.JSONDecodeError as e:
        print("blueprint_check FAIL — JSON illisible :", e)
        return 1

    # 9. marques, chemins internes
    low = raw.lower()
    for b in BANNED:
        if b in low:
            E(f"marque ou nom tiers interdit : « {b} »")
    for rx in INTERNAL:
        m = rx.search(raw)
        if m:
            E(f"référence interne interdite dans un dépôt public : « {m.group(0)} »")
    if "station invaders" not in low and "station-invaders" not in low:
        W("le nom Station Invaders n'apparaît pas dans le blueprint")

    # 1. schéma
    schema = load(SCHEMA)
    v = jsonschema.Draft202012Validator(schema)
    for err in sorted(v.iter_errors(bp), key=lambda e: list(e.path)):
        E("schéma : " + "/".join(map(str, err.path)) + " : " + err.message)
    if errors:
        return finish(path, rapport)

    g = bp["grids"]
    if not on_grid(g["macro"], g["sub"]):
        E("grids.macro doit être un multiple de grids.sub")
    if not on_grid(g["sub"], g["micro"]):
        E("grids.sub doit être un multiple de grids.micro")
    if "travee" in g and not on_grid(g["travee"], g["macro"]):
        E("grids.travee doit être un multiple de grids.macro")
    pl = bp["player"]
    if pl["squeeze_min"] > pl["size"]:
        E("player.squeeze_min dépasse player.size")
    if abs(pl["size"] - 0.06) > 1e-9:
        W(f"player.size = {pl['size']} m, la glue de Station Invaders mesure 0,06 m")

    # 4. catalogue
    cat = {}
    if os.path.exists(kit_path):
        kit = load(kit_path)
        cat = {p["prefab"]: p for p in kit["pieces"]}
        kraw = open(kit_path, encoding="utf-8").read().lower()
        for b in BANNED:
            if b in kraw:
                E(f"catalogue : marque ou nom tiers interdit « {b} »")
        for rx in INTERNAL:
            if rx.search(kraw):
                E("catalogue : référence interne interdite")
    else:
        W(f"catalogue du kit introuvable : {kit_path}")

    # 2-3. pièces
    by_id = {}
    layer_grid = {"structural": "macro", "architectural": "sub", "dressing": "micro"}
    layer_tag = {"structural": "Struct", "architectural": "Archi", "dressing": "Dress"}
    anchors = 0
    for i, p in enumerate(bp["pieces"]):
        tag = f"pieces[{i}] ({p.get('id')})"
        if p["id"] in by_id:
            E(tag + " : id en double")
        by_id[p["id"]] = p
        if not p["prefab"].startswith("SM_SI_"):
            E(tag + f" : prefab « {p['prefab']} » hors nomenclature SM_SI_…")
        if layer_tag[p["layer"]] not in p["prefab"].split("_"):
            E(tag + f" : prefab et layer ({p['layer']}) incohérents")
        if re.search(r"perchoir|perch\b", p["id"] + " " + p["prefab"] + " " + p.get("role", ""), re.I):
            E(tag + " : « perchoir » interdit — les appuis de la glue sont des éléments réels annotés")
        if "attach" in p:
            continue
        anchors += 1
        if not is_vec3(p.get("pos")):
            E(tag + " : pos [x,y,z] requis")
            continue
        step = g[layer_grid[p["layer"]]]
        off = [c for c in p["pos"] if not on_grid(c, step)]
        if off and not p.get("off_grid"):
            (W if p["layer"] == "dressing" else E)(tag + f" : pos hors grille {layer_grid[p['layer']]} ({step} m)")
        if cat:
            if p["prefab"] not in cat:
                E(tag + f" : prefab absent du catalogue ({p['prefab']})")
            elif cat[p["prefab"]]["layer"] != p["layer"]:
                E(tag + " : layer différent de celui du catalogue")
    if anchors == 0:
        E("aucune pièce d'ancrage")

    # 5. sockets déclarés
    links = 0
    for p in bp["pieces"]:
        for s, to in (p.get("sockets") or {}).items():
            links += 1
            if "." not in to:
                E(f"pièce {p['id']} : liaison {s} mal formée ({to})")
                continue
            tid, tsock = to.rsplit(".", 1)
            if tid not in by_id:
                E(f"pièce {p['id']} : liaison {s} vers une pièce inconnue « {tid} »")
                continue
            if cat:
                kp, kt = cat.get(p["prefab"]), cat.get(by_id[tid]["prefab"])
                if kp and s not in kp.get("sockets", []):
                    E(f"pièce {p['id']} : socket {s} absent de {p['prefab']}")
                if kt and tsock not in kt.get("sockets", []):
                    E(f"pièce {p['id']} : socket {tsock} absent de {by_id[tid]['prefab']}")

    boxes = {}
    if cat:
        for p in bp["pieces"]:
            if p["prefab"] in cat and is_vec3(p.get("pos")):
                boxes[p["id"]] = world_aabb(p, cat[p["prefab"]])

    # 8. chevauchements (les pièces en applique touchent leur support : on ignore les contacts ≤ 5 mm)
    ids = sorted(boxes)
    overlaps = 0
    for a_i in range(len(ids)):
        for b_i in range(a_i + 1, len(ids)):
            a, b = ids[a_i], ids[b_i]
            d = overlap_depth(boxes[a], boxes[b])
            if d > 0.005 + 1e-9:
                # pièces creuses (virole, cadre d'écoutille) : leur boîte englobante contient leur vide intérieur,
                # un recouvrement de boîtes n'y signifie pas une collision.
                if any(cat.get(by_id[x]["prefab"], {}).get("hollow") for x in (a, b)):
                    continue
                overlaps += 1
                E(f"chevauchement {d * 100:.1f} cm entre {a} et {b}")

    # 6. passages
    an = bp.get("annotations", {})
    passages = an.get("passages", [])
    measured = []
    for q in passages:
        tag = f"passage {q.get('id')}"
        for pid in q.get("between", []):
            if pid not in by_id:
                E(tag + f" : between vise une pièce inconnue « {pid} »")
        c = q.get("clearance")
        if c is None:
            W(tag + " : clearance non déclarée")
            continue
        if q["mode"] == "walk" and c < pl["size"] - 1e-9:
            E(tag + f" : walk avec {c * 100:.1f} cm < gabarit {pl['size'] * 100:.0f} cm")
        if q["mode"] == "squeeze":
            if c < pl["squeeze_min"] - 1e-9:
                E(tag + f" : squeeze avec {c * 100:.1f} cm < gabarit aplati {pl['squeeze_min'] * 100:.0f} cm")
            if c >= pl["size"]:
                W(tag + " : squeeze alors que le gabarit entier passe")
        # mesure géométrique sous une poignée IVA
        rails = [pid for pid in q.get("between", []) if "Handrail_IVA" in by_id.get(pid, {}).get("prefab", "")]
        if rails and rails[0] in boxes and q["mode"] == "squeeze":
            rail = by_id[rails[0]]
            mn, mx = boxes[rails[0]]
            R = rot_matrix(*rail.get("rot", [0, 0, 0]))
            up = apply(R, [0, 0, 1])  # normale de montage
            axis = max(range(3), key=lambda k: abs(up[k]))
            if abs(up[axis]) > 0.999 and up[axis] > 0:
                # dessous de la barre = base + dégagement ; la barre commence à 3,8 cm de sa surface de montage.
                # Le dégagement réel dépend donc de la position de la poignée par rapport à la surface
                # d'appui (dessus du sol ou de la pièce porteuse sous la poignée).
                base = rail["pos"][axis]
                support_top = None
                for sid, (smn, smx) in boxes.items():
                    if sid == rails[0] or "Handrail_IVA" in by_id[sid].get("prefab", ""):
                        continue
                    if cat.get(by_id[sid]["prefab"], {}).get("hollow"):
                        continue
                    covers = all(smn[k] - 1e-6 <= q["center"][k] <= smx[k] + 1e-6 for k in range(3) if k != axis)
                    # la surface d'appui est sous le dessous nominal de la barre ; elle peut dépasser la base
                    # de la poignée si celle-ci est enfoncée dans son support.
                    if covers and smn[axis] < base + 0.038 - 1e-9 and smx[axis] <= base + 0.038 + 1e-9:
                        support_top = smx[axis] if support_top is None else max(support_top, smx[axis])
                gap = 0.038 + base - (support_top if support_top is not None else base)
                # vérifier que le centre annoté est bien sous la barre
                cc = q["center"]
                inside = all(mn[k] - 1e-6 <= cc[k] <= mx[k] + 1e-6 for k in range(3) if k != axis)
                low = support_top if support_top is not None else base
                if not (inside and low < cc[axis] < base + 0.038):
                    E(tag + " : le centre annoté n'est pas sous la barre de la poignée")
                if gap < pl["squeeze_min"] - 1e-9:
                    E(tag + f" : dégagement réel sous la poignée {gap * 100:.1f} cm < gabarit aplati {pl['squeeze_min'] * 100:.0f} cm")
                if abs(gap - c) > 1e-6:
                    E(tag + f" : clearance déclarée {c} ≠ dégagement réel sous la poignée {gap:.3f}")
                measured.append((q["id"], gap))
            else:
                W(tag + " : poignée non posée au sol, mesure géométrique non faite")
    for pid, gap in measured:
        I(f"{pid} : dégagement mesuré sous la poignée IVA {gap * 100:.1f} cm (squeeze, requis ≥ {pl['squeeze_min'] * 100:.0f} cm, glue entière {pl['size'] * 100:.0f} cm)")

    # 7. voies, lancers, refuges, patrouilles, Pip
    for i, q in enumerate(an.get("glue_paths", [])):
        for end in ("from", "to"):
            if isinstance(q.get(end), str) and q[end] not in by_id:
                E(f"glue_paths[{i}].{end} vise une pièce inconnue « {q[end]} »")
        for vid in q.get("via", []):
            if vid not in by_id:
                E(f"glue_paths[{i}].via vise une pièce inconnue « {vid} »")
        pts = q.get("points", [])
        if len(pts) < 2 or not all(is_vec3(p) for p in pts):
            E(f"glue_paths[{i}] : au moins deux points [x,y,z] requis")
    for i, q in enumerate(an.get("launch_lines", [])):
        if q.get("speed", 0) > 4.5 + 1e-9:
            E(f"launch_lines[{i}] : vitesse {q['speed']} m/s > grand lancer 4,5 m/s")
    refuges = an.get("bio_refuges", [])
    if not refuges:
        E("aucun refuge biologique annoté")
    for r in refuges:
        if r.get("piece") and r["piece"] not in by_id:
            E(f"refuge {r.get('id')} : pièce inconnue « {r['piece']} »")
        if not isinstance(r.get("radius"), (int, float)) or r["radius"] <= 0:
            E(f"refuge {r.get('id')} : radius > 0 requis")
    patrols = an.get("cleaner_patrols", [])
    if not patrols:
        E("aucune patrouille du robot nettoyeur annotée")
    for pt in patrols:
        pts = pt.get("points", [])
        if len(pts) < 2 or not all(is_vec3(p) for p in pts):
            E(f"patrouille {pt.get('id')} : au moins deux points requis")
    for c in an.get("pip_cues", []):
        if c.get("piece") and c["piece"] not in by_id:
            E(f"signal Pip {c.get('id')} : pièce inconnue")
        if c.get("bio_bubble"):
            E(f"signal Pip {c.get('id')} : Pip ne donne aucune bulle biologique")

    # refuge atteignable : au moins une voie finit dans le rayon d'un refuge
    for q in an.get("glue_paths", []):
        pts = q.get("points") or []
        if not pts or q.get("from") == q.get("to"):
            continue
        end = pts[-1]
        if not any(math.dist(end, r["pos"]) <= r["radius"] + 0.2 for r in refuges if is_vec3(r.get("pos"))):
            E(f"voie {q.get('id')} : son arrivée n'est pas dans un refuge biologique")

    # tableau : une action, un lieu, beats ordonnés
    tb = bp.get("tableau")
    if tb:
        for k in ("action", "lieu", "beats"):
            if not tb.get(k):
                E(f"tableau.{k} manquant")
        beats = tb.get("beats", [])
        if [b.get("n") for b in beats] != list(range(1, len(beats) + 1)):
            E("tableau.beats : numérotation non continue")
        if refuges and beats:
            last_goal = beats[-2]["pos"] if len(beats) >= 2 else beats[-1]["pos"]
            if not any(math.dist(last_goal, r["pos"]) <= r["radius"] + 0.2 for r in refuges):
                E("tableau : l'avant-dernier beat (but) n'est pas dans le refuge")
        I(f"tableau « {tb.get('titre')} » : {len(beats)} beats, action = {tb.get('action')}")
    else:
        W("bloc tableau absent")

    # budget triangles de la zone (estimation par budget de pièce)
    if cat:
        tris = sum(cat[p["prefab"]].get("tris_budget", 0) for p in bp["pieces"] if p["prefab"] in cat)
        I(f"budget triangles estimé de la zone : {tris} / {bp['budgets']['tris_total']}")
        if tris > bp["budgets"]["tris_total"]:
            E("budget triangles dépassé")
        counts = {}
        for p in bp["pieces"]:
            counts[p["prefab"]] = counts.get(p["prefab"], 0) + 1
        I(f"{len(counts)} prefabs distincts pour {len(bp['pieces'])} pièces")

    layers = {}
    for p in bp["pieces"]:
        layers[p["layer"]] = layers.get(p["layer"], 0) + 1
    I(f"{len(bp['pieces'])} pièces ({', '.join(f'{k} {v}' for k, v in sorted(layers.items()))}), {links} liaison(s) de sockets déclarée(s), {len(passages)} passage(s), {len(an.get('glue_paths', []))} voie(s), {overlaps} chevauchement(s) signalé(s)")
    return finish(path, rapport)


def finish(path, rapport):
    status = "FAIL" if errors else "PASS"
    print(f"blueprint_check {status} — {os.path.basename(path)}")
    for m in info:
        print("  · " + m)
    for m in warnings:
        print("  AVERTISSEMENT : " + m)
    for m in errors:
        print("  ERREUR : " + m)
    if rapport:
        with open(rapport, "w", encoding="utf-8") as f:
            json.dump({"tool": "blueprint_check", "file": os.path.basename(path), "status": status,
                       "errors": errors, "warnings": warnings, "info": info}, f, ensure_ascii=False, indent=2)
            f.write("\n")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))

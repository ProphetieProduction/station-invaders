"""Separate the sleeves of the fitted Terminus shirts along the cloth.

Inputs use Unity's metre-space bind pose, before the tuck at the belt.
The forearm and the flank almost touch in the catalogue model. A spatial
nearest-bone transfer assigns whole strips of the shirt to the wrong limb.
"""
from heapq import heapify, heappop, heappush
from math import dist, inf


def _distances(graph, start):
    queue = [(0., index) for index in start]
    heapify(queue)
    best = [inf] * len(graph)
    for _, index in queue:
        best[index] = 0.
    while queue:
        distance, index = heappop(queue)
        if distance > best[index]:
            continue
        for other, length in graph[index].items():
            cost = distance + length
            if cost < best[other]:
                best[other] = cost
                heappush(queue, (cost, other))
    return best


def _smooth(value):
    t = min(1., max(0., value))
    return t*t*(3-2*t)


def fit_jersey(points, triangles, joints):
    graph = [{} for _ in points]
    for a, b, c in triangles:
        for i, j in ((a, b), (b, c), (c, a)):
            graph[i][j] = graph[j][i] = dist(points[i], points[j])
    # GLB normals and UV islands can duplicate a vertex at the same location.
    seam = {}
    for i, point in enumerate(points):
        key = tuple(round(x, 5) for x in point)
        j = seam.setdefault(key, i)
        if i != j:
            graph[i][j] = graph[j][i] = 0.

    # A cut just below the armpits crosses three disconnected pieces on
    # these two rigs. Refuse to guess if the garment topology changes.
    below = {i for i, (_, y, _) in enumerate(points) if y < 1.25}
    pieces = []
    while below:
        part = {below.pop()}
        todo = list(part)
        while todo:
            i = todo.pop()
            for j in graph[i]:
                if j in below:
                    below.remove(j)
                    part.add(j)
                    todo.append(j)
        if len(part) > 50:
            pieces.append(part)
    if len(pieces) != 3:
        raise ValueError(f'Expected two sleeve cuffs and one belt, found {len(pieces)} parts')
    left, body, right = sorted(pieces, key=lambda p: sum(points[i][0] for i in p)/len(p))
    if min(points[i][1] for i in body) > 1.05:
        raise ValueError('Cannot identify the belt')
    for i, (x, y, _) in enumerate(points):
        if abs(x) < .085 or y > 1.47:
            body.add(i)
        elif abs(x) > abs(joints['upperarm_l'][0]) + .055 and y < 1.39:
            (left if x < 0 else right).add(i)
    torso = _distances(graph, body)
    sleeves = [_distances(graph, side) for side in (left, right)]
    # Blend by distance along the fabric, with a smooth transition at each
    # shoulder. The arm twists inherit their parent in the baked rig.
    spine = ['pelvis'] + [f'spine_0{i}' for i in range(1, 6)]
    for i, (x, y, _) in enumerate(points):
        side = int(x > 0)
        suffix = ('_l', '_r')[side]
        cuff = sleeves[side][i]
        if torso[i] == cuff == inf:
            raise ValueError(f'Unconnected decoration at {i}')
        arm = _smooth(.5 + (torso[i]-cuff)/.32)
        if i in body:
            arm *= _smooth((y-1.09)/.15)
        collar = _smooth((y-1.34)/.105)*_smooth((abs(x)-.045)/.095)
        base = (1-arm)*(1-collar)
        lo, hi = next(((a,b) for a,b in zip(spine, spine[1:]) if y < joints[b][1]), spine[-2:])
        t = _smooth((y-joints[lo][1])/(joints[hi][1]-joints[lo][1]))
        yield {lo:base*(1-t), hi:base*t, 'clavicle'+suffix:(1-arm)*collar, 'upperarm'+suffix:arm}


def stage_pair():
    """Try a fit on existing exports without touching game assets or re-baking clips."""
    from pathlib import Path
    import struct
    unity = Path(__file__).resolve().parents[2] / 'Unity'
    target = unity / 'Logs/TerminusFit'
    target.mkdir(parents=True, exist_ok=True)
    for name in ('F.bytes', 'M.bytes'):
        data = bytearray((unity / 'Assets/Art/TerminusCrew' / name).read_bytes())
        index = 0

        def read(fmt):
            nonlocal index
            values = struct.unpack_from('<'+fmt, data, index)
            index += struct.calcsize('<'+fmt)
            return values

        rest = {}
        for _ in range(read('i')[0]):
            key = read(str(read('i')[0])+'s')[0].decode()
            rest[key] = read('3f')
        if len(rest) != 80:
            raise ValueError('Unexpected rig')
        body, indices = read('ii')
        index += body*52 + indices*4
        vertices, indices = read('ii')
        first = index
        points = []
        for _ in range(vertices):
            x, y, z = read('3f')
            # Undo the belt tuck in terminus_crew.article for measurement only.
            ease = .88+.18*min(1, max(0, (y-1.025)/.135))
            points.append((x/ease, y, z/ease))
            index += 40
        faces = [read('3i') for _ in range(indices//3)]
        ids = list(rest)
        for i, weights in enumerate(fit_jersey(points, faces, rest)):
            values = sorted(((w, ids.index(k)) for k, w in weights.items()), reverse=True)
            if abs(sum(w for w, _ in values)-1) > 1e-6:
                raise ValueError('Unnormalized weights')
            struct.pack_into('<4B4f', data, first+i*52+32,
                             *(j for _, j in values), *(w for w, _ in values))
        (target/name).write_bytes(data)
        print(name, vertices, 'shirt vertices staged in', target)


if __name__ == '__main__':
    stage_pair()

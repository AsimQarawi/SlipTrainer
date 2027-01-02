"""Repairs a boxer body so it bends well. blender -b -P repair_body.py -- <in.glb> <out.glb>"""
import bpy, sys, heapq, os
import numpy as np
from collections import defaultdict
src, out = [os.path.abspath(p) for p in sys.argv[sys.argv.index("--") + 1:][:2]]
LONGEST = 0.02          # no edge in the bending areas is longer than this (metres)
SAME = [("Hips",), ("Spine", "Spine02"), ("Chest", "Spine01"), ("UpperChest", "Spine"), ("Neck", "neck"), ("Head",)]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
body = bpy.data.objects["Mesh_0"]
mixamo = "Spine02" in arm.data.bones
def bone(kind):
    if kind in ("Hips", "Head"): return kind
    if mixamo:
        table = {"Spine": "Spine02", "Chest": "Spine01", "UpperChest": "Spine", "Neck": "neck"}
        for s in ("Left", "Right"): table.update({s + "UpperArm": s + "Arm", s + "LowerArm": s + "ForeArm", s + "MiddleDistalEnd": s + "Hand_End"})
        return table.get(kind, kind)
    return kind
J = {b.name: np.array(arm.matrix_world @ b.head_local) for b in arm.data.bones}
at = lambda kind: J[bone(kind)]

# ---- the mesh as plain numbers (glTF meshes have one picture position for each point)
me = body.data
P = np.array([body.matrix_world @ v.co for v in me.vertices])
T = np.array([p.vertices[:] for p in me.polygons]); assert T.shape[1] == 3
N = np.zeros_like(P); UV = np.zeros((len(P), 2))
for l, n, u in zip(me.loops, me.corner_normals, me.uv_layers[0].data):
    N[l.vertex_index] = n.vector; UV[l.vertex_index] = u.uv
bones = [g.name for g in body.vertex_groups]; B = {n: i for i, n in enumerate(bones)}
W = np.zeros((len(P), len(bones)))
for v in me.vertices:
    for g in v.groups: W[v.index, g.group] = g.weight
W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
# Points that lie on each other (at the edges of picture pieces) must always move as one.
from mathutils import kdtree
tree = kdtree.KDTree(len(P))
for i, q in enumerate(P): tree.insert(q, i)
tree.balance(); same = -np.ones(len(P), int); groups = 0
for i in range(len(P)):
    if same[i] >= 0: continue
    for _, j, _ in tree.find_range(P[i], 3e-5):
        if same[j] < 0: same[j] = groups
    groups += 1
def joined(V):
    total = np.zeros((groups, V.shape[1])); np.add.at(total, same, V)
    return (total / np.bincount(same, minlength=groups)[:, None])[same]
P, W = joined(P), joined(W)
before = len(T)
def old(*kinds): return sum(W[:, B[bone(k)]] for k in kinds if bone(k) in B)
unit = lambda v: v / np.linalg.norm(v)
def smooth(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)

# ---- hands: cut off inside our glove, and the wrist made slim enough for its cuff
for s in ("Left", "Right"):
    elbow, wrist = at(s + "LowerArm"), at(s + "Hand"); d = unit(wrist - elbow)
    mine = old(s + "LowerArm", s + "Hand") > 0.5
    far = (P - wrist) @ d
    gone = mine & (far > 0.012)
    T = T[~gone[T].all(1)]
    # Long triangles across the cut are pulled back to it.
    P[gone] -= np.outer(far[gone] - 0.012, d)
    off = (P - wrist) - np.outer((P - wrist) @ d, d); r = np.linalg.norm(off, axis=1)
    near = mine & ((P - wrist) @ d > -0.13)
    along = (P - wrist) @ d
    most = 0.039 + 0.024 * smooth((-along - 0.065) / 0.065)
    slim = np.where(near, np.minimum(1, most / np.maximum(r, 1e-6)), 1)
    P -= off * (1 - slim)[:, None]

# ---- small gaps in the trunk are closed
def gaps():
    G = same[T]; E = np.vstack([G[:, [0, 1]], G[:, [1, 2]], G[:, [2, 0]]]); real = np.vstack([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]])
    have = {(a, b) for a, b in E}; nxt = {b: (a, rb) for (a, b), (ra, rb) in zip(E, real) if a != b and (b, a) not in have}
    loops = []
    while nxt:
        start = next(iter(nxt)); k, loop = start, []
        while k in nxt: k, point = nxt.pop(k); loop.append(point)
        if k == start and len(loop) > 2: loops.append(loop)
    return [l for l in loops if at("Hips")[2] < P[l][:, 2].mean() < at("Neck")[2] and abs(P[l][:, 0]).max() < 0.2 and len(l) < 16]
closing = gaps()
for loop in closing:
    k = len(P); P = np.vstack([P, P[loop]]); N = np.vstack([N, N[loop]]); W = np.vstack([W, W[loop]]); same = np.concatenate([same, same[loop]])
    UV = np.vstack([UV, np.repeat(UV[loop[:1]], len(loop), 0) + np.array([[i % 3, i % 2] for i in range(len(loop))]) * 2e-4])
    T = np.vstack([T, [(k, k + i, k + i + 1) for i in range(1, len(loop) - 1)]])
print("GAPS closed", len(closing), "left", len(gaps())); assert not gaps()

# ---- more triangles where the body bends: waist to neck, shoulders, arms
low, high = at("Hips")[2] + 0.02, at("Neck")[2] + 0.03
for _ in range(4):
    soft = np.zeros((groups, 3)); np.add.at(soft, same, N); soft /= np.maximum(np.linalg.norm(soft, axis=1, keepdims=True), 1e-9)
    armpart = old("LeftUpperArm", "LeftLowerArm", "RightUpperArm", "RightLowerArm", "LeftShoulder", "RightShoulder")
    legpart = old("LeftHand", "RightHand", "Head") + sum(W[:, i] for n, i in B.items() if "Leg" in n or "Foot" in n or "Toe" in n)
    bends = ((armpart > 0.3) | ((P[:, 2] > low) & (P[:, 2] < high))) & (legpart < 0.5)
    mid, place, newP, newN, newUV, newW, newS = {}, {}, [], [], [], [], []
    def split(i, j):
        key = (i, j) if i < j else (j, i)
        if key in mid: return mid[key]
        a, b = key
        if not (bends[a] and bends[b]) or np.linalg.norm(P[a] - P[b]) <= LONGEST: mid[key] = -1; return -1
        both = (min(same[a], same[b]), max(same[a], same[b]))
        m = (P[a] + P[b]) / 2; na, nb = soft[same[a]], soft[same[b]]
        # Rounded, not flat: the new point follows the curve of its neighbours.
        bulge = ((m - na * np.dot(m - P[a], na)) + (m - nb * np.dot(m - P[b], nb))) / 2 - m
        size = np.linalg.norm(bulge); cap = 0.12 * np.linalg.norm(P[a] - P[b])
        if size > cap: bulge *= cap / size
        mid[key] = len(P) + len(newP)
        if both not in place: place[both] = (m + 0.7 * bulge, groups + len(place))
        newP.append(place[both][0]); newS.append(place[both][1]); newN.append(unit(N[a] + N[b] + 1e-9)); newUV.append((UV[a] + UV[b]) / 2); newW.append((W[a] + W[b]) / 2)
        return mid[key]
    tris = []
    for a, b, c in T:
        x, y, z = split(a, b), split(b, c), split(c, a)
        k = (x >= 0) + (y >= 0) + (z >= 0)
        if k == 0: tris.append((a, b, c))
        elif k == 3: tris += [(a, x, z), (x, b, y), (z, y, c), (x, y, z)]
        else:
            while not (x >= 0 and (k == 1 or y >= 0)): a, b, c, x, y, z = b, c, a, y, z, x
            if k == 1: tris += [(a, x, c), (x, b, c)]
            else: tris += [(x, b, y), (a, x, y), (a, y, c)]
    if not newP: break
    same = np.concatenate([same, newS]); groups += len(place)
    P, N, UV, W, T = np.vstack([P, newP]), np.vstack([N, newN]), np.vstack([UV, newUV]), np.vstack([W, newW]), np.array(tris)

used = np.unique(T); renumber = -np.ones(len(P), int); renumber[used] = np.arange(len(used))
P, N, UV, W, T = P[used], N[used], UV[used], W[used], renumber[T]
_, first, same = np.unique(same[used], return_index=True, return_inverse=True); same = same.ravel()

# ---- skin: who moves each point
Q = P[first]; n = len(Q)
edges = np.unique(np.sort(np.vstack([same[T[:, [0, 1]]], same[T[:, [1, 2]]], same[T[:, [2, 0]]]]), axis=1), axis=0)
edges = edges[edges[:, 0] != edges[:, 1]]; length = np.linalg.norm(Q[edges[:, 0]] - Q[edges[:, 1]], axis=1)
around = defaultdict(list)
for (i, j), l in zip(edges, length): around[i].append((j, l)); around[j].append((i, l))
def walk(starts):
    far = np.full(n, 9.0); heap = []
    for i, d in starts: far[i] = min(far[i], d); heapq.heappush(heap, (d, i))
    while heap:
        d, i = heapq.heappop(heap)
        if d > far[i] or d > 0.2: continue
        for j, l in around[i]:
            if d + l < far[j]: far[j] = d + l; heapq.heappush(heap, (d + l, j))
    return far
def even(w, rounds):
    degree = np.zeros(n); np.add.at(degree, edges[:, 0], 1); np.add.at(degree, edges[:, 1], 1)
    for _ in range(rounds):
        s = np.zeros_like(w); np.add.at(s, edges[:, 0], w[edges[:, 1]]); np.add.at(s, edges[:, 1], w[edges[:, 0]])
        w = 0.5 * w + 0.5 * (s.T / np.maximum(degree, 1)).T
    return w

# The elbows lose their hard bump: smoothed without shrinking, strongest at the tip.
soft = np.zeros(n)
for s in ("Left", "Right"): soft = np.maximum(soft, smooth((0.085 - np.linalg.norm(Q - at(s + "LowerArm"), axis=1)) / 0.05))
degree = np.maximum(np.bincount(edges.ravel(), minlength=n), 1)[:, None]
for step in range(24):
    mean = np.zeros_like(Q); np.add.at(mean, edges[:, 0], Q[edges[:, 1]]); np.add.at(mean, edges[:, 1], Q[edges[:, 0]])
    Q = Q + (mean / degree - Q) * soft[:, None] * (0.5 if step % 2 == 0 else -0.52)
print("ELBOW moved at most mm", round(float(np.linalg.norm(Q - P[first], axis=1).max() * 1000), 1))
P = Q[same]; G = same[T]
face = np.cross(Q[G[:, 1]] - Q[G[:, 0]], Q[G[:, 2]] - Q[G[:, 0]]); fresh = np.zeros_like(Q)
for c in range(3): np.add.at(fresh, G[:, c], face)
fresh /= np.maximum(np.linalg.norm(fresh, axis=1, keepdims=True), 1e-12)
k = soft[same][:, None]; N = N * (1 - k) + fresh[same] * k

pieces, seen = [], np.zeros(n, bool)
for i in range(n):
    if seen[i]: continue
    seen[i] = True; stack, piece = [i], []
    while stack:
        k = stack.pop(); piece.append(k)
        for j, _ in around[k]:
            if not seen[j]: seen[j] = True; stack.append(j)
    pieces.append(np.array(piece))
print("PIECES", len(pieces), "biggest", max(map(len, pieces)), "of", n)
O = W[first]; o = lambda k: O[:, B[bone(k)]] if bone(k) in B else np.zeros(n)
skin = defaultdict(lambda: np.zeros(n))
left_over = np.ones(n)
for s, side in (("Left", 1), ("Right", -1)):
    joint, elbow, wrist = at(s + "UpperArm"), at(s + "LowerArm"), at(s + "Hand")
    down, x = unit(elbow - joint), np.array([side, 0, 0.0])
    cut = unit(down + x)
    seed = int(np.argmin(np.linalg.norm(Q - (joint * 0.35 + elbow * 0.65) - x * 0.03, axis=1)))
    for offset in np.arange(-0.02, 0.16, 0.005):
        ok = ((Q - joint) @ cut > offset); seen = {seed}; stack = [seed]
        while stack:
            for j, _ in around[stack.pop()]:
                if ok[j] and j not in seen: seen.add(j); stack.append(j)
        mine = np.zeros(n, bool); mine[list(seen)] = True
        # Small loose islands beside the arm belong to it too
        spill = (mine & (Q[:, 0] * side < abs(joint[0]) * 0.55)).sum()
        if spill == 0: break
    print("ARM", s, "cut %.3f" % offset, "points", mine.sum())
    was = o(s + "UpperArm") + o(s + "LowerArm") + o(s + "Hand")
    for piece in pieces:
        if len(piece) < 0.2 * n and was[piece].mean() > 0.5: mine[piece] = True
    border = [(i, l / 2) for (i, j), l in zip(edges, length) if mine[i] != mine[j]] + [(j, l / 2) for (i, j), l in zip(edges, length) if mine[i] != mine[j]]
    far = walk(border) * np.where(mine, 1, -1)
    a = even(smooth((far + 0.045) / 0.10), 3)
    arm_all, half = np.clip(2 * a - 1, 0, 1), 1 - np.abs(2 * a - 1)
    skin[s + "ShoulderHalf"] = half
    left_over -= arm_all + half
    bend = unit(unit(elbow - joint) + unit(wrist - elbow))
    e = smooth(((Q - elbow) @ bend + 0.065) / 0.13)
    fore, mid_, up = np.clip(2 * e - 1, 0, 1), 1 - np.abs(2 * e - 1), np.clip(1 - 2 * e, 0, 1)
    t = np.clip(((Q - elbow) @ unit(wrist - elbow)) / np.linalg.norm(wrist - elbow), 0, 1)
    skin[bone(s + "UpperArm")] = arm_all * up; skin[s + "ElbowHalf"] = arm_all * mid_
    skin[bone(s + "LowerArm")] = arm_all * fore * (1 - t); skin[s + "ForearmTwist"] = arm_all * fore * t
left_over = np.clip(left_over, 0, 1)
for name in bones:
    if any(k in name for k in ("Leg", "Foot", "Toe")): skin[name] = O[:, B[name]] * left_over
head = (o("Head") + (O[:, B["headfront"]] if "headfront" in B else 0) + (O[:, B["head_end"]] if "head_end" in B else 0) + (O[:, B["HeadEnd"]] if "HeadEnd" in B else 0)) * left_over
skin["Head"] = head; skin[bone("Neck")] = o("Neck") * left_over
legs = sum(skin[k] for k in list(skin) if any(x in k for x in ("Leg", "Foot", "Toe")))
trunk = np.clip(left_over - legs - head - skin[bone("Neck")], 0, 1)
# The collar bones carry only the top of the chest and back, never the ribs.
for s, side in (("Left", 1), ("Right", -1)):
    joint = at(s + "UpperArm")
    c = 0.75 * smooth((Q[:, 0] * side - 0.05) / (abs(joint[0]) - 0.07)) * smooth((Q[:, 2] - joint[2] + 0.13) / 0.11)
    skin[s + "Shoulder"] = trunk * c
trunk = trunk - skin["LeftShoulder"] - skin["RightShoulder"]
# The back bones share the trunk by height.
z = [at("Hips")[2] + 0.03, (at("Spine")[2] + at("Chest")[2]) / 2, (at("Chest")[2] + at("UpperChest")[2]) / 2, at("UpperChest")[2] + 0.02]
for i, k in enumerate(("Hips", "Spine", "Chest", "UpperChest")):
    knots = np.zeros(4); knots[i] = 1
    skin[bone(k)] = trunk * np.interp(Q[:, 2], z, knots)
names = sorted(skin); S = even(np.array([skin[k] for k in names]).T, 2)
keep = np.argsort(-S, axis=1)[:, :4]; mask = np.zeros_like(S); np.put_along_axis(mask, keep, 1, 1); S *= mask; S[S < 0.004] = 0
S /= np.maximum(S.sum(1, keepdims=True), 1e-9)

for s in ("Left", "Right"):
    was = o(s + "LowerArm") + o(s + "Hand"); mine = [k for k, name in enumerate(names) if name.startswith(s) and ("Arm" in name or "Half" in name or "Twist" in name)]
    lost = (was > 0.9) & (S[:, mine].sum(1) < 0.9)
    print("CHECK", s, "forearm points that do not follow the arm:", int(lost.sum())); assert lost.sum() == 0

# ---- helper joints
bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode="EDIT")
inv = arm.matrix_world.inverted(); E = arm.data.edit_bones
from mathutils import Vector
for s in ("Left", "Right"):
    for name, parent, place, end in ((s + "ShoulderHalf", s + "Shoulder", at(s + "UpperArm"), at(s + "LowerArm")), (s + "ElbowHalf", bone(s + "UpperArm"), at(s + "LowerArm"), at(s + "Hand")), (s + "ForearmTwist", bone(s + "LowerArm"), at(s + "LowerArm"), at(s + "Hand"))):
        b = E.new(name); b.head = inv @ Vector(place); b.tail = b.head + (inv @ Vector(end) - b.head) * 0.4; b.parent = E[parent]
bpy.ops.object.mode_set(mode="OBJECT")

# ---- put it back together
mesh = bpy.data.meshes.new("Body"); mesh.from_pydata(P.tolist(), [], T.tolist())
layer = mesh.uv_layers.new(name="UVMap"); loops = np.zeros(len(mesh.loops), int); mesh.loops.foreach_get("vertex_index", loops)
layer.data.foreach_set("uv", UV[loops].ravel())
mesh.polygons.foreach_set("use_smooth", np.ones(len(mesh.polygons), bool)); mesh.update()
mesh.normals_split_custom_set_from_vertices((N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)).tolist())
mesh.materials.append(bpy.data.materials.new("Body"))
new = bpy.data.objects.new("Mesh_0_fixed", mesh); bpy.context.collection.objects.link(new)
for k, name in enumerate(names):
    g = new.vertex_groups.new(name=name); col = S[same, k]
    for i in np.nonzero(col)[0]: g.add([int(i)], float(col[i]), "REPLACE")
new.parent = arm; mod = new.modifiers.new("Armature", "ARMATURE"); mod.object = arm
bpy.data.objects.remove(body)
for x in list(bpy.data.objects):
    if x.type == "MESH" and x != new: bpy.data.objects.remove(x)
new.name = "Mesh_0"
bpy.ops.export_scene.gltf(filepath=out, export_format="GLB", export_animations=False, export_tangents=True, export_materials="EXPORT", export_def_bones=False, export_influence_nb=4)
trunk_points = sum(1 for p in Q if low < p[2] < high and abs(p[0]) < 0.2)
print("REPAIRED", os.path.basename(src), "triangles", before, "->", len(T), "points", len(P), "trunk points", trunk_points, "KB", os.path.getsize(out) // 1024)

"""Straightens the glove so its cuff sits on the middle of the arm."""
import bpy, sys, os
import numpy as np
src, out = [os.path.abspath(p) for p in sys.argv[sys.argv.index("--") + 1:][:2]]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src)
o = next(x for x in bpy.data.objects if x.type == "MESH"); M = o.matrix_world; I = M.inverted()
v = np.array([M @ p.co for p in o.data.vertices]); z = v[:, 2]
s = lambda x: np.clip(x, 0, 1) ** 2 * (3 - 2 * np.clip(x, 0, 1))
t = s((z + 0.28) / 0.6)
v[:, 0] += 0.088 * (1 - t) - 0.02 * t; v[:, 1] += -0.036 * (1 - t) - 0.01 * t
cuff = 1 + 0.1 * (1 - s((z + 0.3) / 0.2)); v[:, 0] *= cuff; v[:, 1] *= cuff
from mathutils import Vector
for p, q in zip(o.data.vertices, v): p.co = I @ Vector(q)
bpy.ops.export_scene.gltf(filepath=out, export_format="GLB", export_animations=False)
print("GLOVE DONE", v.min(0).round(3), v.max(0).round(3))

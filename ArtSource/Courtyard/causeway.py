"""Rebuild the Arachne project with --design, or bake an edited .arcd without it."""
import argparse
import json
from pathlib import Path
import random
import struct
import subprocess
from tempfile import TemporaryDirectory
import zipfile

import numpy as np
from scipy.spatial.transform import Rotation

src = Path(__file__).resolve().parent
model = src / "Causeway.arcd"
root = src.parents[1]


def design(exe):
    # The model's z axis follows the garden path. Tops meet the 28 mm walk plane.
    rng = random.Random(128)
    slabs = []

    def slab(name, left, right, z, curb=False):
        top = (.046 if curb else .028) + rng.uniform(-.002, .002)
        gap = rng.uniform(.012, .019)
        slabs.append(dict(name=name, shape="cube", bevel=rng.uniform(.012, .021),
                          position=[(left+right)/2, top-.11, z],
                          size=[right-left-gap, .22, .918-gap],
                          material=dict(name="Edging" if curb else "Honed stone",
                                        color="#71695f" if curb else "#b2ab99",
                                        roughness=.64, metallic=0)))

    for j in range(27):
        z = 1.735 + j*.918
        joints = [-1.7, -1.18, -.4, .4, 1.18, 1.7] if j%2 else [-1.7, -.82, 0, .82, 1.7]
        for i in range(1, len(joints)-1):
            joints[i] += rng.uniform(-.095, .095)
        for i, (a,b) in enumerate(zip(joints, joints[1:])):
            slab(f"Slab-{j:02}-{i}", a, b, z)
        slab(f"Edge-{j:02}-L", -1.94, -1.7, z, True)
        slab(f"Edge-{j:02}-R", 1.7, 1.94, z, True)

    with TemporaryDirectory(dir=root/"Logs") as tmp:
        project = Path(tmp)/"road.json"
        parts = Path(tmp)/"parts.json"
        parts.write_text(json.dumps(slabs), encoding="utf-8")
        def run(*args):
            subprocess.run([exe, *args, "--file", project, "--data-dir", tmp, "--brief"],
                           check=True, stdout=subprocess.DEVNULL)
        run("project", "create", "--name", "Causeway")
        run("part", "add", "--from", parts)
        run("project", "save", "--output", model, "--replace")
    print(f"Created {len(slabs)} paving stones")


def bake():
    # Read Arachne's flat mesh nodes. Keep numeric xyz coordinates so +z goes outdoors.
    with zipfile.ZipFile(model) as package:
        glb = package.read("registration/model.glb")
    size = struct.unpack_from("<I", glb, 12)[0]
    doc = json.loads(glb[20:20+size])
    data = glb[28+size:]

    def array(index):
        a = doc["accessors"][index]
        view = doc["bufferViews"][a["bufferView"]]
        offset = view.get("byteOffset", 0) + a.get("byteOffset", 0)
        dtype = {5123:"<u2", 5125:"<u4", 5126:"<f4"}[a["componentType"]]
        dims = {"VEC3":3, "SCALAR":1}[a["type"]]
        return np.ndarray((a["count"], dims), dtype, data, offset,
                          strides=(view.get("byteStride", dims*np.dtype(dtype).itemsize), np.dtype(dtype).itemsize))

    packed = bytearray(struct.pack("<I", len(doc["nodes"])))
    for node in doc["nodes"]:
        if "children" in node or "matrix" in node:
            raise ValueError("Expected one flat node per slab")
        prim, = doc["meshes"][node["mesh"]]["primitives"]
        rotation = Rotation.from_quat(node.get("rotation", [0,0,0,1]))
        scale = np.array(node.get("scale", [1,1,1]))
        xyz = rotation.apply(array(prim["attributes"]["POSITION"])*scale) + node.get("translation", [0,0,0])
        normals = rotation.apply(array(prim["attributes"]["NORMAL"])/scale)
        normals /= np.linalg.norm(normals, axis=1, keepdims=True)
        indices = array(prim["indices"]).reshape(-1,3)
        a,b,c = xyz[indices].transpose(1,0,2)
        if np.sum(np.cross(b-a, c-a)*normals[indices[:,0]]) < 0:
            indices = indices[:,::-1]
        packed.extend(struct.pack("<II?", len(xyz), indices.size, node["name"].startswith("Edge-")))
        packed.extend(np.column_stack((xyz,normals)).astype("<f4").tobytes())
        packed.extend(indices.astype("<i4").tobytes())
    (root/"Assets/Editor/Causeway.bytes").write_bytes(packed)
    print(f"Baked {len(doc['nodes'])} meshes, {len(packed)} bytes")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--design", metavar="ARACHNE_EXE", help="regenerate the editable .arcd")
    args = parser.parse_args()
    (root/"Logs").mkdir(exist_ok=True)
    if args.design:
        design(args.design)
    bake()

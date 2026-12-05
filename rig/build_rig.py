"""Builds the Spine 4.2 skeleton and texture atlas the game loads.

Usage: python rig/build_rig.py [rig folder]     (default: rig/, the front Angel)

In:  <rig folder>/rig.toml, <rig folder>/animations.toml, <rig folder>/art/*.png
Out: AngelsOfDelusion/animations/<name>.{spine-json,atlas,png}, where name is set in rig.toml
"""
import json
import math
import sys
import tomllib
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
OUT = HERE.parent / "AngelsOfDelusion" / "animations"
RIG = HERE        # the rig folder being built; set in main()
NAME = "angel_front"
SPINE_VERSION = "4.2.43"  # what the base game's characters were exported with
PADDING = 4
MESH_ROWS = 4  # mesh rows per bending bone

EASES = {
    "linear": None,
    "smooth": (0.42, 0.0, 0.58, 1.0),
    "in": (0.55, 0.06, 0.8, 0.4),
    "out": (0.2, 0.6, 0.35, 1.0),
    "snap": (0.1, 0.85, 0.2, 1.0),
}


def fail(message):
    sys.exit(f"rig error: {message}")


def r(value):
    return round(value, 4)


class Rig:
    def __init__(self, cfg):
        self.cfg = cfg
        self.ground = cfg["ground"]
        # name -> parent, world position (y up), world angle in degrees, length
        self.bones = {"root": (None, (0.0, 0.0), 0.0, 0.0)}
        for name, b in cfg["bones"].items():
            if b["parent"] not in self.bones:
                fail(f"bone '{name}' must come after its parent '{b['parent']}'")
            at = self.world(b["at"])
            angle = length = 0.0
            if "tip" in b:
                tip = self.world(b["tip"])
                dx, dy = tip[0] - at[0], tip[1] - at[1]
                angle, length = math.degrees(math.atan2(dy, dx)), math.hypot(dx, dy)
            self.bones[name] = (b["parent"], at, angle, length)
        self.index = {name: i for i, name in enumerate(self.bones)}

    def world(self, px, ground=None):
        ground = ground or self.ground
        return (px[0] - ground[0], ground[1] - px[1])

    def pose(self, part):
        if part["pose"] not in self.cfg.get("poses", {}):
            fail(f"part '{part['name']}' uses unknown pose '{part['pose']}'")
        return self.cfg["poses"][part["pose"]]

    def local(self, bone, point):
        """World point -> the bone's own space."""
        _, at, angle, _ = self.bones[bone]
        return rotate((point[0] - at[0], point[1] - at[1]), -angle)

    def local_rotation(self, name):
        parent, _, angle, _ = self.bones[name]
        delta = angle - self.bones[parent][2]
        return (delta + 180) % 360 - 180

    def bone_json(self):
        out = [{"name": "root"}]
        for name, (parent, at, _, length) in self.bones.items():
            if parent is None:
                continue
            x, y = self.local(parent, at)
            out.append({"name": name, "parent": parent, "length": r(length),
                        "rotation": r(self.local_rotation(name)), "x": r(x), "y": r(y)})
        return out


def rotate(v, degrees):
    a = math.radians(degrees)
    return (v[0] * math.cos(a) - v[1] * math.sin(a), v[0] * math.sin(a) + v[1] * math.cos(a))


def load_parts(rig):
    parts = []
    for part in rig.cfg["parts"]:
        file = part.get("image", part["name"])
        path = RIG / "art" / f"{file}.png"
        if not path.exists():
            fail(f"missing art: {path}")
        image = Image.open(path).convert("RGBA")
        size = rig.pose(part)["canvas"] if "pose" in part else rig.cfg["canvas"]
        if list(image.size) != size:
            fail(f"{path.name} is {image.size}, but it must be {size}")
        box = image.getchannel("A").getbbox()
        if box is None:
            fail(f"{path.name} is empty")
        parts.append({**part, "file": file, "box": box, "image": image.crop(box)})
    return parts


def pack(parts):
    """Simple shelf packing, tallest images first. Parts that share an image share the space."""
    parts = list({p["file"]: p for p in parts}.values())
    width = max(1024, max(p["image"].width for p in parts) + 2 * PADDING)
    x = y = PADDING
    shelf = 0
    for p in sorted(parts, key=lambda p: -p["image"].height):
        w, h = p["image"].size
        if x + w + PADDING > width:
            x, y, shelf = PADDING, y + shelf + PADDING, 0
        p["atlas"] = (x, y)
        x, shelf = x + w + PADDING, max(shelf, h)
    sheet = Image.new("RGBA", (width, y + shelf + PADDING))
    for p in parts:
        sheet.paste(p["image"], p["atlas"])
    lines = [f"{NAME}.png", f"size:{sheet.width},{sheet.height}", "filter:Linear,Linear"]
    for p in parts:
        lines += [p["file"], "bounds:{},{},{},{}".format(*p["atlas"], *p["image"].size)]
    return sheet, "\n".join(lines) + "\n"


def region(rig, part):
    bone = part.get("bone", part.get("slot", part["name"]))
    x0, y0, x1, y1 = part["box"]
    centre = ((x0 + x1) / 2, (y0 + y1) / 2)
    if "pose" in part:
        # Drawn on a screenshot of a pose: place it relative to where the bone was in that pose.
        pose = rig.pose(part)
        if bone not in pose["bones"]:
            fail(f"pose '{part['pose']}' has no position for bone '{bone}'")
        bx, by, angle = pose["bones"][bone]
        wx, wy = rig.world(centre, pose["ground"])
        x, y = rotate((wx - bx, wy - by), -angle)
    else:
        x, y = rig.local(bone, rig.world(centre))
        angle = rig.bones[bone][2]
    return {"path": part["file"], "x": r(x), "y": r(y), "rotation": r(-angle), "width": x1 - x0, "height": y1 - y0}


def bend_weights(rig, chain, point):
    """Blend between the two bones of the chain nearest to this point."""
    # Position along the chain, measured in bones.
    best = (float("inf"), 0.0)
    for i, name in enumerate(chain):
        _, _, _, length = rig.bones[name]
        x, y = rig.local(name, point)
        t = min(max(x / length, 0.0), 1.0)
        best = min(best, (math.hypot(x - t * length, y), i + t))
    pos = best[1] - 0.5  # a bone has full control at its middle
    low = min(max(math.floor(pos), 0), len(chain) - 1)
    high = min(low + 1, len(chain) - 1)
    blend = min(max(pos - low, 0.0), 1.0)
    if high == low or blend < 0.001:
        return [(chain[low], 1.0)]
    if blend > 0.999:
        return [(chain[high], 1.0)]
    return [(chain[low], 1 - blend), (chain[high], blend)]


def mesh(rig, part):
    """A grid over the image, with each corner weighted to the nearby bones."""
    chain = part["bend"]
    x0, y0, x1, y1 = part["box"]
    w, h = x1 - x0, y1 - y0
    long_side = len(chain) * MESH_ROWS
    cols, rows = (4, long_side) if h >= w else (long_side, 4)
    grid = [(c, n) for n in range(rows + 1) for c in range(cols + 1)]
    # Spine wants the outline first, in order, followed by the inner points.
    outline = ([(c, 0) for c in range(cols)] + [(cols, n) for n in range(rows)]
               + [(c, rows) for c in range(cols, 0, -1)] + [(0, n) for n in range(rows, 0, -1)])
    edge = set(outline)
    points = outline + [g for g in grid if g not in edge]
    at = {g: i for i, g in enumerate(points)}
    uvs, vertices, triangles = [], [], []
    for c, n in points:
        u, v = c / cols, n / rows
        uvs += [r(u), r(v)]
        world = rig.world((x0 + u * w, y0 + v * h))
        weights = bend_weights(rig, chain, world)
        vertices.append(len(weights))
        for bone, weight in weights:
            x, y = rig.local(bone, world)
            vertices += [rig.index[bone], r(x), r(y), r(weight)]
    for n in range(rows):
        for c in range(cols):
            a, b, d, e = at[c, n], at[c + 1, n], at[c + 1, n + 1], at[c, n + 1]
            triangles += [a, b, d, a, d, e]
    return {"type": "mesh", "uvs": uvs, "triangles": triangles, "vertices": vertices,
            "hull": len(outline), "width": w, "height": h}


def skin(rig, parts):
    out = {}
    for p in parts:
        slot = p.get("slot", p["name"])
        if slot not in {q["name"] for q in parts if "slot" not in q}:
            fail(f"part '{p['name']}' uses unknown slot '{slot}'")
        out.setdefault(slot, {})[p["name"]] = mesh(rig, p) if "bend" in p else region(rig, p)
    return out


CHANNELS = {"x": ("translate", 0), "y": ("translate", 1), "sx": ("scale", 0), "sy": ("scale", 1)}


def animation(rig, name, cfg):
    poses = cfg["poses"]
    hold = cfg.get("end") == "hold"
    # (bone, timeline) -> [(time, [values], ease)]; a value of None means "not mentioned here"
    used = {}
    slots = {}
    for pose in poses:
        for key in [k for k in pose if k.endswith((".alpha", ".image"))]:
            slot, _, channel = key.partition(".")
            if channel == "alpha":
                slots.setdefault(slot, {}).setdefault("rgba", []).append(
                    {"time": r(float(pose["t"])), "color": "ffffff%02x" % round(255 * min(max(pose[key], 0), 1))})
            else:
                slots.setdefault(slot, {}).setdefault("attachment", []).append(
                    {"time": r(float(pose["t"])), "name": pose[key] or None})
        for key in pose:
            if key in ("t", "ease") or key.endswith((".alpha", ".image")):
                continue
            bone, _, channel = key.partition(".")
            if bone not in rig.bones or (channel and channel not in CHANNELS):
                fail(f"[{name}] unknown bone or channel '{key}'")
            used.setdefault((bone, CHANNELS[channel][0] if channel else "rotate"), None)

    bones = {}
    for bone, timeline in used:
        fields = {"rotate": [""], "translate": [".x", ".y"], "scale": [".sx", ".sy"]}[timeline]
        rest = 1.0 if timeline == "scale" else 0.0
        keys = []
        value = [rest] * len(fields)
        for i, pose in enumerate(poses):
            mentioned = any(bone + f in pose for f in fields)
            last = i == len(poses) - 1
            if not mentioned and i > 0 and not (last and not hold):
                continue
            if not mentioned:
                value = [rest] * len(fields)
            else:
                value = [float(pose.get(bone + f, v)) for f, v in zip(fields, value)]
            keys.append((float(pose["t"]), value, pose.get("ease", "smooth")))
        bones.setdefault(bone, {})[timeline] = timeline_json(name, timeline, keys)
    for shot in cfg.get("shots", []):
        add_shot(rig, name, shot, bones, slots)
    return {"bones": bones, "slots": slots}


def add_shot(rig, anim, shot, bones, slots):
    """Show a part between t and land, flying along an arc and pointing where it goes."""
    part = shot["part"]
    if part not in rig.bones:
        fail(f"[{anim}] unknown shot part '{part}'")
    start, land = float(shot["t"]), float(shot["land"])
    (x0, y0), (x1, y1), arc = shot["from"], shot["to"], shot.get("arc", 0)
    _, (home_x, home_y), _, _ = rig.bones[part]
    steps = 8
    move, turn = [], []
    for i in range(steps + 1):
        f = i / steps
        time = r(start + (land - start) * f)
        move.append({"time": time, "x": r(x0 + (x1 - x0) * f - home_x),
                     "y": r(y0 + (y1 - y0) * f + 4 * arc * f * (1 - f) - home_y)})
        dx, dy = x1 - x0, y1 - y0 + 4 * arc * (1 - 2 * f)
        turn.append({"time": time, "value": r(math.degrees(math.atan2(dy, dx))) if math.hypot(dx, dy) > 50 else 0})
    bones[part] = {"translate": move, "rotate": turn}
    slots[part] = {"attachment": [{"time": r(start), "name": part}, {"time": r(land)}]}


def timeline_json(anim, timeline, keys):
    names = ["value"] if timeline == "rotate" else ["x", "y"]
    out = []
    for i, (t, values, _) in enumerate(keys):
        frame = {"time": r(t), **{n: r(v) for n, v in zip(names, values)}}
        if i + 1 < len(keys):
            t2, values2, ease = keys[i + 1]
            if t2 <= t:
                fail(f"[{anim}] pose times must increase ({t} then {t2})")
            if ease not in EASES:
                fail(f"[{anim}] unknown ease '{ease}', use one of {', '.join(EASES)}")
            if EASES[ease]:
                x1, y1, x2, y2 = EASES[ease]
                frame["curve"] = [r(c) for v, v2 in zip(values, values2) for c in (
                    t + x1 * (t2 - t), v + y1 * (v2 - v), t + x2 * (t2 - t), v + y2 * (v2 - v))]
        out.append(frame)
    return out


def main():
    global RIG, NAME
    RIG = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else HERE
    cfg = tomllib.loads((RIG / "rig.toml").read_text("utf-8"))
    NAME = cfg.get("name", NAME)
    rig = Rig(cfg)
    anims = tomllib.loads((RIG / "animations.toml").read_text("utf-8"))
    parts = load_parts(rig)
    sheet, atlas = pack(parts)

    order = 0
    ik, physics = [], []
    for name, leg in rig.cfg.get("legs", {}).items():
        ik.append({"name": f"leg_{name}", "order": order, "bones": leg["bones"], "target": leg["foot"],
                   "bendPositive": rig.local_rotation(leg["bones"][1]) > 0})
        order += 1
    for cloth in rig.cfg.get("cloth", {}).values():
        for bone in cloth["bones"]:
            physics.append({"name": f"cloth_{bone}", "order": order, "bone": bone, "rotate": 1,
                            "inertia": cloth["inertia"], "strength": cloth["strength"],
                            "damping": cloth["damping"]})
            order += 1

    for name, cfg in anims.items():
        if "copy" in cfg and cfg["copy"] not in anims:
            fail(f"[{name}] copies unknown animation '{cfg['copy']}'")

    boxes = [p["box"] for p in parts]
    left, top = rig.world((min(b[0] for b in boxes), min(b[1] for b in boxes)))
    right, bottom = rig.world((max(b[2] for b in boxes), max(b[3] for b in boxes)))
    skeleton = {
        "skeleton": {"hash": NAME, "spine": SPINE_VERSION, "x": r(left), "y": r(bottom),
                     "width": r(right - left), "height": r(top - bottom)},
        "bones": rig.bone_json(),
        "slots": [{"name": p["name"], "bone": p["bend"][0] if "bend" in p else p.get("bone", p["name"]),
                   **({} if p.get("hidden") else {"attachment": p["name"]}),
                   **({"color": "ffffff%02x" % round(255 * p["alpha"])} if "alpha" in p else {})}
                  for p in parts if "slot" not in p],
        "ik": ik,
        "physics": physics,
        "skins": [{"name": "default", "attachments": skin(rig, parts)}],
        "animations": {name: animation(rig, name, anims[cfg["copy"]] if "copy" in cfg else cfg)
                       for name, cfg in anims.items()},
    }
    OUT.mkdir(parents=True, exist_ok=True)
    sheet.save(OUT / f"{NAME}.png")
    (OUT / f"{NAME}.atlas").write_text(atlas, "utf-8", newline="\n")
    (OUT / f"{NAME}.spine-json").write_text(json.dumps(skeleton, separators=(",", ":")), "utf-8")
    print(f"Built {NAME}: {len(rig.bones)} bones, {len(parts)} parts, {len(anims)} animations")


if __name__ == "__main__":
    main()

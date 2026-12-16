"""在本目录用 py -3.12 -B inspect_layers.py 运行。仅需 Pillow 13，读取 V1，输出 JSON 到标准输出。"""
import json
from pathlib import Path
from PIL import Image

HERE = Path(__file__).resolve().parent
REF = HERE.parents[1] / "references"
pose = json.loads((HERE / "landmarks.json").read_text(encoding="utf-8-sig"))
size = tuple(pose["size"])


def load(path):
    with Image.open(path) as source:
        if source.size != size:
            raise ValueError(f"{path.name} 画布异常")
        image = source.convert("RGBA")
    if any(image.getchannel("A").histogram()[1:255]):
        raise ValueError(f"{path.name} 存在半透明像素")
    return image


front = load(REF / "masters/front.png")
owners = [[] for _ in range(size[0] * size[1])]
merged = Image.new("RGBA", size)
layers = {}
for path in sorted((REF / "layers").glob("*.png")):
    part = load(path)
    alpha = part.getchannel("A")
    layers[path.stem] = {"bounds": alpha.getbbox(), "pixels": alpha.histogram()[255]}
    for index, value in enumerate(alpha.get_flattened_data()):
        if value:
            owners[index].append(path.stem)
    merged.alpha_composite(part)

pairs = list(zip(front.get_flattened_data(), merged.get_flattened_data()))
checks = {
    "overlap": sum(len(names) > 1 for names in owners),
    "missing": sum(bool(a[3] and not b[3]) for a, b in pairs),
    "extra": sum(bool(b[3] and not a[3]) for a, b in pairs),
    "visible_diff": sum(a != b and bool(a[3] or b[3]) for a, b in pairs),
}
points = {}
for side in ("screen_right", "screen_left"):
    arm = pose[side]
    if not set(arm["layers"]).issubset(layers):
        raise ValueError(f"{side} 缺少分区")
    points[side] = {}
    for key in ("historical_shoulder", "estimated_elbow", "estimated_wrist"):
        x, y = arm[key]
        if not (0 <= x < size[0] and 0 <= y < size[1]):
            raise ValueError(f"{side} {key} 坐标越界")
        points[side][key] = owners[y * size[0] + x]
bottom = front.getchannel("A").getbbox()[3]
if [size[0] // 2 + pose["offset"][0], bottom + pose["offset"][1]] != pose["anchor"]:
    raise ValueError("脚底锚点不一致")
print(json.dumps(dict(count=len(layers), checks=checks, point_layers=points, layers=layers), indent=2))
if len(layers) != 18 or any(checks.values()):
    raise SystemExit("分区回归失败")

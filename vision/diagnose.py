"""Gri dokuma deneyinin eşik, konum ve sıkıştırma tanısı."""
import cv2
import torch
import numpy as np
from model import data, hybrid_package, read, score, backbone
from lines import directional, line_map

net = backbone()
model = torch.load(hybrid_package, weights_only=True)
limits = model["limits"]
print("Yatay ve dikey sınırlar", limits)
values = []
for name in model["validation"]:
    image = read(data / "train/good" / name)
    encoded = cv2.imencode(".jpg", image, [cv2.IMWRITE_JPEG_QUALITY, 90])[1]
    jpeg = cv2.imdecode(encoded, cv2.IMREAD_COLOR)
    values.append([float(score(net, model["bank"], a).max()) for a in (image, jpeg)])
scores = np.array(values)
print("PNG / JPEG medyan", np.median(scores, axis=0), "uyarı", (scores >= model["threshold"]).sum(0))
for path in sorted((data / "test/line").glob("*.png")):
    image = read(path)
    heat = score(net, model["bank"], image)
    expected = read(data / "ground_truth/line" / (path.stem + "_mask.png"))[:, :, 0] > 0
    horizontal, vertical = directional(image)
    lines = line_map(image, limits)
    print(path.stem, cv2.boundingRect(expected.astype(np.uint8)), round(float(heat.max()),3),
          cv2.minMaxLoc(heat)[3], round(float(horizontal.max()),2), round(float(vertical.max()),2),
          "maske ile kesişim", int(((lines>1) & expected).sum()))

# Tek eşik ve yön başına eşik için aynı normal referansları kullan.
for size in (256, 512):
    def measurements(path):
        image = read(path)
        if size == 256:
            image = cv2.resize(image, (256, 256), interpolation=cv2.INTER_AREA)
        return [float(a.max()) for a in directional(image)]

    bounds = np.max([measurements(p) for p in sorted((data / "train/good").glob("*.png"))], axis=0)
    for kind in ("line", "good"):
        peaks = np.array([measurements(p) for p in sorted((data / "test" / kind).glob("*.png"))])
        print(size,kind,"ortak", (peaks.max(1)>bounds.max()).sum(),
              "ayrı", (peaks>bounds).any(1).sum())

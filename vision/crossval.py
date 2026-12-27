"""5 katlı ölçüm. Test klasörünü okumaz.

Yanlış alarm: her normal kare, kendisini görmeyen bellek ve sınırlarla puanlanır.
Yakalama: aynı ayrılmış karelere eklenen sentetik yatay soluk çizgiler. Gerçek kusur sonucu değildir.
"""
from concurrent.futures import ThreadPoolExecutor
import cv2
import numpy as np
import torch
from lines import calibrate_long, directional, long_line_map, long_peaks
from model import backbone, data, patches, read


def add_line(image, seed):
    r = np.random.default_rng(seed)
    length = int(r.integers(150, 513))
    left = int(r.integers(0, 513 - length))
    row = r.uniform(40, 472)
    contrast = r.uniform(5, 20) * (-1 if r.random() < .8 else 1)
    thickness = r.uniform(.8, 1.8)
    x = np.arange(512)
    centre = row + np.tan(np.deg2rad(r.uniform(-2, 2))) * (x - 256)
    centre = centre + r.uniform(0, 1.5) * np.sin(x / r.uniform(40, 120) + r.uniform(0, 6))
    distance = np.abs(np.arange(512)[:, None] - centre[None])
    profile = np.exp(-distance ** 2 / (2 * thickness ** 2)) * ((x >= left) & (x < left + length))
    fade = cv2.GaussianBlur(r.normal(1, .6, (1, 512)).astype(np.float32), (0, 0), 6).clip(.4, 1.6)
    frame = np.clip(image + contrast * (profile * fade)[..., None], 0, 255).astype(np.uint8)
    truth = (distance <= 8) & (x >= left) & (x < left + length)
    return frame, abs(contrast), truth


def jpeg(image, quality=90):
    return cv2.imdecode(cv2.imencode(".jpg", image, [cv2.IMWRITE_JPEG_QUALITY, quality])[1], 1)


def coreset(pool):
    projected = pool @ torch.randn(384, 32, generator=torch.Generator().manual_seed(42))
    nearest, chosen, index = torch.full((len(pool),), float("inf")), [], 0
    for _ in range(1024):
        chosen.append(index)
        nearest = torch.minimum(nearest, (projected - projected[index]).square().sum(1))
        index = int(nearest.argmax())
    return pool[chosen]


def heat_peak(features, bank):
    distances = torch.cdist(features, bank).amin(1).reshape(32, 32).numpy()
    return float(cv2.GaussianBlur(distances, (3, 3), .7).max())


def main():
    files = sorted((data / "train/good").glob("*.png"))
    count = len(files)
    images = [read(path) for path in files]
    made = [add_line(image, 9000 + i) for i, image in enumerate(images)]
    sets = {"normal": images, "jpeg": [jpeg(i) for i in images],
            "line": [m[0] for m in made], "line_jpeg": [jpeg(m[0]) for m in made]}
    contrast = np.array([m[1] for m in made])
    short = lambda frame: [float(a.max()) for a in directional(frame)]
    with ThreadPoolExecutor(4) as pool:
        v2 = {k: np.array(list(pool.map(short, v))) for k, v in sets.items()}
        v3 = {k: np.array(list(pool.map(long_peaks, v))) for k, v in sets.items()}
    net = backbone()
    features = {k: [patches(net, image) for image in sets[k]] for k in sets}
    rng = np.random.default_rng(42)
    fold = rng.permutation(count) % 5
    hits = {(m, k): np.zeros(count, bool) for m in ("PatchCore", "çizgi v2", "çizgi v3") for k in sets}
    ious = []
    for f in range(5):
        held = np.where(fold == f)[0]
        rest = rng.permutation(np.where(fold != f)[0])
        split = len(rest) * 4 // 5
        bank = coreset(torch.cat([features["normal"][i][rng.choice(1024, 64, replace=False)]
                                  for i in rest[:split]]))
        threshold = np.quantile([heat_peak(features["normal"][i], bank) for i in rest[split:]], .95)
        old, new = v2["normal"][rest].max(0), calibrate_long(v3["normal"][rest])
        for k in sets:
            hits["PatchCore", k][held] = [heat_peak(features[k][i], bank) >= threshold for i in held]
            hits["çizgi v2", k][held] = (v2[k][held] > old).any(1)
            hits["çizgi v3", k][held] = (v3[k][held] > new).any(1)
        for i in held[:20]:
            marked = long_line_map(sets["line"][i], new) > 1
            if marked.any():
                ious.append((marked & made[i][2]).sum() / (marked | made[i][2]).sum())
    for version in ("v2", "v3"):
        for k in sets:
            hits[f"birleşik {version}", k] = hits["PatchCore", k] | hits[f"çizgi {version}", k]
    faint = contrast < 10
    print(f"{'yöntem':12s} yanlış alarm PNG/JPEG   sentetik çizgi PNG/JPEG   kontrast<10 PNG")
    for m in ("PatchCore", "çizgi v2", "çizgi v3", "birleşik v2", "birleşik v3"):
        h = {k: hits[m, k] for k in sets}
        print(f"{m:12s} {h['normal'].sum():3d}/{h['jpeg'].sum():3d} / {count}      "
              f"{h['line'].sum():3d}/{h['line_jpeg'].sum():3d} / {count}      {h['line'][faint].sum()}/{faint.sum()}")
    print("çizgi v3 yanlış alarm kareleri", [files[i].stem for i in np.where(hits["çizgi v3", "normal"])[0]])
    print("işaretlenen sentetik çizgide ortalama IoU (16 px bant)", len(ious), np.mean(ious).round(3))


if __name__ == "__main__":
    main()

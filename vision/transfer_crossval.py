"""yellow_cloth yanlış alarmı. test/good eğitimin kopyası olduğu için kat dışı ölçülür.

Birebir kopyalar teke indirilir. Kusurlu kareler her katın modeliyle puanlanır, beş katın ortalaması yazılır.
"""
from concurrent.futures import ThreadPoolExecutor
import hashlib
import cv2
import numpy as np
import torch
from crossval import coreset, jpeg
from lines import calibrate_long, directional, long_peaks
from model import backbone, patches, read
from transfer import heat, line_kind, root


def main():
    cv2.setNumThreads(1)
    unique = {}
    for path in sorted((root / "train/good").glob("*")):
        unique.setdefault(hashlib.sha256(path.read_bytes()).hexdigest(), path)
    copies = sum(hashlib.sha256(p.read_bytes()).hexdigest() in unique for p in (root / "test/good").glob("*"))
    print("tekil normal", len(unique), "· eğitimde bire bir bulunan test/good", copies)
    normal = list(unique.values())
    defect = sorted((root / "test/defect").glob("*"))
    kinds = np.array([line_kind(cv2.imdecode(np.fromfile(
        root / "ground_truth/defect" / f"{p.stem}_mask.png", np.uint8), 0) > 127) for p in defect])
    frames = [read(p) for p in normal] + [jpeg(read(p), 95) for p in defect]
    with ThreadPoolExecutor(4) as pool:
        short = np.array(list(pool.map(lambda f: [float(a.max()) for a in directional(f)], frames)))
        long = np.array(list(pool.map(long_peaks, frames)))
    net = backbone()
    features = [patches(net, f) for f in frames]
    n = len(normal)
    rng = np.random.default_rng(42)
    fold = rng.permutation(n) % 5
    # Aynı kalibrasyon kuralıyla v2 satırı, algılayıcı ile eşik kuralının etkisini ayırır.
    names = ("PatchCore", "çizgi v2", "çizgi v2 %99", "çizgi v3")
    alarm = {k: np.zeros(n, bool) for k in names}
    hit = {k: np.zeros((5, len(defect)), bool) for k in names}
    for f in range(5):
        held = np.where(fold == f)[0]
        rest = rng.permutation(np.where(fold != f)[0])
        split = len(rest) * 4 // 5
        bank = coreset(torch.cat([features[i][rng.choice(1024, 64, replace=False)] for i in rest[:split]]))
        peak = lambda i: heat(features[i], bank).max()
        threshold = np.quantile([peak(i) for i in rest[split:]], .95)
        rules = {"çizgi v2": (short, short[rest].max(0)),
                 "çizgi v2 %99": (short, np.array(calibrate_long(short[rest]))),
                 "çizgi v3": (long, np.array(calibrate_long(long[rest])))}
        alarm["PatchCore"][held] = [peak(i) >= threshold for i in held]
        hit["PatchCore"][f] = [peak(n + i) >= threshold for i in range(len(defect))]
        for name, (peaks, limits) in rules.items():
            alarm[name][held] = (peaks[held] > limits).any(1)
            hit[name][f] = (peaks[n:] > limits).any(1)
    for name in names[1:]:
        alarm["birleşik " + name[6:]] = alarm["PatchCore"] | alarm[name]
        hit["birleşik " + name[6:]] = hit["PatchCore"] | hit[name]
    for name in alarm:
        parts = [f"{k} {hit[name][:, kinds == k].sum(1).mean():.1f}/{(kinds == k).sum()}"
                 for k in ("düz çizgi", "eğik çizgi", "diğer")]
        print(f"{name:15s} yanlış alarm {alarm[name].sum():3d}/{n} (%{100 * alarm[name].mean():.1f})  ",
              "  ".join(parts), f"  toplam {hit[name].sum(1).mean():.1f}/{len(defect)}")
    print("çizgi v3 yanlış alarm", [normal[i].stem for i in np.where(alarm["çizgi v3"])[0]])


if __name__ == "__main__":
    main()

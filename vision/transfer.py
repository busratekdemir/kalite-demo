"""v2 ve v3 yöntemini görülmemiş WFDD yellow_cloth grubunda ölçer. Yöntem ayarları değişmez.

Bellek ve sınırlar yalnız train/good karelerinden alınır. Kurallar experiments/yellow-transfer.md içinde.
"""
from concurrent.futures import ThreadPoolExecutor
import json
import cv2
import numpy as np
import torch
from crossval import coreset, jpeg
from lines import calibrate_long, directional, long_peaks
from model import backbone, data, inspect, patches, read

root = data.parents[2] / "wfdd-v1-yellow/WFDD/yellow_cloth"


def line_kind(mask):
    """Yalnız uzman maskesinden: en büyük parça ince uzunsa çizgi, eksene 2 dereceden yakınsa düz."""
    _, labels, stats, _ = cv2.connectedComponentsWithStats(mask.astype(np.uint8))
    points = np.argwhere(labels == 1 + stats[1:, 4].argmax())[:, ::-1].astype(np.float32)
    _, (w, h), angle = cv2.minAreaRect(points)
    long, thin = max(w, h) + 1, min(w, h) + 1
    if long < 97 or long / thin < 8:
        return "diğer"
    angle = (angle if w >= h else angle + 90) % 90
    return "düz çizgi" if min(angle, 90 - angle) <= 2 else "eğik çizgi"


def heat(features, bank):
    distances = torch.cdist(features, bank).amin(1).reshape(32, 32).numpy()
    return cv2.GaussianBlur(distances, (3, 3), .7)


def fit(net, files):
    """v1–v3 ile aynı kurallar: 80/20 ayrım, 64 aday, 1.024 kayıt, %95, %99,9 ve çizgide %99."""
    order = list(files)
    rng = np.random.default_rng(42)
    rng.shuffle(order)
    split = len(order) * 230 // 288
    features = [patches(net, read(p)) for p in order]
    bank = coreset(torch.cat([f[rng.choice(1024, 64, replace=False)] for f in features[:split]]))
    normal = np.stack([heat(f, bank) for f in features[split:]])
    with ThreadPoolExecutor(4) as pool:
        short = list(pool.map(lambda p: [float(a.max()) for a in directional(read(p))], order))
        long = list(pool.map(lambda p: long_peaks(read(p)), order))
    base = dict(bank=bank, threshold=float(np.quantile(normal.max((1, 2)), .95)),
                pixel=float(np.quantile(normal, .999)))
    return {"PatchCore": base, "v2": base | {"limits": np.max(short, axis=0).tolist()},
            "v3": base | {"long_limits": calibrate_long(long)}}


def main():
    cv2.setNumThreads(1)
    train = sorted((root / "train/good").glob("*"))
    good, defect = (sorted((root / "test" / k).glob("*")) for k in ("good", "defect"))
    assert (len(train), len(good), len(defect)) == (949, 95, 95)
    net = backbone()
    models = fit(net, train)
    rows = []
    for path in good + defect:
        image = read(path)
        row = dict(name=path.stem, kind="sağlam")
        # Normaller JPEG 95. Kusurlu PNG kareler ana ölçümde aynı kaliteye getirilir.
        frames = {"ana": image}
        if path in defect:
            truth = cv2.imdecode(np.fromfile(root / "ground_truth/defect" / f"{path.stem}_mask.png", np.uint8), 0) > 127
            row["kind"] = line_kind(truth)
            truth = cv2.resize(truth.astype(np.uint8), (512, 512), interpolation=cv2.INTER_NEAREST) > 0
            frames = {"ana": jpeg(image, 95), "png": image}
        for name, model in models.items():
            for condition, frame in frames.items():
                peak, mask = inspect(net, model, frame)
                row[f"{name}/{condition}"] = bool(peak >= model["threshold"])
                if path in defect and condition == "ana":
                    alert = row[f"{name}/ana"]
                    row[f"{name}/iou"] = float((truth & (mask > 0)).sum() / (truth | (mask > 0)).sum()) if alert else 0.
                    row[f"{name}/kesişim"] = bool(alert and (truth & (mask > 0)).any())
        rows.append(row)
    output = root.parents[1] / "transfer-results.json"
    output.write_text(json.dumps(rows, ensure_ascii=False, indent=1))
    kinds = ("sağlam", "düz çizgi", "eğik çizgi", "diğer")
    for name in models:
        for kind in kinds:
            group = [r for r in rows if r["kind"] == kind]
            text = f"{name:10s} {kind:11s} uyarı {sum(r[f'{name}/ana'] for r in group)}/{len(group)}"
            if kind != "sağlam":
                text += (f" PNG {sum(r[f'{name}/png'] for r in group)}"
                         f" maskeyle kesişen {sum(r[f'{name}/kesişim'] for r in group)}"
                         f" IoU {np.mean([r[f'{name}/iou'] for r in group]):.3f}")
            print(text)
    print({k: v for k, v in models["v3"].items() if k != "bank"}, models["v2"]["limits"])


if __name__ == "__main__":
    main()

import cv2
import torch
import numpy as np
from model import backbone, package, hybrid_package, long_package, inspect, data, read
from localization import refine as refine_regions


def evaluate(net, model, refine=False):
    ious = []
    for group in sorted(p for p in (data / "test").iterdir() if p.is_dir()):
        missed = []
        hits = 0
        for path in sorted(group.glob("*.png")):
            peak, mask = inspect(net, model, read(path))
            if refine:
                peak, mask = refine_regions(read(path), mask, peak, model["threshold"])
            alert = peak >= model["threshold"]
            hits += int(alert)
            if group.name != "good":
                reference = read(data / "ground_truth" / group.name / (path.stem + "_mask.png"))
                assert reference is not None and reference.shape[:2] == (512, 512) and reference.any()
                expected = reference[:, :, 0] > 0
                ious.append((expected & mask).sum() / (expected | mask).sum())
                if not alert:
                    missed.append(path.stem)
        print(group.name, hits, "kaçan", missed)
    print("IoU", len(ious), np.mean(ious))


if __name__ == "__main__":
    net = backbone()
    for file in (package, hybrid_package, long_package):
        print(file.name)
        evaluate(net, torch.load(file, weights_only=True))
    print("v3-loc2")
    evaluate(net, torch.load(long_package, weights_only=True), refine=True)

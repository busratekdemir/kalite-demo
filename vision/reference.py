"""Birkaç sağlam fotoğraftan kumaşa özel referans oluştur ve yeni kareyi onunla karşılaştır."""
from functools import lru_cache
import re
import cv2
import numpy as np
import torch
from localization import refine
from model import patches, root

folder = root / "weights/profiles"
MIN_PHOTOS, MAX_PHOTOS = 3, 10
BANK = 2048
MARGIN = 1.1      # Gri grupta seçildi, sarı grupta sınandı. experiments/fabric-reference.md
OUTLIER = 1.5     # Ortancadan bu kadar uzak fotoğraf referansa alınmaz.


class OddPhoto(ValueError):
    def __init__(self, index):
        super().__init__(f"{index + 1}. fotoğraf diğerlerinden farklı")
        self.index = index


def tiles(image):
    """Kısa kenarı ikiye bölen kareler. Uzun kenarda gerekirse örtüşür."""
    height, width = image.shape[:2]
    side = min(height, width) // 2
    if side < 64 or max(height, width) > 4 * min(height, width):
        raise ValueError("Görüntü çok küçük veya çok uzun.")
    rows, columns = (np.linspace(0, n - side, -(-n // side)).round().astype(int) for n in (height, width))
    return side, [(int(x), int(y)) for y in rows for x in columns]


def features(net, image):
    side, corners = tiles(image)
    return torch.stack([patches(net, image[y:y + side, x:x + side]) for x, y in corners])


def heats(found, bank):
    distance = torch.cdist(found.flatten(0, 1), bank).amin(1).reshape(-1, 32, 32).numpy()
    return [cv2.GaussianBlur(d, (3, 3), .7) for d in distance]


def _bank(items, seed=0):
    pool = torch.cat([f.flatten(0, 1) for f in items])
    return pool[torch.randperm(len(pool), generator=torch.Generator().manual_seed(seed))[:BANK]].clone()


def learn(net, images):
    """Eşik, her fotoğrafın diğerleriyle karşılaştırılmasından çıkar."""
    if not MIN_PHOTOS <= len(images) <= MAX_PHOTOS:
        raise ValueError("Fotoğraf sayısı uygun değil.")
    found = [features(net, image) for image in images]
    peaks = np.array([max(h.max() for h in heats(f, _bank(found[:i] + found[i + 1:])))
                      for i, f in enumerate(found)])
    odd = int(peaks.argmax())
    if peaks[odd] > OUTLIER * np.median(peaks):
        raise OddPhoto(odd)
    return dict(bank=_bank(found), threshold=float(peaks.max() * MARGIN), photos=len(images))


def inspect(net, model, frame):
    side, corners = tiles(frame)
    height, width = frame.shape[:2]
    heat = np.zeros((512, 512), np.float32)
    maps = heats(features(net, frame), model["bank"])
    for (x, y), part in zip(corners, maps):
        x0, x1 = round(x * 512 / width), round((x + side) * 512 / width)
        y0, y1 = round(y * 512 / height), round((y + side) * 512 / height)
        part = cv2.resize(part, (x1 - x0, y1 - y0), interpolation=cv2.INTER_NEAREST)
        heat[y0:y1, x0:x1] = np.maximum(heat[y0:y1, x0:x1], part)
    peak = float(max(p.max() for p in maps))
    mask = (heat >= model["threshold"]).astype(np.uint8)
    return refine(frame, mask, peak, model["threshold"])


def _path(profile):
    if not re.fullmatch(r"ref-[0-9a-f]{32}", profile):
        raise KeyError(profile)
    return folder / f"{profile}.pt"


def save(profile, model):
    path = _path(profile)
    folder.mkdir(parents=True, exist_ok=True)
    partial = path.with_suffix(".tmp")
    torch.save(model, partial)
    partial.replace(path)


@lru_cache(maxsize=16)
def load(profile):
    path = _path(profile)
    if not path.is_file():
        raise KeyError(profile)
    return torch.load(path, map_location="cpu", weights_only=True)

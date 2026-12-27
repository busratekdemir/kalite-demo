"""Önceki sürümün kutularını aynı ham görüntüden tekrar üretmek için arşiv."""
"""Yaygın uyarıda koyu ve çevresi aydınlık açıklıkları yerelleştir."""
import cv2
import numpy as np


def dark_openings(frame):
    grey = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
    grey = cv2.resize(grey, (512, 512), interpolation=cv2.INTER_AREA)
    background = float(np.median(grey))
    result = np.zeros_like(grey)
    dark = (grey < background * .5).astype(np.uint8)
    dark = cv2.morphologyEx(dark, cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8))
    _, labels, stats, _ = cv2.connectedComponentsWithStats(dark)
    for label, (x, y, w, h, area) in enumerate(stats[1:].tolist(), 1):
        # Kenara bağlı el, gölge ve çerçeveleri dışarıda bırak.
        if x < 4 or y < 4 or x+w > 508 or y+h > 508:
            continue
        if not 64 <= area <= grey.size * .1 or area < .2*w*h:
            continue
        patch = grey[y-4:y+h+4, x-4:x+w+4]
        rim = np.concatenate((patch[0], patch[-1], patch[:, 0], patch[:, -1]))
        if np.median(rim) > .7*background and np.median(grey[labels==label]) < .3*background:
            result[labels==label] = 1
    return result


def localize(frame, mask):
    if cv2.countNonZero(mask) >= .9 * mask.size:
        return dark_openings(frame)
    return mask

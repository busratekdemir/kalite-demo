"""Gri dokumada yatay veya dikey, ince ve süreklilik gösteren izler."""
import cv2
import numpy as np


def directional(frame):
    grey = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
    if grey.shape != (512, 512):
        grey = cv2.resize(grey, (512, 512), interpolation=cv2.INTER_AREA)
    grey = grey.astype(np.float32)

    def horizontal(image):
        # Şeridin iki yanındaki dokuya göre parlaklık farkı.
        narrow = cv2.GaussianBlur(image, (1, 5), 1)
        background = cv2.GaussianBlur(image, (1, 25), 4)
        response = cv2.blur(narrow - background, (49, 1))
        response[:12] = response[-12:] = 0
        response[:, :24] = response[:, -24:] = 0
        return np.abs(response)

    return horizontal(grey), horizontal(grey.T).T


def calibrate(images):
    peaks = [[float(channel.max()) for channel in directional(frame)] for frame in images]
    return np.max(peaks, axis=0).tolist()


def line_map(frame, limits):
    horizontal, vertical = directional(frame)
    return np.maximum(horizontal / limits[0], vertical / limits[1])


# grey-r18-v3 · Pencereler ve eğimler yalnız eğitim kareleri ve sentetik çizgilerle seçildi.
WINDOWS = (97, 257)
SLOPES = (-.03, -.015, 0, .015, .03)


def _shear(image, slope):
    if slope == 0:
        return image
    matrix = np.float32([[1, 0, 0], [slope, 1, -slope * 256]])
    return cv2.warpAffine(image, matrix, (512, 512), borderMode=cv2.BORDER_REFLECT)


def long_responses(frame):
    """Yön ve pencere başına, karenin kendi gürültüsüne bölünmüş yanıt haritaları."""
    grey = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
    if grey.shape != (512, 512):
        grey = cv2.resize(grey, (512, 512), interpolation=cv2.INTER_AREA)
    grey = grey.astype(np.float32)
    maps = []
    for vertical in (False, True):
        image = grey.T if vertical else grey
        detail = cv2.GaussianBlur(image, (1, 5), 1) - cv2.GaussianBlur(image, (1, 25), 4)
        # Tek tük koyu noktalar uzun ortalamayı sürüklemesin.
        spread = max(1.4826 * float(np.median(np.abs(detail))), 1e-3)
        detail = np.clip(detail, -3 * spread, 3 * spread)
        sheared = [_shear(detail, slope) for slope in SLOPES]
        for window in WINDOWS:
            half = window // 2
            best = np.zeros((512, 512), np.float32)
            for slope, source in zip(SLOPES, sheared):
                response = np.abs(cv2.blur(source, (window, 1), borderType=cv2.BORDER_REFLECT))
                valid = response[12:-12, half:-half]
                if slope == 0:
                    noise = max(1.4826 * float(np.median(valid)), 1e-3)
                edge = np.zeros_like(response)
                edge[12:-12, half:-half] = valid
                # Eğik taramayı özgün koordinata taşı.
                best = np.maximum(best, edge if slope == 0 else _unshear(edge, slope))
            maps.append((best / noise).T if vertical else best / noise)
    return maps


def _unshear(image, slope):
    matrix = np.float32([[1, 0, 0], [slope, 1, -slope * 256]])
    return cv2.warpAffine(image, matrix, (512, 512),
                          flags=cv2.INTER_NEAREST | cv2.WARP_INVERSE_MAP)


def long_peaks(frame):
    return [float(response.max()) for response in long_responses(frame)]


def calibrate_long(peaks, quantile=.99):
    """Tek bir aykırı normal kare sınırı belirlemesin diye maksimum yerine yüzdelik kullan."""
    peaks = np.asarray(peaks)
    scale = np.quantile(peaks, .95, axis=0)
    limit = float(np.quantile((peaks / scale).max(1), quantile))
    return (scale * limit).tolist()


def long_line_map(frame, limits):
    """1 üzeri uyarı. İşaret, pencerenin yarısı kadar çizgi boyunca uzatılır."""
    result = np.zeros((512, 512), np.float32)
    for index, (response, limit) in enumerate(zip(long_responses(frame), limits)):
        reach = WINDOWS[index % len(WINDOWS)] // 2
        size = (reach, 1) if index < len(WINDOWS) else (1, reach)
        kernel = cv2.getStructuringElement(cv2.MORPH_RECT, size)
        result = np.maximum(result, cv2.dilate(response / limit, kernel))
    return result

"""Kumaş yakın planında açık ve koyu yerel izlerin konumunu bul."""
import cv2
import numpy as np

SIZE = 512
KERNEL = np.ones((5, 5), np.uint8)


def _flat_core(grey):
    """Keskin sınırla çevrili, düşük dokulu açıklık. Çerçeveye değebilir."""
    spread = cv2.dilate(grey, KERNEL) - cv2.erode(grey, KERNEL)
    interior = (spread <= 3).astype(np.uint8)
    count, labels, stats, _ = cv2.connectedComponentsWithStats(interior)
    best = None
    for i in range(1, count):
        x, y, w, h, area = stats[i].tolist()
        if area < 120 or area > .1 * grey.size or area < .4*w*h or max(w,h)>10*min(w,h):
            continue
        # Dışarı taşan kısmı at. Kontrastı yalnız görülebilen çevreden hesapla.
        roi = np.s_[max(0,y-9):y+h+9, max(0,x-9):x+w+9]
        core = (labels[roi] == i).astype(np.uint8)
        rim = cv2.dilate(core, KERNEL, iterations=4) - cv2.dilate(core, KERNEL, iterations=2)
        if not rim.any():
            continue
        shade = np.median(grey[roi][core>0])
        difference = float(np.percentile(np.abs(grey[roi][rim>0].astype(float)-shade),25))
        if difference < 7:
            continue
        quality = difference * np.sqrt(area)
        if best is None or quality > best[0]:
            best = quality, i, difference
    if best is not None:
        return cv2.dilate((labels == best[1]).astype(np.uint8), KERNEL), best[2] / 7
    return None


def _contrast(grey):
    """İnce ve geniş ölçekte yerel dokuya göre her iki yönde sapma ara."""
    smooth = cv2.GaussianBlur(grey.astype(np.float32), (5,5), 1)
    soft = cv2.GaussianBlur(smooth, (0,0), 2)
    radius = max(10, round(.065 * min(grey.shape)))
    size = (2*radius+1, 2*radius+1)
    # Görüntü dışında yapay siyah kenar oluşturma.
    fine = smooth - cv2.blur(smooth, size, borderType=cv2.BORDER_REPLICATE)
    coarse = soft - cv2.blur(soft, size, borderType=cv2.BORDER_REPLICATE)
    fine_limit = max(8., 4 * 1.4826 * float(np.median(np.abs(smooth-soft))))
    coarse_limit = max(5., 4.5 * float(np.median(np.abs(coarse))))
    best = None
    for diff, limit in ((fine, fine_limit), (coarse, coarse_limit)):
        magnitude = np.abs(diff)
        binary = (magnitude >= limit).astype(np.uint8)
        binary = cv2.morphologyEx(binary, cv2.MORPH_CLOSE, KERNEL)
        _, labels, stats, _ = cv2.connectedComponentsWithStats(binary)
        for i,(x,y,w,h,area) in enumerate(stats[1:].tolist(),1):
            if area < 20 or area > .25*grey.size or area < .15*w*h:
                continue
            if max(w,h) > .8*max(grey.shape) or max(w,h) > 10*min(w,h):
                continue
            roi = np.s_[y:y+h, x:x+w]
            strength = float(magnitude[roi][labels[roi]==i].mean()) / limit
            quality = strength * np.sqrt(area)
            if best is None or quality > best[0]:
                best = quality, strength, i, labels
    if best is not None and best[1] >= 1.3:
        return (best[3] == best[2]).astype(np.uint8)
    return None


def _isolated_dark(grey):
    """Keskin koyu boşluğu etrafındaki açık dikişten ayır."""
    background = float(np.median(grey))
    dark = (grey < .5 * background).astype(np.uint8)
    dark = cv2.morphologyEx(dark, cv2.MORPH_CLOSE, KERNEL)
    _, labels, stats, _ = cv2.connectedComponentsWithStats(dark)
    candidates = []
    for i,(x,y,w,h,area) in enumerate(stats[1:].tolist(), 1):
        if not 64 <= area <= .1*grey.size or area < .2*w*h:
            continue
        patch = grey[max(0,y-4):y+h+4, max(0,x-4):x+w+4]
        rim = []
        if y >= 4:
            rim.append(patch[0])
        if y+h+4 <= grey.shape[0]:
            rim.append(patch[-1])
        if x >= 4:
            rim.append(patch[:,0])
        if x+w+4 <= grey.shape[1]:
            rim.append(patch[:,-1])
        if len(rim)<3 or np.median(np.concatenate(rim))<=.7*background:
            continue
        if np.median(grey[y:y+h,x:x+w][labels[y:y+h,x:x+w]==i]) < .3*background:
            candidates.append((area,i))
    if candidates:
        return (labels == max(candidates)[1]).astype(np.uint8)
    return None


def refine(frame, mask, peak, threshold):
    """Çekirdek kontrastını eşik ölçeğine taşı. Kalan arama mevcut uyarıya bağlı."""
    coverage = cv2.countNonZero(mask) / mask.size
    grey = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
    height, width = grey.shape
    scale = SIZE / max(height, width)
    grey = cv2.resize(grey, (max(1,round(width*scale)), max(1,round(height*scale))),
                      interpolation=cv2.INTER_AREA)
    _, _, span_x, span_y = cv2.boundingRect(mask)
    diffuse = coverage >= .5 or (span_x >= .9*SIZE and span_y >= .9*SIZE and
                                cv2.connectedComponents(mask)[0] > 3)
    if min(grey.shape) >= 32:
        core = _flat_core(grey)
        if core is not None:
            region, ratio = core
            return max(peak, ratio*threshold), cv2.resize(region, (SIZE,SIZE), interpolation=cv2.INTER_NEAREST)
        if peak >= threshold and diffuse:
            candidate = _isolated_dark(grey)
            if candidate is None:
                candidate = _contrast(grey)
            if candidate is not None:
                candidate = cv2.resize(candidate, (SIZE,SIZE), interpolation=cv2.INTER_NEAREST)
            if coverage < .5:
                candidate = _supported_region(mask, candidate)
            if candidate is not None:
                return peak, candidate
    if diffuse:
        return peak, np.zeros_like(mask)
    return peak, mask


def _supported_region(mask, candidate):
    """Dağınık kutularda yerel adayı destekleyen tek kompakt bölgeyi koru."""
    _, labels, stats, _ = cv2.connectedComponentsWithStats(mask)
    # Dağınık alarmda geniş çerçeve izlerini ele. Görünen bir iç bölge
    # yerel adayı kapsıyorsa aynı kusuru ikinci kez kutulama.
    options = []
    candidate_area = cv2.countNonZero(candidate) if candidate is not None else 0
    for label,(x,y,w,h,area) in enumerate(stats[1:].tolist(),1):
        if x == 0 or y == 0 or x+w == SIZE or y+h == SIZE:
            continue
        if area < .4*w*h or area < 64:
            continue
        if candidate is not None:
            region = candidate[y:y+h,x:x+w]
            if cv2.countNonZero(region) < .5*candidate_area:
                continue
        options.append((area,label))
    if options:
        return (labels == max(options)[1]).astype(np.uint8)
    return candidate

import hashlib
import os
import time
from uuid import UUID

os.environ["OPENCV_IO_MAX_IMAGE_PIXELS"] = "16000000"
import cv2
import numpy as np
import torch
from fastapi import FastAPI, File, Form, HTTPException
from model import backbone, long_package, inspect
from localization import refine
import reference

app = FastAPI()
net = backbone()
model = torch.load(long_package, map_location="cpu", weights_only=True)


@app.get("/health/ready")
def ready():
    return {"ready": True}


def decode(image):
    if not 0 < len(image) <= 5_242_880 or not image.startswith((b"\xff\xd8\xff", b"\x89PNG\r\n\x1a\n")):
        raise HTTPException(422)
    try:
        frame = cv2.imdecode(np.frombuffer(image, np.uint8), cv2.IMREAD_COLOR)
    except cv2.error:
        raise HTTPException(422)
    if frame is None:
        raise HTTPException(422)
    return frame


@app.post("/v1/profiles")
def learn(profile_id: UUID = Form(), images: list[bytes] = File()):
    """Kumaşın sağlam fotoğraflarından referans kur. Aynı dosya iki kez sayılmaz."""
    if not profile_id.int or not reference.MIN_PHOTOS <= len(images) <= reference.MAX_PHOTOS:
        raise HTTPException(422)
    if len({hashlib.sha256(i).digest() for i in images}) != len(images):
        raise HTTPException(422, {"reason": "duplicate"})
    try:
        learned = reference.learn(net, [decode(i) for i in images])
    except reference.OddPhoto as odd:
        raise HTTPException(422, {"reason": "outlier", "photo": odd.index + 1})
    except ValueError:
        raise HTTPException(422)
    profile = f"ref-{profile_id.hex}"
    reference.save(profile, learned)
    return dict(profile=profile, photos=learned["photos"], threshold=learned["threshold"])


@app.post("/v1/inspections/analyze")
def analyze(request_id: UUID = Form(), model_profile: str = Form(), image: bytes = File()):
    start = time.perf_counter()
    if not request_id.int:
        raise HTTPException(422)
    frame = decode(image)
    if model_profile == "fabric":
        version, threshold = model["version"] + "-loc2", model["threshold"]
        peak, mask = inspect(net, model, frame)
        peak, mask = refine(frame, mask, peak, threshold)
    else:
        try:
            known = reference.load(model_profile)
            peak, mask = reference.inspect(net, known, frame)
        except (KeyError, ValueError):
            raise HTTPException(422)
        version, threshold = f"ref-r18-{model_profile[4:12]}", known["threshold"]
    regions = []
    for x, y, w, h, area in cv2.connectedComponentsWithStats(mask)[2][1:].tolist():
        regions.append(dict(x=x/512, y=y/512, width=w/512, height=h/512))
    return dict(request_id=request_id, model_version=version, score=peak,
                threshold=threshold, regions=regions,
                inference_ms=int((time.perf_counter()-start)*1000))

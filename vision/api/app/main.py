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

app = FastAPI()
net = backbone()
model = torch.load(long_package, map_location="cpu", weights_only=True)


@app.get("/health/ready")
def ready():
    return {"ready": True}


@app.post("/v1/inspections/analyze")
def analyze(request_id: UUID = Form(), model_profile: str = Form(), image: bytes = File()):
    start = time.perf_counter()
    if model_profile != "fabric" or not request_id.int or not 0 < len(image) <= 5_242_880:
        raise HTTPException(422)
    if not image.startswith((b"\xff\xd8\xff", b"\x89PNG\r\n\x1a\n")):
        raise HTTPException(422)
    try:
        frame = cv2.imdecode(np.frombuffer(image, np.uint8), cv2.IMREAD_COLOR)
    except cv2.error:
        raise HTTPException(422)
    if frame is None:
        raise HTTPException(422)
    peak, mask = inspect(net, model, frame)
    peak, mask = refine(frame, mask, peak, model["threshold"])
    regions = []
    for x, y, w, h, area in cv2.connectedComponentsWithStats(mask)[2][1:].tolist():
        regions.append(dict(x=x/512, y=y/512, width=w/512, height=h/512))
    return dict(request_id=request_id, model_version=model["version"]+"-loc2", score=peak,
                threshold=model["threshold"], regions=regions,
                inference_ms=int((time.perf_counter()-start)*1000))

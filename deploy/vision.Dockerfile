FROM python:3.11-slim
WORKDIR /app/vision
COPY vision/requirements.txt .
# CPU sürümü. Varsayılan paket gigabaytlarca ekran kartı dosyası indirir.
RUN pip install --no-cache-dir torch==2.16.0 torchvision==0.29.2 --index-url https://download.pytorch.org/whl/cpu \
    && pip install --no-cache-dir -r requirements.txt
ENV TORCH_HOME=/opt/torch PYTHONDONTWRITEBYTECODE=1
RUN python -c "from torchvision.models import resnet18; resnet18(weights='DEFAULT')"
COPY vision/*.py ./
COPY vision/api api
COPY vision/weights/grey-v3.pt weights/
RUN useradd --uid 10001 vision && mkdir -p weights/profiles && chown vision weights/profiles
USER vision
# Yalnız aynı ağ alanındaki .NET paneli ulaşabilir.
CMD ["python", "-m", "uvicorn", "api.app.main:app", "--host", "127.0.0.1", "--port", "8000"]

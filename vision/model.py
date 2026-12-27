from pathlib import Path
from lines import calibrate, calibrate_long, line_map, long_line_map, long_peaks
import cv2
import numpy as np
import torch
from torchvision.models import resnet18

torch.set_num_threads(3)
torch.backends.mkldnn.enabled = False
root = Path(__file__).resolve().parent
package = root / "weights/grey.pt"
data = root.parent / "data/wfdd-v1/WFDD/grey_cloth"


def read(path):
    return cv2.imdecode(np.fromfile(path, np.uint8), cv2.IMREAD_COLOR)


def backbone():
    net = resnet18(weights="DEFAULT").eval()
    return torch.nn.Sequential(*list(net.children())[:7])


@torch.inference_mode()
def patches(net, image):
    rgb = cv2.cvtColor(cv2.resize(image, (256, 256), interpolation=cv2.INTER_AREA), cv2.COLOR_BGR2RGB)
    x = torch.from_numpy(rgb).float() / 255
    x = ((x - torch.tensor([.485, .456, .406])) / torch.tensor([.229, .224, .225])).permute(2, 0, 1)[None]
    features = []
    for i, layer in enumerate(net):
        x = layer(x)
        if i in (5, 6):
            pooled = torch.nn.functional.avg_pool2d(x, 3, 1, 1, count_include_pad=False)
            features.append(torch.nn.functional.interpolate(pooled, size=32, mode="bilinear"))
    return torch.cat(features, 1).flatten(2)[0].T.contiguous()


def score(net, bank, image):
    distances = torch.cdist(patches(net, image), bank).amin(1).reshape(32, 32).numpy()
    return cv2.GaussianBlur(distances, (3, 3), .7)


def train():
    files = sorted((data / "train/good").glob("*.png"))
    assert len(files) == 288
    rng = np.random.default_rng(42)
    rng.shuffle(files)
    net = backbone()
    # Önce her kareden rastgele adaylar, ardından izdüşümde en uzak noktalar.
    pool = torch.cat([patches(net, read(p))[rng.choice(1024, 64, replace=False)] for p in files[:230]])
    projected = pool @ torch.randn(384, 32, generator=torch.Generator().manual_seed(42))
    nearest = torch.full((len(pool),), float("inf"))
    indices = []
    index = 0
    for _ in range(1024):
        indices.append(index)
        nearest = torch.minimum(nearest, (projected - projected[index]).square().sum(1))
        index = int(nearest.argmax())
    bank = pool[indices]
    normal = np.stack([score(net, bank, read(p)) for p in files[230:]])
    package.parent.mkdir(exist_ok=True)
    torch.save(dict(bank=bank, threshold=float(np.quantile(normal.max((1, 2)), .95)),
                    pixel=float(np.quantile(normal, .999)), validation=[p.name for p in files[230:]]), package)


hybrid_package = package.with_name("grey-v2.pt")


def upgrade():
    model = torch.load(package, map_location="cpu", weights_only=True)
    files = sorted((data / "train/good").glob("*.png"))
    if len(files) != 288:
        raise ValueError("WFDD gri dokuma için 288 normal kare gerekli.")
    model["limits"] = calibrate(read(path) for path in files)
    model["version"] = "grey-r18-v2"
    torch.save(model, hybrid_package)


def inspect(net, model, frame):
    heat = score(net, model["bank"], frame)
    peak = float(heat.max())
    alert = peak >= model["threshold"]
    mask = np.zeros((512, 512), dtype=np.uint8)
    if alert:
        mask = cv2.resize((heat >= model["pixel"]).astype(np.uint8), (512, 512),
                          interpolation=cv2.INTER_NEAREST)
    if "long_limits" in model or "limits" in model:
        response = (long_line_map(frame, model["long_limits"]) if "long_limits" in model
                    else line_map(frame, model["limits"]))
        if response.max() > 1:
            # Yönlü skoru mevcut görüntü eşiğinin ölçeğine taşı.
            peak = max(peak, float(response.max()) * model["threshold"])
            mask[response > 1] = 1
    return peak, mask


long_package = package.with_name("grey-v3.pt")


def upgrade_long():
    """PatchCore belleği aynı kalır. Yalnız çizgi algılayıcısı ve sınırları değişir."""
    model = torch.load(package, map_location="cpu", weights_only=True)
    files = sorted((data / "train/good").glob("*.png"))
    if len(files) != 288:
        raise ValueError("WFDD gri dokuma için 288 normal kare gerekli.")
    model["long_limits"] = calibrate_long([long_peaks(read(path)) for path in files])
    model["version"] = "grey-r18-v3"
    torch.save(model, long_package)


if __name__ == "__main__":
    train()
    upgrade()
    upgrade_long()

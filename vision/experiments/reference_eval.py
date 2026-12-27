"""Kumaşa özel referansın ölçümü. Servisteki kodun aynısını kullanır. Kullanım: reference_eval.py grey|yellow"""
import sys
import numpy as np
import torch
from model import backbone, data, read, root
import reference

base = data if sys.argv[1] == "grey" else root.parent / "data/wfdd-v1-yellow/WFDD/yellow_cloth"
net = backbone()
rng = np.random.default_rng(7)
train = sorted((base / "train/good").glob("*.png"))
rng.shuffle(train)
hold = [read(p) for p in train[40:70]]
bad = {d.name: [read(p) for p in sorted(d.glob("*.png"))[::1 if sys.argv[1] == "grey" else 2]]
       for d in sorted((base / "test").iterdir()) if d.is_dir() and d.name != "good"}
flat = [f for group in bad.values() for f in group]
for count in (3, 5, 10):
    alarms, refused, hits, caught = [], 0, {k: [] for k in bad}, []
    for seed in range(3):
        pick = np.random.default_rng(100 + seed).choice(40, count, replace=False)
        photos = [read(train[i]) for i in pick]
        for k in range(5):
            # Referansa yanlışlıkla kusurlu fotoğraf karışırsa.
            try:
                reference.learn(net, photos[:-1] + [flat[(seed * 5 + k) * len(flat) // 15]])
                caught.append(0)
            except reference.OddPhoto as odd:
                caught.append(odd.index == count - 1)
        try:
            model = reference.learn(net, photos)
        except reference.OddPhoto:
            refused += 1
            continue
        fired = lambda f: reference.inspect(net, model, f)[0] >= model["threshold"]
        alarms += [fired(f) for f in hold]
        for name, frames in bad.items():
            hits[name] += [fired(f) for f in frames]
    every = sum(hits.values(), [])
    print(sys.argv[1], count, "foto | red", refused, "/3 | yanlış alarm", f"{sum(alarms)}/{len(alarms)}",
          "| kusur", f"{sum(every)}/{len(every)}", {k: f"{sum(v)}/{len(v)}" for k, v in hits.items()},
          "| kusurlu referans yakalandı", f"{int(sum(caught))}/{len(caught)}", flush=True)

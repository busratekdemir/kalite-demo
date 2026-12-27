# Visual Quality Control for Garment Production

**Technical summary · December 2026**
Independent student project for an internship application. It is not affiliated with HUGO BOSS and uses no company data.

## The idea

Fabric defects are often found by eye, and some can be missed during a long shift. This project gives inspectors a second pair of eyes. An operator uploads a photo of the fabric, a model highlights suspicious areas, and the production manager makes the final decision. The model never accepts or rejects a product.

## What it does

- **Production panel:** products, work orders, shift planning, machines, staff and reports with CSV export.
- **Inspection:** photo upload, background analysis, marked regions and a recorded manager decision.
- **Rework:** a corrected item returns for a new inspection. The first decision stays in the history, so rework cannot hide a quality problem.
- **Roles and languages:** operators only see the shop-floor screens, and the interface is available in Turkish and English.
- **New fabrics:** a manager can introduce a fabric with 3–10 photos of undamaged material.

## How it is built

| Part | Technology |
|---|---|
| Web application | ASP.NET Core MVC (.NET 10), EF Core |
| Database and job queue | PostgreSQL |
| Analysis service | Python, FastAPI, PyTorch, OpenCV |
| Tests | 90 .NET tests, 16 Python tests |

The model is a simplified version of PatchCore. It compares ResNet18 image features with those of undamaged fabric, so it needs no defect examples for training. A separate OpenCV step looks for faint lines, and another narrows down the marked area.

## Engineering decisions

- **Outages do not stop inspection.** Temporary failures are tried up to three times with the same request ID. The manager can decide without a prediction, and a late result does not change that decision.
- **Double submissions are safe.** End-to-end testing showed that a double-click could create two analysis jobs. A database row lock fixed this, and a regression test covers it.
- **New pages are closed by default.** A page is only available to the manager unless it is explicitly opened to operators.
- **Model alerts do not affect staff figures.** Reports use only manager decisions. Switching every alert on and off left the reports unchanged.

## Results

| Test | Result |
|---|---|
| Grey fabric, images with defects | Alert on 55 of 59 |
| Grey fabric, undamaged test images | False alert on 1 of 21 |
| Grey fabric, 5-fold check on undamaged images | False alert on 21 of 288 |
| Hole photos of other fabrics | Correct location in 28 of 97 |
| Fabric introduced with 5 photos | Grey: 76 of 177 defects found, 2 of 90 false alerts. Yellow: 38 of 144 and 0 of 90 |

The 59 defect images and 21 undamaged images were also examined during development, as were the hole photos. **These figures are not an independent accuracy estimate.** A location counts as correct when the marked and labelled boxes overlap by at least 50% (IoU). The last row combines three random selections of reference photos.

## Limitations

- It has not been tested in a factory. Production and staff records are fictional.
- Creases, seams, patterns and visible backgrounds can mislead the model.
- With only a few reference photos, most subtle defects are missed.
- The model marks an area but does not name the defect type.
- Sign-in uses two fixed demo accounts. There is no user management yet.

## Next step

The next step would be to measure the model on expert-labelled photos taken on different days and from different fabric batches, and to agree with quality staff on how many false alerts are acceptable.

---

Fabric images: [WFDD](https://www.kaggle.com/datasets/hodinhtrieu/the-woven-fabric-defect-detection-wfdd) (MIT licence, as stated by the source) and [Fabric Defect Detection P3](https://www.kaggle.com/datasets/pulakdroy/fabric-defect-without-augmentation) by Pulak Deb Roy (CC BY 4.0).

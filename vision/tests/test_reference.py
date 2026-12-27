import tempfile
import unittest
from pathlib import Path
from unittest import mock
import cv2
import numpy as np
import reference
from model import backbone


def cloth(seed, height=480, width=360):
    """Yapay dokuma. Yalnız akışı sınar, başarı ölçmez."""
    y, x = np.mgrid[:height, :width]
    weave = 120 + 25 * np.sin(x * .9) + 25 * np.sin(y * .9)
    noise = np.random.default_rng(seed).normal(0, 6, weave.shape)
    return cv2.cvtColor(np.clip(weave + noise, 0, 255).astype(np.uint8), cv2.COLOR_GRAY2BGR)


class ReferenceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.net = backbone()
        cls.photos = [cloth(i) for i in range(4)]
        cls.model = reference.learn(cls.net, cls.photos)

    def torn(self):
        image = cloth(9)
        cv2.ellipse(image, (270, 380), (28, 16), 0, 0, 360, (5, 5, 5), -1)
        return image

    def test_tiles_cover_frame_and_reject_strips(self):
        side, corners = reference.tiles(np.zeros((480, 360, 3), np.uint8))
        self.assertEqual((side, len(corners)), (180, 6))
        self.assertEqual((max(x for x, _ in corners), max(y for _, y in corners)), (180, 300))
        for shape in ((100, 100, 3), (200, 900, 3)):
            with self.assertRaises(ValueError):
                reference.tiles(np.zeros(shape, np.uint8))

    def test_healthy_frame_is_quiet_and_tear_is_located(self):
        peak, _ = reference.inspect(self.net, self.model, cloth(8))
        self.assertLess(peak, self.model["threshold"])
        peak, mask = reference.inspect(self.net, self.model, self.torn())
        self.assertGreaterEqual(peak, self.model["threshold"])
        x, y, w, h = cv2.boundingRect(mask)
        self.assertTrue(x <= 270 / 360 * 512 <= x + w and y <= 380 / 480 * 512 <= y + h)

    def test_odd_photo_is_named(self):
        odd = cv2.GaussianBlur(np.random.default_rng(1).integers(0, 255, (480, 360, 3), np.uint8), (0, 0), 6)
        with self.assertRaises(reference.OddPhoto) as caught:
            reference.learn(self.net, [self.photos[0], self.photos[1], odd, self.photos[2], self.photos[3]])
        self.assertEqual(caught.exception.index, 2)

    def test_photo_count_and_profile_name(self):
        with self.assertRaises(ValueError):
            reference.learn(self.net, self.photos[:2])
        for name in ("../grey-v3", "ref-1", "fabric"):
            with self.assertRaises(KeyError):
                reference.load(name)

    def test_saved_profile_gives_same_score(self):
        with tempfile.TemporaryDirectory() as path, mock.patch.object(reference, "folder", Path(path)):
            name = "ref-" + "a" * 32
            reference.save(name, self.model)
            self.assertEqual(reference.inspect(self.net, reference.load(name), self.torn())[0],
                             reference.inspect(self.net, self.model, self.torn())[0])
            reference.load.cache_clear()


if __name__ == "__main__":
    unittest.main()

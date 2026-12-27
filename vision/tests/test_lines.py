"""Çizgi algılayıcısının veri gerektirmeyen kontrolleri. vision içinde: python -m unittest tests/test_lines.py"""
import sys
import unittest
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from lines import calibrate_long, long_line_map, long_peaks


def cloth(seed):
    noise = np.random.default_rng(seed).normal(170, 12, (512, 512))
    return np.repeat(np.clip(noise, 0, 255).astype(np.uint8)[..., None], 3, 2)


class LongLines(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.limits = calibrate_long([long_peaks(cloth(i)) for i in range(20)])

    def marked(self, frame):
        return long_line_map(frame, self.limits) > 1

    def test_tilted_line_is_marked_where_it_is(self):
        for slope in (-.03, 0, .03):
            frame = cloth(100).astype(int)
            x = np.arange(512)
            rows = np.round(150 + slope * (x - 256)).astype(int)
            for offset in range(-1, 2):
                frame[rows + offset, x] -= 10
            mask = self.marked(np.clip(frame, 0, 255).astype(np.uint8))
            found_rows, found_columns = np.where(mask)
            self.assertGreater(len(found_rows), 100)
            self.assertLessEqual(np.abs(found_rows - rows[found_columns]).max(), 12)

    def test_vertical_line_mirrors_horizontal(self):
        frame = cloth(101).astype(int)
        frame[:, 299:302] -= 14
        columns = np.where(self.marked(np.clip(frame, 0, 255).astype(np.uint8)))[1]
        self.assertGreater(len(columns), 100)
        self.assertLessEqual(np.abs(columns - 300).max(), 12)

    def test_flat_frame_has_no_line(self):
        self.assertFalse(self.marked(np.full((512, 512, 3), 128, np.uint8)).any())

    def test_single_outlier_does_not_set_limit(self):
        peaks = np.random.default_rng(1).normal(4, .3, (288, 4))
        clean = np.array(calibrate_long(peaks))
        peaks[0] = 50
        self.assertLess((np.array(calibrate_long(peaks)) / clean).max(), 1.1)


if __name__ == "__main__":
    unittest.main()

import unittest
import cv2
import numpy as np
from localization import refine


class LocalizationTests(unittest.TestCase):
    def setUp(self):
        self.frame = np.full((512,512,3), 175, np.uint8)
        self.mask = np.ones((512,512), np.uint8)

    def test_dark_opening_away_from_center(self):
        self.frame[:, :15] = 0
        self.frame[71:153, 390:420] = 5
        self.assertEqual(cv2.boundingRect(refine(self.frame, self.mask, 2., 1.)[1]), (390,71,30,82))

    def test_uniform_frame_has_no_location(self):
        self.assertFalse(refine(self.frame, self.mask, 2., 1.)[1].any())

    def test_keep_existing_small_region(self):
        self.mask[:300] = 0
        np.testing.assert_array_equal(refine(self.frame, self.mask, 2., 1.)[1], self.mask)

    def test_visible_rim_on_all_four_sides(self):
        for x, y in [(0,125), (484,125), (125,0), (125,484)]:
            for level in (10,245):
                with self.subTest(x=x,y=y,level=level):
                    frame = self.frame.copy()
                    frame[y:y+28,x:x+28] = level
                    score, result = refine(frame, np.zeros_like(self.mask), .7, 1.)
                    self.assertGreaterEqual(score, 1.)
                    self.assertEqual(cv2.boundingRect(result), (x,y,28,28))

    def test_no_extra_alarm_on_uniform_frame(self):
        score, result = refine(self.frame, np.zeros_like(self.mask), .7, 1.)
        self.assertEqual(score, .7)
        self.assertFalse(result.any())

    def test_soft_ellipse_at_edge(self):
        for level in (95, 235):
            with self.subTest(level=level):
                frame = self.frame.copy()
                cv2.ellipse(frame, (16,245), (16,30), 0,0,360,(level,)*3, -1)
                frame = cv2.GaussianBlur(frame, (0,0), 2.5)
                _, mask = refine(frame, self.mask, 2., 1.)
                x,y,w,h = cv2.boundingRect(mask)
                self.assertLessEqual(x, 3)
                self.assertTrue(x+w < 70 and y <= 245 < y+h and h < 110)

    def test_keep_thin_line(self):
        mask = np.zeros_like(self.mask)
        mask[40:42,:] = 1
        score, result = refine(self.frame, mask, 2., 1.)
        self.assertEqual(score, 2.)
        np.testing.assert_array_equal(result, mask)

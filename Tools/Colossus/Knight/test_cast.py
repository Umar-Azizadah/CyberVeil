"""Run with python Tools/Colossus/Knight/test_cast.py after either mesh changes."""
from pathlib import Path
from struct import unpack, iter_unpack
from math import isfinite
import unittest


ROOT = Path(__file__).resolve().parents[3] / "Assets/Colossus/Resources/Knight"


class CastTest(unittest.TestCase):
    def read_mesh(self, filename, rigged):
        with (ROOT / filename).open("rb") as stream:
            count, parts = unpack("<ii", stream.read(8))
            if rigged:
                self.assertEqual((count, parts), (135678, 1))
                pivots = unpack("<36f", stream.read(144))
                self.assertTrue(all(map(isfinite, pivots)))
                scale = unpack("<3f", stream.read(12))
            else:
                self.assertEqual((count, parts), (22701, 3))
                scale = (1, 1, 1)
            stride = 40 if rigged else 32
            data = stream.read(stride * count)
            self.assertEqual(len(data), stride * count)
            rows = list(iter_unpack("<8f8B" if rigged else "<8f", data))
            for row in rows:
                self.assertTrue(all(map(isfinite, row[:8])))
                if rigged:
                    self.assertLess(max(row[8:12]), 12)
                    self.assertEqual(sum(row[12:]), 255)
            for i in (6, 7):
                self.assertGreater(max(row[i] for row in rows) - min(row[i] for row in rows), .5)
            for _ in range(parts):
                size, = unpack("<i", stream.read(4))
                self.assertEqual(size % 3, 0)
                self.assertGreater(size, 0)
                indices = unpack(f"<{size}I", stream.read(4 * size))
                self.assertLess(max(indices), count)
            self.assertEqual(stream.read(1), b"")
            return [(max(row[i] for row in rows) - min(row[i] for row in rows)) * scale[i]
                    for i in range(3)]

    def test_original_body_dimensions(self):
        bounds = self.read_mesh("CyberKnight.bytes", True)
        for measured, expected in zip(bounds, (1.123029, 1.315045, .748052)):
            self.assertAlmostEqual(measured, expected, places=5)

    def test_three_part_axe(self):
        self.read_mesh("ArcaneAxe.bytes", False)


if __name__ == "__main__":
    unittest.main()


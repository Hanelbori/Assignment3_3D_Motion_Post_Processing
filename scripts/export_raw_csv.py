
import os
import sys
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)

from scripts.p1_2_post_processing import export_unity_csv

DIR = os.path.join(ROOT, "data", "processed")

raw = np.load(
    os.path.join(DIR, "Standing_front_kick_raw.npy")
)

export_unity_csv(
    raw,
    os.path.join(DIR, "Standing_front_kick_raw.csv")
)
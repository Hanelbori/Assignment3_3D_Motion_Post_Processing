
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)

from scripts.p1_2_post_processing import load_raw_keypoints
from utils.viser_test import PoseViser

path = os.path.join(
    ROOT, "data", "raw_keypoints", "Standing_front_kick.npz"
)

raw_seq = load_raw_keypoints(path)

print("Motion data shape:", raw_seq.shape)

vis = PoseViser(fps=30)
vis.play_sequence(raw_seq)


import os
import sys
import numpy as np
from scipy.signal import savgol_filter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)

from scripts.p1_2_post_processing import (
    create_height_corrected_target,
    export_unity_csv
)
from utils.viser_test import PoseViser

PROCESSED_DIR = os.path.join(ROOT, "data", "processed")
BASE = "Standing_front_kick"

# 원본 데이터 불러오기
raw = np.load(
    os.path.join(PROCESSED_DIR, f"{BASE}_raw.npy")
)

# 추가 후처리: Savitzky-Golay Smoothing
smoothed = savgol_filter(
    raw,
    window_length=7,
    polyorder=2,
    axis=0
)

# 교수님 제공 높이 보정 적용
improved = create_height_corrected_target(smoothed)

# NPY 저장
output_path = os.path.join(
    PROCESSED_DIR, f"{BASE}_improved.npy"
)
np.save(output_path, improved)

# Unity용 CSV 저장
export_unity_csv(
    improved,
    os.path.join(PROCESSED_DIR, f"{BASE}_improved.csv")
)

print("Advanced post-processing completed!")
print("Motion shape:", improved.shape)
print("Saved:", output_path)

# 시각화
vis = PoseViser(fps=30)
vis.play_sequence(improved)

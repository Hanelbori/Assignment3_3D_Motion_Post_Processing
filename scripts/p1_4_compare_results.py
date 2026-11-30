
import os
import numpy as np
import matplotlib.pyplot as plt

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DIR = os.path.join(ROOT, "data", "processed")
OUT = os.path.join(ROOT, "data", "output")

os.makedirs(OUT, exist_ok=True)

BASE = "Standing_front_kick"

raw = np.load(os.path.join(DIR, f"{BASE}_raw.npy"))
baseline = np.load(os.path.join(DIR, f"{BASE}_target.npy"))
improved = np.load(os.path.join(DIR, f"{BASE}_improved.npy"))

# 1. Height Correction 비교
plt.figure(figsize=(12, 5))

for motion, label in [
    (raw, "Raw"),
    (baseline, "Height Correction"),
    (improved, "Smoothing + Height Correction")
]:
    foot_y = np.minimum(
        motion[:, 31, 1],
        motion[:, 32, 1]
    )
    plt.plot(foot_y, label=label)

plt.axhline(0, color="black", linestyle="--")
plt.xlabel("Frame")
plt.ylabel("Foot Height (m)")
plt.title("Ground Height Comparison")
plt.legend()
plt.grid(alpha=0.3)
plt.tight_layout()
plt.savefig(os.path.join(OUT, "height_comparison.png"), dpi=300)
plt.close()

# 2. Smoothing 비교 (골반 기준 상대 좌표)
def relative_pose(motion):
    pelvis = (motion[:, 23] + motion[:, 24]) / 2
    return motion - pelvis[:, None, :]

b = relative_pose(baseline)
i = relative_pose(improved)

plt.figure(figsize=(12, 5))
plt.plot(b[:, 31, 1], label="Baseline", alpha=0.8)
plt.plot(i[:, 31, 1], label="Improved", alpha=0.8)
plt.xlabel("Frame")
plt.ylabel("Relative Foot Height (m)")
plt.title("Left Foot Motion Comparison")
plt.legend()
plt.grid(alpha=0.3)
plt.tight_layout()
plt.savefig(os.path.join(OUT, "smoothing_comparison.png"), dpi=300)
plt.close()

# 3. 프레임 간 2차 차분 비교
def motion_roughness(motion):
    motion = relative_pose(motion)
    acceleration = np.diff(motion, n=2, axis=0)
    return np.sqrt(np.mean(acceleration ** 2))

before = motion_roughness(baseline)
after = motion_roughness(improved)

reduction = (1 - after / before) * 100 if before > 0 else 0

print("\n===== Results =====")
print(f"Baseline roughness: {before:.6f}")
print(f"Improved roughness: {after:.6f}")
print(f"Roughness reduction: {reduction:.2f}%")

plt.figure(figsize=(7, 5))
bars = plt.bar(
    ["Baseline", "Improved"],
    [before, after],
    color=["steelblue", "seagreen"]
)
plt.bar_label(bars, fmt="%.6f")
plt.ylabel("Motion Roughness")
plt.title("Motion Roughness Comparison")
plt.tight_layout()
plt.savefig(os.path.join(OUT, "roughness_comparison.png"), dpi=300)
plt.close()

print(f"\nGraphs saved to: {OUT}")


# Height Correction Comparison
plt.figure(figsize=(12, 5))

for motion, label, color in [
    (raw, "Raw", "tomato"),
    (baseline, "Height Correction", "steelblue"),
    (improved, "Improved", "seagreen")
]:
    foot_y = np.minimum(
        motion[:, 31, 1],
        motion[:, 32, 1]
    )

    plt.plot(foot_y, label=label, color=color)

plt.axhline(0, color="black", linestyle="--", label="Ground")
plt.xlabel("Frame")
plt.ylabel("Foot Height (m)")
plt.title("Ground Height Comparison")
plt.legend()
plt.grid(alpha=0.3)
plt.tight_layout()

plt.savefig(
    os.path.join(OUT, "height_comparison.png"),
    dpi=300
)
plt.close()

print("Height comparison graph saved!")

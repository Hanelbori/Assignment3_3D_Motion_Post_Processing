# Assignment 3 — 3D Motion Data Post-Processing

인공지능과 머신러닝 과제 3 | 발차기(Standing Front Kick) 3D 모션 데이터 후처리 및 비교 시각화

## 1. 프로젝트 개요

MediaPipe BlazePose를 이용하여 발차기 영상에서 3D 랜드마크를 추출하고, 기본 높이 보정(Height Correction)과 추가 Savitzky–Golay Smoothing을 적용하였다. 후처리 결과를 그래프와 Motion Roughness 지표로 비교하고 Unity에서 세 가지 모션을 동일 프레임으로 재생하는 시각화 기능을 구현하였다.

- 영상: [Standing front kick — Be Fit With Jess](https://www.youtube.com/watch?v=LsVhpaX6GjM)
- 인식 프레임: 455개
- 프레임당 랜드마크: 33개
- 좌표 배열: `(455, 33, 3)`
- 총 랜드마크 위치: 15,015개

## 2. 후처리 방법

- **Raw**: MediaPipe에서 추출한 좌표(추출 시 Y축 부호 반전, 기본 평활화 옵션 활성화).
- **Baseline**: 매 프레임 랜드마크 31, 32의 낮은 Y좌표를 기준으로 높이를 이동하고 음수 Y좌표를 0으로 제한한다.
- **Improved**: 원본 좌표에 Savitzky–Golay Filter(window length=7, polyorder=2, axis=0)를 적용한 뒤 높이 보정을 수행한다.

## 3. 프로젝트 구조

```text
scripts/
  p1_create_raw_keypoints.py       # 3D 랜드마크 추출
  visualize_raw.py                # 원본 시각화
  p1_2_post_processing.py         # 높이 보정
  p1_3_advanced_post_processing.py # 추가 평활화
  p1_4_compare_results.py          # 비교 그래프 및 정량 평가
  export_raw_csv.py               # 원본 Unity CSV 변환
utils/
  viser_test.py                   # Viser 시각화 도구
data/
  raw_keypoints/                  # 원본 NPZ
  processed/                      # NPY 및 CSV
  output/                         # 결과 그래프
unity/
  MotionComparison.cs             # Unity 비교 시각화
environment.yml
```

## 4. 실행 방법

저장소 최상위 폴더에서 실행한다. Python 환경은 `environment.yml`을 참고한다. 기존 수업 환경(aiml)을 사용할 수 있으며 SciPy, Matplotlib, Viser 등 각 스크립트에 필요한 패키지가 설치되어 있어야 한다.

원본 NPZ가 포함되어 있으면 영상 다운로드 및 추출 단계를 생략할 수 있다. 원본 영상 MP4는 저장소에 포함하지 않는다.

```powershell
# 원본 데이터 재추출이 필요한 경우에만 실행
python scripts/p1_create_raw_keypoints.py

# 원본 시각화 (종료: Ctrl+C)
python scripts/visualize_raw.py

# 기본 후처리 (시각화 종료: Ctrl+C)
python scripts/p1_2_post_processing.py

# 추가 후처리 (시각화 종료: Ctrl+C)
python scripts/p1_3_advanced_post_processing.py

# 비교 그래프 및 정량 평가
python scripts/p1_4_compare_results.py

# Unity용 원본 CSV 생성
python scripts/export_raw_csv.py
```

Viser 시각화는 터미널에 표시되는 실제 접속 주소를 이용한다(실험 환경에서는 `http://localhost:8080`).

## 5. 실험 결과

| Method | Motion Roughness |
|---|---:|
| Baseline (Height Correction) | 0.015799 |
| Improved (SG + Height Correction) | 0.006332 |
| 감소율 | **59.92%** |

Motion Roughness는 골반 중심 상대 좌표의 시간축 2차 차분 RMS를 이용한 지표이다. 추가 평활화 후 급격한 좌표 변동이 감소하였고, 왼발 끝 상대 높이의 5회 반복 피크와 동작 시점은 대체로 유지되었다.

### 지면 기준 높이 비교

![Ground Height Comparison](data/output/height_comparison.png)

### 왼발 끝 상대 높이 비교

![Left Foot Motion Comparison](data/output/smoothing_comparison.png)

### Motion Roughness 비교

![Motion Roughness Comparison](data/output/roughness_comparison.png)

## 6. Unity 비교 시각화 (Bonus)

`unity/MotionComparison.cs`는 수업에서 제공된 Unity 프로젝트의 기존 Actor 및 BlazePose 리타게팅 코드에 의존한다. 단독 Unity 프로젝트가 아니므로 제공된 프로젝트에서 사용해야 한다.

1. 기존 Scene을 복사한 후 스크립트를 `Assets/Scripts`에 추가한다.
2. `Standing_front_kick_raw.csv`, `Standing_front_kick_target.csv`, `Standing_front_kick_improved.csv`를 Unity Assets 폴더에 복사한다.
3. 빈 GameObject에 MotionComparison 컴포넌트를 추가하고 캐릭터 Actor, CSV 3개, 카메라를 연결한다.
4. 기존 모션 구동 오브젝트를 복사한 Scene에서 비활성화하고 Play를 실행한다.

세 캐릭터를 동일 프레임으로 재생하며 재생·일시정지·재시작, 0.25x/0.5x/1x 속도 제어, 프레임 탐색, Y=0 기준선 표시를 지원한다. 기존 CSV 로더의 추가 이동 평균은 사용하지 않는다.

## 7. 한계 및 결론

높이 보정은 실제 지면을 측정하는 것이 아니라 낮은 발끝을 기준으로 좌표를 정렬한다. 따라서 양발이 동시에 공중에 뜨는 동작의 실제 높이를 복원할 수 없다. 본 실험은 단일 영상에 대한 결과이며 정답 3D 좌표가 없으므로 절대적인 자세 추정 정확도 향상을 입증하지는 않는다. Unity 캐릭터의 정확한 발 접지 및 스켈레톤 표시 아티팩트는 추가 검증이 필요하다.

수업에서 제공한 기본 코드와 Unity 리타게팅 기능을 기반으로 추가 후처리, 정량 비교, 비교 시각화를 구현하였다.

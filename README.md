# 등롱 아래, 밤의 정자

컴퓨터그래픽스 기말 프로젝트 · Unity 6 (URP)

달 밝은 밤, 등롱이 흔들리는 한옥 정자와 그 앞마당을 거니는 장면입니다.
정자 안에서는 화로 위로 불티가 맴돌고 병풍 앞 등롱이 천천히 흔들립니다. 마당에는 바람에 눕는 풀밭과 디딤돌 길이 있고, 물안개가 낀 연못, 우물, 장독대 옆 벚나무가 놓여 있습니다.
조용한 밤의 정취를 하나의 장면으로 담는 것이 목표였습니다. 그래서 장면의 대부분을 코드로 만든 메시와 직접 작성한 조명 셰이더로 구성했습니다.

## 실행

- 장면: `Assets/Final/Final_Landscape.unity`
- **WASD / 마우스**: 걸으며 둘러보기 (Shift 달리기)
- **C**: 카메라 투어 시작 / 걷기로 돌아오기
- **V**: 이름표 확인 경로 (약 40초, 구역마다 그 구역의 이름표만 보여 줌)
- **L**: 채점 대상 이름표 켜기 / 끄기

## 장면 구성과 구현 기법

| 구분 | 장면의 대상 | 구현 |
|---|---|---|
| ① 반복문 메시 | 등롱 | 옆선 프로파일을 원 둘레로 돌린 회전체 (`Mid_LanternMesh`) |
| ④ 변환 | 등롱 흔들림 | `Matrix4x4`로 T(h)·Rz·Rx·T(−h)·Ry를 곱해 고리 기준으로 흔들고 자전 (`Mid_LanternSwing`) |
| ② 래스터화 | 병풍 일월오봉도 | 소프트웨어 래스터라이저: barycentric 판정, 정점 색 보간 (`Mid_ScreenPainting`) |
| ③ OpenGL | 북두칠성·별똥별 | `GL.LINES`, `GL.QUADS`로 별과 선, `GL.TRIANGLES`로 꼬리가 흐려지는 별똥별 (`Mid_Constellation`, `Final_ShootingStars`) |
| ④ Hierarchy | 화로 위 불티 | 회전하는 부모 → 떠다니며 자전하는 불티 → 불티 둘레를 도는 불씨 (`Mid_SparkOrbit`) |
| 코드 메시 | 석등 | 면마다 정점 분할, UV, Base·Normal·Occlusion 맵, Inspector의 `sides`·`pillarSegments`로 형태 조절 (`Final_StoneLanternMesh`) |
| ProBuilder | 평상 | 다리·난간·기둥을 Extrude하고 정점을 다듬은 단일 메시 |
| ⑤ 조명 1 | 석등 셰이더 | 달빛 Half Lambert + 등불 점광원 Blinn-Phong (`Final_StoneLit`) |
| ⑤ 조명 2 | 연못 물 | 시간에 따라 움직이는 물결 노멀 + 프레넬 반사 + 달빛 반짝임 (`Final_PondWater`) |
| ⑤ 조명 3 | 연잎·연꽃 | 받은 빛의 양으로 단계 수를 계산하는 투톤 툰 + 림 (`Final_TwoToneToon`) |
| ⑥ 곡면 메시 | 우물 지붕 | 4×4 제어점 베지어 패치(De Casteljau) 두 장으로 만든 맞배지붕 (`Final_BezierRoofMesh`) |
| ⑥ 카메라 경로 | Spline 투어 | 입구 → 정자 안 → 연못 → 우물 → 장독대를 걷는 속도로 따라가며 볼거리에서 멈춰 둘러봄 (`Final_SplineTour`) |
| 심화: 데칼 | 우물가·연못가 물 자국 | 직접 만든 물 자국 텍스처를 URP Decal로 투영 |
| 심화: 포스트프로세싱 | `Final_Profile` | 달밤 색감에 맞춘 Color Adjustments, White Balance, Split Toning, Vignette, Film Grain |
| 심화: 반사 | 연못 Reflection Probe | 실시간 프로브, Box Projection, 물 셰이더가 프로브를 샘플링 |
| 심화: VFX | 연못 물안개, 벚꽃잎 | VFX Graph: 속도·회전·중력·드래그·난류 블록으로 구성 |

그 밖에 바람에 흔들리는 풀(코드 메시 + 버텍스 셰이더), 벚나무, 다기, 바둑판, 방석, 조각보 카펫, 난초 화분, 두레박도 코드로 만들었습니다.

## 폴더

- `Assets/Final`: 기말 장면, 스크립트, 셰이더, 재질, VFX, 직접 만든 텍스처
- `Assets/Mid`: 중간 장면에서 이어 쓰는 메시와 스크립트
- `Assets/ThirdParty`: 외부 에셋 (출처는 `Assets/ThirdParty/출처.txt`)

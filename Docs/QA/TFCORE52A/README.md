# CORE-52A Map01 화면·카메라 검수

게임 소스 기준은 QA51G의 `8cbd18f837aae77485329a019706b0fdacfa204f`다. Unity Play Mode의 `RenderMap01CameraAndHudToTextures`가 1/1 통과했다. 숨김 BelowNormal 배치에서 Direct3D11과 Radeon RX 570 Series로 실제 Map01 카메라·HUD를 RenderTexture에 렌더했다. 기존 블록아웃과 모델을 사용했다. 캠프파이어 패드와 인접 보행 지점을 사용한 합성 비전투 장면이며 기준 시점도 대원 쪽으로 이동시킨 뒤 측정했다.

| 원본 PNG | 해상도 | 편성 / 선택 | 직교 크기 | 실제 피치 | 카메라–초점 거리 | 대원 본체 높이 |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| [01 기본 RTS](01-solo-rts-fhd.png) | 1920×1080 | 1 / 1 | 65 | 60° | 469.78 | 8 px |
| [02 최대 근접·저각](02-solo-close-fhd.png) | 1920×1080 | 1 / 1 | 12 | 8° | 16.26 | 77 px |
| [03 최대 근접·저각](03-solo-close-qhd.png) | 2560×1440 | 1 / 1 | 12 | 8° | 16.26 | 103 px |
| [04 8인 그룹·조명기구](04-eight-group-support-qhd.png) | 2560×1440 | 8 / 8 | 65 | 60° | 469.78 | 12 px |
| [05 성장 SP 탭](05-eight-sp-fhd.png) | 1920×1080 | 8 / 1 | 65 | 60° | 469.78 | — |
| [06 일시정지 메뉴](06-eight-pause-qhd.png) | 2560×1440 | 8 / 1 | 65 | 60° | 469.78 | — |

거리는 월드 단위다. 선택한 대원 한 명의 메시를 숨겨 한 번 더 렌더한 뒤 원본과 비교해 달라진 픽셀의 세로 범위를 읽었다. 선택 링은 픽셀 높이에서 제외했다. 성장·일시정지 컷은 HUD 검수용으로 메시 차분을 생략했다. 충돌 캡슐의 예상 픽셀 높이와 실제 차분 결과는 [camera.tsv](camera.tsv)에 함께 있다.

- 기본 RTS 시점에서 대원의 위치는 선택 표시로 찾을 수 있으나 본체의 형태를 구분하기는 어렵다. 근접 8°에서는 본체가 구분된다. 이 저각도는 갈무리한 지점에서만 검증했다.
- 미니맵은 우하단 216×216 px(FHD), 288×288 px(QHD)였다. 성장 SP 패널은 624×285.6 px(FHD), 일시정지 메뉴 카드는 1665.7×1224.7 px(QHD)였다. 측정한 패널은 모두 화면 안에 있었다. 대원 목록의 텍스트 두 요소가 각 01–04 컷에서 권장 높이를 초과했다. [layout.tsv](layout.tsv)에 축척과 좌표가 있다. 좌표 원점은 왼쪽 아래다.
- 04 컷에서 조명기구 상세(480×262.4 px)가 왼쪽 구조선 안내 일부를 가린다. 자동 겹침 검사에 구조선 안내 패널이 포함되지 않아 [원본 이미지](04-eight-group-support-qhd.png)에서 확인했다. 화면 동작은 이번 검수에서 변경하지 않았다.

재현 시 Unity를 숨김 창으로 시작하고 우선순위를 BelowNormal로 설정한다. 별도의 새 출력 폴더를 지정한다.

```text
-batchmode -force-d3d11 -noaudio -tfFarmSeed 123 -job-worker-count 2
-projectPath <Game 절대 경로> -runTests -testPlatform PlayMode
-testFilter RenderMap01CameraAndHudToTextures
-tfCameraCaptureOutput <새 절대 경로> -testResults <결과 XML 경로>
```

성장과 일시정지는 테스트가 기존 HUD 진입 경로를 호출해 열었다. 물리 키·마우스, 사용자 화면, 실제 FPS·GPU 성능, 전투 포함 실시간 50분과 최종 그래픽은 이번 검수에서 측정하지 않았다. TFQA43F·44G·45H·46F·48D·49G·50F·51G의 기존 SHA256 목록과 등재 파일 1,412개를 다시 확인했다.

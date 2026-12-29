# CORE-52C 구조선·기상 HUD 겹침 검수

일반 설치물 상세를 왼쪽 중앙에서 오른쪽 미니맵 제목 위로 옮겼다. 제목 위에 Canvas 단위 8의 여백을 뒀으며, 구조선·기상 안내와 패널 글자 크기는 그대로다. 아군 물자 목록은 중앙에서 열리고 물자를 선택하면 닫힌다.

| 8인 기본 화면 | 구조선 안내와 설치물 상세 | 기상 라디오와 설치물 상세 | 미니맵 제목 위 여백 |
| --- | --- | --- | ---: |
| FHD | 360.0×105.6 → 0 px² | 360.0×58.8 → 0 px² | 9.6 px |
| QHD | 480.0×140.8 → 0 px² | 480.0×78.4 → 0 px² | 12.8 px |
| HD | 수정 후 0 px² | 수정 후 0 px² | 6.4 px |

수정 전 열의 두 수는 겹친 너비×높이(px)다. 숨김 BelowNormal D3D11에서 8인 합성 편성과 기존 조명기구를 사용했다. [FHD 전](before-8-1920-default.png) · [FHD 후](after-8-1920-default.png) · [QHD 전](before-8-2560-default.png) · [QHD 후](after-8-2560-default.png).

수정 후 1·8인, HD/FHD/QHD, 기본·선택 강조 프리셋 조합 12컷과 아군 물자 목록 2컷을 실제 렌더했다. 주요 패널 경계는 화면 안에 있었고 설치물 상태 텍스트의 권장 높이 초과는 없었다. 기존 대원 목록과 물자 목록의 일부 텍스트 높이 경고는 남아 있다. [8인 HD 선택 강조](after-8-1280-emphasis.png) · [1인 QHD 선택 강조](after-1-2560-emphasis.png) · [8인 아군 물자](after-8-1920-supplies.png) · [수정 전 경계](before-layout.tsv) · [수정 후 경계](after-layout.tsv).

실제 UI 레이캐스트로 상세와 물자 목록 위에서 월드의 보급 미리보기가 차단되고, 패널 밖에서는 허용되며, 물자 목록 선택이 기존 설치물을 선택하고 목록을 닫는 것을 확인했다. 정상 Map01의 가시성·조작 회귀에는 구조선·기상 저장복원, 미니맵, 저시력 설정, O·Esc·F10, 카메라 기본 줌과 보관함·회수가 포함됐다.

Play Mode 11건 중 10건 통과, Edit Mode 20/20 통과. 수정 전 캡처 검증 1/1 통과. 기존 `Map01Floors`의 `RadioAndMinimapUseSeparateLeadTimesAndRetainTheForecastOnRestore` 1건은 172행에서 지역 기상 경고를 찾지 못했고, 기존 `40c59a0`의 HUD 소스로 같은 실패를 재현했다. 정상 Map01의 1·8인 지역 기상 저장복원 테스트는 모두 통과했다.

재현은 [CORE-52A 숨김 D3D11 실행 옵션](../TFCORE52A/README.md)과 동일하다. 테스트를 `RenderInstallationHudClearance`로 바꾸고 출력 인자를 `-tfInstallationHudCapture <새 절대 경로>`로 지정한다. 수정 전 소스에서만 `-tfInstallationHudBaseline`을 추가한다. 사용자 창·경기 세이브와 물리 입력을 사용하지 않았다. 실제 FPS·GPU 성능은 미측정이다. TFQA43F부터 TFQA51G까지 기존 검수판 8개와 등재 파일 1,412개의 SHA256이 일치했다.

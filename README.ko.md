[![English](docs/images/language-en-idle.svg)](README.md) [![한국어](docs/images/language-ko-active.svg)](README.ko.md) [![日本語](docs/images/language-ja-idle.svg)](README.ja.md) [![简体中文](docs/images/language-zh-CN-idle.svg)](README.zh-CN.md)

# <img src="src/TapCue.png" width="42" alt=""> TapCue

TapCue는 화면에 원하는 글자나 그림이 나타나면 지정한 곳을 클릭해 주는 Windows용 작업 자동화 프로그램입니다. 보고서 내보내기가 끝날 때마다 ‘결과 보기’를 누르는 일처럼 반복되는 작업에 써 보세요.

## 설치와 첫 실행

**[TapCue.exe 다운로드](https://github.com/GYJeong-AI/TapCue/releases/latest/download/TapCue.exe)** → 받은 파일을 더블클릭하면 바로 시작합니다. Windows 64비트용으로 별도 설치가 필요 없습니다.

처음에는 **연습 창 → 자동 실행 → 확인**을 누르세요. 연습 창을 맨 앞으로 가져오고 마우스를 그대로 두면 START와 FINISH를 한 번씩 누른 뒤 멈춥니다.

## 내 작업 만들기

1. 기본 대상은 **전체 화면**입니다. 특정 창만 보려면 상단 목록에서 창을 고르세요. 테두리로 범위를 확인하고 **캡처**를 누릅니다.
2. **찾을 곳**으로 화면에 나타날 문구나 아이콘을, **누를 곳**으로 클릭할 버튼 안쪽을 그립니다.
3. 확인 주기와 클릭 횟수를 정한 뒤 **미리보기**로 위치를 확인하세요. 다음 화면에서도 이어서 누르려면 **다음 장면 추가**로 연결하세요.

![클릭할 영역을 지정하는 화면](images/editor-ko.png)

**Ctrl + Alt + F8**로 중지하고 **Ctrl + Alt + F10**으로 잠시 멈추거나 다시 시작할 수 있습니다.

전체 화면으로 실행할 때는 카운트다운이 끝나기 전에 작업할 창으로 전환하세요. 그 창 안에서만 클릭하고, 다른 창으로 옮기면 멈춥니다. 상단의 조준점 버튼으로 캡처 범위를 다시 볼 수 있습니다.

앱은 Windows 표시 언어를 따릅니다. 오른쪽 위에서 언어를 바꾸거나 **시스템 설정**으로 되돌릴 수 있습니다.

글자는 모양을 비교합니다. 글꼴이나 배치가 크게 달라지면 대체 사진을 등록하세요. 프로필을 공유할 때는 안에 담긴 이미지도 확인하세요.

이 버전은 코드 서명이 없어 Windows에서 경고가 뜰 수 있습니다. [배포 페이지](https://github.com/GYJeong-AI/TapCue/releases/latest)에서 파일의 SHA-256 값을 확인할 수 있습니다. 자동화가 허용된 작업에만 사용하세요.

![앱 정보와 라이선스](images/about-ko.png)

[빌드와 테스트](BUILD.md) · [업데이트](https://github.com/GYJeong-AI/TapCue/releases) · [버그 신고 및 기능 제안](https://github.com/GYJeong-AI/TapCue/issues) · [개발자 홈페이지](https://gyjeong-ai.github.io/)

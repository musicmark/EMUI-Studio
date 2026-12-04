# EMUI Studio

[EMUI](https://github.com/musicmark/EMUI) `.emui` 레이아웃과 `emui.conf`를 편집하는 데스크톱 도구 (Svelte + Tauri).
`.emui` 해석·검증은 EMUI의 C# `EMUI.Format`을 그대로 쓰는 사이드카 `emui-cli`가 담당합니다.

## 구성

| 경로 | 내용 |
|---|---|
| `src/` | Svelte 프런트엔드 (캔버스 미리보기, 인스펙터, i18n·설정 편집기, 진단) |
| `src-tauri/` | Tauri 앱 (파일 입출력, `emui-cli` 실행, NSIS 설치 프로그램) |
| `cli/emui-cli/` | `emui-cli`: `schema`, `lint`, `resolve-config`, `format`, `snippet`, `compat` (JSON 입출력) |
| `external/EMUI/` | EMUI 저장소 (git submodule, `EMUI.Format`과 예제 사용) |

## 빌드

```powershell
git clone --recurse-submodules https://github.com/musicmark/EMUI-Studio
cd EMUI-Studio
pnpm install
pnpm sidecar        # emui-cli를 단일 파일로 게시해 src-tauri/binaries에 복사
pnpm tauri:dev      # 개발 실행
pnpm tauri:build    # NSIS 설치 프로그램
```

- 필요: .NET SDK 9, Node.js + pnpm, Rust (Tauri 2).
- 이미 받은 저장소라면 `git submodule update --init`으로 EMUI를 받습니다. EMUI를 갱신하려면 `external/EMUI`에서 원하는 커밋으로 옮긴 뒤 커밋합니다.

## 라이선스

[MIT](LICENSE).

서브모듈 `external/EMUI`(EMUI 저장소)는 그 저장소의 라이선스(LGPL-3.0-or-later)를 따릅니다.

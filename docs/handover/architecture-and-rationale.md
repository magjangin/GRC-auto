# 설계 의도와 우회 사유 (Rationale)

코드 주석과 기존 문서에서 작성자가 남긴 의도·주의 문장을 그대로 옮겼다(파일:줄).

- `GRC 커스텀 리드미\BGM_BGA_관리_시스템.md:193` — 핵심 메서드**: 실제 프리뷰 BGM이 변경되는 시점
- `GRC 커스텀 리드미\BGM_BGA_관리_시스템.md:254` — 핵심 메서드**: 커스텀 차트 감지 및 아트워크/BGM 로드에 사용
- `GRC 커스텀 리드미\BGM_BGA_관리_시스템.md:332` — [게임 클래스 구조](게임_클래스_구조.md): 핵심 클래스 및 데이터 구조 상세 설명
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:50` — NoteDirection 열거형
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:125` — 게임 노트 변환 (BmsNoteConverter)
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:135` — 각 노트를 `NoteCreateData`로 변환
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:140` — `HoldNoteProcessor.ProcessHoldEndNotes()` 호출
- `GRC 커스텀 리드미\BMS_파싱_및_변환_로직_가이드.md:144` — `FairyNoteProcessor.ProcessFairyEndNotes()` 호출
- `GRC auto\AutoPlay\AutoPlayHook.cs:141` — 혹시 시그니처가 다른 경우를 대비한 fallback:
- `GRC auto\AutoPlay\AutoPlayMod.cs:130` — 폴백(옵션): ActiveScene을 직접 읽어서 동기화
- `GRC auto\AutoPlay\AutoPlayMod.cs:152` — 폴백(옵션): ActiveScene을 직접 읽어서 씬 변경을 감지/기록
- `GRC auto\AutoPlay\AutoPlayMod.cs:171` — Fallback: Harmony 후킹이 안 돼도 락이 켜져 있으면 주기적으로 AutoPlay를 강제 유지
- `GRC auto\AutoPlay\AutoPlayRuntime.cs:135` — hookEnabled와 무관하게 "사용자가 락을 켰는지"만 확인 (fallback 강제 유지용)

[한국어](../GRC%20판정%20조작모드/ANALYSIS.md) · [English](../GRC%20판정%20조작모드-en/ANALYSIS.md) · [日本語](../GRC%20판정%20조작모드-ja/ANALYSIS.md) · [简体中文](../GRC%20판정%20조작모드-zh-CN/ANALYSIS.md)

# GRC judge 분석 문서

이 문서는 `GRC judge` 모드의 내부 동작을 **코드 기준으로 상세 분석**한 문서입니다.

## 1) 모드 개요

- **플랫폼/로더**: MelonLoader
- **패치 프레임워크**: Harmony
- **대상 게임**: `INTI CREATES / GUNVOLT RECORDS Cychronicle`
- **핵심 목표**
  - 게임의 “판정 처리” 경로를 후킹해 판정 정보를 관찰(통계 수집)
  - 필요 시 판정 결과를 강제로 특정 값(기본: `Perfect`)으로 치환

## 2) 엔트리 포인트 및 초기화 흐름

### 2.1 MelonLoader 엔트리

- 어셈블리 속성:
  - `Properties/AssemblyInfo.cs`에 `MelonInfo`, `MelonGame`이 선언되어 로더가 게임/모드 매칭을 수행합니다.

### 2.2 초기화: `GRCJudgeMod.OnInitializeMelon()`

초기화에서 수행하는 것:

- MelonPreferences 설정 생성
  - 카테고리: `GRCJudge`
  - 엔트리: `debugmod` (bool)
- Harmony 인스턴스 생성: `"GRC.judge"`
- **게임 어셈블리(`Assembly-CSharp`) 로딩 대기 코루틴** 시작
- **판정 조작 자동 활성화**
  - `ForceAllPerfect()` 호출 → 내부적으로 `JudgeHooks.SetJudgeManipulation(true, JudgeGrade.Perfect)`

중요 포인트:

- 이 모드는 “관찰”만 하는 것이 아니라, 초기화 시점에 **기본적으로 치환(Perfect 강제)** 기능이 켜집니다.

## 3) 후킹(패치) 지점

### 3.1 대상 어셈블리

- `AppDomain.CurrentDomain.GetAssemblies()`에서 이름이 `Assembly-CSharp`인 어셈블리를 찾아 사용합니다.

### 3.2 대상 타입/메서드

- 타입: `IntiCreates.cNotecWorkBase`
- 메서드: `onJudgeMent` (instance, public/non-public 모두 탐색)

패치 방식:

- Prefix: `JudgeHooks.OnJudgeMentPrefix`
- Postfix: `JudgeHooks.OnJudgeMentPostfix`

설계 의도:

- `onJudgeMent`는 노트 판정 처리의 중심에 있을 가능성이 높고,
- 파라미터로 `OnJudgeParam`(또는 유사 구조체/클래스)이 전달될 것으로 가정하고 이를 조작/관찰합니다.

## 4) 판정 조작(Perfect 강제) 메커니즘

### 4.1 조작 스위치

- `JudgeHooks` 내부 정적 상태:
  - `enableJudgeManipulation` (bool)
  - `forcedJudgeGrade` (`JudgeGrade?`)

설정 API:

- `JudgeHooks.SetJudgeManipulation(bool enable, JudgeGrade? forcedGrade = null)`

### 4.2 조작 대상 제외: `num` 판정 스킵

판정 조작은 모든 판정에 적용되지 않습니다.

- `IsNumJudgment(onJudgeParam, onJudgeParamType)`가 `true`면 조작/모니터링을 건너뜁니다.
- 구현은 `OnJudgeParam` 객체에서 다음 후보 필드/프로퍼티를 탐색해 문자열에 `NUM`이 포함되는지 검사합니다:
  - `noteType`, `noteTypeId`, `type` 계열(대소문자/언더스코어 변형 포함)

의미(추정):

- “숫자 노트/숫자 판정”처럼 일반 판정과 다른 체계로 처리되는 케이스가 있어 예외 처리한 것으로 보입니다.

### 4.3 Prefix 조작: `OnJudgeMentPrefix`

전략:

1. `__args`에서 `OnJudgeParam`로 보이는 인자를 찾습니다.
   - 조건: `Name == "OnJudgeParam"`, `FullName`에 `"OnJudgeParam"` 포함, 또는 `Name`에 `"Judge"`와 `"Param"`이 포함
2. `num` 판정이면 즉시 리턴
3. `OnJudgeParam` 내부의 “판정 타입/결과”로 보이는 필드/프로퍼티를 폭넓게 탐색하여 강제 판정 값을 주입합니다.

탐색 후보(필드/프로퍼티 이름):

- `judgeType`, `type`, `result`, `judge`, `grade`, `judgeGrade`, `judgeResult` 등 다양한 변형

주입 방식:

- 대상이 **Enum**이면:
  - 강제 등급 문자열(예: `PERFECT`)과의 일치/부분일치로 enum 값을 찾아 세팅
  - `JUDGE_PERFECT`, `TYPE_PERFECT`, `E_PERFECT` 등 가능한 패턴까지 포함해 매칭 폭을 넓힘
- 대상이 **int**이면:
  - 내부 매핑을 통해 주입  
    - `Perfect=0`, `Great=1`, `Good=2`, `Miss=3`

의미:

- 게임 내부 판정 enum/정수 표현이 프로젝트의 `JudgeGrade`와 정확히 동일하지 않을 수 있어,
  - “이름 기반 매칭” + “부분일치” + “정수 매핑”의 3중 방어로 강제 판정을 시도합니다.

### 4.4 Postfix 조작: `OnJudgeMentPostfix`

Postfix에서도 두 가지를 합니다:

- **(A) 재조작**: Prefix에서 실패했을 경우를 대비해, 다시 한 번 `OnJudgeParam`의 모든 enum 필드를 훑으며 `PERFECT`(또는 강제값)과 유사한 enum을 찾아 세팅
- **(B) 모니터링**: `OnJudgeParam.judgeType`에서 판정 등급을 추출해 통계에 누적

## 5) 판정 모니터링(통계 누적) 구조

### 5.1 데이터 모델

- `JudgeGrade` (`Perfect/Great/Good/Miss`)
- `JudgeResult`
  - `Grade`
  - `TimeDifference` (샘플 단위 차이, 절대값)
  - `IsEarly` (일찍 눌렀는지)
- `JudgeStatistics`
  - `Dictionary<JudgeGrade, int> counts`
  - `AddJudge`, `GetCount`, `GetTotalCount`
  - `GetAccuracy()` = (Perfect + Great) / Total * 100

### 5.2 누적 흐름

- `GRCJudgeMod`가 정적 `JudgeStatistics`를 보유
  - `GRCJudgeMod.GetStatistics()`로 접근
- `JudgeHooks.OnJudgeMentPostfix`에서 판정을 파싱하면:
  - `new JudgeResult(...)`
  - `GRCJudgeMod.GetStatistics().AddJudge(result)`

현재 코드에서 시간/early 정보:

- `OnJudgeMentPostfix`는 `OnJudgeParam` 내부의 필드명을 훑어
  - `time/diff/delta` 키워드가 있으면 `timeDifference` 후보로 사용
  - `early/before` 키워드가 있으면 `isEarly` 후보로 사용
- 단, 필드명/타입이 게임 빌드마다 달라질 수 있어 “best-effort” 추출입니다.

## 6) 오토플레이(Reflection) 제어

### 6.1 인스턴스 탐색

- 씬 초기화 시점(`OnSceneWasInitialized`)에
  - 씬 이름에 `FairyMode`, `PlayMovie`, `Play`가 포함되면
  - `IntiCreates.cFairyModeNotesManager` 타입을 얻고
  - `UnityEngine.Object.FindObjectOfType<T>()`를 리플렉션으로 호출해 인스턴스를 찾습니다.

### 6.2 제어/조회

- 활성/비활성:
  - `setIsAutoPlay(bool)` 메서드를 리플렉션으로 찾아 호출
- 상태 조회:
  - `mIsCurrentAutoPlay` 필드를 리플렉션으로 조회

현상태 한계:

- API는 있지만, 현재 프로젝트에는 이를 호출하는 **핫키/커맨드/UI가 구현되어 있지 않음**

## 7) 로깅/디버그 모드 관찰 포인트

- `debugmod` 설정이 존재하지만,
  - `JudgeHooks.OnJudgeMentPostfix`는 일부 로그를 `DebugMod`로 제어합니다.
- 반면 `JudgeHooks.JudgePostfix`는 항상 `MelonLogger.Msg(...)`로 판정 로그를 찍습니다.

해석:

- 과거에 범용 후킹(`JudgePrefix/JudgePostfix`)을 쓰다가 `onJudgeMent` 전용(`OnJudgeMentPrefix/OnJudgeMentPostfix`)으로 옮기는 과정에서 로그 정책이 일관되지 않게 남은 흔적일 가능성이 있습니다.
- 실제로 현재 `GRCJudgeMod`는 `JudgePrefix/JudgePostfix`를 패치에 사용하지 않고 `OnJudgeMentPrefix/OnJudgeMentPostfix`만 패치합니다.

## 8) 깨질 수 있는 지점(리스크)

- **타입/메서드명 변경**: `IntiCreates.cNotecWorkBase.onJudgeMent`가 이름 변경/시그니처 변경되면 후킹 실패
- **OnJudgeParam 구조 변경**:
  - `judgeType` 필드가 없어지거나 다른 이름이면 추출 실패
  - enum 값 이름이 `PERFECT`와 전혀 다르면 이름 매칭 실패
- **정수 매핑 불일치**:
  - `Perfect=0` 등 매핑이 게임과 다르면 잘못된 치환 가능
- **성능/로그 과다**:
  - 판정은 매우 자주 발생하므로 로그가 과도하면 프레임 드랍/로그 파일 비대화 가능

## 9) 개선 제안(향후 작업 아이디어)

- **토글 기능 제공**
  - Perfect 강제 on/off, 강제 등급 선택(Perfect/Great/Good/Miss), 오토플레이 토글을 핫키나 콘솔 커맨드로 연결
- **로그 정책 통일**
  - 모든 판정 로그를 `debugmod`로 게이트하거나 rate-limit
- **판정 추출 안정화**
  - `OnJudgeParam`의 실제 필드명을 한 번 탐색/캐시하여 매번 전수조사 비용을 줄이기
  - 게임 버전별 매핑 테이블(타입명/필드명/enum명)을 분리해 유지보수 용이하게
- **치환 범위 제어**
  - `num` 외에도 특정 노트 타입/상황(예: 롱노트 틱 등)을 제외할 수 있도록 설정화

## 10) 참고 파일 맵

- 모드 엔트리/초기화: `GRC judge/GRCJudgeMod.cs`
- 후킹/조작/파싱 로직: `GRC judge/JudgeHooks.cs`
- 데이터 모델: `GRC judge/JudgeGrade.cs`, `GRC judge/JudgeResult.cs`, `GRC judge/JudgeStatistics.cs`
- MelonLoader 어셈블리 속성: `GRC judge/Properties/AssemblyInfo.cs`



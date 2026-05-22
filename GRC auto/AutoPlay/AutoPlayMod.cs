using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MelonLoader;

[assembly: MelonInfo(typeof(GRC_auto.AutoPlay.AutoPlayMod), "GRC AutoPlay", "0.1.0", "GRC-auto")]
[assembly: MelonGame("INTI CREATES", "GUNVOLT RECORDS Cychronicle")]

namespace GRC_auto.AutoPlay
{
    public sealed class AutoPlayMod : MelonMod
    {
        private readonly AutoPlayController _controller = new AutoPlayController();
        private DateTime _lastHookRetryUtc = DateTime.MinValue;
        private DateTime _lastEnforceUtc = DateTime.MinValue;
        private DateTime _lastAutoApplyUtc = DateTime.MinValue;
        private DateTime _lastAutoApplyBurstUtc = DateTime.MinValue;
        private int _autoApplyBurstRemaining = 0;
        private DateTime _lastAutoDisableBurstUtc = DateTime.MinValue;
        private int _autoDisableBurstRemaining = 0;
        private bool _wasAllowedScene = false;
        private string _lastDetectedSceneName;
        private DateTime _lastSceneDetectLogUtc = DateTime.MinValue;

        private MelonPreferences_Category _cat;
        private MelonPreferences_Entry<string> _toggleKey;
        private MelonPreferences_Entry<string> _forceOnKey;
        private MelonPreferences_Entry<string> _forceOffKey;
        private MelonPreferences_Entry<string> _statusKey;

        private MelonPreferences_Entry<bool> _onlyInPlayScenes;
        private MelonPreferences_Entry<string> _sceneNameKeywordsCsv;

        private MelonPreferences_Entry<bool> _enableOnLoad;
        private MelonPreferences_Entry<bool> _hookEnabled;
        private MelonPreferences_Entry<bool> _hookCallLogEnabled;
        private MelonPreferences_Entry<int> _hookCallLogIntervalMs;
        private MelonPreferences_Entry<bool> _sceneDetectLogEnabled;
        private MelonPreferences_Entry<int> _sceneDetectLogIntervalMs;
        private MelonPreferences_Entry<bool> _useUnityActiveSceneFallback;

        // 키 없이 자동 동작용
        private MelonPreferences_Entry<bool> _autoEnableInAllowedScenes;
        private MelonPreferences_Entry<bool> _autoDisableOutsideAllowedScenes;
        private MelonPreferences_Entry<bool> _autoDesiredValue;
        private MelonPreferences_Entry<bool> _enableManualToggleKeys;
        private MelonPreferences_Entry<int> _autoApplyBurstMaxCount;
        private MelonPreferences_Entry<int> _autoApplyBurstIntervalMs;
        private MelonPreferences_Entry<bool> _autoOffOnLeaveAllowedScenes;
        private MelonPreferences_Entry<int> _autoOffBurstMaxCount;
        private MelonPreferences_Entry<int> _autoOffBurstIntervalMs;
        private MelonPreferences_Entry<bool> _blockRecordsForAutoPlay;

        public override void OnInitializeMelon()
        {
            _cat = MelonPreferences.CreateCategory("GRC_AutoPlay");

            _toggleKey = _cat.CreateEntry("ToggleKey", "F8", "ToggleKey (Unity KeyCode name)");
            _forceOnKey = _cat.CreateEntry("ForceOnKey", "F9", "ForceOnKey (Unity KeyCode name)");
            _forceOffKey = _cat.CreateEntry("ForceOffKey", "F10", "ForceOffKey (Unity KeyCode name)");
            _statusKey = _cat.CreateEntry("StatusKey", "F7", "StatusKey (Unity KeyCode name)");

            _onlyInPlayScenes = _cat.CreateEntry("OnlyInPlayScenes", true, "OnlyInPlayScenes");
            _sceneNameKeywordsCsv = _cat.CreateEntry("SceneNameKeywordsCsv", "FairyMode,PlayMovie,Play", "SceneNameKeywordsCsv");

            _enableOnLoad = _cat.CreateEntry("EnableOnLoad", false, "EnableOnLoad");
            _hookEnabled = _cat.CreateEntry("HookEnabled", true, "후킹 사용(Harmony) - setIsAutoPlay를 후킹해서 락 값을 강제");
            _hookCallLogEnabled = _cat.CreateEntry("HookCallLogEnabled", true, "후킹 호출 로그 출력(스팸 방지 스로틀 적용)");
            _hookCallLogIntervalMs = _cat.CreateEntry("HookCallLogIntervalMs", 1000, "후킹 호출 로그 스로틀(ms) - 기본 1000");
            _sceneDetectLogEnabled = _cat.CreateEntry("SceneDetectLogEnabled", true, "씬 감지 로그 출력(씬 변경 감지)");
            _sceneDetectLogIntervalMs = _cat.CreateEntry("SceneDetectLogIntervalMs", 1500, "씬 감지 로그 스로틀(ms) - 기본 1500");
            _useUnityActiveSceneFallback = _cat.CreateEntry("UseUnityActiveSceneFallback", false, "MelonLoader 씬 콜백이 누락될 때만 Unity ActiveScene 폴백 감지 사용");

            _autoEnableInAllowedScenes = _cat.CreateEntry("AutoEnableInAllowedScenes", true, "허용(플레이) 씬이면 자동으로 AutoPlay를 켭니다(키 없이 자동)");
            _autoDisableOutsideAllowedScenes = _cat.CreateEntry("AutoDisableOutsideAllowedScenes", true, "허용(플레이) 씬이 아니면 자동 락을 해제합니다(메뉴 영향 방지)");
            _autoDesiredValue = _cat.CreateEntry("AutoDesiredValue", true, "자동 모드에서 적용할 AutoPlay 값(true=ON)");
            _enableManualToggleKeys = _cat.CreateEntry("EnableManualToggleKeys", false, "수동 키(F8/F9/F10) 사용(기본=false, 키 없이 자동 모드)");
            _autoApplyBurstMaxCount = _cat.CreateEntry("AutoApplyBurstMaxCount", 5, "허용(플레이) 씬 진입 시 강제 적용 최대 횟수(기본 5)");
            _autoApplyBurstIntervalMs = _cat.CreateEntry("AutoApplyBurstIntervalMs", 200, "강제 적용 간격(ms) (기본 200, 5회면 약 1초)");
            _autoOffOnLeaveAllowedScenes = _cat.CreateEntry("AutoOffOnLeaveAllowedScenes", true, "허용(플레이) 씬을 벗어나면 AutoPlay를 자동 OFF로 강제합니다(플레이 종료 시 OFF)");
            _autoOffBurstMaxCount = _cat.CreateEntry("AutoOffBurstMaxCount", 5, "플레이 종료(허용 씬 이탈) 시 OFF 강제 적용 최대 횟수(기본 5)");
            _autoOffBurstIntervalMs = _cat.CreateEntry("AutoOffBurstIntervalMs", 200, "플레이 종료 OFF 강제 적용 간격(ms) (기본 200)");
            _blockRecordsForAutoPlay = _cat.CreateEntry("BlockRecordsForAutoPlay", true, "AutoPlay 결과의 저장/베스트/클리어 기록 저장을 차단합니다");

            AutoPlayRuntime.UpdateConfig(
                onlyInPlayScenes: _onlyInPlayScenes.Value,
                sceneNameKeywordsCsv: _sceneNameKeywordsCsv.Value,
                hookEnabled: _hookEnabled.Value,
                hookCallLogEnabled: _hookCallLogEnabled.Value,
                hookCallLogIntervalMs: _hookCallLogIntervalMs.Value);
            AutoPlayRuntime.UpdateRecordBlockConfig(_blockRecordsForAutoPlay.Value);

            if (AutoPlayHook.TryInstall("GRC.AutoPlay", out var hookErr))
                MelonLogger.Msg("[GRC AutoPlay] 후킹 설치 완료: setIsAutoPlay");
            else
                MelonLogger.Warning("[GRC AutoPlay] 후킹 설치 실패: " + hookErr);

            if (AutoPlayRecordBlockHook.TryInstall("GRC.AutoPlay.RecordBlock", out var recordHookErr))
                MelonLogger.Msg("[GRC AutoPlay] 기록 차단 후킹 설치 완료: 결과/세이브");
            else
                MelonLogger.Warning("[GRC AutoPlay] 기록 차단 후킹 설치 실패: " + recordHookErr);

            MelonLogger.Msg("[GRC AutoPlay] 로드 완료.");
            if (_enableManualToggleKeys.Value)
                MelonLogger.Msg($"[GRC AutoPlay] 키(수동): 토글={_toggleKey.Value}, 켜기={_forceOnKey.Value}, 끄기={_forceOffKey.Value} | 상태={_statusKey.Value}");
            else
                MelonLogger.Msg($"[GRC AutoPlay] 키(수동): 비활성화(EnableManualToggleKeys=true로 사용) | 상태={_statusKey.Value}");

            MelonLogger.Msg($"[GRC AutoPlay] 자동: 허용씬 자동적용={_autoEnableInAllowedScenes.Value}, 자동해제={_autoDisableOutsideAllowedScenes.Value}, 값={_autoDesiredValue.Value}, ON강제={_autoApplyBurstMaxCount.Value}회/{_autoApplyBurstIntervalMs.Value}ms, 종료OFF={_autoOffOnLeaveAllowedScenes.Value}({ _autoOffBurstMaxCount.Value }회/{ _autoOffBurstIntervalMs.Value }ms), 기록차단={_blockRecordsForAutoPlay.Value}");
        }

        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            // MelonLoader가 주는 sceneName도 반영 (추가로 OnUpdate에서도 ActiveScene을 직접 감지함)
            AutoPlayRuntime.UpdateScene(sceneName);
            AutoPlayRuntime.SceneLoaded(sceneName);
            AutoPlayRuntime.UpdateConfig(
                onlyInPlayScenes: _onlyInPlayScenes.Value,
                sceneNameKeywordsCsv: _sceneNameKeywordsCsv.Value,
                hookEnabled: _hookEnabled.Value,
                hookCallLogEnabled: _hookCallLogEnabled.Value,
                hookCallLogIntervalMs: _hookCallLogIntervalMs.Value);
            AutoPlayRuntime.UpdateRecordBlockConfig(_blockRecordsForAutoPlay.Value);

            // MelonLoader 내장 씬 콜백 기반 로그
            if (_sceneDetectLogEnabled.Value)
                MelonLogger.Msg($"[GRC AutoPlay] 씬 초기화됨: {sceneName} (index={buildIndex})");

            // 폴백(옵션): ActiveScene을 직접 읽어서 동기화
            if (_useUnityActiveSceneFallback.Value)
                DetectScene(forceLog: true);

            // 씬 진입 시 자동 적용(키 없이)
            AutoApplyIfEnabled(force: true);

            // 씬 로딩마다 캐시를 리셋해서 인스턴스 교체(씬 언로드/로드)에 안전하게 대응
            _controller.InvalidateCache();

            // 초기화 시점에 타입이 아직 없어서 후킹이 실패했을 수 있으니, 씬 진입 후에도 재시도
            TryInstallHookWithThrottle(forceLog: false);

            if (_enableOnLoad.Value && IsAllowedScene(sceneName))
            {
                if (TryResolve(out _))
                    SetAndLock(true);
            }
        }

        public override void OnUpdate()
        {
            // 폴백(옵션): ActiveScene을 직접 읽어서 씬 변경을 감지/기록
            if (_useUnityActiveSceneFallback.Value)
                DetectScene(forceLog: false);

            // 설정값은 런타임(후킹)에서도 보게끔 매 프레임 반영 (가볍게 처리됨)
            AutoPlayRuntime.UpdateConfig(
                onlyInPlayScenes: _onlyInPlayScenes.Value,
                sceneNameKeywordsCsv: _sceneNameKeywordsCsv.Value,
                hookEnabled: _hookEnabled.Value,
                hookCallLogEnabled: _hookCallLogEnabled.Value,
                hookCallLogIntervalMs: _hookCallLogIntervalMs.Value);
            AutoPlayRuntime.UpdateRecordBlockConfig(_blockRecordsForAutoPlay.Value);

            // 키 없이 자동 적용(허용 씬이면 AutoPlay ON)
            AutoApplyIfEnabled(force: false);

            // 후킹이 초기화 때 실패했으면 주기적으로 재시도 (로그 스팸 방지)
            TryInstallHookWithThrottle(forceLog: false);

            // Fallback: Harmony 후킹이 안 돼도 락이 켜져 있으면 주기적으로 AutoPlay를 강제 유지
            // (IL2CPP 환경에서 Harmony가 실제 호출 경로를 못 잡는 경우를 대비)
            EnforceLockedValueWithThrottle();

            // 키 입력 처리
            if (UnityReflection.IsKeyDown(_statusKey.Value))
            {
                LogStatus();
            }

            if (_enableManualToggleKeys.Value && UnityReflection.IsKeyDown(_toggleKey.Value))
            {
                ToggleLock();
            }

            if (_enableManualToggleKeys.Value && UnityReflection.IsKeyDown(_forceOnKey.Value))
            {
                SetAndLock(true);
            }

            if (_enableManualToggleKeys.Value && UnityReflection.IsKeyDown(_forceOffKey.Value))
            {
                SetAndLock(false);
            }
        }

        private void AutoApplyIfEnabled(bool force)
        {
            if (_autoEnableInAllowedScenes == null || !_autoEnableInAllowedScenes.Value)
                return;

            var now = DateTime.UtcNow;
            var allowed = AutoPlayRuntime.IsAllowedSceneNow();

            // 허용 씬에 "들어가는 순간"에만 강제 적용 버스트(최대 N회)를 예약
            if (allowed && !_wasAllowedScene)
            {
                var max = _autoApplyBurstMaxCount?.Value ?? 5;
                if (max < 0) max = 0;
                if (max > 25) max = 25; // 과도한 값 방지
                _autoApplyBurstRemaining = max;
                _lastAutoApplyBurstUtc = DateTime.MinValue;
            }

            // 허용 씬에서 "나가는 순간"에 OFF 강제 버스트 예약
            if (!allowed && _wasAllowedScene)
            {
                if (_autoOffOnLeaveAllowedScenes != null && _autoOffOnLeaveAllowedScenes.Value)
                {
                    var offMax = _autoOffBurstMaxCount?.Value ?? 5;
                    if (offMax < 0) offMax = 0;
                    if (offMax > 25) offMax = 25;
                    _autoDisableBurstRemaining = offMax;
                    _lastAutoDisableBurstUtc = DateTime.MinValue;
                }
            }
            _wasAllowedScene = allowed;

            if (!allowed)
            {
                _autoApplyBurstRemaining = 0;

                // 플레이 종료 OFF 강제(허용 씬 이탈 직후 잠깐 시도)
                if (_autoDisableBurstRemaining > 0)
                {
                    var intervalMs = _autoOffBurstIntervalMs?.Value ?? 200;
                    if (intervalMs <= 0) intervalMs = 200;

                    if (force || (now - _lastAutoDisableBurstUtc).TotalMilliseconds >= intervalMs)
                    {
                        _lastAutoDisableBurstUtc = now;
                        _autoDisableBurstRemaining--;

                        // 락은 해제하고, 가능하면 AutoPlay 자체를 OFF로 내립니다.
                        AutoPlayRuntime.SetLock(enabled: false, value: true);

                        if (TryResolve(out _))
                        {
                            _controller.TrySetIsAutoPlay(false, out _);
                            _controller.TrySetIsAutoPlayField(false, out _);
                        }
                    }

                    return;
                }

                if (_autoDisableOutsideAllowedScenes != null && _autoDisableOutsideAllowedScenes.Value)
                    AutoPlayRuntime.SetLock(enabled: false, value: true);
                return;
            }

            var desired = _autoDesiredValue == null ? true : _autoDesiredValue.Value;

            // 허용 씬이면 자동으로 락 ON + 값 적용
            AutoPlayRuntime.SetLock(enabled: true, value: desired);
            if (desired)
                AutoPlayRuntime.MarkAutoPlayRecordBlockPending();

            // ===== 강제 적용(버스트): 최대 N회까지 더 촘촘히 시도 =====
            if (force || _autoApplyBurstRemaining > 0)
            {
                var intervalMs = _autoApplyBurstIntervalMs?.Value ?? 200;
                if (intervalMs <= 0) intervalMs = 200;

                if (force || (now - _lastAutoApplyBurstUtc).TotalMilliseconds >= intervalMs)
                {
                    _lastAutoApplyBurstUtc = now;
                    if (_autoApplyBurstRemaining > 0)
                        _autoApplyBurstRemaining--;

                    if (TryResolve(out _))
                    {
                        // 가능한 경우 메서드로 우선 적용, 실패하면 필드 강제
                        if (!_controller.TrySetIsAutoPlay(desired, out _))
                            _controller.TrySetIsAutoPlayField(desired, out _);
                        else
                            _controller.TrySetIsAutoPlayField(desired, out _);
                    }
                }

                return;
            }

            // ===== 평상시 유지(스팸 방지): 1초에 1번만 가볍게 유지 =====
            if (!force && (now - _lastAutoApplyUtc) < TimeSpan.FromSeconds(1))
                return;
            _lastAutoApplyUtc = now;

            if (!TryResolve(out _))
                return;

            _controller.TrySetIsAutoPlayField(desired, out _);
        }

        private bool TryResolve(out string why)
        {
            return _controller.TryResolve(force: false, throttle: TimeSpan.FromSeconds(1), out why);
        }

        private bool EnsureAllowedAndResolved(out string why)
        {
            if (!AutoPlayRuntime.IsAllowedSceneNow())
            {
                why = "not-allowed-scene";
                return false;
            }

            if (!TryResolve(out why))
                return false;

            return true;
        }

        private void SetAndLock(bool desired)
        {
            if (!EnsureAllowedAndResolved(out var why))
            {
                MelonLogger.Warning("[GRC AutoPlay] 준비되지 않음: " + why);
                return;
            }

            AutoPlayRuntime.SetLock(enabled: true, value: desired);
            if (desired)
                AutoPlayRuntime.MarkAutoPlayRecordBlockPending();

            if (_controller.TrySetIsAutoPlay(desired, out var err))
            {
                if (_controller.TryGetIsAutoPlay(out var cur))
                    MelonLogger.Msg($"[GRC AutoPlay] AutoPlay => {cur}");
                else
                    MelonLogger.Msg($"[GRC AutoPlay] AutoPlay 설정 요청 완료 (요청={desired}, 현재값 확인 불가)");
            }
            else
            {
                MelonLogger.Error($"[GRC AutoPlay] 설정 실패: {err}");
            }
        }

        private void ToggleLock()
        {
            if (!EnsureAllowedAndResolved(out var why))
            {
                MelonLogger.Warning("[GRC AutoPlay] 준비되지 않음: " + why);
                return;
            }

            // 현재 상태를 읽을 수 있으면 그 기반으로 반전, 못 읽으면 "켜기"로 간주
            var next = true;
            if (_controller.TryGetIsAutoPlay(out var cur))
                next = !cur;

            AutoPlayRuntime.SetLock(enabled: true, value: next);
            if (next)
                AutoPlayRuntime.MarkAutoPlayRecordBlockPending();

            if (_controller.TrySetIsAutoPlay(next, out var err))
            {
                if (_controller.TryGetIsAutoPlay(out var applied))
                    MelonLogger.Msg($"[GRC AutoPlay] AutoPlay => {applied}");
                else
                    MelonLogger.Msg($"[GRC AutoPlay] AutoPlay => {next} (현재값 확인 불가)");
            }
            else
            {
                MelonLogger.Error($"[GRC AutoPlay] 토글 실패: {err}");
            }
        }

        private void LogStatus()
        {
            // 상태 확인 시점에는(사용자 요청) 후킹 설치도 강제로 재시도하고, 실패 원인을 로그로 남깁니다.
            TryInstallHookWithThrottle(forceLog: true);

            // 씬/허용 여부는 항상 출력(디버깅용)
            var scene = AutoPlayRuntime.GetActiveSceneName();
            if (string.IsNullOrEmpty(scene) && UnityReflection.TryGetActiveSceneName(out var unityScene))
                scene = unityScene;
            if (string.IsNullOrEmpty(scene))
                scene = "?";

            var allowed = AutoPlayRuntime.IsAllowedSceneNow();
            var lockOn = AutoPlayRuntime.TryGetLock(out var lockValue);
            var loaded = AutoPlayRuntime.GetLoadedScenesSnapshot();
            var loadedText = loaded == null || loaded.Length == 0 ? "(없음)" : string.Join(", ", loaded);
            MelonLogger.Msg($"[GRC AutoPlay] 상태: 씬={scene}, 허용={allowed}, 후킹사용={_hookEnabled.Value}, 후킹설치={AutoPlayHook.IsInstalled}, 기록차단후킹={AutoPlayRecordBlockHook.IsInstalled}, 락={lockOn}({lockValue}), 기록차단대기={AutoPlayRuntime.GetRecordBlockPending()}, 로드된씬=[{loadedText}]");

            if (!allowed)
                return;

            if (!TryResolve(out var why))
            {
                MelonLogger.Msg($"[GRC AutoPlay] 상태: 해석 실패({why}) | 후킹사용={_hookEnabled.Value}, 후킹설치={AutoPlayHook.IsInstalled}, 락={AutoPlayRuntime.GetLockEnabled()}");
                return;
            }

            if (_controller.TryGetIsAutoPlay(out var cur))
                MelonLogger.Msg($"[GRC AutoPlay] 상태: AutoPlay={cur} | 후킹사용={_hookEnabled.Value}, 후킹설치={AutoPlayHook.IsInstalled}, 락={AutoPlayRuntime.GetLockEnabled()}");
            else
                MelonLogger.Msg($"[GRC AutoPlay] 상태: AutoPlay=알수없음(필드 미탐색) | 후킹사용={_hookEnabled.Value}, 후킹설치={AutoPlayHook.IsInstalled}, 락={AutoPlayRuntime.GetLockEnabled()}");
        }

        private void DetectScene(bool forceLog)
        {
            if (!UnityReflection.TryGetActiveSceneName(out var sceneName))
                return;
            if (string.IsNullOrEmpty(sceneName))
                return;

            // Runtime에도 최신 씬 이름을 계속 반영 (후킹 로그/허용 씬 체크에 사용)
            AutoPlayRuntime.UpdateScene(sceneName);

            var changed = _lastDetectedSceneName == null ||
                          !string.Equals(_lastDetectedSceneName, sceneName, StringComparison.Ordinal);

            if (changed)
            {
                var prev = _lastDetectedSceneName ?? "(없음)";
                _lastDetectedSceneName = sceneName;

                if (_sceneDetectLogEnabled != null && _sceneDetectLogEnabled.Value)
                {
                    MelonLogger.Msg($"[GRC AutoPlay] 씬 감지: {prev} -> {sceneName}");
                    _lastSceneDetectLogUtc = DateTime.UtcNow;
                }

                return;
            }

            if (!forceLog)
                return;

            if (_sceneDetectLogEnabled == null || !_sceneDetectLogEnabled.Value)
                return;

            var intervalMs = _sceneDetectLogIntervalMs?.Value ?? 1500;
            if (intervalMs <= 0) intervalMs = 1500;

            var now = DateTime.UtcNow;
            if ((now - _lastSceneDetectLogUtc).TotalMilliseconds < intervalMs)
                return;

            _lastSceneDetectLogUtc = now;
            MelonLogger.Msg($"[GRC AutoPlay] 현재 씬: {sceneName}");
        }

        // MelonLoader 내장 씬 감지 콜백들
        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            AutoPlayRuntime.UpdateScene(sceneName);
            AutoPlayRuntime.SceneLoaded(sceneName);
            if (_sceneDetectLogEnabled != null && _sceneDetectLogEnabled.Value)
                MelonLogger.Msg($"[GRC AutoPlay] 씬 로드됨: {sceneName} (index={buildIndex})");
        }

        public override void OnSceneWasUnloaded(int buildIndex, string sceneName)
        {
            AutoPlayRuntime.SceneUnloaded(sceneName);
            if (_sceneDetectLogEnabled != null && _sceneDetectLogEnabled.Value)
                MelonLogger.Msg($"[GRC AutoPlay] 씬 언로드됨: {sceneName} (index={buildIndex})");
        }

        private void TryInstallHookWithThrottle(bool forceLog)
        {
            if (!_hookEnabled.Value)
                return;
            if (AutoPlayHook.IsInstalled)
                return;

            var now = DateTime.UtcNow;
            if (!forceLog && (now - _lastHookRetryUtc) < TimeSpan.FromSeconds(5))
                return;

            _lastHookRetryUtc = now;

            if (AutoPlayHook.TryInstall("GRC.AutoPlay", out var hookErr))
                MelonLogger.Msg("[GRC AutoPlay] 후킹 설치 완료: setIsAutoPlay");
            else if (forceLog)
                MelonLogger.Warning("[GRC AutoPlay] 후킹 설치 실패: " + hookErr);
        }

        private void EnforceLockedValueWithThrottle()
        {
            if (!AutoPlayRuntime.IsAllowedSceneNow())
                return;

            // 락이 켜져 있지 않으면 아무것도 하지 않음
            if (!AutoPlayRuntime.TryGetLock(out var desired))
                return;

            var now = DateTime.UtcNow;
            if ((now - _lastEnforceUtc) < TimeSpan.FromMilliseconds(250))
                return;
            _lastEnforceUtc = now;

            // 너무 공격적으로 호출하지 않도록: 상태를 읽을 수 있으면 불일치일 때만 set 호출
            if (TryResolve(out _))
            {
                if (_controller.TryGetIsAutoPlay(out var cur))
                {
                    if (cur != desired)
                        _controller.TrySetIsAutoPlay(desired, out _);
                }
                else
                {
                    // 상태를 못 읽으면 일단 set만 시도
                    _controller.TrySetIsAutoPlay(desired, out _);
                }
            }
        }

        private bool IsAllowedScene(string sceneName)
        {
            if (!_onlyInPlayScenes.Value)
                return true;

            if (string.IsNullOrEmpty(sceneName))
                return true;

            var keywords = (_sceneNameKeywordsCsv.Value ?? string.Empty).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var raw in keywords)
            {
                var k = raw.Trim();
                if (k.Length == 0)
                    continue;

                if (sceneName.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace GRC_auto.AutoPlay
{
    /// <summary>
    /// 런타임 상태(씬/설정/잠금)를 static으로 보관해서 Harmony 후킹(Prefix)에서도 접근 가능하게 합니다.
    /// </summary>
    internal static class AutoPlayRuntime
    {
        private static volatile string _activeSceneName;
        private static volatile bool _onlyInPlayScenes = true;
        private static volatile string[] _sceneKeywords = Array.Empty<string>();

        // Additive 로드 대응: 현재 로드된 씬 목록 스냅샷
        private static readonly object _sceneGate = new object();
        private static readonly HashSet<string> _loadedSceneSet = new HashSet<string>(StringComparer.Ordinal);
        private static volatile string[] _loadedSceneSnapshot = Array.Empty<string>();

        // Hook/Lock 상태
        private static volatile bool _hookEnabled = true;
        private static volatile bool _lockEnabled = false;
        private static volatile bool _lockedValue = true;
        private static volatile bool _blockRecordsForAutoPlay = true;
        private static volatile bool _autoPlayRecordBlockPending = false;

        // Hook 호출 로그(스팸 방지용 스로틀)
        private static volatile bool _hookCallLogEnabled = true;
        private static volatile int _hookCallLogIntervalMs = 1000;
        private static readonly object _hookLogGate = new object();
        private static DateTime _lastHookCallLogUtc = DateTime.MinValue;
        private static int _hookCallSuppressed = 0;

        internal static void UpdateScene(string sceneName)
        {
            _activeSceneName = sceneName;
        }

        internal static void SceneLoaded(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return;

            lock (_sceneGate)
            {
                if (_loadedSceneSet.Add(sceneName))
                    _loadedSceneSnapshot = _loadedSceneSet.ToArray();
            }
        }

        internal static void SceneUnloaded(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return;

            lock (_sceneGate)
            {
                if (_loadedSceneSet.Remove(sceneName))
                    _loadedSceneSnapshot = _loadedSceneSet.ToArray();
            }
        }

        internal static string[] GetLoadedScenesSnapshot() => _loadedSceneSnapshot;

        internal static void UpdateConfig(bool onlyInPlayScenes, string sceneNameKeywordsCsv, bool hookEnabled, bool hookCallLogEnabled, int hookCallLogIntervalMs)
        {
            _onlyInPlayScenes = onlyInPlayScenes;
            _hookEnabled = hookEnabled;
            _hookCallLogEnabled = hookCallLogEnabled;
            _hookCallLogIntervalMs = hookCallLogIntervalMs <= 0 ? 1000 : hookCallLogIntervalMs;

            var csv = sceneNameKeywordsCsv ?? string.Empty;
            var raw = csv.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (raw.Length == 0)
            {
                _sceneKeywords = Array.Empty<string>();
                return;
            }

            var cleaned = new string[raw.Length];
            var n = 0;
            for (var i = 0; i < raw.Length; i++)
            {
                var k = raw[i]?.Trim();
                if (string.IsNullOrEmpty(k))
                    continue;
                cleaned[n++] = k;
            }

            if (n == 0)
            {
                _sceneKeywords = Array.Empty<string>();
                return;
            }

            if (n != cleaned.Length)
            {
                var resized = new string[n];
                Array.Copy(cleaned, resized, n);
                _sceneKeywords = resized;
                return;
            }

            _sceneKeywords = cleaned;
        }

        internal static void SetLock(bool enabled, bool value)
        {
            _lockEnabled = enabled;
            _lockedValue = value;
        }

        internal static void UpdateRecordBlockConfig(bool blockRecordsForAutoPlay)
        {
            _blockRecordsForAutoPlay = blockRecordsForAutoPlay;
        }

        internal static void MarkAutoPlayRecordBlockPending()
        {
            if (_blockRecordsForAutoPlay)
                _autoPlayRecordBlockPending = true;
        }

        internal static bool ShouldBlockAutoPlayRecords()
        {
            return _blockRecordsForAutoPlay && _autoPlayRecordBlockPending;
        }

        internal static void ClearAutoPlayRecordBlockPending()
        {
            _autoPlayRecordBlockPending = false;
        }

        // hookEnabled와 무관하게 "사용자가 락을 켰는지"만 확인 (fallback 강제 유지용)
        internal static bool TryGetLock(out bool value)
        {
            value = _lockedValue;
            return _lockEnabled;
        }

        internal static bool TryGetLockedValue(out bool value)
        {
            value = _lockedValue;
            return _hookEnabled && _lockEnabled;
        }

        internal static bool GetHookEnabled() => _hookEnabled;
        internal static bool GetLockEnabled() => _lockEnabled;
        internal static bool GetRecordBlockPending() => _autoPlayRecordBlockPending;
        internal static string GetActiveSceneName() => _activeSceneName;
        internal static bool GetHookCallLogEnabled() => _hookCallLogEnabled;
        internal static int GetHookCallLogIntervalMs() => _hookCallLogIntervalMs;

        internal static bool ShouldLogHookCall(out int suppressed)
        {
            suppressed = 0;
            if (!_hookCallLogEnabled)
                return false;

            lock (_hookLogGate)
            {
                var now = DateTime.UtcNow;
                if ((now - _lastHookCallLogUtc).TotalMilliseconds < _hookCallLogIntervalMs)
                {
                    _hookCallSuppressed++;
                    return false;
                }

                suppressed = _hookCallSuppressed;
                _hookCallSuppressed = 0;
                _lastHookCallLogUtc = now;
                return true;
            }
        }

        internal static bool IsAllowedSceneNow()
        {
            if (!_onlyInPlayScenes)
                return true;

            var keywords = _sceneKeywords;
            if (keywords == null || keywords.Length == 0)
                return true;

            // 1) Unity ActiveScene (가능하면 우선)
            if (UnityReflection.TryGetActiveSceneName(out var unityActive) && !string.IsNullOrEmpty(unityActive))
            {
                if (MatchesKeywords(unityActive, keywords))
                    return true;
            }

            // 2) 마지막으로 알게 된 씬 이름(콜백 기반)
            var sceneName = _activeSceneName;
            if (!string.IsNullOrEmpty(sceneName) && MatchesKeywords(sceneName, keywords))
                return true;

            // 3) Additive 로드 씬 중 하나라도 매칭되면 허용
            var loaded = _loadedSceneSnapshot;
            if (loaded != null && loaded.Length > 0)
            {
                for (var i = 0; i < loaded.Length; i++)
                {
                    var s = loaded[i];
                    if (string.IsNullOrEmpty(s))
                        continue;
                    if (MatchesKeywords(s, keywords))
                        return true;
                }
            }

            return false;
        }

        private static bool MatchesKeywords(string sceneName, string[] keywords)
        {
            if (string.IsNullOrEmpty(sceneName))
                return true;
            if (keywords == null || keywords.Length == 0)
                return true;

            for (var i = 0; i < keywords.Length; i++)
            {
                var k = keywords[i];
                if (string.IsNullOrEmpty(k))
                    continue;
                if (sceneName.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }
    }
}




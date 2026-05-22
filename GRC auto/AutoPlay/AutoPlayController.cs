using System;
using System.Linq;
using System.Reflection;

namespace GRC_auto.AutoPlay
{
    internal sealed class AutoPlayController
    {
        private const string ManagerTypeName = "IntiCreates.cFairyModeNotesManager";
        private const string AutoPlayMethodName = "setIsAutoPlay";
        private const string AutoPlayFieldName = "mIsCurrentAutoPlay";

        private Type _managerType;
        private object _managerInstance;

        private MethodInfo _setIsAutoPlayBool;
        private MethodInfo _setIsAutoPlayNoArgs;
        private FieldInfo _isCurrentAutoPlayField;

        private DateTime _lastResolveAttemptUtc = DateTime.MinValue;

        public void InvalidateCache()
        {
            _managerType = null;
            _managerInstance = null;
            _setIsAutoPlayBool = null;
            _setIsAutoPlayNoArgs = null;
            _isCurrentAutoPlayField = null;
            _lastResolveAttemptUtc = DateTime.MinValue;
        }

        public bool TryResolve(bool force, TimeSpan throttle, out string reason)
        {
            reason = null;

            if (!force)
            {
                var now = DateTime.UtcNow;
                if (now - _lastResolveAttemptUtc < throttle)
                {
                    reason = "throttled";
                    return _managerInstance != null;
                }
            }

            _lastResolveAttemptUtc = DateTime.UtcNow;

            _managerType = _managerType ?? UnityReflection.FindType(ManagerTypeName);
            if (_managerType == null)
            {
                reason = $"type-not-found: {ManagerTypeName}";
                return false;
            }

            _managerInstance = _managerInstance ?? UnityReflection.FindObjectOfType(_managerType, includeInactive: true);
            if (_managerInstance == null)
            {
                reason = "instance-not-found";
                return false;
            }

            BindMembersIfNeeded();
            reason = "ok";
            return true;
        }

        public bool TryGetIsAutoPlay(out bool isAutoPlay)
        {
            isAutoPlay = false;
            if (_managerInstance == null)
                return false;

            try
            {
                BindMembersIfNeeded();
                if (_isCurrentAutoPlayField == null)
                    return false;

                var v = _isCurrentAutoPlayField.GetValue(_managerInstance);
                if (v is bool b)
                {
                    isAutoPlay = b;
                    return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        // 가능하면 필드로 강제(게임이 setIsAutoPlay를 안 부르는 케이스 대비)
        public bool TrySetIsAutoPlayField(bool desired, out string error)
        {
            error = null;
            if (_managerInstance == null)
            {
                error = "manager-instance-null";
                return false;
            }

            try
            {
                BindMembersIfNeeded();
                if (_isCurrentAutoPlayField == null)
                {
                    error = "field-not-found";
                    return false;
                }

                _isCurrentAutoPlayField.SetValue(_managerInstance, desired);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.GetType().Name + ": " + ex.Message;
                return false;
            }
        }

        public bool TrySetIsAutoPlay(bool desired, out string error)
        {
            error = null;
            if (_managerInstance == null)
            {
                error = "manager-instance-null";
                return false;
            }

            try
            {
                BindMembersIfNeeded();

                if (_setIsAutoPlayBool != null)
                {
                    _setIsAutoPlayBool.Invoke(_managerInstance, new object[] { desired });
                    return true;
                }

                if (_setIsAutoPlayNoArgs != null)
                {
                    _setIsAutoPlayNoArgs.Invoke(_managerInstance, null);
                    return true;
                }

                error = "setIsAutoPlay-method-not-found";
                return false;
            }
            catch (Exception ex)
            {
                error = ex.GetType().Name + ": " + ex.Message;
                return false;
            }
        }

        private void BindMembersIfNeeded()
        {
            if (_managerType == null)
                return;

            if (_setIsAutoPlayBool == null && _setIsAutoPlayNoArgs == null)
            {
                var methods = _managerType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                _setIsAutoPlayBool = methods.FirstOrDefault(m =>
                    m.Name == AutoPlayMethodName &&
                    m.GetParameters().Length == 1 &&
                    m.GetParameters()[0].ParameterType == typeof(bool));

                _setIsAutoPlayNoArgs = methods.FirstOrDefault(m =>
                    m.Name == AutoPlayMethodName &&
                    m.GetParameters().Length == 0);
            }

            if (_isCurrentAutoPlayField == null)
            {
                _isCurrentAutoPlayField = _managerType.GetField(
                    AutoPlayFieldName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }
        }
    }
}




using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameDevBuddies
{
    public enum ScanEase
    {
        Linear = 0,
        InSine,
        OutSine,
        InOutSine,
        InQuad,
        OutQuad,
        InOutQuad,
        InCubic,
        OutCubic,
        InOutCubic,
        InQuart,
        OutQuart,
        InOutQuart,
        InQuint,
        OutQuint,
        InOutQuint,
        InExpo,
        OutExpo,
        InOutExpo,
        InCirc,
        OutCirc,
        InOutCirc
    }

    public static class ScanEaseEvaluator
    {
        public static float Evaluate(ScanEase ease, float time, float duration)
        {
            if (duration <= 0f)
            {
                return 1f;
            }

            float t = Mathf.Clamp01(time / duration);
            switch (ease)
            {
                case ScanEase.Linear: return t;
                case ScanEase.InSine: return 1f - Mathf.Cos(t * Mathf.PI * 0.5f);
                case ScanEase.OutSine: return Mathf.Sin(t * Mathf.PI * 0.5f);
                case ScanEase.InOutSine: return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
                case ScanEase.InQuad: return t * t;
                case ScanEase.OutQuad: return 1f - (1f - t) * (1f - t);
                case ScanEase.InOutQuad: return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
                case ScanEase.InCubic: return t * t * t;
                case ScanEase.OutCubic: return 1f - Mathf.Pow(1f - t, 3f);
                case ScanEase.InOutCubic: return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
                case ScanEase.InQuart: return t * t * t * t;
                case ScanEase.OutQuart: return 1f - Mathf.Pow(1f - t, 4f);
                case ScanEase.InOutQuart: return t < 0.5f ? 8f * t * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 4f) * 0.5f;
                case ScanEase.InQuint: return t * t * t * t * t;
                case ScanEase.OutQuint: return 1f - Mathf.Pow(1f - t, 5f);
                case ScanEase.InOutQuint: return t < 0.5f ? 16f * t * t * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 5f) * 0.5f;
                case ScanEase.InExpo: return t <= 0f ? 0f : Mathf.Pow(2f, 10f * t - 10f);
                case ScanEase.OutExpo: return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
                case ScanEase.InOutExpo:
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return t < 0.5f ? Mathf.Pow(2f, 20f * t - 10f) * 0.5f : (2f - Mathf.Pow(2f, -20f * t + 10f)) * 0.5f;
                case ScanEase.InCirc: return 1f - Mathf.Sqrt(1f - t * t);
                case ScanEase.OutCirc: return Mathf.Sqrt(1f - Mathf.Pow(t - 1f, 2f));
                case ScanEase.InOutCirc:
                    return t < 0.5f
                        ? (1f - Mathf.Sqrt(1f - Mathf.Pow(2f * t, 2f))) * 0.5f
                        : (Mathf.Sqrt(1f - Mathf.Pow(-2f * t + 2f, 2f)) + 1f) * 0.5f;
                default: return t;
            }
        }
    }

    public class TerrainScanSpreadRecorder : MonoBehaviour
    {
        [Serializable]
        public enum TerrainScanState : byte
        {
            Inactive = 0,
            Spawning = 1,
            Prewarm = 2,
            Expanding = 3
        }

        [Header("Recording Settings: ")]
        [SerializeField] private int _samplesCountPerSecond = 240;

        [Header("Global Animation Options: ")]
        [SerializeField] private float _spawnAnimationDuration = 0.2f;
        [SerializeField] private float _prewarmAnimationDuration = 0.3f;
        [SerializeField] private float _expansionAnimationDuration = 2.5f;

        [Header("Pre Warm Animation Options: ")]
        [SerializeField] private float _spawnInitialVelocity = 12f;
        [SerializeField] private float _preWarmVelocity = 2f;

        [Header("Spawn Options: ")]
        [SerializeField] private ScanEase _spawnVelocityAnimationType = ScanEase.InCubic;
        [SerializeField] private float _spawnInitialRange = 0.5f;
        [SerializeField] private ScanEase _spawnOpacityAnimationType = ScanEase.InQuart;
        [SerializeField] private float _spawnFinalOpacity = 0.55f;

        [Header("Expansion Options: ")]
        [SerializeField] private ScanEase _expansionAccelerationAnimationType = ScanEase.InOutQuad;
        [SerializeField] private float _expansionMaxVelocity = 300f;
        [SerializeField] private float _expansionDurationForMaxVelocity = 0.3f;
        [SerializeField] private ScanEase _expansionDeccelerationAnimationType = ScanEase.OutCubic;
        [SerializeField] private float _expansionFinalVelocity = 5f;
        [SerializeField] private ScanEase _fadeOutAnimationType = ScanEase.OutQuad;
        [SerializeField] private float _fadeOutDuration = 1.7f;

        [Header("Dark Circle Options: ")]
        [SerializeField] private ScanEase _darkCircleFadeOutAnimationType = ScanEase.OutCubic;
        [SerializeField] private float _darkCircleFadeOutDuration = 0.2f;

        // Animation properties.
        private TerrainScanState _currentAnimationState = TerrainScanState.Inactive;
        private float _currentAnimationStateTime = 0f;

        // Expansion properties.
        private float _currentVelocity = 0f;
        private float _currentRange = 0f;

        // Opacity properties.
        private float _currentOpacity = 0f;
        private float _currentDarkCircleOpacity = 0f;

        public float TotalScanDuration { get { return _spawnAnimationDuration + _prewarmAnimationDuration + _expansionAnimationDuration; } }

        public TerrainSpreadRecordedFrame[] RecordTerrainSpread()
        {
            float timeDelta = 1.0f / Mathf.Max(1, _samplesCountPerSecond);
            List<TerrainSpreadRecordedFrame> recordedSpreadingFrames = new List<TerrainSpreadRecordedFrame>();

            SetInitialValues();

            float currentRecordingTime = 0f;
            while (currentRecordingTime < TotalScanDuration)
            {
                TerrainSpreadRecordedFrame frame = new TerrainSpreadRecordedFrame
                {
                    SpreadRange = _currentRange,
                    Time = currentRecordingTime,
                    GlobalEffectOpacity = _currentOpacity,
                    DarkCircleOpacity = _currentDarkCircleOpacity
                };
                recordedSpreadingFrames.Add(frame);

                UpdateAnimation(timeDelta);
                currentRecordingTime += timeDelta;
            }

            if (recordedSpreadingFrames.Count == 0 || recordedSpreadingFrames[^1].Time < TotalScanDuration)
            {
                recordedSpreadingFrames.Add(new TerrainSpreadRecordedFrame
                {
                    SpreadRange = _currentRange,
                    Time = TotalScanDuration,
                    GlobalEffectOpacity = 0f,
                    DarkCircleOpacity = 0f
                });
            }

            return recordedSpreadingFrames.ToArray();
        }

        private void SetInitialValues()
        {
            _currentAnimationStateTime = 0f;
            _currentAnimationState = TerrainScanState.Spawning;
            _currentRange = _spawnInitialRange;
            _currentVelocity = _spawnInitialVelocity;
            _currentOpacity = 0f;
            _currentDarkCircleOpacity = 0f;
        }

        public void UpdateAnimation(float timeDelta)
        {
            if (_currentAnimationState == TerrainScanState.Inactive)
            {
                return;
            }

            _currentAnimationStateTime += timeDelta;

            switch (_currentAnimationState)
            {
                case TerrainScanState.Spawning:
                    if (_currentAnimationStateTime >= _spawnAnimationDuration)
                    {
                        _currentAnimationStateTime -= _spawnAnimationDuration;
                        _currentAnimationState = TerrainScanState.Prewarm;
                    }
                    break;
                case TerrainScanState.Prewarm:
                    if (_currentAnimationStateTime >= _prewarmAnimationDuration)
                    {
                        _currentAnimationStateTime -= _prewarmAnimationDuration;
                        _currentAnimationState = TerrainScanState.Expanding;
                    }
                    break;
                case TerrainScanState.Expanding:
                    if (_currentAnimationStateTime >= _expansionAnimationDuration)
                    {
                        _currentOpacity = 0f;
                        _currentDarkCircleOpacity = 0f;
                        _currentAnimationState = TerrainScanState.Inactive;
                        return;
                    }
                    break;
                case TerrainScanState.Inactive:
                default:
                    return;
            }

            UpdateSpreadSpeed(timeDelta);
            UpdateOpacity();
        }

        private void UpdateSpreadSpeed(float timeDelta)
        {
            switch (_currentAnimationState)
            {
                case TerrainScanState.Spawning:
                    float animationPercentage = ScanEaseEvaluator.Evaluate(_spawnVelocityAnimationType, _currentAnimationStateTime, _spawnAnimationDuration);
                    _currentVelocity = Mathf.Lerp(_spawnInitialVelocity, _preWarmVelocity, Mathf.Clamp01(animationPercentage));
                    break;
                case TerrainScanState.Prewarm:
                    break;
                case TerrainScanState.Expanding:
                    if (_currentAnimationStateTime <= _expansionDurationForMaxVelocity)
                    {
                        float expandingAccelerationPercentage = ScanEaseEvaluator.Evaluate(_expansionAccelerationAnimationType, _currentAnimationStateTime, _expansionDurationForMaxVelocity);
                        _currentVelocity = Mathf.Lerp(_preWarmVelocity, _expansionMaxVelocity, Mathf.Clamp01(expandingAccelerationPercentage));
                    }
                    else
                    {
                        float expandingDeccelerationPercentage = ScanEaseEvaluator.Evaluate(_expansionDeccelerationAnimationType, _currentAnimationStateTime - _expansionDurationForMaxVelocity, _expansionAnimationDuration - _expansionDurationForMaxVelocity);
                        _currentVelocity = Mathf.Lerp(_expansionMaxVelocity, _expansionFinalVelocity, Mathf.Clamp01(expandingDeccelerationPercentage));
                    }
                    break;
                case TerrainScanState.Inactive:
                default:
                    _currentVelocity = 0f;
                    break;
            }

            _currentVelocity = Mathf.Min(_expansionMaxVelocity, _currentVelocity);
            _currentVelocity = Mathf.Max(0f, _currentVelocity);
            _currentRange += timeDelta * _currentVelocity;
        }

        private void UpdateOpacity()
        {
            _currentDarkCircleOpacity = 0f;
            switch (_currentAnimationState)
            {
                case TerrainScanState.Spawning:
                    float animationPercentage = ScanEaseEvaluator.Evaluate(_spawnOpacityAnimationType, _currentAnimationStateTime, _spawnAnimationDuration);
                    _currentOpacity = Mathf.Lerp(0f, _spawnFinalOpacity, Mathf.Clamp01(animationPercentage));
                    _currentDarkCircleOpacity = 1f;
                    break;
                case TerrainScanState.Prewarm:
                    _currentOpacity = _spawnFinalOpacity;
                    _currentDarkCircleOpacity = 1f;
                    break;
                case TerrainScanState.Expanding:
                    float hideStartTime = _expansionAnimationDuration - _fadeOutDuration;
                    if (_currentAnimationStateTime >= hideStartTime)
                    {
                        float easedHidePercentage = ScanEaseEvaluator.Evaluate(_fadeOutAnimationType, _currentAnimationStateTime - hideStartTime, _fadeOutDuration);
                        _currentOpacity = Mathf.Lerp(_spawnFinalOpacity, 0f, Mathf.Clamp01(easedHidePercentage));
                    }

                    if (_currentAnimationStateTime <= _darkCircleFadeOutDuration)
                    {
                        float darkCircleVisibilityPercentage = ScanEaseEvaluator.Evaluate(_darkCircleFadeOutAnimationType, _currentAnimationStateTime, _darkCircleFadeOutDuration);
                        _currentDarkCircleOpacity = 1.0f - Mathf.Clamp01(darkCircleVisibilityPercentage);
                    }
                    break;
                case TerrainScanState.Inactive:
                default:
                    _currentOpacity = 0f;
                    break;
            }
        }
    }
}

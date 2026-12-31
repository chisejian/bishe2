using System;
using UnityEngine;

namespace RobotV4Runtime
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1200)]
    public sealed class ShoulderBirdMotion : MonoBehaviour
    {
        [Header("小鸟独立动画")]
        [InspectorName("小鸟动画器")] public Animator birdAnimator;
        [InspectorName("机器人根节点")] public Transform robotRoot;
        [Header("肩膀上的原地小跳")]
        [InspectorName("启用小跳")] public bool enableHops = true;
        [InspectorName("最短间隔（秒）"), Min(0.5f)] public float minimumInterval = 5f;
        [InspectorName("最长间隔（秒）"), Min(0.5f)] public float maximumInterval = 9f;
        [InspectorName("跳跃高度（米）"), Range(0f, 0.06f)] public float hopHeight = 0.025f;
        [InspectorName("单次小跳时长（秒）"), Range(0.2f, 0.8f)] public float hopDuration = 0.38f;

        Vector3 restPosition;
        Quaternion restRotation;
        System.Random random;
        float nextHop, hopTime;
        bool hopping, hasRestPose;

        public bool IsHopping => hopping;
        public float CurrentHopHeight { get; private set; }
        public int CompletedHops { get; private set; }

        void OnEnable()
        {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
            hasRestPose = true;
            random = new System.Random(GetInstanceID());
            ScheduleHop();
            if (birdAnimator)
            {
                birdAnimator.applyRootMotion = false;
                birdAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;
            if (!hopping)
            {
                if (enableHops && (nextHop -= dt) <= 0f) HopNow();
                return;
            }
            hopTime += dt;
            float t = Mathf.Clamp01(hopTime / Mathf.Max(0.2f, hopDuration));
            CurrentHopHeight = hopHeight * 4f * t * (1f - t);
            Vector3 up = robotRoot ? robotRoot.TransformVector(Vector3.up) : Vector3.up;
            Vector3 localOffset = transform.parent ? transform.parent.InverseTransformVector(up * CurrentHopHeight) : up * CurrentHopHeight;
            transform.localPosition = restPosition + localOffset;
            transform.localRotation = restRotation * Quaternion.Euler(-2f * Mathf.Sin(t * Mathf.PI * 2f), 0f, 0f);
            if (t >= 1f)
            {
                hopping = false;
                CompletedHops++;
                RestorePose();
                ScheduleHop();
            }
        }

        [ContextMenu("预览：原地小跳（播放模式）")]
        public void HopNow()
        {
            if (!Application.isPlaying || !hasRestPose) return;
            hopTime = 0f;
            hopping = true;
        }

        void ScheduleHop()
        {
            float low = Mathf.Max(0.5f, minimumInterval);
            float high = Mathf.Max(low, maximumInterval);
            nextHop = Mathf.Lerp(low, high, (float)random.NextDouble());
        }

        void RestorePose()
        {
            if (!hasRestPose) return;
            transform.localPosition = restPosition;
            transform.localRotation = restRotation;
            CurrentHopHeight = 0f;
        }
        void OnDisable() { hopping = false; RestorePose(); }
    }
}

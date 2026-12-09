namespace Sergio.Rendering
{
    using UnityEngine;

    [ExecuteAlways]
    public class GlobalWindController : MonoBehaviour
    {
        // =========================
        // GLOBAL
        // =========================
        [Range(0f, 360f)]
        public float GlobalWindDirection = 45f;

        [Header("Wind Noise Texture")]
        public Texture2D WindNoiseTexture;
        public Vector2 WindNoiseTiling = new Vector2(0.02f, 0.02f);

        [Space(5)]
        [Range(0f, 2f)]
        public float GlobalWindStrengthMultiplier = 1f;
        [Range(0f, 2f)]
        public float GlobalWindSpeedMultiplier = 1f;

        // =========================
        // VEGETATION WIND
        // =========================
        [Header("Wind")]
        [Range(0f, 2f)]
        public float Strength = 1f;
        [Range(0f, 2f)]
        public float Speed = 1f;
        [Range(0f, 2f)]
        public float SnapBackStrength = 1f;
        [Range(0f, 2f)]
        public float Variation = 1f;

        // =========================
        // DEBUG / VISUALIZATION
        // =========================
        [Header("Debug Visualization")]
        public bool EnableEditorVisualization = true;
        [Range(0f, 50f)]
        public float GizmoRadius = 3f;
        public Color GizmoColor = Color.cyan;

        // =========================
        // UNITY EVENTS
        // =========================
        void OnEnable()
        {
            ApplyGlobals();
        }

        void OnValidate()
        {
            ApplyGlobals();
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            if (!EnableEditorVisualization) return;
            Gizmos.color = GizmoColor;
            Gizmos.DrawWireSphere(transform.position, GizmoRadius);
        }
#endif


        // =========================
        // PUBLIC (OPTIONAL)
        // =========================
        /// <summary>Call this if you modify values from other scripts at runtime.</summary>
        public void MarkDirty()
        {
            if (!isActiveAndEnabled) return;
            ApplyGlobals();
        }

        // =========================
        // APPLY GLOBALS
        // =========================
        private void ApplyGlobals()
        {
            Shader.SetGlobalFloat("_Global_Wind_Direction", GlobalWindDirection);

            if (WindNoiseTexture != null)
                Shader.SetGlobalTexture("_Wind_Noise_Global", WindNoiseTexture);

            Shader.SetGlobalVector("_Wind_Noise_Tiling_Global", WindNoiseTiling);
            Shader.SetGlobalFloat("_Wind_Strength_Multiplier", Strength * GlobalWindStrengthMultiplier);
            Shader.SetGlobalFloat("_Wind_Speed_Multiplier", Speed * GlobalWindSpeedMultiplier);
            Shader.SetGlobalFloat("_Wind_Snap_Back_Strength_Multiplier", SnapBackStrength * GlobalWindStrengthMultiplier);
            Shader.SetGlobalFloat("_Wind_Directional_Variation_Multiplier", Variation * GlobalWindStrengthMultiplier);
        }
    }
}
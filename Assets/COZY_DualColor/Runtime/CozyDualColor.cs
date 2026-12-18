using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace Gafa.CozyDualColor
{
    // No material instances, renderer traversal or writes to COZY lights.
    [ExecuteAlways, DisallowMultipleComponent]
    [AddComponentMenu("COZY/受光与阴影色彩")]
    public sealed class CozyDualColor : MonoBehaviour
    {
        [Range(0f, 3f), Tooltip("1 保持原样。大于 1 时增强太阳光的色彩。")]
        public float lit = 1.5f;
        [Range(0f,1f)] public float sunRetention = 1f;
        [Range(0f, 3f), Tooltip("1 保持原样。大于 1 时增强环境光和反射的色彩，阴影处最明显。")]
        public float shade = 1.35f;
        public Color shadowColor=new Color(0.34f,0.42f,0.82f,1f);
        public float shadowTintStrength=0.55f, shadowHaloStrength=0.65f;
        public Color haloColor=new Color(1f,0.48f,0.24f,1f);
        public float haloWidth=3f, haloSoftness=0.7f;
        static readonly int Tint=Shader.PropertyToID("_CzShade5"), Glow=Shader.PropertyToID("_CzGlow5"), Shape=Shader.PropertyToID("_CzShape5");
        static Vector4 Pack(Color c,float w)
        {
            if(QualitySettings.activeColorSpace==ColorSpace.Linear)c=c.linear;
            return new Vector4(c.r,c.g,c.b,w);
        }
        [Tooltip("仅对安装时选择适配的 Grass01 生效。关闭后按原来的 Unlit 绘制。")]
        public bool lightGrass = true;
        [HideInInspector] public bool createdByInstaller;

        static readonly int Property = Shader.PropertyToID("_GafaCzDuoV2");
        static readonly int AmbientProperty = Shader.PropertyToID("_GafaCzDuoAmbientV3");
        static CozyDualColor owner;
        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            RenderPipelineManager.beginCameraRendering += BeforeCamera;
            SceneManager.activeSceneChanged -= SceneChanged;
            SceneManager.activeSceneChanged += SceneChanged;
            Apply();
        }
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            SceneManager.activeSceneChanged -= SceneChanged;
            if (owner == this) Clear();
        }
        void SceneChanged(Scene before, Scene after) => Apply();
        void BeforeCamera(ScriptableRenderContext context, Camera camera)
        {
            if (gameObject.scene != SceneManager.GetActiveScene())
            {
                if (owner == this) Clear();
                return;
            }
#if UNITY_EDITOR
            bool preview = camera.cameraType == CameraType.Preview ||
                UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null;
            if (preview)
            {
                Shader.SetGlobalVector(Tint,Vector4.zero); Shader.SetGlobalVector(Glow,Vector4.zero); Shader.SetGlobalVector(Shape,Vector4.zero); Shader.SetGlobalVector(Property, Vector4.zero);
                Shader.SetGlobalVector(AmbientProperty, Vector4.zero);
                return;
            }
#endif
            Apply();
        }
        // Write deltas so a missing or disabled component is exactly neutral.
        public void Apply()
        {
            if (!isActiveAndEnabled || gameObject.scene != SceneManager.GetActiveScene()) return;
            owner = this;
            Shader.SetGlobalVector(Tint,Pack(shadowColor,Mathf.Clamp(shadowTintStrength,0f,1f)));
            Shader.SetGlobalVector(Glow,Pack(haloColor,Mathf.Clamp(shadowHaloStrength,0f,3f)));
            Shader.SetGlobalVector(Shape,new Vector4(Mathf.Clamp(haloWidth,0.5f,12f),Mathf.Clamp(haloSoftness,0f,1f),Mathf.Clamp01(sunRetention),0));
            Shader.SetGlobalVector(Property, new Vector4(Mathf.Clamp(lit, 0f, 3f)-1f,
                Mathf.Clamp(shade, 0f, 3f)-1f, lightGrass ? 1f : 0f, 0f));
            // COZY writes these scene ambient settings as it updates its weather.
            // Standard shader ambient globals are also available as a fallback.
            if (RenderSettings.ambientMode == AmbientMode.Trilight || RenderSettings.ambientMode == AmbientMode.Flat)
            {
                Color sky = RenderSettings.ambientSkyColor;
                Color horizon = RenderSettings.ambientEquatorColor;
                if (RenderSettings.ambientMode == AmbientMode.Flat)
                    sky = horizon = RenderSettings.ambientLight;
                if (QualitySettings.activeColorSpace == ColorSpace.Linear)
                {
                    sky = sky.linear;
                    horizon = horizon.linear;
                }
                Color guide = sky * 0.65f + horizon * 0.35f;
                Shader.SetGlobalVector(AmbientProperty, new Vector4(guide.r, guide.g, guide.b, 1f));
            }
            else Shader.SetGlobalVector(AmbientProperty, Vector4.zero);
        }
        static void Clear()
        {
            owner = null;
            Shader.SetGlobalVector(Tint,Vector4.zero); Shader.SetGlobalVector(Glow,Vector4.zero); Shader.SetGlobalVector(Shape,Vector4.zero); Shader.SetGlobalVector(Property, Vector4.zero);
            Shader.SetGlobalVector(AmbientProperty, Vector4.zero);
        }
    }
}

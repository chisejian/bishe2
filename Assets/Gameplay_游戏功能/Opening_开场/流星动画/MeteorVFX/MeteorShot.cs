using UnityEngine;
using UnityEngine.Rendering;
using DistantLands.Cozy;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Bishe.Effects
{
    [ExecuteAlways, RequireComponent(typeof(Camera)), DefaultExecutionOrder(21000)]
    [AddComponentMenu("特效/流星固定机位")]
    public sealed class MeteorShot : MonoBehaviour
    {
        [InspectorName("流星")] public MeteorWake meteor;
        [InspectorName("月光")] public Transform moon;
        [InspectorName("固定开场取景")] public bool fixedOpeningFrame;
        [InspectorName("落点")] public Vector3 landing;
        [InspectorName("爆炸取景高度")] public float aimHeight = 11f;
        [InspectorName("原开场菜单")] public Canvas openingMenu;
        [InspectorName("机器人菜单相机")] public Camera menuCamera;
        [InspectorName("菜单预览位置")] public Vector3 menuPosition;
        [InspectorName("菜单预览角度")] public Vector3 menuAngles;
        [InspectorName("菜单预览视野")] public float menuFov = 37;
        [InspectorName("撞击震感"), Range(0,2)] public float shake=1;
        const float DriftStart=1.06f, PanStart=4.80f, Arrive=MeteorWake.End;
        // Stay on the menu camera's vertical axis, above the rail and leaves.
        Vector3 Viewpoint => menuPosition+Vector3.up*4.55f;
        Camera lens;
        Vector3 origin;
        Quaternion openingFrame;
        float originalFov, originalNear;
        CanvasGroup reveal;
        CozySatelliteModule satellites;
        Transform drawingSky;
        Vector3 skyOrigin;

        void OnEnable()
        {
            lens = GetComponent<Camera>();
            RememberOrigin();
            RenderPipelineManager.beginCameraRendering += AlignMoon;
            RenderPipelineManager.endCameraRendering += RestoreSky;
#if UNITY_EDITOR
            if (!Application.IsPlaying(gameObject))
            {
                rest=transform.rotation;
                EditorApplication.update += Preview;
                return;
            }
#endif
            UpdateShot();
        }

        // COZY normally centres its satellite orbits around the player camera.
        // Only change the orbit origin for this camera's own render pass.
        void AlignMoon(ScriptableRenderContext context, Camera cam)
        {
            if (cam != lens || !moon || drawingSky) return;
            if (!satellites)
            {
                var weather=moon.GetComponentInParent<CozyWeather>();
                if (weather) satellites=weather.GetComponentInChildren<CozySatelliteModule>();
            }
            if (!satellites || !satellites.satHolder) return;
            drawingSky=satellites.satHolder;
            skyOrigin=drawingSky.position;
            drawingSky.position=transform.position;
        }

        void RestoreSky(ScriptableRenderContext context, Camera cam)
        {
            if (cam != lens || !drawingSky) return;
            drawingSky.position=skyOrigin;
            drawingSky=null;
        }

        void LateUpdate()
        {
            if (Application.IsPlaying(gameObject)) UpdateShot();
        }

        void UpdateShot()
        {
            if(meteor && meteor.isActiveAndEnabled) meteor.DriveGust(landing,Viewpoint);
            if (!meteor || !meteor.isActiveAndEnabled || !moon ||
                meteor.impactSeconds >= MeteorWake.End-.0001f)
            {
                Restore();
                return;
            }
            if (!reveal && openingMenu)
            {
                reveal=openingMenu.gameObject.AddComponent<CanvasGroup>();
                reveal.blocksRaycasts=false;
                reveal.interactable=false;
            }
            if (reveal) reveal.alpha=Mathf.SmoothStep(0,1,1+(meteor.impactSeconds-Arrive)/.65f);
            lens.enabled=true;
            Aim();
        }

        void Restore()
        {
            if (lens) lens.enabled=false;
            if (reveal)
            {
                reveal.alpha=1;
                reveal.interactable=reveal.blocksRaycasts=true;
                Destroy(reveal);
                reveal=null;
            }
        }

        void RememberOrigin()
        {
            origin=transform.position;
            openingFrame=transform.rotation;
            originalFov=lens.fieldOfView;
            originalNear=lens.nearClipPlane;
        }

        // Each impulse starts at zero displacement. Always apply to the
        // undisturbed aim so the tripod returns exactly to its rest angle.
        static Vector3 Kick(float t,float power,float phase)
        {
            if(t<0 || t>=.88f) return Vector3.zero;
            float decay=power*Mathf.Exp(-5.1f*t)*(1-Mathf.SmoothStep(0,1,(t-.57f)/.31f));
            return decay*new Vector3(-2.35f*Mathf.Sin(29*t),
                1.15f*Mathf.Sin(38*t)*Mathf.Cos(phase+t*7),
                .94f*Mathf.Sin(24*t)*Mathf.Sin(phase+.8f));
        }

        // Integral of smoothstep velocity ramps. The lead-in and braking
        // distances can be different without inserting an intermediate stop.
        static float Glide(float u,float start,float brake)
        {
            float area=1-.5f*(start+brake);
            if(u<start){
                float a=u/start;
                return start*a*a*a*(1-.5f*a)/area;
            }
            if(u>1-brake){
                float b=(1-u)/brake;
                return 1-brake*b*b*b*(1-.5f*b)/area;
            }
            return (u-.5f*start)/area;
        }

        // Measure against the original moon framing, never the rotating lens.
        // Signed plane distances give progress along the straight flight even
        // when the camera is already following or the clip is scrubbed.
        float FollowProgress(Quaternion opening,Vector3 eye)
        {
            if(meteor.impactSeconds>=0)return 1;
            var inverse=Quaternion.Inverse(opening);
            Vector3 pod=inverse*(meteor.transform.position-eye);
            Vector3 end=inverse*(landing-eye);
            float halfHeight=Mathf.Tan(originalFov*Mathf.Deg2Rad*.5f);
            // Start a slow pickup before the right third line. Cap the angle
            // on ultrawide displays so the moon still gets its opening hold.
            float right=.64f*halfHeight*Mathf.Min(lens.aspect,1.75f);
            float across=(right*pod.z-pod.x)/Mathf.Max(.001f,right*end.z-end.x);
            // On narrower displays use the moon's horizontal midline as a
            // second cue, leaving space to accelerate before the lower edge.
            float down=-pod.y/Mathf.Max(.001f,-end.y);
            return Mathf.Clamp01(Mathf.Max(across,down));
        }

        public void Aim()
        {
            if (!moon || !meteor) return;
            float t=meteor.impactSeconds;
            Vector3 eye=Viewpoint;
            // Keep stars and pickup timing in the moon's original frame even
            // as the opening composition widens to include the canopy.
            var moonFrame = fixedOpeningFrame ? openingFrame : Quaternion.LookRotation(-moon.forward);
            meteor.SkyGlints(eye,moonFrame,lens.farClipPlane,originalFov);
            float progress=FollowProgress(moonFrame,eye);
            float lead=progress*(1-progress);
            float tilt=Glide(progress+.05f*lead,.39f,.35f);
            float pan=Glide(progress+.22f*lead,.345f,.40f);
            Vector3 from=moonFrame.eulerAngles+new Vector3(22.5f,21f,0);
            Vector3 follow=Quaternion.LookRotation(landing+Vector3.up*aimHeight-eye).eulerAngles;
            var aim=Quaternion.Euler(Mathf.LerpAngle(from.x,follow.x,tilt),
                Mathf.LerpAngle(from.y,follow.y,pan),0);
            var kick=Kick(t,1,.1f)+Kick(t-.265f,.59f,2.57f)+Kick(t-.585f,.33f,4.41f);
            if(t<=DriftStart)
            {
                transform.SetPositionAndRotation(eye,aim*Quaternion.Euler(kick*shake));
                lens.fieldOfView=originalFov+14f*(1-Glide(progress,.4f,.4f));
                lens.nearClipPlane=originalNear;
                return;
            }

            // RobotOpeningSequence resolves its seated pose and wall clearance
            // in LateUpdate. Use that actual camera as the moving end mark.
            bool live=Application.IsPlaying(gameObject) && menuCamera && menuCamera.isActiveAndEnabled;
            Vector3 end=live ? menuCamera.transform.position : menuPosition;
            Quaternion facing=live ? menuCamera.transform.rotation : Quaternion.Euler(menuAngles);
            float fov=live ? menuCamera.fieldOfView : menuFov;
            float near=live ? menuCamera.nearClipPlane : .03f;
            float u=Mathf.InverseLerp(PanStart,Arrive,t);
            float drift=Glide(Mathf.InverseLerp(DriftStart,Arrive,t),.13f,.20f);
            float turn=.09f*drift+.91f*Glide(u,.45f,.34f);
            // Finish lowering the camera before the robot comes into close view.
            float lower=Glide(Mathf.InverseLerp(5.22f,8.24f,t),.36f,.37f);
            Vector3 pos=Vector3.Lerp(eye,end,lower);
            var startAngles=aim.eulerAngles;
            var endAngles=facing.eulerAngles;
            var rot=Quaternion.Euler(Mathf.LerpAngle(startAngles.x,endAngles.x,lower),
                Mathf.LerpAngle(startAngles.y,endAngles.y,turn),0);
            transform.SetPositionAndRotation(pos,turn>=1f ? facing : rot*Quaternion.Euler(kick*shake));
            lens.fieldOfView=Mathf.Lerp(originalFov,fov,lower);
            lens.nearClipPlane=Mathf.Lerp(originalNear,near,lower);
        }

#if UNITY_EDITOR
        void Preview()
        {
            if (!this || !isActiveAndEnabled || EditorApplication.isPlayingOrWillChangePlaymode ||
                !gameObject.scene.IsValid() || EditorUtility.IsPersistent(this)) return;
            bool active=AnimationMode.InAnimationMode() && meteor && meteor.impactSeconds>-MeteorWake.Contact+.0001f;
            if (active) Aim();
            else if (previewing) ResetView();
            previewing=active;
            if (!active) { rest=transform.rotation; RememberOrigin(); }
        }
        void ResetView()
        {
            if(meteor)meteor.ClearGlints();
            transform.SetPositionAndRotation(origin,rest);
            if (lens) { lens.fieldOfView=originalFov; lens.nearClipPlane=originalNear; }
        }
        bool previewing;
        Quaternion rest;
#endif
        void OnDisable()
        {
            if(meteor)meteor.ClearGlints();
            RenderPipelineManager.beginCameraRendering -= AlignMoon;
            RenderPipelineManager.endCameraRendering -= RestoreSky;
            RestoreSky(default,lens);
#if UNITY_EDITOR
            EditorApplication.update-=Preview;
            if (!Application.IsPlaying(gameObject))
            {
                if (previewing) ResetView();
                previewing=false;
                return;
            }
#endif
            Restore();
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace Gafa.CozyDualColor
{
    // No material assets or COZY lights are edited.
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
        // Day keeps the original serialized V7 fields and prefab overrides.
        [System.Serializable]
        public struct Palette
        {
            public float lit,shade,sunRetention,shadowTintStrength,shadowHaloStrength,haloWidth,haloSoftness;
            public Color shadowColor,haloColor;
            public static Palette Mix(Palette a, Palette b, float t)
            {
                t = Mathf.Clamp01(t);
                return new Palette {
                    lit=Mathf.Lerp(a.lit,b.lit,t), shade=Mathf.Lerp(a.shade,b.shade,t),
                    sunRetention=Mathf.Lerp(a.sunRetention,b.sunRetention,t),
                    shadowTintStrength=Mathf.Lerp(a.shadowTintStrength,b.shadowTintStrength,t),
                    shadowHaloStrength=Mathf.Lerp(a.shadowHaloStrength,b.shadowHaloStrength,t),
                    haloWidth=Mathf.Lerp(a.haloWidth,b.haloWidth,t),
                    haloSoftness=Mathf.Lerp(a.haloSoftness,b.haloSoftness,t),
                    shadowColor=Color.Lerp(a.shadowColor,b.shadowColor,t),
                    haloColor=Color.Lerp(a.haloColor,b.haloColor,t)
                };
            }
        }
        public Palette dusk=new Palette {
            lit=2.04f,shade=1.2f,sunRetention=1f,shadowTintStrength=.2f,shadowHaloStrength=.55f,
            haloWidth=3,haloSoftness=.7f,shadowColor=new Color(.49f,.35f,.64f),haloColor=new Color(1,.45f,.18f)
        };
        public Palette night=new Palette {
            lit=1,shade=1,haloWidth=3,haloSoftness=.7f,
            shadowColor=new Color(.22f,.29f,.55f),haloColor=new Color(.48f,.65f,1)
        };
        public GameObject weatherSphere;
        public Palette dawn=new Palette {
            lit=1.45f,shade=1.13f,sunRetention=.8f,shadowTintStrength=.18f,shadowHaloStrength=.32f,
            haloWidth=3,haloSoftness=.7f,shadowColor=new Color(.39f,.44f,.66f),haloColor=new Color(1,.67f,.47f)
        };
        static readonly int RampOn=Shader.PropertyToID("CZY_SkyRampEnabled");
        static readonly int RampRows=Shader.PropertyToID("CZY_SkyRampRows");
        public int From {get;private set;}
        public float Blend {get;private set;}
        public bool SkySync {get;private set;}
        Palette Row(int row,Palette day)
        {
            switch(row){case 0:return night;case 1:return dawn;case 2:return day;default:return dusk;}
        }
        public float Minute {get;private set;}=-1;

        public string ClockIssue {get;private set;}
        public string SourceName => source ? source.name : "";
        Component source;
        GameObject bound;
        float retry;
        static System.Type sphereType;
        static bool searched;
        // Resolve once across asmdefs. COZY can live in Assembly-CSharp or a vendor assembly.
        sealed class Reader
        {
            System.Type type;
            System.Reflection.PropertyInfo prop;
            System.Reflection.FieldInfo field;
            public object Get(object obj,string name)
            {
                if(obj==null)return null;
                if(type!=obj.GetType())
                {
                    type=obj.GetType();
                    const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
                    prop=type.GetProperty(name,flags);
                    field=prop==null ? type.GetField(name,flags) : null;
                }
                return prop!=null ? prop.GetValue(obj) : field?.GetValue(obj);
            }
        }
        readonly Reader moduleRead=new Reader(),timeRead=new Reader(),hourRead=new Reader(),minuteRead=new Reader();
        static bool Live(Component c) => c && c.gameObject.activeInHierarchy && (!(c is Behaviour b)||b.enabled);
        void ResolveClock()
        {
            if(bound!=weatherSphere){source=null;bound=weatherSphere;retry=0;}
            if(Live(source))return;
            source=null;
            if(Time.realtimeSinceStartup<retry)return;
            retry=Time.realtimeSinceStartup+1;
            if(!searched)
            {
                searched=true;
                foreach(var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
                {
                    sphereType=assembly.GetType("DistantLands.Cozy.CozyWeather",false);
                    if(sphereType!=null)break;
                }
            }
            if(weatherSphere)
            {
                source=weatherSphere.GetComponent("CozyWeather");
                if(!source && sphereType!=null)source=weatherSphere.GetComponent(sphereType);
                return;
            }
            if(sphereType==null)return;
            int best=0;
            foreach(var item in UnityEngine.Object.FindObjectsByType(sphereType,FindObjectsSortMode.None))
            {
                var candidate=item as Component;
                if(!Live(candidate))continue;
                int rank=candidate.gameObject.scene==gameObject.scene ? 2 : 1;
                if(rank>best){best=rank;source=candidate;}
                else if(rank==best)source=null;
            }
        }
        float ReadMinute()
        {
            try
            {
                ResolveClock();
                if(!Live(source)){ClockIssue="未找到唯一启用的 COZY，请拖入天气球。";return -1;}
                var module=moduleRead.Get(source,"timeModule") ?? source.GetComponent("CozyTimeModule");
                var time=timeRead.Get(module,"currentTime");
                if(time is float f && f>=0 && f<=1)return Mathf.Repeat(f,1)*1440;
                if(hourRead.Get(time,"hours") is int h && minuteRead.Get(time,"minutes") is int m &&
                    h>=0 && h<24 && m>=0 && m<60)return h*60+m;
                ClockIssue="未读到时间，请检查 COZY 时间模块（Time Module）。";
            }
            catch(System.Exception ex){ClockIssue="COZY 时间读取失败 "+ex.GetType().Name;}
            return -1;
        }
        Palette Current()
        {
            var day=new Palette {lit=this.lit,shade=this.shade,sunRetention=this.sunRetention,
                shadowColor=this.shadowColor,shadowTintStrength=this.shadowTintStrength,
                haloColor=this.haloColor,shadowHaloStrength=this.shadowHaloStrength,
                haloWidth=this.haloWidth,haloSoftness=this.haloSoftness};
            ClockIssue=null;
            // CozySkyGradientRuntime already smooths z. Never smooth it twice.
            Vector4 rows=Shader.GetGlobalVector(RampRows);
            int index=Mathf.FloorToInt(rows.x*4f);
            SkySync=Shader.GetGlobalFloat(RampOn)>.5f && index>=0 && index<=3 &&
                Mathf.Abs(rows.x*4f-index-.5f)<.01f &&
                Mathf.Abs(rows.y*4f-((index+1)%4)-.5f)<.01f && rows.z>=0 && rows.z<=1;
            if(SkySync)
            {
                Minute=-1;
                From=index;
                Blend=rows.z;
            }
            else
            {
                Minute=ReadMinute();
                if(Minute<0){From=2;Blend=0;return day;}
                float phase=Mathf.Repeat(Minute/1440f,1f)*4f;
                From=Mathf.FloorToInt(phase)%4;
                Blend=Mathf.SmoothStep(0f,1f,phase-Mathf.Floor(phase));
            }
            return Palette.Mix(Row(From,day),Row((From+1)%4,day),Blend);
        }
        static readonly int Tint=Shader.PropertyToID("_CzShade5"), Glow=Shader.PropertyToID("_CzGlow5"), Shape=Shader.PropertyToID("_CzShape5");
        static Vector4 Pack(Color c,float w)
        {
            if(QualitySettings.activeColorSpace==ColorSpace.Linear)c=c.linear;
            return new Vector4(c.r,c.g,c.b,w);
        }
        [Tooltip("仅对安装时选择适配的 Grass01 生效。关闭后按原来的 Unlit 绘制。")]
        public bool lightGrass = true;
        public bool syncFlatKit = true;
        [HideInInspector] public bool createdByInstaller;

        static readonly int Property = Shader.PropertyToID("_GafaCzDuoV2");
        static readonly int AmbientProperty = Shader.PropertyToID("_GafaCzDuoAmbientV3");
        static CozyDualColor owner;
        // The two water materials share URP/Lit. Override only the plugin values during rendering.
        sealed class WaterSlot
        {
            public Renderer renderer;
            public Material water;
            public int slot;
            public MaterialPropertyBlock prior=new MaterialPropertyBlock(),block=new MaterialPropertyBlock();
            public bool applied;
        }
        readonly System.Collections.Generic.List<WaterSlot> waterSlots=new System.Collections.Generic.List<WaterSlot>();
        readonly System.Collections.Generic.List<Material> shared=new System.Collections.Generic.List<Material>();
        public int WaterCount=>waterSlots.Count;
        static bool Water(Material m)
        {
            if(!m)return false;
            string n=m.name;
            return n=="Water01" || n=="Water02" || n=="Water01 (Instance)" || n=="Water02 (Instance)";
        }
        public void FindWater()
        {
            ReleaseWater();
            waterSlots.Clear();
            if(!isActiveAndEnabled || gameObject.scene!=SceneManager.GetActiveScene())return;
            foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(!r || !r.gameObject.scene.isLoaded)continue;
                r.GetSharedMaterials(shared);
                for(int i=0;i<shared.Count;i++)
                    if(Water(shared[i])) waterSlots.Add(new WaterSlot{renderer=r,water=shared[i],slot=i});
            }
            shared.Clear();
        }
        void ProtectWater(ScriptableRenderContext context,System.Collections.Generic.List<Camera> cameras)
        {
            if(gameObject.scene!=SceneManager.GetActiveScene())return;
            foreach(var item in waterSlots)
            {
                var r=item.renderer;
                if(!r || item.applied)continue;
                r.GetSharedMaterials(shared);
                if(item.slot>=shared.Count || shared[item.slot]!=item.water)continue;
                r.GetPropertyBlock(item.prior,item.slot);
                if(item.prior.isEmpty)r.GetPropertyBlock(item.block);
                else r.GetPropertyBlock(item.block,item.slot);
                item.block.SetVector(Property,Vector4.zero);
                item.block.SetVector(Tint,Vector4.zero);
                item.block.SetVector(Glow,Vector4.zero);
                item.block.SetVector(Shape,Vector4.zero);
                item.block.SetVector(AmbientProperty,Vector4.zero);
                r.SetPropertyBlock(item.block,item.slot);
                item.applied=true;
            }
            shared.Clear();
        }
        void EndWater(ScriptableRenderContext context,System.Collections.Generic.List<Camera> cameras)=>ReleaseWater();
        void ReleaseWater()
        {
            foreach(var item in waterSlots)
            {
                if(!item.applied)continue;
                item.applied=false;
                if(!item.renderer)continue;
                item.renderer.GetSharedMaterials(shared);
                if(item.slot<shared.Count)
                    item.renderer.SetPropertyBlock(item.prior.isEmpty?null:item.prior,item.slot);
            }
            shared.Clear();
        }
        void WaterScene(Scene scene,LoadSceneMode mode)=>FindWater();
        void OnEnable()
        {
            FindWater();
            RenderPipelineManager.beginContextRendering+=ProtectWater;
            RenderPipelineManager.endContextRendering+=EndWater;
            SceneManager.sceneLoaded+=WaterScene;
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
            RenderPipelineManager.beginContextRendering-=ProtectWater;
            RenderPipelineManager.endContextRendering-=EndWater;
            SceneManager.sceneLoaded-=WaterScene;
            ReleaseWater();
            if (owner == this) Clear();
        }
        void SceneChanged(Scene before, Scene after) {FindWater();Apply();}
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
            var palette=Current();
            Shader.SetGlobalVector(Tint,Pack(palette.shadowColor,Mathf.Clamp(palette.shadowTintStrength,0f,1f)));
            Shader.SetGlobalVector(Glow,Pack(palette.haloColor,Mathf.Clamp(palette.shadowHaloStrength,0f,3f)));
            Shader.SetGlobalVector(Shape,new Vector4(Mathf.Clamp(palette.haloWidth,0.5f,12f),Mathf.Clamp(palette.haloSoftness,0f,1f),Mathf.Clamp01(palette.sunRetention),0));
            Shader.SetGlobalVector(Property, new Vector4(Mathf.Clamp(palette.lit, 0f, 3f)-1f,
                Mathf.Clamp(palette.shade, 0f, 3f)-1f, lightGrass ? 1f : 0f, syncFlatKit ? 1f : 0f));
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

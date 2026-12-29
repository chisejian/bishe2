using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Bishe.Effects
{
    [ExecuteAlways, DisallowMultipleComponent, DefaultExecutionOrder(500)]
    [AddComponentMenu("特效/流星拖尾")]
    public sealed class MeteorWake : MonoBehaviour
    {
        [InspectorName("拖尾时长（秒）"), Range(.1f, .85f)] public float duration = .46f;
        [InspectorName("拖尾宽度"), Range(.3f, 2f)] public float width = 1;
        [InspectorName("星屑数量 / 秒"), Range(0, 360)] public int density = 195;
        [InspectorName("星屑扩散"), Range(0, 2)] public float spread = 1;
        [InspectorName("亮度"), Range(0, 4)] public float brightness = 1;
        [InspectorName("流星头部")] public Color sun = new Color(1,.85f,.54f);
        [InspectorName("光带")] public Color ice = new Color(.23f,.76f,1);
        [InspectorName("尾端")] public Color tip = new Color(.48f,.34f,1);
        [InspectorName("发光着色器")] public Shader glow;
        [InspectorName("预览动画")] public AnimationClip previewClip;
        [InspectorName("星空闪烁亮度"), Range(0,2)] public float twinkleGain=1;
        [InspectorName("落地前起燃（秒）"), Range(0,2.5f)] public float entrySeconds=2.04f;
        [Header("落地爆炸")]
        [InspectorName("爆炸范围"), Range(.25f, 2.5f)] public float blastScale = 1;
        [InspectorName("爆炸亮度"), Range(0, 3)] public float blastGain = 1;
        [InspectorName("火星数量"), Range(0, 220)] public int sparkCount = 134;
        [Header("落地白烟")]
        [InspectorName("落地后延迟（秒）"), Range(.05f, 4.5f)] public float smokeDelay = 3f;
        [InspectorName("主烟柱")] public UnityEngine.VFX.VisualEffect mainSmoke;
        [InspectorName("副烟柱")] public UnityEngine.VFX.VisualEffect sideSmoke;
        // Signed seconds from impact. Camera, flight, burst and VFX share one clock.
        // Build the wake off camera before the head crosses the right edge.
        public const float Hold = 2f, Flight = 2.5f, Launch = 1.25f;
        public const float Contact = Hold+Flight, End = 10.5f;
        [HideInInspector] public float impactSeconds = -Contact;

        struct Sample
        {
            public Vector3 p;
            public double t;
            public Sample(Vector3 pos, double time) { p = pos; t = time; }
        }

        readonly List<Sample> path = new List<Sample>(180);
        readonly ParticleSystem.Particle[] dots = new ParticleSystem.Particle[420];
        readonly Material[] materials = new Material[15];
        MeshRenderer nucleus, hull, airborne;
        bool wasHidden, hullHidden, showingPod;
        ParticleSystem grit, leaves;
        MeteorGust gust;
        ParticleSystem twinkles;
        MeshRenderer sheath;
        Mesh tongues;
        ParticleSystem wave, flash, sparks, cinders, debris;
        MeshRenderer fire;
        Mesh billows;
        Light burstLight;
        bool impacted, finished;
        GameObject root;
        LineRenderer trail;
        ParticleSystem dust, star;
        float Diameter => Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.x));

        GameObject Part(string label, Transform parent)
        {
            var go = new GameObject(label) { layer = gameObject.layer };
            if (parent) go.transform.SetParent(parent, false);
            else if (go.scene != gameObject.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,gameObject.scene);
            go.hideFlags = HideFlags.HideAndDontSave;
            return go;
        }

        void Style(Renderer r, int kind)
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.sharedMaterial = materials[kind];
        }

        ParticleSystem Particles(string label, int kind, int limit)
        {
            var ps = Part(label, root.transform).AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = limit;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.maxParticleSize = 1.5f;
            Style(r, kind);
            ps.Play(false);
            ps.Pause(false);
            return ps;
        }

        void Build()
        {
            // Keep editor selection outlines off the transparent billboard quads.
            root = Part("流星 · 临时渲染", null);
            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = new Material(glow) { hideFlags = HideFlags.HideAndDontSave };
                materials[i].SetFloat("_Kind", i);
            }
            trail = root.AddComponent<LineRenderer>();
            Style(trail, 0);
            trail.useWorldSpace = true;
            trail.alignment = LineAlignment.View;
            trail.textureMode = LineTextureMode.Stretch;
            trail.positionCount = 0;
            trail.widthCurve = AnimationCurve.EaseInOut(0,1,1,.48f);
            dust = Particles("金色碎光",14,dots.Length);
            var flecks=dust.GetComponent<ParticleSystemRenderer>();
            flecks.renderMode=ParticleSystemRenderMode.Stretch;
            flecks.lengthScale=1.75f;
            flecks.velocityScale=.026f;
            flecks.minParticleSize=0;
            // The open hatch exposes the reverse side of the original shell.
            materials[13].SetFloat("_Cull",(int)CullMode.Off);
            materials[13].SetFloat("_Dst",(int)BlendMode.Zero);
            materials[13].SetFloat("_WriteDepth",1);
            materials[13].renderQueue=2491;
            star = Particles("星芒", 2, 1);
            twinkles = Particles("月边闪星",9,100);
            materials[10].SetFloat("_Dst",0);
            materials[10].SetFloat("_WriteDepth",1);
            materials[10].SetFloat("_Cull",(int)CullMode.Back);
            materials[10].renderQueue=2489;
            for(int j=11;j<=12;j++){
                materials[j].SetFloat("_Dst",(int)BlendMode.OneMinusSrcAlpha);
                materials[j].renderQueue=3028+j;
            }
            var hot=Part("大气摩擦 · 焰鞘",root.transform);
            tongues=BuildSheath();
            hot.AddComponent<MeshFilter>().sharedMesh=tongues;
            sheath=hot.AddComponent<MeshRenderer>();
            Style(sheath,8);
            sheath.enabled=false;
            impacted = false;
            finished = false;
        }

        // A fixed star field around the moon. Each glint has its own period,
        // colour and phase. No reseeding or following the meteor's pan.
        public void SkyGlints(Vector3 eye,Quaternion sky,float farClip,float fov)
        {
            if(!twinkles)return;
            float sec=impactSeconds+Contact;
            float fade=1-Mathf.SmoothStep(0,1,(sec-Hold+.02f)/.85f);
            if(fade<=0 || twinkleGain<=0)
            {
                if(twinkles.particleCount>0)twinkles.SetParticles(dots,0);
                return;
            }
            materials[9].SetFloat("_Gain",twinkleGain);
            float depth=Mathf.Min(330,farClip*.72f);
            float scale=depth*Mathf.Tan(fov*Mathf.Deg2Rad*.5f);
            int n=0;
            for(uint i=0;i<79;i++)
            {
                uint k=13000+i*8;
                float x=(Noise(k)-.5f)*2.55f, y=(Noise(k+1)-.5f)*2.02f;
                // Follow the opening between the two banks of COZY clouds.
                if(x*x+y*y<.026f || x<-.73f-.56f*Mathf.Max(0,y) ||
                    x>.39f+.31f*Mathf.Max(0,y)+.39f*y*y)continue;
                float pulse=.5f+.5f*Mathf.Cos(6.283185f*(Noise(k+2)+sec*(.44f+.57f*Noise(k+3))));
                pulse=pulse*pulse*pulse*pulse;
                var tint=Color.Lerp(new Color(.48f,.74f,1),new Color(1,.89f,.69f),Noise(k+4));
                tint.a=fade*(.075f+pulse*.92f)*(.42f+.58f*Noise(k+5));
                float extent=scale*(.014f+.025f*Noise(k+6))*(1+.82f*pulse);
                dots[n++]=Dot(eye+sky*new Vector3(x*scale,y*scale,depth),extent,tint,Noise(k+7)*24-12);
            }
            twinkles.SetParticles(dots,n);
        }

        public void ClearGlints()
        {
            if(twinkles)twinkles.SetParticles(dots,0);
        }

        // The first band is attached to the heat shield. The other two
        // bands are short-lived curls that peel away and ride the slipstream.
        static Mesh BuildSheath()
        {
            const int count=11,steps=48;
            var vertices=new List<Vector3>();
            var data=new List<Vector4>();
            var triangles=new List<int>();
            for(int i=0;i<3*count;i++)
            {
                float a=(i%count)*2*Mathf.PI/count+(i/count)*2.39996323f;
                float seed=Noise((uint)i+375);
                if(i>=count)seed=-1-seed;
                for(int j=0;j<=steps;j++)
                {
                    int p=vertices.Count;
                    for(int side=-1;side<=1;side+=2)
                    {
                        vertices.Add(Vector3.zero);
                        data.Add(new Vector4((float)j/steps,side,a,seed));
                    }
                    if(j==steps)break;
                    triangles.Add(p);triangles.Add(p+2);triangles.Add(p+1);
                    triangles.Add(p+1);triangles.Add(p+2);triangles.Add(p+3);
                }
            }
            var mesh=new Mesh{name="救生舱 · 分流火焰",hideFlags=HideFlags.HideAndDontSave};
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,data);
            mesh.SetTriangles(triangles,0,false);
            mesh.bounds=new Bounds(Vector3.forward*6,new Vector3(12,12,18));
            mesh.UploadMeshData(true);
            return mesh;
        }

        void PrepareImpact()
        {
            if (fire) return;
            // Opaque fire surfaces occlude one another, even from the side.
            materials[3].SetFloat("_Dst", (int)BlendMode.Zero);
            materials[3].SetFloat("_WriteDepth", 1);
            materials[3].SetFloat("_Cull", (int)CullMode.Back);
            materials[3].renderQueue = 2490;
            materials[4].renderQueue = 3037;
            materials[7].SetFloat("_Dst", (int)BlendMode.OneMinusSrcAlpha);
            materials[7].renderQueue = 3039;
            debris = Particles("飞石", 7, 124);
            grit = Particles("风压 · 尘浪",11,144);
            leaves = Particles("风压 · 碎叶",12,180);
            var body = Part("翻卷火焰",root.transform);
            billows = BuildBillows();
            body.AddComponent<MeshFilter>().sharedMesh = billows;
            fire = body.AddComponent<MeshRenderer>();
            Style(fire,3);
            materials[6].SetFloat("_Dst", (int)BlendMode.OneMinusSrcAlpha);
            wave = Particles("冲击环", 4, 1);
            wave.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            flash = Particles("闪光", 5, 1);
            sparks = Particles("飞溅火星", 6, 220);
            var streak = sparks.GetComponent<ParticleSystemRenderer>();
            streak.renderMode = ParticleSystemRenderMode.Stretch;
            streak.velocityScale = .115f;
            streak.lengthScale = 1.1f;
            cinders = Particles("余烬", 1, 280);
            burstLight = Part("瞬时火光",root.transform).AddComponent<Light>();
            burstLight.type = LightType.Point;
            burstLight.shadows = LightShadows.None;
            burstLight.color = new Color(1,.54f,.19f);
            burstLight.enabled = false;
        }

        void ClearImpact()
        {
            if (!fire) return;
            fire.enabled=false;
            grit.SetParticles(dots,0);
            leaves.SetParticles(dots,0);
            debris.SetParticles(dots,0);
            wave.SetParticles(dots,0);
            flash.SetParticles(dots,0);
            sparks.SetParticles(dots,0);
            cinders.SetParticles(dots,0);
            burstLight.enabled = false;
        }

        GameObject mainPreview, sidePreview;

        void SetSmoke(UnityEngine.VFX.VisualEffect source, ref GameObject preview, bool show)
        {
#if UNITY_EDITOR
            // Animation scrubbing must never save an active smoke emitter into the scene.
            if (!Application.IsPlaying(gameObject))
            {
                if (!show || !source)
                {
                    Release(preview);
                    preview = null;
                }
                else if (!preview)
                {
                    preview = Instantiate(source.gameObject, source.transform.parent, false);
                    preview.hideFlags = HideFlags.HideAndDontSave;
                    preview.SetActive(true);
                }
                return;
            }
#endif
            if (source && source.gameObject.activeSelf != show)
                source.gameObject.SetActive(show);
        }

        void SyncSmoke(bool show)
        {
            SetSmoke(mainSmoke, ref mainPreview, show);
            SetSmoke(sideSmoke, ref sidePreview, show);
        }

        bool ShowImpact()
        {
            if(impactSeconds<Launch-Contact-.0001f || impactSeconds>=-.0001f) RestoreBody();
            float delay = fasterOpening ? smokeDelay * .5f : smokeDelay;
            SyncSmoke(impactSeconds + .0001f >= delay);
            if (impactSeconds < Launch-Contact-.0001f)
            {
                if (!root) Build();
                if (impacted) ClearImpact();
                impacted = finished = false;
                trail.enabled = false;
                sheath.enabled = false;
                trail.positionCount = 0;
                star.SetParticles(dots,0);
                dust.SetParticles(dots,0);
                path.Clear();
                return true;
            }
            if (impactSeconds < -.0001f)
            {
                if (impacted) ClearImpact();
                impacted = false;
                finished = false;
                return false;
            }
            if (!root) Build();
            if (!impacted)
            {
                trail.enabled = false;
                sheath.enabled = false;
                trail.positionCount = 0;
                star.SetParticles(dots,0);
                dust.SetParticles(dots,0);
                path.Clear();
                impacted = true;
            }
            if (impactSeconds >= 6f || blastGain <= 0)
            {
                // Keep the paused systems ready for the next animation seek.
                if (!finished) { ClearImpact(); finished = true; }
                return true;
            }
            finished = false;
            PrepareImpact();
            // Accelerate all parts together, including the light and shader motion.
            float u = Mathf.Clamp01(impactSeconds / 3f);
            float t = 1.5f*u*(.30f+.70f*u);
            float s = Diameter*blastScale;
            Vector3 center = transform.position;
            root.transform.position = center;
            for (int i=1;i<materials.Length;i++)
            {
                materials[i].SetFloat("_Gain",blastGain);
                materials[i].SetFloat("_Phase",t);
            }
            if(impactSeconds>=3f)
            {
                if(fire.enabled || wave.particleCount+grit.particleCount+leaves.particleCount+
                    sparks.particleCount+debris.particleCount+flash.particleCount>0)ClearImpact();
                DrawAfterglow(center,s,0);
                return true;
            }
            float pulse = Mathf.Exp(-t*12f);
            burstLight.enabled = t < .9f;
            burstLight.range = 15*s;
            burstLight.intensity = (64*Mathf.Exp(-8*t) + 10*Mathf.Clamp01(1-t/.9f))*blastGain;
            burstLight.transform.position = center+Vector3.up*s*(1.5f+3*t);
            dots[0] = Dot(center+Vector3.up*s*.7f,s*(18+12*(1-pulse)),new Color(1,1,1,pulse*.68f),0);
            float glowAge = Mathf.Clamp01(t/.78f);
            dots[1] = Dot(center+Vector3.up*s*(1+4*t),s*(7+6*(1-pulse)),
                new Color(1,1,1,.025f*(1-glowAge*glowAge)),0);
            flash.SetParticles(dots,t<.78f ? 2 : 0);
            PressureFront(center,s,Mathf.Max(0,impactSeconds));

            DrawBillows(center,s,t);

            // Fast fragments decelerate in air, arc downwards and cool.
            int n=0;
            for(uint i=0;i<Mathf.Min(220,sparkCount/2);i++)
            {
                uint seed=400+i*9;
                float age=t/(.33f+1.15f*Noise(seed+1));
                if(age>=1)continue;
                float a=6.283185f*Noise(seed);
                float h=.08f+.91f*Noise(seed+2);
                float speed=15+Noise(seed+3)*30;
                float horizontal=Mathf.Sqrt(1-h*h);
                Vector3 v=new Vector3(horizontal*Mathf.Cos(a),h,horizontal*Mathf.Sin(a))*speed;
                float drag=Mathf.Exp(-2.3f*t);
                Vector3 offset=v*((1-drag)/2.3f)-Vector3.up*(5.1f*t*t);
                if(offset.y<-.15f) continue;
                var tint=Color.Lerp(new Color(1,.91f,.47f),new Color(1,.18f,.025f),Mathf.Clamp01(age*1.4f));
                tint.a=(1-age*age)*(.84f+.16f*Noise(seed+4));
                float sz=s*(.085f+Noise(seed+5)*.225f)*(1-.53f*age);
                dots[n]=Dot(center+s*offset,sz,tint,0);
                dots[n++].velocity=s*(v*drag-Vector3.up*(10.2f*t));
            }
            sparks.SetParticles(dots,n);
            int tips=n;
            for(int i=0;i<tips;i++) dots[i].startSize*=.95f;
            for(uint i=0;i<24;i++)
            {
                uint seed=3000+i*5;
                float age=t/(.6f+Noise(seed)*.9f);
                if(age>=1)continue;
                float a=Noise(seed+1)*6.283185f;
                var p=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*((1-pulse)*Noise(seed+2)*5.4f);
                p.y=(.3f+Noise(seed+3)*8.5f)*Mathf.Sqrt(t);
                var col=new Color(1,.38f+.42f*Noise(seed+4),.064f,(1-age)*(.72f+.27f*Mathf.Sin(23*t+a)));
                dots[n++]=Dot(center+p*s,s*(.18f+.24f*Noise(seed+4)),col,a*55);
            }
            // Peel off small hot flecks as the rolling outer skin breaks up.
            for(uint i=0;i<76;i++)
            {
                uint k=8500+5*i;
                float age=(t-.48f-.65f*Noise(k))/.36f;
                if(age<0 || age>=1) continue;
                float a=6.283185f*Noise(k+1);
                float h=Noise(k+2);
                var p=Radial(a)*(6.8f-3.4f*h+age*(2+2*Noise(k+3)));
                p.y=1.8f+8.7f*h+age*(4-2.7f*age);
                float flare=Mathf.Sin(Mathf.PI*age);
                var tint=new Color(1,.56f-.31f*age,.048f,flare);
                dots[n++]=Dot(center+p*s,s*(.12f+.24f*Noise(k+4))*flare,tint,a*55);
            }
            DrawAfterglow(center,s,n);
            return true;
        }

        void DrawAfterglow(Vector3 center,float s,int n)
        {
            float sec=impactSeconds;
            float fade=1-Mathf.SmoothStep(0,1,(sec-3.15f)/2.85f);
            if(sec>=2.35f){
                burstLight.enabled=fade>0;
                burstLight.range=12*s;
                burstLight.transform.position=center+Vector3.up*2*s;
                burstLight.intensity=fade*blastGain*Mathf.SmoothStep(0,1,(sec-2.35f)/.56f)*(3.8f+.54f*Mathf.Sin(sec*13));
            }
            for(uint i=0;i<112;i++)
            {
                uint k=29000+7*i;
                float age=(sec-1.97f-Noise(k)*2.1f)/(1.55f+1.52f*Noise(k+1));
                if(age<=0 || age>=1)continue;
                float a=i*2.4f;
                var p=Radial(a+age*.65f)*(1.2f+Noise(k+2)*6+age*1.4f);
                p.y=.6f+age*(5+Noise(k+3)*10);
                p.x+=age*age*2.8f;
                float strength=fade*Mathf.Sin(Mathf.PI*age)*(.75f+.22f*Mathf.Sin(i+sec*11));
                dots[n++]=Dot(center+p*s,s*(.12f+.24f*Noise(k+4)),new Color(1,.33f+.36f*Noise(k+5),.065f,strength),a);
            }
            cinders.SetParticles(dots,n);
        }

        // The pressure front travels faster than the stylized fireball.
        void PressureFront(Vector3 center,float s,float sec)
        {
            float radius=MeteorGust.Radius(sec);
            float opacity=1-Mathf.SmoothStep(0,1,(radius-6)/39);
            dots[0]=Dot(center+Vector3.up*(1.4f+.8f*sec),2.38f*radius,
                new Color(1,1,1,opacity*.92f),0);
            wave.SetParticles(dots,opacity>0 ? 1:0);
            int n=0;
            for(uint i=0;i<128;i++){
                uint k=30000+7*i;
                float age=sec-.013f-.13f*Noise(k);
                if(age<0 || age>1.52f) continue;
                float a=i*2.39996f;
                float r=MeteorGust.Radius(age)*(.63f+.35f*Noise(k+1));
                float puff=Mathf.Clamp01(age*6)*(1-Mathf.SmoothStep(0,1,(age-.22f)/1.3f));
                float h=.15f+age*(1.3f+Noise(k+2)*4.1f);
                float extent=(1.1f+Noise(k+3)*2.3f)*s*Mathf.Clamp01(age*9);
                dots[n++]=Dot(center+Radial(a)*r+Vector3.up*h,extent,
                    new Color(1,1,1,puff*(.23f+.54f*Noise(k+4))),i*67+age*104);
            }
            grit.SetParticles(dots,n);
            n=0;
            for(uint i=0;i<165;i++){
                uint k=47000+i*8;
                var outwards=Radial(i*2.39996f);
                float d=8+Noise(k)*26;
                float age=sec-MeteorGust.Arrival(d);
                float span=.73f+Noise(k+1)*1.44f;
                if(age<0 || age>span)continue;
                float u=age/span;
                float radiusNow=d+(6+Noise(k+2)*9)*(1-Mathf.Exp(-3*age));
                var p=outwards*radiusNow+Vector3.Cross(Vector3.up,outwards)*Mathf.Sin(7*age+i);
                p.y=1+7*Noise(k+3)+(6+Noise(k+4)*9)*4*u*(1-u)-u*4;
                var col=Color.Lerp(new Color(.075f,.11f,.027f),new Color(.72f,.46f,.11f),Noise(k+5));
                col.a=Mathf.Clamp01(age*9)*Mathf.Clamp01(4-4*u);
                dots[n++]=Dot(center+p,(.19f+.54f*Noise(k+6))*s*(.68f+.28f*Mathf.Sin(age*19+i)),col,i*47+age*693);
            }
            leaves.SetParticles(dots,n);
        }

        static Vector3 Radial(float a) => new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));

        // Shared topology. Each lobe carries its own radial frame, parent
        // plume dimensions and orbit. The shader rolls it using the clip clock.
        static Mesh BuildBillows()
        {
            var vertices=new List<Vector3>(32000);
            var frames=new List<Vector4>(32000);
            var plumes=new List<Vector4>(32000);
            var orbits=new List<Vector4>(32000);
            var indices=new List<int>(180000);
            void Lobe(int rings, Vector4 frame, Vector4 plume, Vector4 orbit)
            {
                int first=vertices.Count, sides=rings*2;
                for(int y=0;y<=rings;y++)
                {
                    float v=Mathf.PI*((float)y/rings-.5f);
                    float r=y==0 || y==rings ? 0 : Mathf.Cos(v);
                    for(int i=0;i<sides;i++)
                    {
                        float a=2*Mathf.PI*i/sides;
                        vertices.Add(new Vector3(r*Mathf.Cos(a),Mathf.Sin(v),r*Mathf.Sin(a)));
                        frames.Add(frame);
                        plumes.Add(plume);
                        orbits.Add(orbit);
                        if(y==rings)continue;
                        int p=first+y*sides+i, q=first+y*sides+(i+1)%sides;
                        if(y>0){indices.Add(p); indices.Add(p+sides); indices.Add(q);}
                        if(y+1<rings){indices.Add(q); indices.Add(p+sides); indices.Add(q+sides);}
                    }
                }
            }
            void Ring(int count, int level, float radius, float height, float size, float phase)
            {
                for(int j=0;j<count;j++)
                {
                    uint k=(uint)(level*1000+11*j+1);
                    float a=phase+(j+.23f*Noise(k))*2*Mathf.PI/count;
                    var frame=new Vector4(Mathf.Cos(a),Mathf.Sin(a),level,Noise(k+1));
                    var plume=new Vector4(radius*(.88f+.22f*Noise(k+2)),height*(.82f+.34f*Noise(k+3)),
                        size*(.87f+.23f*Noise(k+4)),Noise(k+5));
                    Lobe(level<2?13:10,frame,plume,new Vector4(1,0,0,0));
                    // A tapered tongue runs around the outside of each vortex.
                    if(level!=2 || j%2==0) Lobe(12,frame,plume,new Vector4(-1,0,0,0));
                    for(int i=0;i<(level==2?2:3);i++)
                    {
                        float b=i*2.095f+Noise(k+6)*3;
                        float z=.49f*Mathf.Sin(1.6f*b);
                        Lobe(9,frame,plume,new Vector4(.45f+.24f*Noise(k+7+(uint)i),
                            .81f*Mathf.Cos(b),.81f*Mathf.Sin(b),z));
                    }
                }
            }
            Ring(5,0,1.65f,7.1f,2.85f,.1f);
            Ring(9,1,5.3f,3.85f,2.38f,.34f);
            Ring(12,2,7.02f,1.04f,1.48f,.22f);
            Ring(4,3,1.55f,2.83f,3.4f,.61f);
            // Tapered streaks burst in all directions from the crater.
            for(uint i=0;i<42;i++){
                float a=i*2.4f;
                var axis=new Vector4(Mathf.Cos(a),Mathf.Sin(a),4,Noise(i+660));
                Lobe(6,axis,new Vector4(7+Noise(i+701)*4.4f,.18f+1.13f*Noise(i+810),
                    .036f+.14f*Noise(i+909),Noise(i+978)),Vector4.zero);
            }
            var mesh=new Mesh { name="流星 · 立体爆燃",hideFlags=HideFlags.HideAndDontSave };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,frames);
            mesh.SetUVs(1,plumes);
            mesh.SetUVs(2,orbits);
            mesh.SetTriangles(indices,0,false);
            mesh.bounds=new Bounds(Vector3.up*7,new Vector3(34,26,34));
            mesh.UploadMeshData(true);
            return mesh;
        }

        void DrawBillows(Vector3 center, float s, float t)
        {
            fire.enabled=t<1.48f;
            fire.transform.localScale=Vector3.one*s;
            int n=0;
            for(uint i=0;i<56;i++)
            {
                uint k=7200+i*7;
                float dt=t-.085f*Noise(k);
                if(dt<0) continue;
                float speed=8+Noise(k+1)*19;
                float y=dt*(speed-15.8f*dt);
                if(y<0) continue;
                var p=Radial(i*2.4f)*(2.1f+10.3f*Noise(k+2))*(1-Mathf.Exp(-3.2f*dt));
                p.y=y;
                float size=.072f+.43f*Mathf.Pow(Noise(k+3),4);
                float opacity=Mathf.Clamp01((1.43f-t)*6);
                dots[n++]=Dot(center+s*p,size*s,new Color(Noise(k+4),Noise(k+5),0,opacity),
                    i*133+dt*(Noise(k+6)-.5f)*1500);
            }
            debris.SetParticles(dots,n);
        }

        static void Release(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        // A tumbling capsule keeps spinning through contact. Drive the pose
        // from the shot clock so a backwards seek retraces the same motion.
        Quaternion PodPose(float t,Quaternion wake)
        {
            float pitch=t*(251+29*t)+12*Mathf.Sin(4.9f*t);
            float spin=t*(142+16*t)+8*Mathf.Sin(6.4f*t);
            float bank=19*Mathf.Sin(t*3.27f)+8*Mathf.Sin(t*5.86f);
            var transverse=wake*new Vector3(.31f,.93f,-.18f);
            return Quaternion.AngleAxis(bank,wake*Vector3.right)
                *Quaternion.AngleAxis(pitch,transverse)
                *hull.transform.rotation*Quaternion.AngleAxis(spin,Vector3.forward);
        }

        // Borrow just the visible hull. Never move the scene prefab, its
        // collision geometry, the seated passenger or the smoke emitters.
        void DrawPod(Quaternion wake)
        {
            if(!airborne)
            {
                var parent=mainSmoke ? mainSmoke.transform.parent : null;
                var pod=parent ? parent.Find("坠落仓_烧蚀材质") : null;
                if(!pod || !TryGetComponent(out nucleus))return;
                foreach(var r in pod.GetComponentsInChildren<MeshRenderer>())
                    if(r.enabled && r.sharedMaterial && r.TryGetComponent(out MeshFilter filter) && filter.sharedMesh)
                    {
                        hull=r;
                        var go=Part("救生舱 · 再入",root.transform);
                        go.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                        airborne=go.AddComponent<MeshRenderer>();
                        Style(airborne,13);
                        materials[13].SetTexture("_HullMap",r.sharedMaterial.mainTexture);
                        break;
                    }
            }
            if(!hull || !airborne || !nucleus)return;
            if(!showingPod)
            {
                wasHidden=nucleus.forceRenderingOff;
                hullHidden=hull.forceRenderingOff;
                nucleus.forceRenderingOff=hull.forceRenderingOff=true;
                airborne.enabled=showingPod=true;
            }
            // Keep the mass centre on the trajectory despite the offset FBX pivot.
            float t=impactSeconds;
            var rotation=PodPose(t,wake);
            // The windward shoulder changes with attitude. At the tips the
            // plume still carries the orientation from 160 ms earlier.
            var inverse=Quaternion.Inverse(wake);
            var nose=inverse*(rotation*Vector3.forward);
            var lag=inverse*(PodPose(t-.16f,wake)*Vector3.forward);
            materials[8].SetVector("_Attitude",new Vector4(nose.x,nose.y,lag.x,lag.y));
            var scale=hull.transform.lossyScale*(1+.23f*Mathf.SmoothStep(0,1,-t/.75f));
            var bounds=hull.localBounds;
            var center=bounds.center-Vector3.forward*(.20f*bounds.extents.z);
            airborne.transform.localScale=scale;
            airborne.transform.localRotation=rotation;
            airborne.transform.localPosition=-(rotation*Vector3.Scale(center,scale));
        }

        void RestoreBody()
        {
            if(!showingPod)return;
            if(nucleus)nucleus.forceRenderingOff=wasHidden;
            if(hull)hull.forceRenderingOff=hullHidden;
            if(airborne)airborne.enabled=false;
            showingPod=false;
        }

        // Keep the moon hold and post-impact camera on their original clocks.
        const float EntrySpeed = 1.3f;
        bool fasterOpening;
        Animator entryAnimator;
        float savedSpeed;
        bool speeding;

        void UpdateEntrySpeed(bool flying)
        {
            if (!entryAnimator || speeding == flying) return;
            if (flying) savedSpeed = entryAnimator.speed;
            entryAnimator.speed = flying ? savedSpeed * EntrySpeed : savedSpeed;
            speeding = flying;
        }

        void OnDisable()
        {
            UpdateEntrySpeed(false);
            entryAnimator = null;
            fasterOpening = false;
            RestoreBody();
            airborne=hull=nucleus=null;
            gust?.Dispose();
            gust=null;
            SyncSmoke(false);
#if UNITY_EDITOR
            EditorApplication.update -= Preview;
            AnimationUtility.onCurveWasModified -= RefreshClip;
#endif
            Release(root);
            Release(billows);
            Release(tongues);
            tongues=null;
            billows=null;
            fire=null;
            root = null;
            foreach (var m in materials) Release(m);
            path.Clear();
        }

        void OnEnable()
        {
            fasterOpening = Application.IsPlaying(gameObject) &&
                gameObject.scene.path == "Assets/Scenes_场景/Main_正式场景/正式场景_清理版.unity";
            if (fasterOpening) entryAnimator = GetComponent<Animator>();
#if UNITY_EDITOR
            if (!Application.IsPlaying(gameObject))
            {
                EditorApplication.update += Preview;
                AnimationUtility.onCurveWasModified += RefreshClip;
                dirty = true;
            }
#endif
        }

        internal void DriveGust(Vector3 landing,Vector3 eye)
        {
            if(!Application.IsPlaying(gameObject) || !root)return;
            // Restoring the terrain can cost a frame. Do it after the pan.
            if(impactSeconds>=End-.0001f || blastGain<=0)
            {
                gust?.Dispose();
                gust=null;
                return;
            }
            if(gust==null){
                gust=new MeteorGust();
                gust.Prepare(landing,eye,gameObject.scene,materials[10]);
            }
            gust.Sample(impactSeconds);
        }

        void LateUpdate()
        {
            if (!Application.IsPlaying(gameObject) || !glow) return;
            if (fasterOpening)
                UpdateEntrySpeed(impactSeconds >= Launch - Contact - .0001f && impactSeconds < -.0001f);
            if (ShowImpact()) return;
            double now = Time.timeAsDouble;
            Vector3 pos = transform.position;
            if (path.Count > 0)
            {
                Sample last = path[path.Count - 1];
                // Drop the jump between the last and first frame of a loop.
                if (now < last.t || now-last.t > .25 ||
                    Vector3.Distance(last.p, pos) > Mathf.Max(Diameter*5, 275f*(float)(now-last.t)))
                    path.Clear();
                else if (now == last.t) path.RemoveAt(path.Count - 1);
            }
            path.Add(new Sample(pos, now));
            while (path.Count > 2 && now-path[1].t > duration*1.24f) path.RemoveAt(0);
            Draw(now);
        }

        // Interpolate a fixed number of points, even with a variable frame rate.
        Vector3 At(double time, ref int j)
        {
            while (j > 0 && path[j].t > time) j--;
            if (j == path.Count-1) return path[j].p;
            Sample a = path[j], b = path[j+1];
            return Vector3.Lerp(a.p, b.p, (float)((time-a.t)/(b.t-a.t)));
        }

        static float Noise(uint x)
        {
            unchecked {
                x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15;
                x *= 0x846ca68bu; x ^= x >> 16;
                return (x & 65535) / 65535f;
            }
        }

        static ParticleSystem.Particle Dot(Vector3 p, float size, Color tint, float rotation)
        {
            return new ParticleSystem.Particle { position = p, startSize = size, startColor = tint,
                startLifetime = 1, remainingLifetime = 1, rotation = rotation };
        }

        void Draw(double now)
        {
            if (!root) Build();
            for(int i=0;i<materials.Length;i++)
            {
                if(i>=9)continue;
                var m=materials[i];
                m.SetColor("_Ice", ice);
                m.SetColor("_Tip", tip);
                m.SetColor("_Sun", sun);
                m.SetFloat("_Gain", brightness);
                m.SetFloat("_Phase",impactSeconds);
            }
            float size = Diameter;
            root.transform.position = transform.position;
            materials[2].SetFloat("_Radius",-1.32f*size);
            float heat=entrySeconds>0 ? Mathf.Clamp01(1+impactSeconds/entrySeconds) : 0;
            materials[2].SetFloat("_Heat",heat);
            materials[8].SetFloat("_Heat",heat);
            materials[8].SetVector("_BlastCenter",transform.position);
            materials[8].SetFloat("_Radius",size);
            materials[13].SetFloat("_Heat",heat);
            materials[13].SetFloat("_Phase",impactSeconds);
            materials[13].SetFloat("_Gain",brightness);
            materials[14].SetFloat("_Gain",brightness);
            dots[0] = Dot(transform.position, size*(6.7f+heat*1.5f), Color.white, 0);
            star.SetParticles(dots, 1);
            int j = path.Count-1;
            float span = Mathf.Min(duration, (float)(now-path[0].t));
            float length = 0;
            Vector3 previous = transform.position;
            const int steps = 120;
            trail.positionCount = steps+1;
            for (int i = 0; i <= steps; i++)
            {
                var p = At(now - span*i/steps, ref j);
                length += Vector3.Distance(previous,p);
                trail.SetPosition(i,p);
                previous = p;
            }
            trail.enabled = length > size*.45f;
            trail.widthMultiplier = size*width*(6.4f+heat*1.9f)*Mathf.Clamp01(length/(size*2));
            Vector3 back=(previous-transform.position).normalized;
            if(back.sqrMagnitude<.5f)back=Vector3.up;
            materials[13].SetVector("_Back",back);
            materials[2].SetVector("_Back",back);
            var wake=Quaternion.LookRotation(back);
            DrawPod(wake);
            sheath.enabled=heat>.0001f && trail.enabled;
            if(sheath.enabled)
            {
                sheath.transform.rotation=wake;
                sheath.transform.localScale=Vector3.one*size;
            }

            int count = 0;
            j = path.Count-1;
            double life = duration*1.22;
            for (long n = (long)(now*density); density > 0 && count < dots.Length; n--)
            {
                double birth = (double)n/density;
                if (birth < path[0].t || now-birth > life) break;
                uint seed = unchecked((uint)n*7);
                float age = (float)((now-birth)/life)/Mathf.Lerp(.5f,1,Noise(seed));
                if (age >= 1) continue;
                Vector3 p = At(birth,ref j);
                int k = j;
                Vector3 delta = p-At(birth-.015,ref k);
                if (delta.sqrMagnitude < size*size*.0004f) continue;
                Vector3 tangent=delta.normalized;
                Vector3 drift=Vector3.ProjectOnPlane(new Vector3(Noise(seed+1)-.5f,Noise(seed+2)-.5f,Noise(seed+3)-.5f),tangent);
                float flare=Noise(seed+10);
                float fan=1.32f+8.3f*flare*flare;
                p+=size*spread*(drift*(2.1f+fan*age)-Vector3.up*(age*age*.29f));
                float f = Noise(seed+4);
                Color c=Color.Lerp(new Color(1,.61f,.28f),new Color(1,.96f,.89f),Noise(seed+5));
                c.a=Mathf.Min(1,age*12)*(1-age*age)*(.53f+.43f*Mathf.Sin(age*15+f*9));
                dots[count]=Dot(p,size*(.065f+.129f*f*f*f)*(1-.37f*age),c,0);
                dots[count++].velocity=(tangent+.13f*drift)*size*(1.84f+6*f+39*Mathf.Pow(f,16));
            }
            dust.SetParticles(dots,count);
        }

#if UNITY_EDITOR
        bool dirty;
        AnimationCurve x, y, z;
        Matrix4x4 lastMatrix;
        float lastSeconds;
        void OnValidate() => dirty = true;
        void RefreshClip(AnimationClip clip, EditorCurveBinding binding, AnimationUtility.CurveModifiedType change)
        {
            if (clip == previewClip) dirty = true;
        }
        AnimationCurve Curve(string axis) => AnimationUtility.GetEditorCurve(previewClip,
            EditorCurveBinding.FloatCurve("",typeof(Transform),"m_LocalPosition."+axis));
        Vector3 Evaluate(float t) => new Vector3(x.Evaluate(t),y.Evaluate(t),z.Evaluate(t));

        // The Animation window can jump or scrub backwards. Rebuild the recent
        // path from the clip without moving the animated object or adding keys.
        void Preview()
        {
            if (!this || !isActiveAndEnabled || EditorApplication.isPlayingOrWillChangePlaymode ||
                !gameObject.scene.IsValid() || EditorUtility.IsPersistent(this) || !glow) return;
            if (!dirty && root && lastMatrix == transform.localToWorldMatrix && lastSeconds == impactSeconds) return;
            lastMatrix = transform.localToWorldMatrix;
            lastSeconds = impactSeconds;
            if (dirty)
            {
                x = y = z = null;
                if (previewClip) { x = Curve("x"); y = Curve("y"); z = Curve("z"); }
                dirty = false;
            }
            path.Clear();
            if (ShowImpact()) { SceneView.RepaintAll(); return; }
            float time = Contact + impactSeconds;
            if (previewClip && x != null && y != null && z != null)
            {
                float span = Mathf.Min(time-Launch,duration*1.24f);
                for (int i = 100; i > 0; --i)
                {
                    if (span<=0) break;
                    float t = time-span*i/100f;
                    Vector3 p = Evaluate(t);
                    path.Add(new Sample(transform.parent ? transform.parent.TransformPoint(p) : p,t));
                }
            }
            path.Add(new Sample(transform.position,time));
            Draw(time);
            SceneView.RepaintAll();
        }
#endif
    }
}


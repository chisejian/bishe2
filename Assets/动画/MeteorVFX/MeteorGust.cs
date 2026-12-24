using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Bishe.Effects
{
    // Runtime-only actors. All motion is sampled on the shot clock.
    internal sealed class MeteorGust
    {
        const float reach=49f;
        public static float Radius(float time)=>reach*(1-Mathf.Exp(-1.92f*time));
        public static float Arrival(float distance)=>-Mathf.Log(Mathf.Max(.001f,1-distance/reach))/1.92f;

        struct Plant
        {
            public Transform root;
            public Quaternion rest;
            public Vector3 axis;
            public float delay, angle, speed;
        }
        struct Rock
        {
            public Transform root;
            public Vector3 from, to, axis, size;
            public Quaternion rest;
            public float delay, span, turns;
            public bool original;
        }
        sealed class GrassBatch
        {
            public Mesh mesh;
            public Material material;
            public Matrix4x4[] matrices;
            public Vector3[] points, axes, scales;
            public Quaternion[] rotation;
            public float[] delays,angles;
        }
        readonly List<Plant> plants=new List<Plant>();
        readonly List<Rock> stones=new List<Rock>();
        readonly List<GrassBatch> grass=new List<GrassBatch>();
        readonly List<Material> blades=new List<Material>();
        readonly List<Mesh> chunks=new List<Mesh>();
        Terrain ground;
        TerrainData source, copy;
        GameObject actors;
        Vector3 origin;
        bool settled;
        readonly System.Random rng=new System.Random(3911);
        float Range(float min,float max)=>Mathf.Lerp(min,max,(float)rng.NextDouble());
        Vector3 Flat(Vector3 pt)=>Vector3.ProjectOnPlane(pt-origin,Vector3.up);
        void AddPlant(Transform root,float angle)
        {
            var delta=Flat(root.position);
            float d=delta.magnitude;
            if(d<.1f || d>43)return;
            plants.Add(new Plant{root=root,rest=root.rotation,axis=Vector3.Cross(Vector3.up,delta.normalized),
                delay=Arrival(d),angle=angle*(1-Mathf.SmoothStep(0,1,(d-21)/24))*Range(.83f,1.12f),
                speed=Range(.88f,1.19f)});
        }
        GameObject Actor(string name,Transform parent)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            go.hideFlags=HideFlags.HideAndDontSave;
            return go;
        }
        public void Prepare(Vector3 center,Vector3 eye,Scene scene,Material stone)
        {
            origin=center;
            actors=new GameObject("流星 · 冲击响应");
            if(actors.scene!=scene)SceneManager.MoveGameObjectToScene(actors,scene);
            actors.hideFlags=HideFlags.HideAndDontSave;
            foreach(var group in scene.GetRootGameObjects())
            {
                if(group.name!="树草" && group.name!="自制花" && group.name!="机器周围的植物")continue;
                foreach(Transform tr in group.transform)
                {
                    if(!tr.gameObject.activeInHierarchy)continue;
                    string nm=tr.name;
                    if(group.name=="自制花" && !nm.EndsWith("+")) AddPlant(tr,11);
                    else if(nm.StartsWith("Musa") || nm.StartsWith("Tropica") || nm.StartsWith("Philo") ||
                            nm.Contains("Bush") || nm.Contains("Sunflower")) AddPlant(tr,47);
                    else if(nm.StartsWith("Banana") || nm.StartsWith("OakTree")) AddPlant(tr,14);
                }
                foreach(var r in group.GetComponentsInChildren<MeshRenderer>())
                {
                    var tr=r.transform;
                    if(!(tr.name.StartsWith("SM_Env_Rock_Small") || tr.name.StartsWith("Rock ") ||
                         tr.name.StartsWith("SM_Env_Rock_Round")))continue;
                    float d=Flat(tr.position).magnitude;
                    if(d>37 || r.bounds.size.magnitude>3.7f)continue;
                    stones.Add(new Rock{root=tr,from=tr.position,to=tr.position,rest=tr.rotation,
                        axis=Vector3.Cross(Flat(tr.position).normalized,Vector3.up),
                        span=Range(.87f,1.46f)*(1-.012f*d),turns=1,delay=Arrival(d),original=true});
                }
            }
            foreach(var terrain in Terrain.activeTerrains)
            {
                var d=terrain.terrainData;
                if(!d || terrain.gameObject.scene!=scene)continue;
                var local=center-terrain.transform.position;
                if(local.x<0 || local.z<0 || local.x>d.size.x || local.z>d.size.z)continue;
                ground=terrain;
                source=d;
                break;
            }
            // New fragments start below the rim and follow independent ballistic arcs.
            stone.SetVector("_BlastCenter",center+Vector3.up*6);
            for(int i=0;i<6;i++) chunks.Add(Basalt());
            for(int i=0;i<64;i++)
            {
                float angle=i*2.39996f;
                var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                float d=Range(3,13);
                var from=center+dir*d;
                from.y=Height(from)-.28f;
                var end=from+dir*Range(14,27);
                end.y=Height(end);
                var m=chunks[i%chunks.Count];
                var go=Actor("抛石",actors.transform);
                var tr=go.transform;
                tr.localScale=Vector3.zero;
                go.AddComponent<MeshFilter>().sharedMesh=m;
                var r=go.AddComponent<MeshRenderer>();
                r.sharedMaterial=stone;
                r.shadowCastingMode=ShadowCastingMode.Off;
                float size=i%5==0 ? Range(1.05f,1.78f) : Range(.34f,.91f);
                stones.Add(new Rock{root=tr,from=from,to=end,rest=Quaternion.Euler(i*33,i*72,0),
                    size=size*new Vector3(1,Range(.63f,1.1f),Range(.7f,1.17f)),axis=Vector3.Cross(dir,Vector3.up),
                    span=Range(1.32f,2.57f),delay=Arrival(d)+Range(0,.08f),turns=Range(1.2f,3.4f)});
            }
            if(!ground || !ground.drawTreesAndFoliage)return;
            // Never write back into the shared world, even while running in the editor.
            copy=Object.Instantiate(source);
            copy.hideFlags=HideFlags.HideAndDontSave;
            var prefabs=source.treePrototypes;
            var keep=new List<TreeInstance>();
            foreach(var tree in source.treeInstances)
            {
                var at=ground.transform.position+Vector3.Scale(source.size,tree.position);
                var prefab=prefabs[tree.prototypeIndex].prefab;
                if(!prefab || Flat(at).sqrMagnitude>42*42 || prefab.name.Contains("Root") ||
                    prefab.name.Contains("Broken") || !MakeTree(prefab,at,tree)) keep.Add(tree);
            }
            copy.SetTreeInstances(keep.ToArray(),false);
            MakeGrass(eye);
            ground.terrainData=copy;
        }
        Mesh Basalt()
        {
            const int n=6;
            var v=new Vector3[n*2+2];
            var tris=new List<int>(n*12);
            v[2*n]=new Vector3(.04f,.55f,-.1f);
            v[2*n+1]=new Vector3(-.06f,-.51f,.06f);
            for(int i=0;i<n;i++)
            {
                float a=i*2*Mathf.PI/n;
                v[i]=new Vector3(.45f*Mathf.Cos(a),Range(.12f,.41f),.53f*Mathf.Sin(a))*Range(.7f,1.13f);
                v[i+n]=new Vector3(.57f*Mathf.Cos(a+.24f),Range(-.4f,-.06f),.5f*Mathf.Sin(a+.24f))*Range(.76f,1.1f);
                int j=(i+1)%n;
                tris.AddRange(new[]{2*n,j,i, i,j,i+n, i+n,j,j+n, 2*n+1,i+n,j+n});
            }
            var stone=new Mesh{name="陨石坑 · 岩屑",hideFlags=HideFlags.HideAndDontSave};
            stone.vertices=v;
            stone.SetTriangles(tris,0);
            stone.UploadMeshData(true);
            return stone;
        }
        float Height(Vector3 p)=>ground ? ground.transform.position.y+ground.SampleHeight(p) : origin.y;

        bool MakeTree(GameObject prefab,Vector3 at,TreeInstance tree)
        {
            var group=prefab.GetComponent<LODGroup>();
            Renderer[] renderers=group && group.lodCount>0 ? group.GetLODs()[0].renderers :
                prefab.GetComponentsInChildren<MeshRenderer>();
            Transform pivot=null;
            foreach(var r in renderers)
            {
                if(!r || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh)continue;
                if(!pivot){
                    pivot=Actor(prefab.name,actors.transform).transform;
                    pivot.SetPositionAndRotation(at,Quaternion.AngleAxis(tree.rotation*Mathf.Rad2Deg,Vector3.up));
                    pivot.localScale=new Vector3(tree.widthScale,tree.heightScale,tree.widthScale);
                }
                var go=Actor(r.name,pivot);
                go.layer=r.gameObject.layer;
                var m=prefab.transform.worldToLocalMatrix*r.localToWorldMatrix;
                go.transform.SetLocalPositionAndRotation(m.GetColumn(3),m.rotation);
                go.transform.localScale=m.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;
                var mr=go.AddComponent<MeshRenderer>();
                mr.sharedMaterials=r.sharedMaterials;
                mr.shadowCastingMode=r.shadowCastingMode;
            }
            if(!pivot)return false;
            string id=prefab.name;
            AddPlant(pivot,id.Contains("Banana")?22:id.Contains("Tree") || id.Contains("Kapokier")?8:48);
            return true;
        }
        void MakeGrass(Vector3 eye)
        {
            if(!SystemInfo.supportsInstancing)return;
            int N=source.detailPatchCount;
            if(N<=0)return;
            int res=source.detailResolutionPerPatch;
            var offset=ground.transform.position;
            var step=source.size/N;
            var types=source.detailPrototypes;
            for(int layer=0;layer<types.Length;layer++){
                var proto=types[layer].prototype;
                if(!proto || !proto.name.StartsWith("Grass01") ||
                   !proto.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh ||
                   !proto.TryGetComponent<MeshRenderer>(out var r) || !r.sharedMaterial)continue;
                var mat=new Material(r.sharedMaterial){enableInstancing=true,hideFlags=HideFlags.HideAndDontSave};
                if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",new Color(.3f,.32f,.14f,1));
                blades.Add(mat);
                for(int z=0;z<N;z++)for(int x=0;x<N;x++)
                {
                    var c=offset+new Vector3((x+.5f)*step.x,0,(z+.5f)*step.z);
                    if(Flat(c).magnitude>39+step.x*.65f)continue;
                    if(Vector3.ProjectOnPlane(c-eye,Vector3.up).magnitude>ground.detailObjectDistance)continue;
                    var list=source.ComputeDetailInstanceTransforms(x,z,layer,ground.detailObjectDensity,out _);
                    if(list.Length==0)continue;
                    copy.SetDetailLayer(x*res,z*res,layer,new int[res,res]);
                    for(int first=0;first<list.Length;first+=480)
                    {
                        int n=Mathf.Min(480,list.Length-first);
                        var b=new GrassBatch{mesh=f.sharedMesh,material=mat,
                            points=new Vector3[n],axes=new Vector3[n],rotation=new Quaternion[n],scales=new Vector3[n],
                            matrices=new Matrix4x4[n],delays=new float[n],angles=new float[n]};
                        for(int i=0;i<n;i++){
                            var v=list[first+i];
                            var p=offset+new Vector3(v.posX,v.posY,v.posZ);
                            var delta=Flat(p);
                            float d=delta.magnitude;
                            b.points[i]=p;
                            b.rotation[i]=Quaternion.AngleAxis(v.rotationY*Mathf.Rad2Deg,Vector3.up);
                            b.scales[i]=new Vector3(v.scaleXZ,v.scaleY,v.scaleXZ);
                            b.axes[i]=Vector3.Cross(Vector3.up,delta.normalized);
                            b.delays[i]=Arrival(d);
                            b.angles[i]=Range(56,78)*(1-Mathf.SmoothStep(0,1,(d-23)/20));
                            b.matrices[i]=Matrix4x4.TRS(p,b.rotation[i],b.scales[i]);
                        }
                        grass.Add(b);
                    }
                }
            }
        }
        static float Bend(float t)
        {
            if(t<=0 || t>=1.49f)return 0;
            return Mathf.SmoothStep(0,1,t/.14f)*Mathf.Cos(7.3f*(t-.14f))*
                Mathf.Exp(-2.9f*Mathf.Max(0,t-.14f))*(1-Mathf.SmoothStep(0,1,t-.49f));
        }
        public void Sample(float t)
        {
            if(t>=0 && !settled)
            {
                foreach(var p in plants)if(p.root)
                    p.root.rotation=Quaternion.AngleAxis(p.angle*Bend((t-p.delay)*p.speed),p.axis)*p.rest;
                foreach(var r in stones)if(r.root)
                {
                    float u=Mathf.Clamp01((t-r.delay)/r.span);
                    float y=(r.original?14.5f:17f)*r.span*r.span*u*(1-u);
                    var pos=Vector3.Lerp(r.from,r.to,u)+y*Vector3.up;
                    if(r.original)pos+=Flat(r.from).normalized*(y*.19f);
                    else r.root.localScale=r.size*(Mathf.Clamp01(18*u)*Mathf.Clamp01(14*(1-u)));
                    r.root.SetPositionAndRotation(pos,u>=1?r.rest:Quaternion.AngleAxis(360*u*r.turns,r.axis)*r.rest);
                }
            }
            foreach(var b in grass)
            {
                if(t>=0 && !settled)
                    for(int i=0;i<b.matrices.Length;i++){
                        float a=b.angles[i]*Bend((t-b.delays[i])*1.35f);
                        b.matrices[i]=Matrix4x4.TRS(b.points[i],Quaternion.AngleAxis(a,b.axes[i])*b.rotation[i],b.scales[i]);
                    }
                var rp=new RenderParams(b.material){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true};
                Graphics.RenderMeshInstanced(rp,b.mesh,0,b.matrices);
            }
            settled=t>=3.1f;
        }
        public void Dispose()
        {
            if(ground && copy && ground.terrainData==copy)ground.terrainData=source;
            if(copy)Object.Destroy(copy);
            foreach(var mat in blades)Object.Destroy(mat);
            foreach(var mesh in chunks)Object.Destroy(mesh);
            foreach(var p in plants)if(p.root)p.root.rotation=p.rest;
            foreach(var r in stones)if(r.original && r.root)r.root.SetPositionAndRotation(r.from,r.rest);
            if(actors)Object.Destroy(actors);
        }
    }
}

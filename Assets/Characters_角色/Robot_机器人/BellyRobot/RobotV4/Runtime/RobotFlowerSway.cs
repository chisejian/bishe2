using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobotV4Runtime {
[DisallowMultipleComponent]
public sealed class RobotFlowerSway : MonoBehaviour {
    [Serializable] public class Flower {
        public SkinnedMeshRenderer renderer;
        public bool headFlower;
    }
    public Flower[] flowers = Array.Empty<Flower>();
    [Range(0, .02f)] public float headAmplitude = .006f;
    [Range(0, .02f)] public float backAmplitude = .004f;
    [Range(.1f, 2)] public float speed = 1f;
    sealed class State {
        public Flower flower; public Mesh original, mesh;
        public Vector3[] vertices, output, horizontal, depth;
        public float[] weights, heights; public float minY,maxY,phase;
        public Bounds bounds;
    }
    sealed class Lamp {
        public Transform transform; public Vector3 original, robotPosition; public State state;
    }
    readonly List<State> states = new List<State>();
    readonly List<Lamp> lamps = new List<Lamp>();
    public int AnimatedMeshCount => states.Count;
    void OnEnable() { if(Application.isPlaying) Initialize(); }
    void LateUpdate() { if(Application.isPlaying) Sample(Time.time); }
    void OnDisable() { Restore(); }
    void OnDestroy() { Restore(); }
    void Initialize() {
        if(states.Count>0) return;
        int index=0;
        foreach(var flower in flowers) {
            var renderer=flower.renderer;
            if(!renderer || !renderer.sharedMesh)continue;
            var original=renderer.sharedMesh;
            var vertices=original.vertices;
            var weights=original.boneWeights;var poses=original.bindposes;var bones=renderer.bones;
            var matrices=new Matrix4x4[bones.Length];
            for(int b=0;b<bones.Length;b++)matrices[b]=bones[b]?bones[b].localToWorldMatrix*poses[b]:renderer.localToWorldMatrix;
            var state=new State {flower=flower, original=original,vertices=vertices,output=new Vector3[vertices.Length],
                horizontal=new Vector3[vertices.Length],depth=new Vector3[vertices.Length],weights=new float[vertices.Length],heights=new float[vertices.Length],
                minY=float.PositiveInfinity,maxY=float.NegativeInfinity,phase=flower.headFlower?.6f:(index++)*1.79f};
            var display=new Vector3[vertices.Length];
            for(int i=0;i<vertices.Length;i++) {
                Matrix4x4 skin=renderer.localToWorldMatrix;
                if(weights.Length==vertices.Length) {
                    var w=weights[i];skin=new Matrix4x4();
                    Accumulate(ref skin,matrices,w.boneIndex0,w.weight0);Accumulate(ref skin,matrices,w.boneIndex1,w.weight1);
                    Accumulate(ref skin,matrices,w.boneIndex2,w.weight2);Accumulate(ref skin,matrices,w.boneIndex3,w.weight3);
                }
                var position=transform.InverseTransformPoint(skin.MultiplyPoint3x4(vertices[i]));display[i]=position;state.heights[i]=position.y;
                state.minY=Mathf.Min(state.minY,position.y);state.maxY=Mathf.Max(state.maxY,position.y);
                var inverse=skin.inverse;
                state.horizontal[i]=inverse.MultiplyVector(transform.TransformVector(Vector3.right));
                state.depth[i]=inverse.MultiplyVector(transform.TransformVector(Vector3.forward));
                if(i==0)state.bounds=new Bounds(position,Vector3.zero);else state.bounds.Encapsulate(position);
            }
            for(int i=0;i<vertices.Length;i++) {
                float height=Mathf.InverseLerp(state.minY,state.maxY,display[i].y);
                state.weights[i]=height*height;
            }
            state.mesh=Instantiate(original);state.mesh.name=original.name+"_SwayPreview";
            state.mesh.hideFlags=HideFlags.DontSave;state.mesh.MarkDynamic();
            // The original skin bounds remain valid with this small displacement margin.
            var bounds=original.bounds;bounds.Expand(bounds.size.magnitude*.08f);state.mesh.bounds=bounds;
            renderer.sharedMesh=state.mesh;states.Add(state);
        }
        float headMin=float.PositiveInfinity,headMax=float.NegativeInfinity;
        foreach(var state in states)if(state.flower.headFlower){headMin=Mathf.Min(headMin,state.minY);headMax=Mathf.Max(headMax,state.maxY);}
        foreach(var state in states)if(state.flower.headFlower){
            state.minY=headMin;state.maxY=headMax;
            for(int i=0;i<state.weights.Length;i++){float h=Mathf.InverseLerp(headMin,headMax,state.heights[i]);state.weights[i]=h*h;}
        }
        foreach(var light in GetComponentsInChildren<Light>(true)) {
            if(!light.name.StartsWith("Bellflower_Light_"))continue;
            var position=transform.InverseTransformPoint(light.transform.position);
            State nearest=null;float distance=float.PositiveInfinity;
            foreach(var state in states) {
                if(state.flower.headFlower)continue;
                float d=(state.bounds.ClosestPoint(position)-position).sqrMagnitude;
                if(d<distance){distance=d;nearest=state;}
            }
            if(nearest!=null)lamps.Add(new Lamp{transform=light.transform,original=light.transform.localPosition,robotPosition=position,state=nearest});
        }
    }
    static void Accumulate(ref Matrix4x4 result,Matrix4x4[] matrices,int bone,float weight) {
        if(weight<=0 || bone<0 || bone>=matrices.Length)return;
        var matrix=matrices[bone];for(int i=0;i<16;i++)result[i]+=matrix[i]*weight;
    }
    Vector2 Offset(State state,float time) {
        float t=time*speed;float amplitude=state.flower.headFlower?headAmplitude:backAmplitude;
        return new Vector2((Mathf.Sin(t*1.17f+state.phase)+.22f*Mathf.Sin(t*2.03f+state.phase*.7f))*amplitude,
            Mathf.Sin(t*.83f+state.phase+1.2f)*amplitude*.55f);
    }
    public void Sample(float time) {
        Initialize();
        foreach(var state in states) {
            var delta=Offset(state,time);
            for(int i=0;i<state.vertices.Length;i++)state.output[i]=state.vertices[i]+(state.horizontal[i]*delta.x+state.depth[i]*delta.y)*state.weights[i];
            state.mesh.vertices=state.output;
        }
        foreach(var lamp in lamps) {
            if(!lamp.transform)continue;
            var delta=Offset(lamp.state,time);float height=Mathf.InverseLerp(lamp.state.minY,lamp.state.maxY,lamp.robotPosition.y);
            var baseline=lamp.transform.parent?lamp.transform.parent.TransformPoint(lamp.original):lamp.original;
            lamp.transform.position=baseline+transform.TransformVector(new Vector3(delta.x,0,delta.y)*height*height);
        }
    }
    public void Restore() {
        foreach(var lamp in lamps)if(lamp.transform)lamp.transform.localPosition=lamp.original;
        lamps.Clear();
        foreach(var state in states) {
            if(state.flower.renderer && state.flower.renderer.sharedMesh==state.mesh)state.flower.renderer.sharedMesh=state.original;
            if(state.mesh){if(Application.isPlaying)Destroy(state.mesh);else DestroyImmediate(state.mesh);}
        }
        states.Clear();
    }
}
}

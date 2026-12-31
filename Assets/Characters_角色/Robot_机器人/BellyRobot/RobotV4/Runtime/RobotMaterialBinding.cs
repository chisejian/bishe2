using UnityEngine;
using System.Collections.Generic;
namespace RobotV4Runtime {
// Keep the imported multi-material character on the regular renderer path.
// This avoids incorrect per-material texture bindings seen with this editor's SRP batcher.
[ExecuteAlways,DisallowMultipleComponent]
public sealed class RobotMaterialBinding : MonoBehaviour {
 // Register only this character, without changing its lighting or physics layers.
 static readonly HashSet<RobotMaterialBinding> activeRobots = new HashSet<RobotMaterialBinding>();
 readonly List<(Renderer renderer, int submesh)> opaqueParts = new List<(Renderer, int)>();
 void OnEnable(){Apply();activeRobots.Add(this);}
 void OnDisable(){activeRobots.Remove(this);}
 public static void MaskInk(UnityEngine.Rendering.RasterCommandBuffer cmd, Material material, int pass, int cameraMask){
  foreach(var robot in activeRobots){
   if(!robot)continue;
   foreach(var part in robot.opaqueParts){
    var r=part.renderer;
    if(!r || !r.isVisible || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy)continue;
    if((cameraMask & (1 << r.gameObject.layer))!=0)cmd.DrawRenderer(r,material,part.submesh,pass);
   }
  }
 }
 void OnValidate(){Apply();}
 public void Apply(){
  var block=new MaterialPropertyBlock();
  opaqueParts.Clear();
  var materials=new List<Material>();
  foreach(var renderer in GetComponentsInChildren<Renderer>(true)){
   block.Clear();renderer.GetPropertyBlock(block);block.SetFloat("_Cutoff",.5f);renderer.SetPropertyBlock(block);
   Mesh mesh;
   if (renderer is SkinnedMeshRenderer skin)
    mesh = skin.sharedMesh;
   else if (renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter))
    mesh = filter.sharedMesh;
   else
    continue;
   if(!mesh)continue;
   renderer.GetSharedMaterials(materials);
   for(int i=0;i<mesh.subMeshCount && i<materials.Count;i++)
    if(materials[i] && materials[i].renderQueue<=2500)opaqueParts.Add((renderer,i));
  }
 }
}
}

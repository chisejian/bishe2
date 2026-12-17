using UnityEngine;
namespace RobotV4Runtime {
// Keep the imported multi-material character on the regular renderer path.
// This avoids incorrect per-material texture bindings seen with this editor's SRP batcher.
[ExecuteAlways,DisallowMultipleComponent]
public sealed class RobotMaterialBinding : MonoBehaviour {
 void OnEnable(){Apply();}
 void OnValidate(){Apply();}
 public void Apply(){
  var block=new MaterialPropertyBlock();
  foreach(var renderer in GetComponentsInChildren<Renderer>(true)){
   block.Clear();renderer.GetPropertyBlock(block);block.SetFloat("_Cutoff",.5f);renderer.SetPropertyBlock(block);
  }
 }
}
}

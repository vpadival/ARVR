using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
#pragma warning disable CS0649
public static class HorizonStage17 {
 const string Root="Assets/Horizon17/";
 [Serializable] class Pose { public float[] position,forward,up,scale; public string asset,label; }
 [Serializable] class Part { public string name,path,category,collision,lod; public float[] position; public int triangles;public float[] boundsMin,boundsMax; public string[] materials; }
 [Serializable] class Surface { public string name,texture; public float[] color; public float metallic,roughness; }
 [Serializable] class Data { public Pose spawn;public float[] surfaceSamples; public Pose[] placements; public Part[] assets; public Surface[] materials; public float[] eyeEstimate; public string[] audio; }
 static Vector3 V(float[] p)=>new Vector3(p[0],p[1],p[2]);
 static void Apply(Transform t,Pose p){t.localPosition=V(p.position);t.localRotation=Quaternion.LookRotation(V(p.forward),V(p.up));t.localScale=V(p.scale);}
 static T Load<T>(string path) where T:UnityEngine.Object {
  var a=AssetDatabase.LoadAssetAtPath<T>(Root+path);if(!a)throw new Exception(path);return a;
 }
 static void Log(string s){Debug.Log("H17 "+s);File.AppendAllText("Documentation/UnityCheck.txt",s+"\n");}
 [MenuItem("Tools/Horizon/Rebuild Stage 17 inspection prefab")]
 public static void Run(){
  File.WriteAllText("Documentation/UnityCheck.txt",Application.unityVersion+"\n");
  var d=JsonUtility.FromJson<Data>(File.ReadAllText(Root+"Horizon.json"));
  var shader=Shader.Find("Universal Render Pipeline/Lit");if(!shader)throw new Exception("Missing URP");
  if(!AssetDatabase.IsValidFolder(Root+"Surfaces"))AssetDatabase.CreateFolder("Assets/Horizon17","Surfaces");
  var mats=new Dictionary<string,Material>();
  foreach(var a in d.materials){
   string path=Root+"Surfaces/"+a.name+".mat";
   var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
   m.SetColor("_BaseColor",new Color(a.color[0],a.color[1],a.color[2]).gamma);
   m.SetFloat("_Metallic",a.metallic);m.SetFloat("_Smoothness",1-a.roughness);m.enableInstancing=true;
   if(a.texture.Length>0){
    string t="Textures/"+a.texture+"_";
    var imp=(TextureImporter)AssetImporter.GetAtPath(Root+t+"Normal.png");
    if(imp.textureType!=TextureImporterType.NormalMap){imp.textureType=TextureImporterType.NormalMap;imp.SaveAndReimport();}
    m.SetColor("_BaseColor",Color.white);m.SetTexture("_BaseMap",Load<Texture2D>(t+"BaseColor.png"));
    m.SetTexture("_BumpMap",Load<Texture2D>(t+"Normal.png"));m.EnableKeyword("_NORMALMAP");
   }
   EditorUtility.SetDirty(m);mats.Add(a.name,m);
  }
  var meshes=new Dictionary<string,Mesh>();var surfaces=new Dictionary<string,Material[]>();
  foreach(var a in d.assets){
   var prefab=Load<GameObject>(a.path);var mf=prefab.GetComponentsInChildren<MeshFilter>().Single();var mesh=mf.sharedMesh;
   var names=mf.GetComponent<Renderer>().sharedMaterials.Select(m=>m.name).ToArray();
   Log(a.name+" "+mesh.bounds+" triangles "+mesh.triangles.Length/3+"/"+a.triangles+" slots "+names.Length+" transform "+mf.transform.localEulerAngles+" "+mf.transform.localScale);
   if(mesh.normals.Length!=mesh.vertexCount||mesh.uv.Length!=mesh.vertexCount||names.Length!=mesh.subMeshCount)throw new Exception("Invalid mesh "+a.name);
   if(a.name=="Raceway")Log("Road sample "+mesh.vertices[0]+" normal "+mesh.normals[0]);
   if(a.name=="Chassis")Log("Body extent "+mesh.bounds.min+" "+mesh.bounds.max);
   float diff=Mathf.Max((mesh.bounds.min-V(a.boundsMin)).magnitude,(mesh.bounds.max-V(a.boundsMax)).magnitude);
   if(diff>.002f)throw new Exception("Bounds mismatch "+a.name+" "+diff);
   if(!names.All(x=>a.materials.Contains(x)))throw new Exception("Surface mismatch "+a.name);
   meshes.Add(a.name,mesh);surfaces.Add(a.name,names.Select(n=>mats[n]).ToArray());
  }
  foreach(var f in d.audio)Log(f+" "+Load<AudioClip>(f).length+" s");
  var scene=EditorSceneManager.NewPreviewScene();
  GameObject Node(string name,Transform parent=null){
   var o=new GameObject(name);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(o,scene);
   if(parent)o.transform.SetParent(parent,false);return o;
  }
  var root=Node("Southpoint Stage 17");var car=Node("Kestrel F09",root.transform);Apply(car.transform,d.spawn);
  Node("Eye estimate",car.transform).transform.localPosition=V(d.eyeEstimate);
  GameObject Model(string key,Transform parent){
   var o=Node(key,parent);var part=d.assets.Single(x=>x.name==key);
   if(key!="Terrain_Collision"){
    o.AddComponent<MeshFilter>().sharedMesh=meshes[key];o.AddComponent<MeshRenderer>().sharedMaterials=surfaces[key];
   }
   if(part.collision=="StaticMesh")o.AddComponent<MeshCollider>().sharedMesh=meshes[key];
   return o;
  }
  foreach(var a in d.assets.Where(x=>x.category=="Vehicle"||x.category=="World"||x.name=="Terrain_Collision")){
   var o=Model(a.name,a.category=="Vehicle"?car.transform:root.transform);
   o.transform.localPosition=V(a.position);
   if(a.name=="Dashboard")o.transform.SetParent(car.transform.Find("Steering"),true);
  }
  foreach(var p in d.placements){
   var obj=Node(p.label,root.transform);Apply(obj.transform,p);
   var hi=Model(p.asset,obj.transform);var lo=Model(p.asset+"_Far",obj.transform);
   var group=obj.AddComponent<LODGroup>();group.SetLODs(new[]{new LOD(.09f,new[]{hi.GetComponent<Renderer>()}),new LOD(.008f,new[]{lo.GetComponent<Renderer>()})});group.RecalculateBounds();
  }
  Physics.SyncTransforms();
  var road=root.transform.Find("Raceway").GetComponent<MeshCollider>();
  Log("All imported bounds within 2 mm. Source material names verified.");
  float maxDelta=0;int misses=0;
  for(int j=0;j<d.surfaceSamples.Length;j+=3){
   var pt=new Vector3(d.surfaceSamples[j],d.surfaceSamples[j+1],d.surfaceSamples[j+2]);
   if(road.Raycast(new Ray(pt+Vector3.up,Vector3.down),out var h,2))maxDelta=Mathf.Max(maxDelta,Mathf.Abs(h.distance-1));else misses++;
  }
  Log("Survey rows "+d.surfaceSamples.Length/3+" misses "+misses+" max height delta "+maxDelta+" m");
  foreach(string k in new[]{"FL","FR","RL","RR"}){
   var wheel=car.transform.Find("Wheel_"+k);
   var ray=new Ray(wheel.position+car.transform.up,-car.transform.up);
   if(!road.Raycast(ray,out var hit,3))throw new Exception("No road under "+k);
   Log(k+" gap "+(hit.distance-1-meshes[wheel.name].bounds.extents.y)+" m, contact "+hit.point+" normal "+hit.normal);
  }
  if(!PrefabUtility.SaveAsPrefabAsset(root,Root+"Southpoint17.prefab"))throw new Exception("Prefab failed");
  EditorSceneManager.ClosePreviewScene(scene);AssetDatabase.SaveAssets();
  var saved=Load<GameObject>("Southpoint17.prefab");
  Log("Saved "+saved.GetComponentsInChildren<MeshRenderer>().Length+" renderers "+saved.GetComponentsInChildren<LODGroup>().Length+" LOD groups "+saved.GetComponentsInChildren<MeshCollider>().Length+" static colliders, "+mats.Count+" URP materials");
 }
}

using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.OpenXR;
using UnityEditor.XR.Management;
using Horizon20;
using Horizon21;
using Obj=UnityEngine.Object;

public static class BuildCoast{
    const string Root="Assets/Horizon21/";
    const string Scene=Root+"Southpoint Dusk.unity";
    static T Save<T>(T obj,string name) where T:Obj{
        string p=Root+name;
        var old=AssetDatabase.LoadAssetAtPath<T>(p);
        if(old){EditorUtility.CopySerialized(obj,old);EditorUtility.SetDirty(old);return old;}
        AssetDatabase.CreateAsset(obj,p);return obj;
    }
    static Cubemap Cube(string name,int size){
        var c=new Cubemap(size,TextureFormat.RGBAHalf,true);
        var raw=File.ReadAllBytes(Root+"Editor/"+name+".bytes");
        for(int j=0;j<6;j++)c.SetPixelData(raw,0,(CubemapFace)j,j*size*size*8);
        c.Apply(true,false);c.filterMode=FilterMode.Trilinear;
        return Save(c,name+".asset");
    }
    static Vector3 V(BinaryReader b)=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
    static void Plants(Coast scene){
        scene.models=new Mesh[23];
        using(var b=new BinaryReader(File.OpenRead(Root+"Editor/Flora.bytes"))){
            for(int j=0;j<23;j++){
                int n=b.ReadInt32()*3;
                Vector3[] p=new Vector3[n],normal=new Vector3[n];Color32[] col=new Color32[n];
                for(int k=0;k<n;k++){
                    p[k]=V(b);normal[k]=V(b);var s=V(b);
                    float light=Mathf.Lerp(.57f,1.13f,Mathf.Clamp01(p[k].y/(j>=10&&j<13?1.2f:16f)));
                    col[k]=new Color(s.x*light,s.y*light,s.z*light,1);
                }
                var mesh=new Mesh{name="Flora "+j,vertices=p,normals=normal,colors32=col,triangles=Enumerable.Range(0,n).ToArray()};
                mesh.RecalculateBounds();scene.models[j]=Save(mesh,"Plant"+j+".asset");
            }
        }
        var leaf=new Material(Shader.Find("Southpoint/Canopy")){enableInstancing=true};
        scene.leaves=Save(leaf,"Vegetation.mat");
        var terrain=GameObject.Find("Terrain");
        var ground=terrain.AddComponent<MeshCollider>();ground.sharedMesh=terrain.GetComponent<MeshFilter>().sharedMesh;
        var road=scene.sprint.cars[0].line;
        var avoid=new List<Bounds>();
        foreach(var m in Obj.FindObjectsByType<MeshRenderer>()){
            var label=m.name;
            if(label.StartsWith("Kit_")||label=="Paddock"||label=="GarageFront"||label=="Ramps"||label=="Spectator"){
                var bound=m.bounds;bound.Expand(new Vector3(9,0,9));avoid.Add(bound);
            }
        }
        Physics.SyncTransforms();
        var pts=new List<Coast.Plant>();var rng=new System.Random(2094);
        float Rand(float lo,float hi)=>lo+(hi-lo)*(float)rng.NextDouble();
        int count=road.Length;
        float clearance=999;
        bool Add(int model,Vector3 pos,float size){
            if(!ground.Raycast(new Ray(new Vector3(pos.x,500,pos.z),Vector3.down),out var hit,580)||hit.normal.y<.68f)return false;
            var point=hit.point;
            if(point.y< -65)return false;
            foreach(var b in avoid)if(point.x>b.min.x&&point.x<b.max.x&&point.z>b.min.z&&point.z<b.max.z)return false;
            // Keep the full pit merge, apron and rear service area free.
            float south=point.z-.1613f*point.x;
            if(point.x> -339&&point.x<380&&south<0&&south> -185)return false;
            float min=9999999;
            foreach(var v in road){float dx=v.x-point.x,dz=v.z-point.z;min=Mathf.Min(min,dx*dx+dz*dz);}
            float margin=model<6?27:model<10?17:13.5f;
            if(min<margin*margin)return false;
            foreach(var spot in pts){
                float gap=model>=10?1.4f:spot.model<6?8:5;
                if((spot.p-point).sqrMagnitude<gap*gap)return false;
            }
            clearance=Mathf.Min(clearance,Mathf.Sqrt(min));
            pts.Add(new Coast.Plant{p=point-Vector3.up*(model<6?1.56f*size:model<10?.46f:.24f),size=size,rotation=Rand(0,360),model=model});
            return true;
        }
        for(int j=0;j<count;j+=4){
            var dir=(road[(j+1)%count]-road[j]).normalized;
            var normal=Vector3.Cross(Vector3.up,dir).normalized;
            foreach(int side in new[]{1,-1}){
                if(rng.NextDouble()<.52)Add(rng.Next(6,10),road[j]+normal*side*Rand(18,37),Rand(.72f,1.28f));
                if(rng.NextDouble()<.69){
                    var patch=road[j]+normal*side*Rand(15,24);
                    for(int q=0;q<4;q++)Add(rng.Next(10,13),patch+dir*Rand(-5,5)+normal*Rand(-1.5f,1.5f),Rand(.65f,1.6f));
                }
                for(int k=0;k<5;k++){
                    var location=road[j]+normal*side*Rand(28,190)+dir*Rand(-6,6);
                    if(Mathf.PerlinNoise(location.x*.013f+33,location.z*.013f+51)<.36f)continue;
                    Add(rng.Next(6),location,Rand(.65f,1.25f));
                }
            }
        }
        Obj.DestroyImmediate(ground);scene.plants=pts.ToArray();
        Debug.Log("S21 vegetation "+pts.Count+" crowns "+pts.Count(x=>x.model<6)+" palms "+pts.Count(x=>x.model>=6&&x.model<10)+" understory "+pts.Count(x=>x.model>=10)+" closest stem "+clearance+"m");
    }
    static void Weather(Coast world){
        var sea=GameObject.Find("Distant water | visual only").GetComponent<MeshRenderer>();
        sea.sharedMaterial=Save(new Material(Shader.Find("Southpoint/Strait")),"Tidal shelf.mat");
        var sun=RenderSettings.sun;
        sun.transform.rotation=Quaternion.LookRotation(-new Vector3(.965f,.207f,-.158f),Vector3.up);
        sun.color=new Color(1,.81f,.59f);sun.intensity=2.85f;sun.shadowStrength=.84f;sun.shadowBias=.12f;sun.shadowNormalBias=.32f;
        var sky=new Material(Shader.Find("Skybox/Cubemap"));
        var dome=Cube("Sky",512);sky.SetTexture("_Tex",dome);
        sky.SetFloat("_Exposure",.93f);RenderSettings.skybox=Save(sky,"Trade winds.mat");
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.70f,.77f,.89f);
        RenderSettings.ambientEquatorColor=new Color(.76f,.68f,.58f);
        RenderSettings.ambientGroundColor=new Color(.39f,.33f,.30f);
        RenderSettings.fogColor=new Color(.87f,.735f,.59f);RenderSettings.fogDensity=.00175f;
        RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflectionTexture=dome;
        RenderSettings.reflectionIntensity=1.15f;
        var texture=new Texture2D(1024,1024,TextureFormat.RGB24,true);
        texture.SetPixelData(File.ReadAllBytes(Root+"Editor/Aggregate.bytes"),0);
        texture.Apply(true,false);texture.filterMode=FilterMode.Trilinear;texture.anisoLevel=8;
        var grain=Save(texture,"Aggregate.asset");
        var shared=new Dictionary<Material,Material>();
        foreach(var rend in Obj.FindObjectsByType<MeshRenderer>()){
            var slots=rend.sharedMaterials;bool replace=false;
            for(int j=0;j<slots.Length;j++){
                var old=slots[j];if(!old)continue;
                string name=old.name;
                if(!shared.ContainsKey(old)){
                    var m=new Material(old);
                    if(name.Contains("Obsidian")){m.SetFloat("_Smoothness",.91f);m.SetFloat("_Metallic",.73f);m.SetColor("_BaseColor",new Color(.14f,.17f,.21f));}
                    else if(name.Contains("Champagne")){m.SetFloat("_Smoothness",.83f);m.SetFloat("_Metallic",.79f);m.SetColor("_BaseColor",new Color(.98f,.71f,.365f));}
                    else if(name=="Lagoon"||name=="Hibiscus")m.SetFloat("_Smoothness",.84f);
                    else if(name.Contains("Basalt_race")){m.SetTexture("_BaseMap",grain);m.SetTextureScale("_BaseMap",Vector2.one*.6f);m.SetColor("_BaseColor",new Color(.87f,.875f,.87f));m.SetFloat("_Smoothness",.31f);}
                    
                    else if(name.Contains("glass")){m.SetFloat("_Smoothness",.88f);m.SetFloat("_Metallic",.65f);}
                    else {Obj.DestroyImmediate(m);continue;}
                    shared[old]=Save(m,"Dusk "+name+".mat");
                }
                slots[j]=shared[old];replace=true;
            }
            if(replace)rend.sharedMaterials=slots;
        }
        Debug.Log("S21 new finishes "+shared.Count);
        foreach(int j in new[]{179,545,960,1250}){
            var name="Probe"+j;
            if(!File.Exists(Root+"Editor/"+name+".bytes"))continue;
            var go=new GameObject("Static reflections "+j);
            go.transform.position=world.sprint.cars[0].line[j]+Vector3.up*1.6f;
            var probe=go.AddComponent<ReflectionProbe>();probe.mode=ReflectionProbeMode.Custom;
            probe.customBakedTexture=Cube(name,256);probe.size=new Vector3(860,340,530);probe.blendDistance=90;
            probe.intensity=1.12f;probe.boxProjection=false;
            Debug.Log("S21 probe "+name);
        }
    }
    static void Land(Coast scene){
        var render=GameObject.Find("Terrain").GetComponent<MeshRenderer>();
        var b=render.bounds;
        int w=2048,h=1024;
        var data=new byte[w*h];Array.Fill(data,(byte)255);
        foreach(var p in scene.plants){
            var pos=p.p-b.min;float x=pos.x*w/b.size.x,y=pos.z*h/b.size.z;
            float r=(p.model>=10?1.8f:p.model<6?8f:3.7f)*p.size;
            for(int j=Mathf.Max(0,(int)(y-1.2f*r));j<=y+1.2f*r&&j<h;j++)
            for(int i=Mathf.Max(0,(int)(x-1.2f*r));i<=x+1.2f*r&&i<w;i++){
                float d=Mathf.Sqrt((i-x)*(i-x)+(j-y)*(j-y))/r;
                float strength=.54f*Mathf.Clamp01(1-d)+.24f*Mathf.Clamp01(1-d*3);
                data[j*w+i]=(byte)Mathf.Max(55,data[j*w+i]*(1-strength));
            }
        }
        var tex=new Texture2D(w,h,TextureFormat.R8,true,true);tex.SetPixelData(data,0);tex.Apply(true,false);
        var mat=new Material(Shader.Find("Southpoint/Hills"));
        mat.SetTexture("_BaseMap",render.sharedMaterial.GetTexture("_BaseMap"));
        mat.SetTexture("_Shade",Save(tex,"Root shade.asset"));
        mat.SetTexture("_Detail",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Aggregate.asset"));
        render.sharedMaterial=Save(mat,"Hillsides.mat");
    }
    public static void Make(){
        var scene=EditorSceneManager.OpenScene("Assets/Horizon20/Southpoint Sprint.unity");
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Stage copy");
        var world=new GameObject("Southpoint | Coastal forest").AddComponent<Coast>();
        world.sprint=Obj.FindAnyObjectByType<Sprint>();
        Plants(world);Weather(world);Land(world);
        Debug.Log("S21 colliders "+Obj.FindObjectsByType<Collider>().Length);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Save");
        AssetDatabase.SaveAssets();Build();
    }
    [MenuItem("Tools/Horizon/Build Stage 21 PC XR")]
    public static void Build(){
        var xr=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
        var settings=OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
        var names=new[]{"OculusTouchControllerProfile","ValveIndexControllerProfile","MetaQuestTouchPlusControllerProfile","MetaQuestTouchProControllerProfile"};
        var profiles=settings.GetFeatures().Where(f=>f&&names.Contains(f.GetType().Name)).ToArray();
        bool[] values=profiles.Select(f=>f.enabled).ToArray();
        bool init=xr.InitManagerOnStart;
        var mode=settings.renderMode;
        try{
            if(profiles.Length<2)throw new Exception("Missing OpenXR input profiles");
            foreach(var p in profiles){p.enabled=true;EditorUtility.SetDirty(p);Debug.Log("S21 profile "+p.name);}
            settings.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
            xr.InitManagerOnStart=false;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
            string path=Path.GetFullPath("../Builds/Stage21/Southpoint Dusk.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r=BuildPipeline.BuildPlayer(new[]{Scene},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
            Debug.Log("S21 BUILD "+r.summary.result+" "+r.summary.totalSize);
            if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Player build failed");
        }finally{
            for(int j=0;j<profiles.Length;j++){profiles[j].enabled=values[j];EditorUtility.SetDirty(profiles[j]);}
            settings.renderMode=mode;xr.InitManagerOnStart=init;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
        }
    }
}



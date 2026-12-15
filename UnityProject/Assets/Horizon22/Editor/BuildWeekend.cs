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
using Horizon22;
using Obj=UnityEngine.Object;
public static class BuildWeekend{
    const string Root="Assets/Horizon22/";
    const string Scene=Root+"Southpoint Weekend.unity";
    static T Save<T>(T obj,string name) where T:Obj{
        var old=AssetDatabase.LoadAssetAtPath<T>(Root+name);
        if(old){EditorUtility.CopySerialized(obj,old);EditorUtility.SetDirty(old);return old;}
        AssetDatabase.CreateAsset(obj,Root+name);return obj;
    }
    static string Read(BinaryReader b)=>System.Text.Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32()));
    static Vector3 V(BinaryReader b)=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
    static void Import(Weekend menu){
        var car=menu.race.cars[0];
        var body=new GameObject("Meridian R7");
        body.transform.SetParent(car.transform,false);menu.r7=body.transform;
        var palette=new Dictionary<string,Material>();
        int count=0;
        using(var b=new BinaryReader(File.OpenRead(Root+"Editor/Meridian.bytes"))){
            int total=b.ReadInt32();
            for(int i=0;i<total;i++){
                string part=Read(b);var node=new GameObject(part);node.transform.SetParent(body.transform,false);
                node.transform.localPosition=V(b);
                var points=new List<Vector3>();var normals=new List<Vector3>();
                int slots=b.ReadInt32();var materials=new Material[slots];var indices=new int[slots][];
                var lookup=new Dictionary<(Vector3,Vector3),int>();
                for(int j=0;j<slots;j++){
                    var name=Read(b);var rgb=V(b);var metal=b.ReadSingle();float rough=b.ReadSingle(),em=b.ReadSingle();
                    if(!palette.TryGetValue(name,out var m)){
                        bool glass=name.Contains("Laminated")||name.Contains("optical lens");
                        m=new Material(Shader.Find(glass?"Southpoint/R7Glass":"Universal Render Pipeline/Lit"));
                        if(!glass){
                            Color color=new Color(rgb.x,rgb.y,rgb.z);
                            m.SetColor("_BaseColor",color.gamma);m.SetFloat("_Metallic",metal);
                            m.SetFloat("_Smoothness",1-rough);m.SetFloat("_Cull",0);
                            if(em>.1f){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*em);}
                        }
                        palette[name]=Save(m,"R7 Finish "+palette.Count+".mat");
                    }
                    materials[j]=palette[name];
                    int size=b.ReadInt32();indices[j]=new int[size];count+=size/3;
                    for(int k=0;k<size;k++){
                        var pos=V(b);var normal=V(b);
                        if(!lookup.TryGetValue((pos,normal),out var id)){
                            id=points.Count;points.Add(pos);normals.Add(normal);lookup[(pos,normal)]=id;
                        }
                        indices[j][k]=id;
                    }
                }
                var mesh=new Mesh{name=part,indexFormat=points.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(points);mesh.SetNormals(normals);mesh.subMeshCount=slots;
                for(int j=0;j<slots;j++)mesh.SetTriangles(indices[j],j,false);
                mesh.RecalculateBounds();
                node.AddComponent<MeshFilter>().sharedMesh=Save(mesh,"R7 "+part+".asset");
                node.AddComponent<MeshRenderer>().sharedMaterials=materials;
                Debug.Log("S22 geometry "+part+" "+mesh.bounds);
            }
        }
        var display=Obj.Instantiate(menu.race.panel,body.transform);
        display.name="R7 Display";display.transform.localPosition=new Vector3(-.335f,.846f,.56f);
        display.transform.localRotation=Quaternion.identity;display.characterSize=.0034f;menu.display=display;
        body.SetActive(false);
        Debug.Log($"S22 Meridian {count} triangles {palette.Count} finishes");
    }
    public static void Make(){
        var yaml=File.ReadAllText("Assets/Horizon21/Southpoint Dusk.unity");
        foreach(var src in new[]{"Horizon20/KestrelDrive","Horizon20/SeatedDrive","Horizon20/Sprint","Horizon21/Coast"}){
            var old=AssetDatabase.AssetPathToGUID("Assets/"+src+".cs");
            var updated=AssetDatabase.AssetPathToGUID(Root+Path.GetFileName(src)+".cs");
            if(old.Length!=32||updated.Length!=32||!yaml.Contains(old))throw new Exception("Reference "+src);
            yaml=yaml.Replace(old,updated);
        }
        File.WriteAllText(Scene,yaml);AssetDatabase.ImportAsset(Scene,ImportAssetOptions.ForceSynchronousImport);
        var scene=EditorSceneManager.OpenScene(Scene);
        var race=Obj.FindAnyObjectByType<Sprint>();
        var menu=race.gameObject.AddComponent<Weekend>();menu.race=race;race.menu=menu;
        Import(menu);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Save");
        AssetDatabase.SaveAssets();Build();
    }
    [MenuItem("Tools/Horizon/Build Stage 22 PC XR")]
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
            foreach(var p in profiles){p.enabled=true;EditorUtility.SetDirty(p);Debug.Log("S22 profile "+p.name);}
            settings.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
            xr.InitManagerOnStart=false;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
            string path=Path.GetFullPath("../Builds/Stage22/Project Horizon.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r=BuildPipeline.BuildPlayer(new[]{Scene},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
            Debug.Log("S22 BUILD "+r.summary.result+" "+r.summary.totalSize);
            if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Player build failed");
        }finally{
            for(int j=0;j<profiles.Length;j++){profiles[j].enabled=values[j];EditorUtility.SetDirty(profiles[j]);}
            settings.renderMode=mode;xr.InitManagerOnStart=init;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
        }
    }
}




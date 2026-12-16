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
using Horizon26;
using Obj=UnityEngine.Object;
public static class BuildStrategy{
    const string Root="Assets/Horizon26/";
    const string Scene=Root+"Southpoint Strategy.unity";
    static void MarkBox(Sprint race){
        Physics.SyncTransforms();
        var lane=GameObject.Find("PitRoad").GetComponent<MeshCollider>();
        Vector3[] path=race.cars[0].line;
        Vector3 forward=(path[126]-path[124]).normalized;
        Vector3 right=Vector3.Cross(Vector3.up,forward).normalized;
        Vector3 pos=path[125]+right*Sprint.Offset(125);
        if(!lane.Raycast(new Ray(pos+Vector3.up*3,Vector3.down),out var hit,6))throw new Exception("Pit road surface missing");
        var root=new GameObject("Garage 08 | Service bay").transform;
        root.SetPositionAndRotation(hit.point,Quaternion.LookRotation(Vector3.ProjectOnPlane(forward,hit.normal),hit.normal));
        Material Paint(string id,Color c){
            var file=Root+id+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(file);
            if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));AssetDatabase.CreateAsset(m,file);}
            m.SetColor("_BaseColor",c);EditorUtility.SetDirty(m);return m;
        }
        var amber=Paint("Apron amber",new Color(1,.66f,.08f));
        var dark=Paint("Board",new Color(.024f,.05f,.076f));
        void Block(string name,Vector3 p,Vector3 size,Material mat){
            var b=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Obj.DestroyImmediate(b.GetComponent<BoxCollider>());b.name=name;
            b.transform.SetParent(root,false);b.transform.localPosition=p;b.transform.localScale=size;
            b.GetComponent<Renderer>().sharedMaterial=mat;
        }
        foreach(int sign in new[]{-1,1}){
            Block("Bay line",new Vector3(sign*1.52f,.023f,0),new Vector3(.125f,.016f,6.6f),amber);
            Block("Stop stripe",new Vector3(0,.026f,sign*3.25f),new Vector3(3.14f,.016f,.14f),amber);
            for(int k=0;k<4;k++)Block("Index",new Vector3(1.8f,.03f,sign*(.4f+k*.7f)),new Vector3(.42f,.02f,.28f),amber);
        }
        Block("Stand",new Vector3(2.63f,.97f,3),new Vector3(.12f,2,.12f),dark);
        Block("Pit board",new Vector3(2.63f,1.85f,3),new Vector3(1.84f,1,.1f),dark);
        Block("Header",new Vector3(2.63f,2.36f,3),new Vector3(1.84f,.11f,.11f),amber);
        var label=new GameObject("Bay number").AddComponent<TextMesh>();
        label.transform.SetParent(root,false);label.transform.localPosition=new Vector3(2.63f,1.85f,2.935f);
        label.text="BOX 08";label.fontSize=80;label.characterSize=.055f;
        label.anchor=TextAnchor.MiddleCenter;label.fontStyle=FontStyle.Bold;
        Debug.Log("S26 service bay "+hit.point);
    }
    public static void Make(){
        var yaml=File.ReadAllText("Assets/Horizon25/Southpoint Handling.unity");
        foreach(var src in new[]{"Horizon25/KestrelDrive","Horizon25/SeatedDrive","Horizon25/Sprint","Horizon25/Coast","Horizon25/Weekend","Horizon25/Conditions"}){
            var old=AssetDatabase.AssetPathToGUID("Assets/"+src+".cs");
            var updated=AssetDatabase.AssetPathToGUID(Root+Path.GetFileName(src)+".cs");
            if(old.Length!=32||updated.Length!=32||!yaml.Contains(old))throw new Exception("Reference "+src);
            yaml=yaml.Replace(old,updated);
        }
        File.WriteAllText(Scene,yaml);AssetDatabase.ImportAsset(Scene,ImportAssetOptions.ForceSynchronousImport);
        var scene=EditorSceneManager.OpenScene(Scene);
        var race=Obj.FindAnyObjectByType<Sprint>();
        var menu=race.menu;

        if(!menu.weather||!menu.weather.asphalt||!menu.tint)throw new Exception("Missing dependencies");
        MarkBox(race);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Save");
        AssetDatabase.SaveAssets();Build();
    }
    [MenuItem("Tools/Horizon/Build Stage 26 PC XR")]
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
            foreach(var p in profiles){p.enabled=true;EditorUtility.SetDirty(p);Debug.Log("S26 profile "+p.name);}
            settings.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
            xr.InitManagerOnStart=false;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
            string path=Path.GetFullPath("../Builds/Stage26/Project Horizon.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r=BuildPipeline.BuildPlayer(new[]{Scene},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
            Debug.Log("S26 BUILD "+r.summary.result+" "+r.summary.totalSize);
            if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Player build failed");
        }finally{
            for(int j=0;j<profiles.Length;j++){profiles[j].enabled=values[j];EditorUtility.SetDirty(profiles[j]);}
            settings.renderMode=mode;xr.InitManagerOnStart=init;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
        }
    }
}

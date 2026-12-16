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
using Horizon23;
using Obj=UnityEngine.Object;
public static class BuildTrial{
    const string Root="Assets/Horizon23/";
    const string Scene=Root+"Southpoint Trial.unity";
    public static void Make(){
        var yaml=File.ReadAllText("Assets/Horizon22/Southpoint Weekend.unity");
        foreach(var src in new[]{"Horizon22/KestrelDrive","Horizon22/SeatedDrive","Horizon22/Sprint","Horizon22/Coast","Horizon22/Weekend"}){
            var old=AssetDatabase.AssetPathToGUID("Assets/"+src+".cs");
            var updated=AssetDatabase.AssetPathToGUID(Root+Path.GetFileName(src)+".cs");
            if(old.Length!=32||updated.Length!=32||!yaml.Contains(old))throw new Exception("Reference "+src);
            yaml=yaml.Replace(old,updated);
        }
        File.WriteAllText(Scene,yaml);AssetDatabase.ImportAsset(Scene,ImportAssetOptions.ForceSynchronousImport);
        var scene=EditorSceneManager.OpenScene(Scene);
        var race=Obj.FindAnyObjectByType<Sprint>();
        var menu=race.menu;
        var tint=AssetDatabase.LoadAssetAtPath<Material>(Root+"Pace.mat");
        if(!tint){tint=new Material(Shader.Find("Southpoint/Pace"));AssetDatabase.CreateAsset(tint,Root+"Pace.mat");}
        menu.tint=tint;EditorUtility.SetDirty(menu);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Save");
        AssetDatabase.SaveAssets();Build();
    }
    [MenuItem("Tools/Horizon/Build Stage 23 PC XR")]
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
            foreach(var p in profiles){p.enabled=true;EditorUtility.SetDirty(p);Debug.Log("S23 profile "+p.name);}
            settings.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
            xr.InitManagerOnStart=false;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
            string path=Path.GetFullPath("../Builds/Stage23/Project Horizon.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r=BuildPipeline.BuildPlayer(new[]{Scene},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
            Debug.Log("S23 BUILD "+r.summary.result+" "+r.summary.totalSize);
            if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Player build failed");
        }finally{
            for(int j=0;j<profiles.Length;j++){profiles[j].enabled=values[j];EditorUtility.SetDirty(profiles[j]);}
            settings.renderMode=mode;xr.InitManagerOnStart=init;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
        }
    }
}





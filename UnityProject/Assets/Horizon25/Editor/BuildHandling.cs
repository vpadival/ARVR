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
using Horizon25;
using Obj=UnityEngine.Object;
public static class BuildHandling{
    const string Root="Assets/Horizon25/";
    const string Scene=Root+"Southpoint Handling.unity";
    public static void Make(){
        var yaml=File.ReadAllText("Assets/Horizon24/Southpoint Weather.unity");
        foreach(var src in new[]{"Horizon24/KestrelDrive","Horizon24/SeatedDrive","Horizon24/Sprint","Horizon24/Coast","Horizon24/Weekend","Horizon24/Conditions"}){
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
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Save");
        AssetDatabase.SaveAssets();Build();
    }
    [MenuItem("Tools/Horizon/Build Stage 25 PC XR")]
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
            foreach(var p in profiles){p.enabled=true;EditorUtility.SetDirty(p);Debug.Log("S25 profile "+p.name);}
            settings.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
            xr.InitManagerOnStart=false;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
            string path=Path.GetFullPath("../Builds/Stage25/Project Horizon.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r=BuildPipeline.BuildPlayer(new[]{Scene},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
            Debug.Log("S25 BUILD "+r.summary.result+" "+r.summary.totalSize);
            if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Player build failed");
        }finally{
            for(int j=0;j<profiles.Length;j++){profiles[j].enabled=values[j];EditorUtility.SetDirty(profiles[j]);}
            settings.renderMode=mode;xr.InitManagerOnStart=init;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
        }
    }
}


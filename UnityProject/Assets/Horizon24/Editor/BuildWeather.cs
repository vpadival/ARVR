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
using Horizon24;
using Obj=UnityEngine.Object;
public static class BuildWeather{
    const string Root="Assets/Horizon24/";
    const string Scene=Root+"Southpoint Weather.unity";
    public static void Make(){
        var yaml=File.ReadAllText("Assets/Horizon23/Southpoint Trial.unity");
        foreach(var src in new[]{"Horizon23/KestrelDrive","Horizon23/SeatedDrive","Horizon23/Sprint","Horizon23/Coast","Horizon23/Weekend"}){
            var old=AssetDatabase.AssetPathToGUID("Assets/"+src+".cs");
            var updated=AssetDatabase.AssetPathToGUID(Root+Path.GetFileName(src)+".cs");
            if(old.Length!=32||updated.Length!=32||!yaml.Contains(old))throw new Exception("Reference "+src);
            yaml=yaml.Replace(old,updated);
        }
        File.WriteAllText(Scene,yaml);AssetDatabase.ImportAsset(Scene,ImportAssetOptions.ForceSynchronousImport);
        var scene=EditorSceneManager.OpenScene(Scene);
        var race=Obj.FindAnyObjectByType<Sprint>();
        var menu=race.menu;

        Material MakeMaterial(string id){
            var path=Root+id+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Southpoint/"+id));AssetDatabase.CreateAsset(mat,path);}
            return mat;
        }
        menu.weather=menu.gameObject.AddComponent<Conditions>();
        menu.weather.race=race;
        menu.weather.sky=MakeMaterial("Maritime");
        menu.weather.ocean=MakeMaterial("Sea24");
        menu.weather.rain=MakeMaterial("Shower");
        menu.weather.asphalt=AssetDatabase.LoadAssetAtPath<Material>("Assets/Horizon21/Dusk H17_015_SPC_Basalt_race_asphalt.mat");
        if(!menu.weather.asphalt||!menu.tint)throw new Exception("Missing surface material");
        EditorUtility.SetDirty(menu);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Save");
        AssetDatabase.SaveAssets();Build();
    }
    [MenuItem("Tools/Horizon/Build Stage 24 PC XR")]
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
            foreach(var p in profiles){p.enabled=true;EditorUtility.SetDirty(p);Debug.Log("S24 profile "+p.name);}
            settings.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
            xr.InitManagerOnStart=false;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
            string path=Path.GetFullPath("../Builds/Stage24/Project Horizon.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r=BuildPipeline.BuildPlayer(new[]{Scene},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
            Debug.Log("S24 BUILD "+r.summary.result+" "+r.summary.totalSize);
            if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Player build failed");
        }finally{
            for(int j=0;j<profiles.Length;j++){profiles[j].enabled=values[j];EditorUtility.SetDirty(profiles[j]);}
            settings.renderMode=mode;xr.InitManagerOnStart=init;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
        }
    }
}

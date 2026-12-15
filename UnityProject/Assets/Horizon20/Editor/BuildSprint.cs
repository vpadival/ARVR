using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.OpenXR;
using UnityEditor.XR.Management;
using UnityEngine.XR.Interaction.Toolkit;

using Horizon20;

public static class BuildSprint
{
    const string Scene="Assets/Horizon20/Southpoint Sprint.unity";
    static Transform Node(string name,Transform parent){
        var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
    }
    static Material Paint(string name,Color col){
        string path="Assets/Horizon20/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){
            m=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Horizon17/Surfaces/H17_000_H9_Obsidian_metallic_body.mat"));
            AssetDatabase.CreateAsset(m,path);
        }
        m.SetColor("_BaseColor",col);m.SetFloat("_Metallic",.38f);m.SetFloat("_Smoothness",.68f);
        EditorUtility.SetDirty(m);return m;
    }
    static void Repaint(Transform root,Material body,Material trim){
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
            var a=r.sharedMaterials;
            for(int i=0;i<a.Length;i++){
                if(!a[i])continue;
                if(a[i].name.Contains("Obsidian"))a[i]=body;
                if(a[i].name.Contains("Champagne"))a[i]=trim;
            }
            r.sharedMaterials=a;
        }
    }
    public static void Make(){
        var yaml=File.ReadAllText("Assets/Horizon19/Southpoint XR.unity");
        foreach(var script in new[]{"Horizon18/KestrelDrive","Horizon19/SeatedDrive"}){
            var old=AssetDatabase.AssetPathToGUID("Assets/"+script+".cs");
            var updated=AssetDatabase.AssetPathToGUID("Assets/Horizon20/"+Path.GetFileName(script)+".cs");
            if(old.Length!=32||updated.Length!=32||!yaml.Contains(old))throw new Exception("Missing reference "+script);
            yaml=yaml.Replace(old,updated);
        }
        File.WriteAllText(Scene,yaml);AssetDatabase.ImportAsset(Scene,ImportAssetOptions.ForceSynchronousImport);
        var scene=EditorSceneManager.OpenScene(Scene);
        var seat=UnityEngine.Object.FindAnyObjectByType<SeatedDrive>();
        var player=seat.car;
        var race=Node("Southpoint | Sprint director",null).gameObject.AddComponent<Sprint>();
        race.seat=seat;race.cars=new KestrelDrive[3];race.cars[0]=player;player.race=race;
        int grid=Enumerable.Range(0,player.line.Length).OrderBy(i=>player.line[i].sqrMagnitude).First();
        race.grid=grid;race.finish=164;
        var trim=Paint("Ice",new Color(.92f,.98f,1));
        Physics.SyncTransforms();
        for(int i=1;i<=2;i++){
            var bot=UnityEngine.Object.Instantiate(player,player.transform.parent);
            bot.name=i==1?"Kestrel 27 | Lagoon":"Kestrel 54 | Hibiscus";
            UnityEngine.Object.DestroyImmediate(bot.GetComponent<SeatedDrive>());
            UnityEngine.Object.DestroyImmediate(bot.eye.gameObject);
            bot.eye=null;bot.view=null;bot.rival=true;bot.engine.spatialBlend=1;
            bot.engine.minDistance=4;bot.engine.maxDistance=75;bot.engine.dopplerLevel=.32f;
            bot.engine.volume=.08f;
            int j=grid+(i==1?6:3);
            var f=(player.line[j+1]-player.line[j-1]).normalized;
            var p=player.line[j]+Vector3.Cross(Vector3.up,f).normalized*(i==1?-3.35f:3.35f);
            if(!player.raceway.Raycast(new Ray(p+Vector3.up*3,Vector3.down),out var hit,6))throw new Exception("Spawn missed");
            bot.transform.SetPositionAndRotation(hit.point+hit.normal*.055f,Quaternion.LookRotation(f,hit.normal));
            Repaint(bot.transform,i==1?Paint("Lagoon",new Color(.01f,.68f,.78f)):Paint("Hibiscus",new Color(.94f,.045f,.14f)),trim);
            race.cars[i]=bot;
        }
        var status=UnityEngine.Object.Instantiate(seat.readout,player.steering);
        status.name="Steering | Position and time";status.text="READY";
        status.transform.localPosition=new Vector3(0,-.012f,-.052f);
        status.characterSize=.00245f;status.color=new Color(1,.78f,.29f);race.panel=status;
        race.lamps=new Renderer[5];
        var lightMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Horizon18/InstrumentGold.mat");
        float dist=0;int row=0;
        while(dist+Vector3.Distance(player.line[row+1],player.line[row])<407.45f){dist+=Vector3.Distance(player.line[row+1],player.line[row]);row++;}
        var tangent=(player.line[row+1]-player.line[row]).normalized;
        var cross=Vector3.Cross(Vector3.up,tangent).normalized;
        for(int i=0;i<5;i++){
            var bulb=GameObject.CreatePrimitive(PrimitiveType.Sphere);UnityEngine.Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.name="Launch light "+(i+1);bulb.transform.SetParent(race.transform);
            bulb.transform.position=player.line[row]+tangent*(407.38f-dist)+Vector3.up*6.88f+cross*(i-2)*1.2f;
            bulb.transform.localScale=Vector3.one*.65f;
            race.lamps[i]=bulb.GetComponent<Renderer>();race.lamps[i].sharedMaterial=lightMat;
        }
        Debug.Log("S20 grid "+grid+" finish "+race.finish+" gantry "+row);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Scene save");
        AssetDatabase.SaveAssets();Build();
    }
    [MenuItem("Tools/Horizon/Build Stage 20 PC XR")]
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
            foreach(var p in profiles){p.enabled=true;EditorUtility.SetDirty(p);Debug.Log("S20 profile "+p.name);}
            settings.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
            xr.InitManagerOnStart=false;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
            string path=Path.GetFullPath("../Builds/Stage20/Southpoint Sprint.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r=BuildPipeline.BuildPlayer(new[]{Scene},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
            Debug.Log("S20 BUILD "+r.summary.result+" "+r.summary.totalSize);
            if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Player build failed");
        }finally{
            for(int j=0;j<profiles.Length;j++){profiles[j].enabled=values[j];EditorUtility.SetDirty(profiles[j]);}
            settings.renderMode=mode;xr.InitManagerOnStart=init;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
        }
    }
}

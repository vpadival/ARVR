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
using Horizon18;
using Horizon19;

public static class BuildSeat
{
    const string Scene="Assets/Horizon19/Southpoint XR.unity";
    static Transform Node(string name,Transform parent){
        var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
    }
    public static void Make(){
        var scene=EditorSceneManager.OpenScene("Assets/Horizon18/Southpoint.unity");
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Could not prepare Stage 19 copy");
        var car=UnityEngine.Object.FindAnyObjectByType<KestrelDrive>();
        var seat=car.gameObject.AddComponent<SeatedDrive>();seat.car=car;
        var baseNode=Node("H19 | Seated XR Origin",car.eye);
        var floor=Node("Device space",baseNode);seat.tracking=Node("Calibrated seat",floor);
        var head=Node("OpenXR eyes",seat.tracking);
        var camera=head.gameObject.AddComponent<Camera>();camera.enabled=false;
        camera.nearClipPlane=.024f;camera.farClipPlane=2100;camera.fieldOfView=77;
        head.gameObject.AddComponent<AudioListener>().enabled=false;seat.head=camera;
        var pose=head.gameObject.AddComponent<TrackedPoseDriver>();pose.enabled=false;
        pose.positionInput=new InputActionProperty(new InputAction("Head position",InputActionType.Value,"<XRHMD>/centerEyePosition"));
        pose.rotationInput=new InputActionProperty(new InputAction("Head rotation",InputActionType.Value,"<XRHMD>/centerEyeRotation"));
        pose.trackingStateInput=new InputActionProperty(new InputAction("Head tracking",InputActionType.Value,"<XRHMD>/trackingState"));
        pose.updateType=TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        var origin=baseNode.gameObject.AddComponent<XROrigin>();seat.rig=origin;origin.enabled=false;
        origin.Origin=baseNode.gameObject;origin.CameraFloorOffsetObject=floor.gameObject;
        origin.Camera=camera;origin.CameraYOffset=0;origin.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Device;
        new GameObject("H19 | Interaction manager").AddComponent<XRInteractionManager>();
        var panel=car.steering.Find("Live instrument");
        panel.localScale=new Vector3(.127f,.045f,.002f);
        foreach(var seg in car.segments)seg.transform.localPosition+=Vector3.left*.038f;
        var speed=Node("Speed kmh",car.steering);
        speed.localPosition=new Vector3(.018f,.025f,-.051f);
        var txt=speed.gameObject.AddComponent<TextMesh>();
        txt.text="000";txt.anchor=TextAnchor.MiddleCenter;txt.alignment=TextAlignment.Center;
        txt.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.GetComponent<MeshRenderer>().sharedMaterial=txt.font.material;
        txt.fontSize=80;txt.characterSize=.0047f;txt.fontStyle=FontStyle.Bold;
        txt.color=new Color(.82f,.98f,1);
        seat.readout=txt;
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Scene save");
        AssetDatabase.SaveAssets();
        Build();
    }
    [MenuItem("Tools/Horizon/Build Stage 19 PC XR")]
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
            foreach(var p in profiles){p.enabled=true;EditorUtility.SetDirty(p);Debug.Log("S19 profile "+p.name);}
            settings.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
            xr.InitManagerOnStart=false;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
            string path=Path.GetFullPath("../Builds/Stage19/Project Horizon XR.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r=BuildPipeline.BuildPlayer(new[]{Scene},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
            Debug.Log("S19 BUILD "+r.summary.result+" "+r.summary.totalSize);
            if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Player build failed");
        }finally{
            for(int j=0;j<profiles.Length;j++){profiles[j].enabled=values[j];EditorUtility.SetDirty(profiles[j]);}
            settings.renderMode=mode;xr.InitManagerOnStart=init;
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();
        }
    }
}

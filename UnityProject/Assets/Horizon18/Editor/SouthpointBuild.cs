using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System.IO;
using Horizon18;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management;
public static class SouthpointBuild
{
    [System.Serializable] class Route {public float[] surfaceSamples=null;}
    const string scenePath="Assets/Horizon18/Southpoint.unity";
    static void Shape(GameObject owner,Vector3 center,Vector3 size){
        var box=owner.AddComponent<BoxCollider>();box.center=center;box.size=size;
    }
    static Material Finish(string name,Color color){
        string path="Assets/Horizon18/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.25f);EditorUtility.SetDirty(m);
        return m;
    }
    static GameObject Visual(string label,Transform parent,Vector3 center,Vector3 size,Material surface){
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(obj.GetComponent<BoxCollider>());obj.name=label;
        obj.transform.SetParent(parent,false);obj.transform.localPosition=center;obj.transform.localScale=size;
        var r=obj.GetComponent<MeshRenderer>();r.sharedMaterial=surface;r.shadowCastingMode=ShadowCastingMode.Off;
        return obj;
    }
    public static void Make(){
        var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
        var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Horizon17/Southpoint17.prefab"));
        PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        root.name="Southpoint | Stage 18";
        var car=root.transform.Find("Kestrel F09");
        car.localScale=Vector3.one;
        car.gameObject.layer=2;
        var rb=car.gameObject.AddComponent<Rigidbody>();
        rb.mass=815;rb.interpolation=RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        rb.solverIterations=12;rb.solverVelocityIterations=5;rb.angularDamping=.55f;
        Shape(car.gameObject,new Vector3(0,.37f,-.38f),new Vector3(1.54f,.47f,2.85f));
        Shape(car.gameObject,new Vector3(0,.30f,1.64f),new Vector3(.47f,.31f,1.74f));
        Shape(car.gameObject,new Vector3(0,.24f,2.4f),new Vector3(1.87f,.17f,.36f));
        Shape(car.gameObject,new Vector3(0,.59f,-2.1f),new Vector3(1.1f,.85f,.75f));
        var c=car.gameObject.AddComponent<KestrelDrive>();
        c.wheels=new Transform[4];c.uprights=new Transform[4];c.tires=new WheelCollider[4];
        string[] tags={"FL","FR","RL","RR"};
        for(int i=0;i<4;i++){
            c.wheels[i]=car.Find("Wheel_"+tags[i]);c.uprights[i]=car.Find("Upright_"+tags[i]);
            var go=new GameObject("Physics "+tags[i]);go.layer=2;go.transform.SetParent(car,false);
            go.transform.localPosition=c.wheels[i].localPosition+Vector3.up*.069f;
            var t=go.AddComponent<WheelCollider>();c.tires[i]=t;
            t.mass=i<2?19:22;t.radius=i<2?.361f:.371f;t.suspensionDistance=.18f;
            t.suspensionSpring=new JointSpring{spring=i<2?48000:56000,damper=i<2?5000:5800,targetPosition=.42f};
            t.forceAppPointDistance=.15f;t.wheelDampingRate=.5f;
            var f=t.forwardFriction;f.stiffness=1.48f;t.forwardFriction=f;
            var side=t.sidewaysFriction;side.stiffness=i<2?1.65f:1.82f;t.sidewaysFriction=side;
        }
        c.raceway=root.transform.Find("Raceway").GetComponent<MeshCollider>();
        var samples=JsonUtility.FromJson<Route>(File.ReadAllText("Assets/Horizon17/Horizon.json")).surfaceSamples;
        c.line=new Vector3[samples.Length/3-1];
        for(int i=0;i<c.line.Length;i++)c.line[i]=new Vector3(samples[3*i],samples[3*i+1],samples[3*i+2]);
        c.steering=car.Find("Steering");c.eye=car.Find("Eye estimate");c.pilot=car.Find("Driver").GetComponent<Renderer>();
        var camera=Camera.main;c.view=camera;camera.nearClipPlane=.035f;camera.farClipPlane=2150;
        camera.transform.position=car.TransformPoint(0,2.5f,-6.6f);
        camera.transform.LookAt(car.TransformPoint(0,.72f,3.5f));camera.fieldOfView=58;
        c.engine=car.gameObject.AddComponent<AudioSource>();
        c.engine.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Horizon18/KestrelLoop.wav");
        c.engine.loop=true;c.engine.playOnAwake=true;c.engine.volume=.2f;c.engine.pitch=.65f;
        var sun=Object.FindAnyObjectByType<Light>();sun.transform.eulerAngles=new Vector3(32,-40,0);
        sun.color=new Color(1,.887f,.745f);sun.intensity=2.1f;sun.shadows=LightShadows.Soft;
        RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.69f,.79f,.95f);
        RenderSettings.ambientEquatorColor=new Color(.58f,.63f,.69f);
        RenderSettings.ambientGroundColor=new Color(.35f,.32f,.28f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=.0022f;RenderSettings.fogColor=new Color(.75f,.823f,.88f);
        string skyPath="Assets/Horizon18/MaritimeSky.mat";
        var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if(!sky){sky=new Material(RenderSettings.skybox);AssetDatabase.CreateAsset(sky,skyPath);}
        sky.SetColor("_GroundColor",new Color(.64f,.77f,.87f));EditorUtility.SetDirty(sky);
        RenderSettings.skybox=sky;
        Visual("Distant water | visual only",root.transform,new Vector3(170,-98.8f,150),new Vector3(5000,1,5000),Finish("Strait",new Color(.12f,.46f,.57f)));
        var screen=Visual("Live instrument",c.steering,new Vector3(0,.025f,-.049f),new Vector3(.085f,.045f,.002f),Finish("Readout",new Color(.015f,.05f,.057f)));
        var glow=Finish("InstrumentGold",new Color(1,.75f,.28f));glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(1,.59f,.17f)*2f);
        c.segments=new GameObject[7];
        float[] sx={0,1,1,0,-1,-1,0},sy={2,1,-1,-2,-1,1,0};
        for(int j=0;j<7;j++){
            var pos=new Vector3(.008f*sx[j],.025f+.008f*sy[j],-.0506f);
            var size=sx[j]==0?new Vector3(.014f,.0028f,.0007f):new Vector3(.0028f,.0135f,.0007f);
            c.segments[j]=Visual("Readout "+j,c.steering,pos,size,glow);
        }
        if(!EditorSceneManager.SaveScene(scene,scenePath))throw new System.Exception("Scene save");
        AssetDatabase.SaveAssets();
        Build();
    }
    public static void Build(){
        var xr=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
        bool init=xr&&xr.InitManagerOnStart;
        try{
            if(xr){xr.InitManagerOnStart=false;EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();}
            string exe=Path.GetFullPath("../Builds/Stage18/Project Horizon.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(exe));
            var report=BuildPipeline.BuildPlayer(new[]{scenePath},exe,BuildTarget.StandaloneWindows64,BuildOptions.None);
            Debug.Log("H18 BUILD "+report.summary.result+" "+report.summary.totalSize);
            if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
        }finally{
            if(xr){xr.InitManagerOnStart=init;EditorUtility.SetDirty(xr);AssetDatabase.SaveAssets();}
        }
    }
}


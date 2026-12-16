using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Horizon26 {
[DefaultExecutionOrder(-20)]
public sealed class Conditions : MonoBehaviour {
    public Sprint race;
    public Material sky,rain,asphalt;
    public int forecast,daylight;
    static readonly string[] Weather={"CLEAR","RAIN","CHANGING"};
    static readonly string[] Hours={"DUSK","MORNING","NOON"};
    public string Forecast=>Weather[forecast];
    public string Hour=>Hours[daylight];
    public string Key=>forecast+"_"+daylight+"_"+race.menu.AssistKey+"_"+race.menu.startTire;
    public float Wet {get;private set;}
    public float Rain {get;private set;}
    public string Status=>Rain>.2f?"RAIN":Wet>.08f?"DAMP":"DRY";
    public float Grip=>1-.24f*Wet;
    public float PeakWet {get;private set;}
    public bool Drying {get;private set;}
    readonly List<(Renderer renderer,int index)> road=new();
    readonly List<(WheelCollider wheel,WheelFrictionCurve forward,WheelFrictionCurve side,KestrelDrive car,int slot)> tires=new();
    MaterialPropertyBlock props;
    Mesh drops;
    MeshRenderer curtains;
    public Material ocean;
    Material water;
    readonly List<(ReflectionProbe probe,float initial)> probes=new();
    AudioSource patter;
    Light sun;
    Quaternion evening;
    float previewClock;
    int phase=-1;
    bool graphics;
    void Awake(){
        sun=RenderSettings.sun;evening=sun.transform.rotation;
        foreach(var car in race.cars)for(int i=0;i<car.tires.Length;i++){
            var w=car.tires[i];tires.Add((w,w.forwardFriction,w.sidewaysFriction,car,i));
        }
        foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include)){
            var slots=r.sharedMaterials;
            for(int i=0;i<slots.Length;i++)if(slots[i]==asphalt)road.Add((r,i));
        }
        Debug.Log($"S26 road slots={road.Count} tires={tires.Count}");
        graphics=SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null;
        if(graphics){
            foreach(var probe in FindObjectsByType<ReflectionProbe>())probes.Add((probe,probe.intensity));
            water=new Material(ocean);
            foreach(var r in FindObjectsByType<MeshRenderer>()){
                var mats=r.sharedMaterials;
                bool changed=false;
                for(int i=0;i<mats.Length;i++){
                    if(mats[i]&&mats[i].shader.name=="Southpoint/Strait"){mats[i]=water;changed=true;}
                }
                if(changed){r.sharedMaterials=mats;Debug.Log("S26 coastal lighting "+r.name);}
            }
            sky=new Material(sky);rain=new Material(rain);
            // Draw the shower before the screen-space menu.
            rain.renderQueue=(int)RenderQueue.Transparent-1;
            sky.SetTexture("_Sky",RenderSettings.skybox.GetTexture("_Tex"));
            RenderSettings.skybox=sky;
            props=new MaterialPropertyBlock();
            CreateShower();
        }
        ResetConditions();
    }
    public void ResetConditions(){
        phase=-1;PeakWet=0;Drying=false;
        Simulate(0);
        if(graphics)Lighting();
    }
    void FixedUpdate(){
        if(!race.menu.Blocked&&race.Racing&&!race.Finished&&forecast==2&&race.Clock<138)Simulate(race.Clock);
        else ApplyGrip();
    }
    void Simulate(float t){
        float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        Rain=forecast==0?0:forecast==1?1:Ease(12,29)*(1-Ease(62,81));
        Wet=forecast==0?0:forecast==1?1:Ease(15,44)*(1-Ease(74,137));
        int state=Rain>.2f?1:Wet>.08f?2:0;
        if(phase!=state){phase=state;Debug.Log($"S26 {Hour} {Forecast} at {t:F1}s {Status} wet={Wet:F2} grip={Grip:F2}");}
        PeakWet=Mathf.Max(PeakWet,Wet);Drying|=t>81&&Wet>.2f&&Rain==0;
        ApplyGrip();
    }
    float Factor(KestrelDrive car,int i)=>car.GripFactor[i]>0?car.GripFactor[i]:1;
    void ApplyGrip(){
        foreach(var entry in tires){
            float tire=Factor(entry.car,entry.slot);
            var f=entry.forward;var s=entry.side;
            f.stiffness*=(1-.19f*Wet)*tire;s.stiffness*=Grip*tire;
            entry.wheel.forwardFriction=f;entry.wheel.sidewaysFriction=s;
        }
    }
    public bool Verify(){
        if(road.Count==0||tires.Count!=12)return false;
        foreach(var e in tires){
            if(Mathf.Abs(e.wheel.sidewaysFriction.stiffness-e.side.stiffness*Grip*Factor(e.car,e.slot))>.01f||
               Mathf.Abs(e.wheel.forwardFriction.stiffness-e.forward.stiffness*(1-.19f*Wet)*Factor(e.car,e.slot))>.01f)return false;
        }
        return forecast==0?PeakWet==0:PeakWet>.99f&&(forecast==1||Drying);
    }
    void Lighting(){
        bool noon=daylight==2,morning=daylight==1;
        float cover=forecast==2?Mathf.Max(Rain,.46f*Wet):Rain;
        sun.transform.rotation=noon?Quaternion.Euler(64,34,0):morning?Quaternion.Euler(19,128,0):evening;
        sun.color=Color.Lerp(noon?new Color(1,.977f,.94f):morning?new Color(1,.852f,.705f):new Color(1,.81f,.59f),new Color(.78f,.858f,1),cover);
        sun.intensity=Mathf.Lerp(noon?2.55f:morning?2.7f:2.85f,.49f,cover);
        sun.shadowStrength=Mathf.Lerp(.93f,.34f,cover);
        RenderSettings.fogDensity=Mathf.Lerp(noon?.0012f:morning?.0022f:.00175f,.0051f,cover);
        var horizon=noon?new Color(.78f,.884f,.998f):morning?new Color(1,.82f,.697f):new Color(.87f,.735f,.59f);
        RenderSettings.fogColor=Color.Lerp(horizon,new Color(.70f,.77f,.815f),cover);
        RenderSettings.ambientSkyColor=Color.Lerp(noon?new Color(.74f,.85f,1):new Color(.7f,.77f,.89f),new Color(.56f,.659f,.75f),cover);
        RenderSettings.ambientEquatorColor=Color.Lerp(noon?new Color(.72f,.78f,.84f):new Color(.76f,.68f,.58f),new Color(.48f,.56f,.65f),cover);
        RenderSettings.ambientGroundColor=Color.Lerp(new Color(.39f,.33f,.3f),new Color(.21f,.25f,.3f),cover);
        float scale=Mathf.Lerp(daylight==0?1f:.78f,.28f,cover);
        RenderSettings.reflectionIntensity=1.15f*scale;
        foreach(var item in probes)item.probe.intensity=item.initial*scale;
        sky.SetColor("_Horizon",horizon.linear);
        sky.SetColor("_Zenith",noon?new Color(.035f,.236f,.64f):new Color(.09f,.295f,.51f));
        sky.SetVector("_SunVector",-sun.transform.forward);
        sky.SetFloat("_Dusk",daylight==0?1:0);sky.SetFloat("_Cloud",cover);
        water.SetVector("_SunVector",-sun.transform.forward);
        water.SetVector("_SeaMist",RenderSettings.fogColor.linear);
        water.SetFloat("_Cloud",cover);
        props.SetFloat("_Smoothness",Mathf.Lerp(.31f,.58f,Wet));
        props.SetFloat("_Metallic",Wet*.055f);
        props.SetColor("_BaseColor",Color.Lerp(asphalt.GetColor("_BaseColor"),new Color(.48f,.56f,.63f),Wet));
        foreach(var slot in road)slot.renderer.SetPropertyBlock(props,slot.index);
    }
    void LateUpdate(){
        if(!graphics)return;
        if(race.menu.Showcase)previewClock+=Time.unscaledDeltaTime;
        float t=race.menu.Showcase?previewClock:race.Clock;
        if(forecast==2)Lighting();
        sky.SetFloat("_Clock",t);
        var car=race.cars[0];
        patter.volume=Rain*(car.Cockpit?.092f:.17f);
        curtains.enabled=Rain>.001f;
        if(!curtains.enabled)return;
        var cam=race.seat.InSeat?race.seat.head:car.view;
        rain.SetFloat("_Clock",t);rain.SetFloat("_Density",Rain);
        rain.SetVector("_Velocity",race.menu.Showcase?Vector3.zero:car.GetComponent<Rigidbody>().linearVelocity);
        curtains.transform.position=cam.transform.position;
    }
    void CreateShower(){
        const int count=3200;
        var random=new System.Random(2401);
        float Unit()=>(float)random.NextDouble();
        Vector3[] v=new Vector3[4*count];Vector2[] uv=new Vector2[v.Length];int[] ids=new int[6*count];
        for(int i=0;i<count;i++){
            Vector3 seed=new Vector3(Unit(),Unit(),Unit());int j=i*4,k=i*6;
            for(int h=0;h<4;h++){v[j+h]=seed;uv[j+h]=new Vector2(h%2,h/2);}
            ids[k]=j;ids[k+1]=j+1;ids[k+2]=j+2;ids[k+3]=j+1;ids[k+4]=j+3;ids[k+5]=j+2;
        }
        drops=new Mesh{name="Local shower",vertices=v,uv=uv,triangles=ids,bounds=new Bounds(Vector3.zero,Vector3.one*40)};
        var field=new GameObject("Rain volume");
        field.AddComponent<MeshFilter>().sharedMesh=drops;
        curtains=field.AddComponent<MeshRenderer>();curtains.sharedMaterial=rain;
        curtains.shadowCastingMode=ShadowCastingMode.Off;curtains.receiveShadows=false;
        curtains.lightProbeUsage=LightProbeUsage.Off;
        patter=gameObject.AddComponent<AudioSource>();patter.loop=true;patter.volume=0;
        float[] samples=new float[44100*6];float low=0,hit=0;
        for(int i=0;i<samples.Length;i++){
            float noise=Unit()*2-1;low+=.14f*(noise-low);
            hit=Unit()<.004f?Unit():hit*.976f;
            samples[i]=(noise*(.18f+.36f*hit)+.72f*low)*Mathf.Min(1,Mathf.Min(i,samples.Length-1-i)*.002f);
        }
        patter.clip=AudioClip.Create("Rainfall",samples.Length,1,44100,false);patter.clip.SetData(samples,0);patter.Play();
    }
    void OnDestroy(){
        if(drops){Destroy(water);Destroy(drops);Destroy(rain);Destroy(sky);}
        if(patter)Destroy(patter.clip);
    }
}
}

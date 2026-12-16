using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Horizon26 {
// Standing-start reference. Time is sampled in physics ticks, never render frames.
public sealed class Pace {
    struct Sample {
        public float time,station;
        public Vector3 position;
        public Quaternion rotation;
    }
    const int Magic=230103;
    const int Limit=36000;
    readonly List<Sample> recording=new List<Sample>(4096);
    readonly List<Sample> prior=new List<Sample>(4096);
    readonly float[] gates=new float[3];
    string file;
    GameObject ghost;
    int frame,ticks;
    float farthest;
    public float Best {get;private set;}
    public bool Saved {get;private set;}
    public bool Failed {get;private set;}
    public bool Visible=>ghost&&ghost.activeSelf;
    public bool HasDelta {get;private set;}
    public float Delta {get;private set;}
    public string Gap=>HasDelta?Delta.ToString("+0.00;-0.00;0.00"):"--";
    public float Sector(int i)=>gates[i]-(i==0?0:gates[i-1]);
    public void Clear(){
        if(ghost){ghost.SetActive(false);UnityEngine.Object.Destroy(ghost);}
        prior.Clear();recording.Clear();
        Best=Delta=farthest=0;frame=ticks=0;Failed=Saved=HasDelta=false;
    }
    public void Load(int vehicle,bool test,string conditions){
        Clear();
        file=Path.Combine(test?Application.temporaryCachePath:Application.persistentDataPath,
            "Southpoint26_"+conditions+"_"+(test?"test_":"")+(vehicle==0?"F09":"R7")+".bin");
        if(!File.Exists(file))return;
        try{
            using(var b=new BinaryReader(File.OpenRead(file))){
                if(b.ReadInt32()!=Magic||b.ReadInt32()!=vehicle)throw new InvalidDataException();
                int count=b.ReadInt32();
                if(count<2||count>Limit)throw new InvalidDataException();
                float last=0;
                for(int i=0;i<3;i++){
                    gates[i]=b.ReadSingle();
                    if(!(gates[i]>last&&gates[i]<1900))throw new InvalidDataException();
                    last=gates[i];
                }
                float time=-1,station=-1;
                for(int i=0;i<count;i++){
                    var s=new Sample{time=b.ReadSingle(),station=b.ReadSingle(),
                        position=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle()),
                        rotation=new Quaternion(b.ReadSingle(),b.ReadSingle(),b.ReadSingle(),b.ReadSingle())};
                    if(!(s.time>time&&s.station>=station&&s.station<2000&&s.position.sqrMagnitude<1e9f&&
                        Mathf.Abs(Quaternion.Dot(s.rotation,s.rotation)-1)<.01f))throw new InvalidDataException();
                    prior.Add(s);time=s.time;station=s.station;
                }
                if(time!=gates[2]||b.BaseStream.Position!=b.BaseStream.Length)throw new InvalidDataException();
                Best=time;
                Debug.Log($"S26 loaded vehicle={vehicle} time={Best:F3} samples={count}");
            }
        }catch(Exception e){Clear();Debug.LogWarning("Unreadable time trial reference "+e.Message);}
    }
    public void Begin(KestrelDrive car,Material tint,bool show){
        Capture(car,0,0);
        if(Best==0||!show)return;
        ghost=new GameObject("Personal best");
        // Copy render geometry only. No colliders, rigidbodies, listeners or controllers.
        foreach(var source in car.GetComponentsInChildren<MeshFilter>()){
            var mr=source.GetComponent<MeshRenderer>();
            if(!mr||!mr.enabled||!source.sharedMesh||source.GetComponent<TextMesh>()||
               source.transform.IsChildOf(car.eye))continue;
            var child=new GameObject(source.name).transform;
            child.SetParent(ghost.transform,false);
            child.localPosition=car.transform.InverseTransformPoint(source.transform.position);
            child.localRotation=Quaternion.Inverse(car.transform.rotation)*source.transform.rotation;
            child.localScale=source.transform.lossyScale;
            child.gameObject.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;
            var r=child.gameObject.AddComponent<MeshRenderer>();
            var slots=new Material[source.sharedMesh.subMeshCount];Array.Fill(slots,tint);
            r.sharedMaterials=slots;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        }
        ghost.SetActive(false);
        Debug.Log($"S26 ghost parts={ghost.transform.childCount} colliders={ghost.GetComponentsInChildren<Collider>(true).Length}");
    }
    void Capture(KestrelDrive car,float time,float station){
        var body=car.GetComponent<Rigidbody>();
        recording.Add(new Sample{time=time,station=station,position=body.position,rotation=body.rotation});
    }
    public void Tick(KestrelDrive car,float time,float station,bool invalid){
        if(invalid){if(ghost)ghost.SetActive(false);HasDelta=false;return;}
        farthest=Mathf.Max(farthest,station);
        if(++ticks%5==0&&recording.Count<Limit)Capture(car,time,farthest);
        if(Best==0)return;
        int lo=0,hi=prior.Count-1;
        while(hi-lo>1){int mid=(lo+hi)/2;if(prior[mid].station<station)lo=mid;else hi=mid;}
        var a=prior[lo];var b=prior[hi];
        Delta=time-Mathf.Lerp(a.time,b.time,Mathf.InverseLerp(a.station,b.station,station));
        HasDelta=station>0;
    }
    public void Play(KestrelDrive car,float time){
        if(!ghost)return;
        while(frame+1<prior.Count&&prior[frame+1].time<=time)frame++;
        if(frame+1>=prior.Count){ghost.SetActive(false);return;}
        var a=prior[frame];var b=prior[frame+1];float t=Mathf.InverseLerp(a.time,b.time,time);
        Vector3 p=Vector3.Lerp(a.position,b.position,t);
        ghost.transform.SetPositionAndRotation(p,Quaternion.Slerp(a.rotation,b.rotation,t));
        ghost.SetActive((p-car.transform.position).sqrMagnitude>10);
    }
    public void Finish(KestrelDrive car,int id,float[] split,float station){
        if(Best>0&&split[2]>=Best)return;
        if(recording.Count>=Limit){Failed=true;return;}
        if(recording[^1].time>=split[2])recording.RemoveAt(recording.Count-1);
        Capture(car,split[2],Mathf.Max(station,farthest));
        try{
            using(var b=new BinaryWriter(File.Create(file+".tmp"))){
                b.Write(Magic);b.Write(id);b.Write(recording.Count);
                foreach(float gate in split)b.Write(gate);
                foreach(var s in recording){
                    b.Write(s.time);b.Write(s.station);
                    b.Write(s.position.x);b.Write(s.position.y);b.Write(s.position.z);
                    b.Write(s.rotation.x);b.Write(s.rotation.y);b.Write(s.rotation.z);b.Write(s.rotation.w);
                }
            }
            if(File.Exists(file))File.Replace(file+".tmp",file,null);else File.Move(file+".tmp",file);
            Saved=true;Debug.Log($"S26 saved vehicle={id} time={split[2]:F3} samples={recording.Count}");
        }catch(Exception e){Failed=true;Debug.LogWarning("Time trial save failed "+e.Message);}
    }
}
}



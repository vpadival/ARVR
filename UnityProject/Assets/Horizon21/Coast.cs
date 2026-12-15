using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
using System.IO;
using System;
using Horizon20;
namespace Horizon21
{
    [DefaultExecutionOrder(180)]
    public class Coast : MonoBehaviour
    {
        public Sprint sprint;
        public Material leaves;
        public Mesh[] models;
        [Serializable] public struct Plant{public Vector3 p;public float rotation,size;public int model;}
        public Plant[] plants;
        Matrix4x4[] world;
        Matrix4x4[][] batches;
        int[] counts;
        int[] triangles;
        int visible,submitted,draws;
        float maxVisible,maxTriangles;
        int frames;
        Vector3[] route=>sprint.cars[0].line;
        bool survey;
        Camera observer;
        static bool Arg(string k)=>Array.IndexOf(Environment.GetCommandLineArgs(),k)>=0;
        void Awake(){
            survey=Arg("-coast-review");
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null){enabled=false;return;}
            batches=new Matrix4x4[models.Length][];counts=new int[models.Length];triangles=new int[models.Length];
            for(int i=0;i<models.Length;i++){
                triangles[i]=(int)models[i].GetIndexCount(0)/3;
                batches[i]=new Matrix4x4[500];
            }
            world=new Matrix4x4[plants.Length];
            for(int i=0;i<plants.Length;i++){
                var p=plants[i];world[i]=Matrix4x4.TRS(p.p,Quaternion.Euler(0,p.rotation,0),Vector3.one*p.size);
            }
            Debug.Log($"S21 plants={plants.Length} instancing={SystemInfo.supportsInstancing}");
        }
        void Start(){
            if(survey)StartCoroutine(Review());
        }
        void Draw(int m){
            int count=counts[m];if(count==0)return;
            var settings=new RenderParams(leaves){
                shadowCastingMode=m<10?ShadowCastingMode.On:ShadowCastingMode.Off,
                receiveShadows=true,lightProbeUsage=LightProbeUsage.Off,
                reflectionProbeUsage=ReflectionProbeUsage.Off
            };
            if(SystemInfo.supportsInstancing)Graphics.RenderMeshInstanced(settings,models[m],0,batches[m],count);
            else for(int k=0;k<count;k++)Graphics.RenderMesh(settings,models[m],0,batches[m][k]);
            submitted+=triangles[m]*count;visible+=count;draws++;counts[m]=0;
        }
        void Update(){
            var cam=observer?observer:sprint.seat.InSeat?sprint.seat.head:sprint.cars[0].view;
            Vector3 eye=cam.transform.position,forward=cam.transform.forward;
            visible=submitted=draws=0;
            for(int i=0;i<plants.Length;i++){
                var p=plants[i];int m=p.model;
                var d=p.p-eye;float r=d.sqrMagnitude;
                if(r>(m>=10?95*95:460*460))continue;
                if(r>60*60&&Vector3.Dot(forward,d)<-.13f*Mathf.Sqrt(r))continue;
                if(r>4800&&Vector3.Dot(forward,d)<.20f*Mathf.Sqrt(r)&&!survey&&!sprint.seat.Live)continue;
                if(m<10&&r>(m<6?70*70:122*122))m+=13;
                batches[m][counts[m]++]=world[i];if(counts[m]==500)Draw(m);
            }
            for(int i=0;i<counts.Length;i++)Draw(i);
            maxVisible=Math.Max(visible,maxVisible);maxTriangles=Math.Max(submitted,maxTriangles);frames++;
        }
        void OnDestroy(){
            if(frames>0)Debug.Log($"S21 frames={frames} peak visible={maxVisible} peak vegetation triangles submitted={maxTriangles}");
        }
        IEnumerator Review(){
            Application.runInBackground=true;
            var car=sprint.cars[0];
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Views"));
            Directory.CreateDirectory(folder);
            observer=new GameObject("Location review").AddComponent<Camera>();
            observer.enabled=false;observer.nearClipPlane=.08f;observer.farClipPlane=2200;
            var target=RenderTexture.GetTemporary(1440,810,24,RenderTextureFormat.ARGB32);
            observer.targetTexture=target;
            yield return new WaitForSeconds(1);
            if(Arg("-bake-coast")){
                var rt=RenderTexture.GetTemporary(256,256,24,RenderTextureFormat.ARGBHalf);
                observer.targetTexture=rt;observer.allowHDR=true;observer.fieldOfView=90;observer.aspect=1;
                foreach(int j in new[]{179,545,960,1250}){
                    observer.transform.position=route[j]+Vector3.up*1.6f;
                    using(var stream=File.Create(Path.Combine(folder,"Probe"+j+".bytes"))){
                        foreach(var dir in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back}){
                            observer.transform.rotation=Quaternion.LookRotation(dir,dir.y>0?Vector3.back:dir.y<0?Vector3.forward:Vector3.up);
                            yield return null;yield return null;
                            observer.Render();
                            var old=RenderTexture.active;RenderTexture.active=rt;
                            var raw=new Texture2D(256,256,TextureFormat.RGBAHalf,false,true);
                            raw.ReadPixels(new Rect(0,0,256,256),0,0);raw.Apply();
                            var colors=raw.GetPixels();
                            for(int y=0;y<128;y++)for(int x=0;x<256;x++){
                                int a=x+y*256,b=x+(255-y)*256;var t=colors[a];colors[a]=colors[b];colors[b]=t;
                            }
                            raw.SetPixels(colors);raw.Apply();var bytes=raw.GetRawTextureData();
                            stream.Write(bytes,0,bytes.Length);
                            Destroy(raw);RenderTexture.active=old;
                        }
                    }
                    Debug.Log("S21 captured probe "+j);
                }
                observer.targetTexture=target;observer.ResetAspect();RenderTexture.ReleaseTemporary(rt);
            }
            foreach(int j in new[]{205,340,530,730,900,1120,1280,154}){
                var f=(route[(j+4)%route.Length]-route[j]).normalized;
                observer.transform.position=route[j]+Vector3.up*(j==154?25:2.3f);
                observer.transform.LookAt(route[(j+12)%route.Length]+Vector3.up*1.5f);
                observer.fieldOfView=58;
                yield return null;yield return null;
                observer.Render();
                var old=RenderTexture.active;RenderTexture.active=target;
                var tex=new Texture2D(1440,810,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,1440,810),0,0);tex.Apply();
                File.WriteAllBytes(Path.Combine(folder,"Turn"+j+".png"),tex.EncodeToPNG());
                Destroy(tex);RenderTexture.active=old;
                Debug.Log($"S21 row={j} instances={visible} triangles={submitted} batches={draws}");
            }
            observer.targetTexture=null;RenderTexture.ReleaseTemporary(target);Application.Quit();
        }
    }
}


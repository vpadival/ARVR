using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Horizon20
{
    [DefaultExecutionOrder(-40)]
    public class Sprint:MonoBehaviour
    {
        public KestrelDrive[] cars;
        public SeatedDrive seat;
        public int grid,finish;
        public Renderer[] lamps;
        public TextMesh panel;
        public bool Finished => time[0]>0;
        enum Phase{Grid,Countdown,Running}
        Phase mode;
        int n,lights=-1,completed,passes;
        float countdown,clock,best;
        readonly int[] last=new int[3],distance=new int[3],safe=new int[3],rank=new int[3],rescues=new int[3];
        readonly float[] time=new float[3],hold=new float[3],stuck=new float[3],maxOffset=new float[3],split=new float[3];
        readonly string[] names={"09   YOU","27   LAGOON","54   HIBISCUS"};
        readonly float[] lane={0,-3.35f,3.35f};
        bool test,preview,record;
        // Fractional stations keep the order continuous even side by side.
        readonly float[] progress=new float[3];
        float Count=>n+finish-grid+.45f;
        float Fraction(int i,int j){
            var segment=path[(j+1)%n]-path[j];
            return Vector3.Dot(cars[i].GetComponent<Rigidbody>().position-path[j],Forward(j))/segment.magnitude;
        }
        bool inputCheck;
        IEnumerator CheckControls(){
            var keyboard=InputSystem.AddDevice<Keyboard>();
            void KeyState(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(keys));
            yield return new WaitForSeconds(1);
            KeyState(Key.W);
            yield return new WaitForSeconds(2.3f);
            bool locked=mode==Phase.Countdown&&cars[0].Speed<.15f;
            yield return new WaitForSeconds(3.3f);
            bool drove=mode==Phase.Running&&cars[0].Speed>5;
            KeyState(Key.R);yield return new WaitForSeconds(.25f);
            bool recovered=hold[0]>1&&rescues[0]==1;
            KeyState(Key.Home);yield return new WaitForSeconds(.2f);
            KeyState();yield return new WaitForSeconds(.3f);
            bool reset=mode==Phase.Grid&&Place(0)==3&&rescues[0]==0&&clock==0;
            Debug.Log($"S20 controls gridHold={locked} drive={drove} recovery={recovered} reset={reset}");
            Application.Quit(locked&&drove&&recovered&&reset?0:1);
        }
        int Sector=>distance[0]<finish-grid+n/3?1:distance[0]<finish-grid+2*n/3?2:3;
        Vector3[] path=>cars[0].line;
        Vector3 Forward(int j)=>(path[(j+1)%n]-path[(j+n-1)%n]).normalized;
        Vector3 Right(int j)=>Vector3.Cross(Vector3.up,Forward(j)).normalized;
        static string Stamp(float t)=>t>0?$"{(int)t/60}:{t%60:00.00}":"--:--.--";
        int Place(int i){
            if(rank[i]!=0)return rank[i];
            int p=1;
            for(int k=0;k<3;k++)if(k!=i&&(rank[k]!=0||progress[k]>progress[i]||(progress[k]==progress[i]&&k<i)))p++;
            return p;
        }
        void Start(){
            n=path.Length;
            test=SeatedDrive.Flag("-sprint-test");preview=SeatedDrive.Flag("-sprint-views");
            best=PlayerPrefs.GetFloat("S20Clean",0);
            ResetGrid();
            inputCheck=SeatedDrive.Flag("-sprint-controls");
            if(inputCheck){Application.runInBackground=true;StartCoroutine(CheckControls());}
            if(test||preview){
                Application.runInBackground=true;cars[0].Testing=true;
                if(test){QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;Time.timeScale=10;}
                else StartCoroutine(Shots());
            }
        }
        public void ResetGrid(){
            mode=Phase.Grid;completed=passes=0;clock=countdown=0;record=false;
            for(int i=0;i<3;i++){
                cars[i].Place(true,-1);safe[i]=last[i]=cars[i].Nearest;
                distance[i]=last[i]-grid;progress[i]=distance[i];
                hold[i]=stuck[i]=time[i]=maxOffset[i]=split[i]=0;rank[i]=rescues[i]=0;
            }
            SetLights(0);Debug.Log("S20 grid ready");
        }
        void SetLights(int value){
            if(lights==value)return;
            lights=value;
            var block=new MaterialPropertyBlock();
            for(int i=0;i<5;i++){
                Color c=value==6?new Color(.02f,1,.32f):i<value?new Color(1,.008f,.002f):new Color(.022f,.018f,.018f);
                block.SetColor("_BaseColor",c);block.SetColor("_EmissionColor",i<value?c*4:Color.black);
                lamps[i].SetPropertyBlock(block);
            }
        }
        public void Rescue(int i){
            if(mode!=Phase.Running||time[i]>0)return;
            int j=safe[i];int rollback=(last[i]-j+n+n/2)%n-n/2;
            distance[i]-=Mathf.Max(0,rollback);last[i]=j;progress[i]=distance[i];
            cars[i].Place(false,j,lane[i]);
            rescues[i]++;stuck[i]=0;hold[i]=2;
            Debug.Log($"S20 recovery {i} station={j} time={clock:F2}");
        }
        void Pilot(int i){
            var car=cars[i];int j=car.Nearest;
            float v=car.Speed;
            int look=Mathf.Clamp(Mathf.RoundToInt(v*.22f+1.6f),4,8);
            int ahead=(j+look)%n;
            float side=lane[i];
            float curve=Vector3.Angle(Forward(j),Forward((j+16)%n));
            float limit=i==1?25.8f:i==2?22.3f:28.5f;
            float targetSpeed=Mathf.Lerp(limit,14.2f,Mathf.InverseLerp(7,46,curve));
            if(i>0){
                for(int k=0;k<3;k++){
                    if(k==i)continue;
                    var local=car.transform.InverseTransformPoint(cars[k].transform.position);
                    if(local.z>0&&local.z<18&&Mathf.Abs(local.x)<2.55f){
                        if(local.z>7)side=Mathf.Clamp(side+(local.x>0?-2.6f:2.6f),-4.45f,4.45f);
                        else targetSpeed=Mathf.Min(targetSpeed,Mathf.Max(0,cars[k].Speed-2));
                    }
                }
            }
            Vector3 target=car.transform.InverseTransformPoint(path[ahead]+Right(ahead)*side);
            float turn=Mathf.Atan2(7.1f*target.x,target.sqrMagnitude)*Mathf.Rad2Deg;
            float lockAngle=5+24/(1+.0028f*v*v);
            car.Command(turn/lockAngle,Mathf.Clamp01((targetSpeed-v)*.44f),Mathf.Clamp01((v-targetSpeed)*.28f));
        }
        void Update(){
            if(Time.timeScale==0||test||preview)return;
            var k=Keyboard.current;var pad=Gamepad.current;
            if((k?.enterKey.wasPressedThisFrame==true||pad?.buttonSouth.wasPressedThisFrame==true)&&Finished){ResetGrid();return;}
            if(mode==Phase.Grid&&(k?.enterKey.wasPressedThisFrame==true||pad?.buttonSouth.wasPressedThisFrame==true))mode=Phase.Countdown;
        }
        void FixedUpdate(){
            float dt=Time.fixedDeltaTime;
            if(mode==Phase.Grid&&(cars[0].Throttling||((test||preview)&&Time.time>1)))mode=Phase.Countdown;
            if(mode==Phase.Countdown){
                countdown+=dt;SetLights(Mathf.Min(5,1+(int)(countdown/.65f)));
                if(countdown>=3.7f){mode=Phase.Running;SetLights(6);Debug.Log("S20 lights out");}
            }
            if(mode!=Phase.Running){
                foreach(var car in cars)car.Command(0,0,1);return;
            }
            clock+=dt;
            if(clock>1.4f)SetLights(0);
            int prev=Place(0);
            for(int i=0;i<3;i++){
                var car=cars[i];
                if(time[i]>0){
                    if(clock-time[i]<3.5f)Pilot(i);else car.Command(0,0,1);
                    continue;
                }
                if(hold[i]>0){hold[i]-=dt;car.Command(0,0,1);continue;}
                int j=car.Nearest;
                float err=Mathf.Abs(Vector3.Dot(Right(j),car.transform.position-path[j]));
                maxOffset[i]=Mathf.Max(maxOffset[i],err);
                int delta=(j-last[i]+n+n/2)%n-n/2;
                if(Mathf.Abs(delta)>3||(car.transform.position-path[j]).sqrMagnitude>105||Vector3.Dot(car.transform.up,Vector3.up)<.15f){
                    Rescue(i);continue;
                }
                if(err<6.9f&&car.ContactCount>=2&&delta>=0)safe[i]=j;
                distance[i]+=delta;last[i]=j;
                float prior=progress[i];progress[i]=distance[i]+Fraction(i,j);
                float Cross(float gate)=>clock-dt+dt*Mathf.InverseLerp(prior,progress[i],gate);
                if(i>0){
                    stuck[i]=car.Speed<1?stuck[i]+dt:0;
                    if(stuck[i]>3){Rescue(i);continue;}
                }
                if(i==0){
                    for(int k=0;k<2;k++)if(split[k]==0&&progress[i]>=Count-n+n*(k+1)/3f){
                        split[k]=Cross(Count-n+n*(k+1)/3f);
                        Debug.Log($"S20 sector {k+1} {clock:F2}");
                    }
                }
                if(progress[i]>=Count){
                    rank[i]=++completed;time[i]=Cross(Count);
                    for(int k=0;k<3;k++)if(time[k]>time[i]&&rank[k]<rank[i]){int tmp=rank[i];rank[i]=rank[k];rank[k]=tmp;}
                    if(i==0){
                        split[2]=time[i];
                        if(rescues[0]==0&&(best==0||time[i]<best)&&!test&&!preview){
                            best=time[i];record=true;PlayerPrefs.SetFloat("S20Clean",best);PlayerPrefs.Save();
                        }
                    }
                    Debug.Log($"S20 P{rank[i]} {names[i]} {time[i]:F2} recoveries={rescues[i]} maxLateral={maxOffset[i]:F2}");
                }
                if(i>0||test||preview)Pilot(i);
            }
            if(Place(0)<prev)passes+=prev-Place(0);
            if(test&&(completed==3||clock>245)){
                bool ok=completed==3&&split[1]>split[0]&&split[0]>0&&split[2]>split[1]&&rank[0]+rank[1]+rank[2]==6;
                Debug.Log($"S20 {(ok?"PASS":"FAIL")} finishers={completed} playerP={rank[0]} passes={passes} sectors={split[0]:F2}/{split[1]-split[0]:F2}/{split[2]-split[1]:F2}");
                ResetGrid();Debug.Log($"S20 restart {mode} {Place(0)}");enabled=false;Application.Quit(ok?0:1);
            }
        }
        void LateUpdate(){
            panel.text=mode==Phase.Grid?"THROTTLE TO START":mode==Phase.Countdown?"READY  "+lights+"/5":
               Finished?$"P{rank[0]}  {Stamp(time[0])}":hold[0]>0?"RECOVERING":$"P{Place(0)}  S{Sector}  {Stamp(clock)}";
        }
        static void Fill(float x,float y,float w,float h,Color c){
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void OnGUI(){
            if(seat.Live||Event.current.type!=EventType.Repaint||Time.timeScale==0)return;
            float s=Mathf.Min(Screen.width/1600f,Screen.height/900f);var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(Vector3.one*s);
            float cx=Screen.width/s*.5f,cy=Screen.height/s*.5f;
            var dark=new Color(.025f,.042f,.065f,.92f);var gold=new Color(1,.76f,.36f);
            var label=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            void Say(float x,float y,float w,string value,int size,Color color){
                label.fontSize=size;label.normal.textColor=color;GUI.Label(new Rect(x,y,w,size+14),value,label);
            }
            Fill(36,146,335,92,dark);Fill(36,146,4,92,gold);
            Say(44,150,88,"P"+Place(0),36,gold);
            Say(126,154,183,Stamp(Finished?time[0]:clock),27,Color.white);
            Say(45,200,308,"SECTOR  "+Sector+" / 3      BEST  "+Stamp(best),16,Color.white);
            if(mode!=Phase.Running||clock<1.4f||hold[0]>0){
                Fill(cx-210,36,420,91,dark);
                for(int i=0;i<5;i++)Fill(cx-174+i*72,53,60,18,lights==6?Color.green:i<lights?new Color(1,.1f,.08f):Color.gray);
                Say(cx-210,78,420,mode==Phase.Grid?"PRESS W OR THROTTLE TO START":mode==Phase.Countdown?"HOLD THROTTLE":hold[0]>0?"RECOVERY   +2 s":"GO",20,gold);
            }
            if(Finished){
                Fill(cx-296,cy-185,592,370,dark);Fill(cx-296,cy-185,592,5,gold);
                Say(cx-284,cy-165,568,record?"PERSONAL BEST":"SOUTHPOINT   /   FINISH",25,gold);
                for(int i=0;i<3;i++){
                    float y=cy-108+44*(Place(i)-1);Color col=i==0?gold:Color.white;
                    Say(cx-267,y,66,"P"+Place(i),22,col);Say(cx-201,y,250,names[i],22,col);
                    Say(cx+69,y,183,time[i]>0?Stamp(time[i]):"RACING",22,col);
                }
                Say(cx-290,cy+37,580,$"S1  {split[0]:F2}      S2  {split[1]-split[0]:F2}      S3  {split[2]-split[1]:F2}",18,Color.white);
                Say(cx-290,cy+80,580,rescues[0]==0?"CLEAN RUN":"RECOVERIES    "+rescues[0],16,gold);
                Say(cx-290,cy+127,580,"ENTER   /   RACE AGAIN",18,Color.white);
            }
            GUI.matrix=old;
        }
        IEnumerator Shots(){
            Application.runInBackground=true;
            yield return new WaitForSeconds(3.9f);Capture(cars[0].view,"Grid");
            yield return new WaitForSeconds(2.7f);seat.SetSeat(true);
            yield return new WaitForSeconds(.45f);Capture(seat.head,"Launch");
            seat.SetSeat(false);
            yield return new WaitForSeconds(.55f);Capture(cars[0].view,"Sprint");
            Application.Quit();
        }
        void Capture(Camera cam,string name){
            var folder=System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"..","Views"));System.IO.Directory.CreateDirectory(folder);
            var target=RenderTexture.GetTemporary(1440,810,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;cam.targetTexture=target;cam.Render();RenderTexture.active=target;
            var tex=new Texture2D(1440,810,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,1440,810),0,0);tex.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,name+".png"),tex.EncodeToPNG());
            Destroy(tex);cam.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);
            Debug.Log("S20 capture "+name);
        }
    }
}

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Horizon26
{
    [DefaultExecutionOrder(-40)]
    public partial class Sprint:MonoBehaviour
    {
        public KestrelDrive[] cars;
        public SeatedDrive seat;
        public Weekend menu;
        public readonly Pace pace=new Pace();
        public bool Trial=>menu.trial;
        public int Laps=>Trial?1:menu.laps;
        int Field=>Trial?1:3;
        public bool Slower=>test&&SeatedDrive.Flag("-pursuit");
        public void Prepare(){pace.Load(menu.vehicle,test,menu.weather.Key);}
        void LateGhost(){
            if(Trial&&Racing&&Penalties==0)pace.Play(cars[0],Finished?float.PositiveInfinity:Clock);
        }
        public float Result(int i)=>time[i];
        public float[] Sectors=>split;
        public int Position(int i)=>Place(i);
        public bool Record=>record;
        public int Penalties=>rescues[0];
        public string Name(int i)=>i==0?(cars[0].road?"R7   YOU":"09   YOU"):names[i];
        public float Best=>best;
        public bool AllDone=>completed==Field;
        public float Clock=>clock;
        public bool Racing=>mode==Phase.Running;
        public void StartLights(){ResetGrid();menu.weather.ResetConditions();
            if(Trial){Prepare();pace.Begin(cars[0],menu.tint,menu.showGhost);}
            for(int i=1;i<3;i++)cars[i].gameObject.SetActive(!Trial);
            mode=Phase.Countdown;}
        string BestKey=>"Southpoint26_"+menu.weather.Key+"_"+menu.vehicle+"_"+menu.level+"_"+menu.laps;
        public int Lap=>Mathf.Clamp(1+Mathf.FloorToInt((progress[0]-finish+grid-.45f)/n),1,Laps);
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
        bool test,record,straight;
        // Fractional stations keep the order continuous even side by side.
        readonly float[] progress=new float[3];
        float Count=>n*Laps+finish-grid+.45f;
        float Fraction(int i,int j){
            var segment=path[(j+1)%n]-path[j];
            return Vector3.Dot(cars[i].GetComponent<Rigidbody>().position-path[j],Forward(j))/segment.magnitude;
        }
        int Sector=>Mathf.Clamp(1+Mathf.FloorToInt((progress[0]-finish+grid-.45f-(Lap-1)*n)*3/n),1,3);
        Vector3[] path=>cars[0].line;
        Vector3 Forward(int j)=>(path[(j+1)%n]-path[(j+n-1)%n]).normalized;
        Vector3 Right(int j)=>Vector3.Cross(Vector3.up,Forward(j)).normalized;
        static string Stamp(float t)=>t>0?$"{(int)t/60}:{t%60:00.00}":"--:--.--";
        int Place(int i){
            if(Trial)return 1;
            if(rank[i]!=0)return rank[i];
            int p=1;
            for(int k=0;k<3;k++)if(k!=i&&(rank[k]!=0||progress[k]>progress[i]||(progress[k]==progress[i]&&k<i)))p++;
            return p;
        }
        void Start(){
            n=path.Length;MeasureCorners();
            test=SeatedDrive.Flag("-weekend-test")||SeatedDrive.Flag("-weekend-tour");
            straight=test&&SeatedDrive.Flag("-shift-check");
            ResetGrid();
        }
        public void ResetGrid(){
            ResetPlan();pace.Clear();best=PlayerPrefs.GetFloat(BestKey,0);mode=Phase.Grid;completed=passes=0;clock=countdown=0;record=false;
            for(int i=0;i<3;i++){
                cars[i].gameObject.SetActive(true);cars[i].Place(true,-1);safe[i]=last[i]=cars[i].Nearest;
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
            if(i==0&&InLane){InLane=Servicing=Released=false;Requested=false;}
            int j=safe[i];int rollback=(last[i]-j+n+n/2)%n-n/2;
            distance[i]-=Mathf.Max(0,rollback);last[i]=j;progress[i]=distance[i];
            cars[i].Place(false,j,lane[i]);
            if(Trial)pace.Tick(cars[0],clock,0,true);
            rescues[i]++;stuck[i]=0;hold[i]=2;
            Debug.Log($"S20 recovery {i} station={j} time={clock:F2}");
        }
        // Short arcs catch chicanes whose entry and exit headings nearly cancel.
        float[] cornerRadius;
        void MeasureCorners(){
            cornerRadius=new float[n];
            for(int j=0;j<n;j++){
                float angle=Vector3.Angle(Forward((j+n-2)%n),Forward((j+2)%n))*Mathf.Deg2Rad;
                float chord=Vector3.Distance(path[(j+n-2)%n],path[(j+2)%n]);
                cornerRadius[j]=chord/Mathf.Max(.001f,2*Mathf.Sin(angle*.5f));
            }
        }
        float ApproachLimit(int j,float wet){
            float distance=0,limit=1600;
            for(int k=0;k<=19;k++){
                int point=(j+k)%n;
                float radius=cornerRadius[point];
                if(radius<42){
                    float lateral=Mathf.Lerp(12,8.1f,wet);
                    float braking=Mathf.Lerp(8,6.3f,wet);
                    limit=Mathf.Min(limit,radius*lateral+2*braking*Mathf.Max(0,distance-6));
                }
                distance+=Vector3.Distance(path[point],path[(point+1)%n]);
            }
            return Mathf.Sqrt(limit);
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
            if(i>0)targetSpeed*=menu.level==0?.78f:menu.level==1?1f:1.16f;
            if(i==0&&Slower)targetSpeed*=.94f;
            if(i==0&&test&&SeatedDrive.Flag("-faster"))targetSpeed*=1.025f;
            if(car.road)targetSpeed*=.89f;
            targetSpeed*=1-.105f*menu.weather.Wet;
            if(i>0){
                targetSpeed=Mathf.Min(targetSpeed,ApproachLimit(j,menu.weather.Wet));
                if(cornerRadius[ahead]<30)side*=.87f;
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
            float turn=Mathf.Atan2((car.road?5.5f:7.1f)*target.x,target.sqrMagnitude)*Mathf.Rad2Deg;
            float lockAngle=5+24/(1+.0028f*v*v);
            if(test&&i==0&&car.Manual){
                if(car.Revs>car.Redline*.925f)car.Shift(1);
                else if(car.Gear>1&&car.Revs<car.Redline*.48f)car.Shift(-1);
            }
            car.Command(turn/lockAngle,Mathf.Clamp01((targetSpeed-v)*.44f),Mathf.Clamp01((v-targetSpeed)*.28f));
        }
        void FixedUpdate(){
            if(menu.Showcase||menu.Paused)return;
            float dt=Time.fixedDeltaTime;
            if(mode==Phase.Grid&&cars[0].Throttling)mode=Phase.Countdown;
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
            for(int i=0;i<Field;i++){
                var car=cars[i];
                if(time[i]>0){
                    if(i==0&&InLane)car.Command(0,0,1);else if(clock-time[i]<3.5f)Pilot(i);else car.Command(0,0,1);
                    continue;
                }
                if(hold[i]>0){hold[i]-=dt;car.Command(0,0,1);continue;}
                int j=car.Nearest;
                if(i==0)PitUpdate(car,j,dt);
                float err=Mathf.Abs(Vector3.Dot(Right(j),car.transform.position-path[j]));
                maxOffset[i]=Mathf.Max(maxOffset[i],err);
                int delta=(j-last[i]+n+n/2)%n-n/2;
                bool assisted=i==0&&InLane;
                float routeError=assisted?Mathf.Abs(Vector3.Dot(Right(j),car.transform.position-path[j])-Offset(j)):err;
                if(Mathf.Abs(delta)>3||routeError>10.25f||Mathf.Abs(car.transform.position.y-path[j].y)>7||Vector3.Dot(car.transform.up,Vector3.up)<.15f){
                    Rescue(i);continue;
                }
                if(!assisted&&err<6.9f&&car.ContactCount>=2&&delta>=0)safe[i]=j;
                distance[i]+=delta;last[i]=j;
                float prior=progress[i];progress[i]=distance[i]+Fraction(i,j);
                float Cross(float gate)=>clock-dt+dt*Mathf.InverseLerp(prior,progress[i],gate);
                if(i>0){
                    stuck[i]=car.Speed<1?stuck[i]+dt:0;
                    if(stuck[i]>3){Rescue(i);continue;}
                }
                if(i==0){
                    if(Trial)pace.Tick(car,clock,progress[0],Penalties>0);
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
                        if(Trial&&Penalties==0)pace.Finish(car,menu.vehicle,split,Count);
                        if(!Trial&&rescues[0]==0&&(best==0||time[i]<best)&&!test){
                            best=time[i];record=true;PlayerPrefs.SetFloat(BestKey,best);PlayerPrefs.Save();
                        }
                    }
                    Debug.Log($"S20 P{rank[i]} {Name(i)} {time[i]:F2} recoveries={rescues[i]} maxLateral={maxOffset[i]:F2}");
                }
                if(assisted)Guide(car,j,dt);else if(i>0||(test&&!straight))Pilot(i);
            }
            if(Place(0)<prev)passes+=prev-Place(0);
        }
        void LateUpdate(){
            string info=mode==Phase.Grid?"READY":mode==Phase.Countdown?"READY  "+lights+"/5":
               Finished?$"P{rank[0]}  {Stamp(time[0])}":hold[0]>0?"RECOVERING":$"P{Place(0)}  L{Lap}  {Stamp(clock)}";
            LateGhost();
            if(Trial&&Racing)info=Penalties>0?"INVALID":$"S{Sector}  {Stamp(clock)}  {pace.Gap}";
            if(Racing&&!Trial&&!Finished)info=Merged?"TAKE CONTROL":InLane?PitStatus:$"P{Place(0)} L{Lap}  "+PitStatus;
            else if(Racing&&menu.weather.forecast>0)info+=" "+menu.weather.Status;
            if(cars[0].road)menu.display.text=$"{Mathf.RoundToInt(cars[0].Speed*3.6f):000} {cars[0].DriveLabel}  "+info;
            else panel.text=info;
        }
        static void Fill(float x,float y,float w,float h,Color c){
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void OnGUI(){
            if(menu.Blocked||seat.Live||Event.current.type!=EventType.Repaint||Time.timeScale==0)return;
            float s=Mathf.Min(Screen.width/1600f,Screen.height/900f);var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(Vector3.one*s);
            float cx=Screen.width/s*.5f,cy=Screen.height/s*.5f;
            var dark=new Color(.025f,.042f,.065f,.92f);var gold=new Color(1,.76f,.36f);
            var label=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            void Say(float x,float y,float w,string value,int size,Color color){
                label.fontSize=size;label.normal.textColor=color;GUI.Label(new Rect(x,y,w,size+14),value,label);
            }
            Fill(36,146,335,92,dark);Fill(36,146,4,92,gold);
            Say(44,150,88,Trial?"S"+Sector:"P"+Place(0),36,gold);
            Say(126,154,183,Stamp(Finished?time[0]:clock),27,Color.white);
            if(Trial){
                Say(45,200,308,Penalties>0?"INVALID   /   RECOVERY":pace.Best>0?"BEST   "+Stamp(pace.Best)+"      "+pace.Gap:"SET A CLEAN TIME",17,Penalties>0||pace.Delta>.005f?new Color(1,.54f,.4f):Color.cyan);
            }else Say(45,200,308,"SECTOR  "+Sector+" / 3      BEST  "+Stamp(best),16,Color.white);
            if(mode!=Phase.Running||clock<1.4f||hold[0]>0){
                Fill(cx-210,36,420,91,dark);
                for(int i=0;i<5;i++)Fill(cx-174+i*72,53,60,18,lights==6?Color.green:i<lights?new Color(1,.1f,.08f):Color.gray);
                Say(cx-210,78,420,mode==Phase.Grid?"PRESS W OR THROTTLE TO START":mode==Phase.Countdown?"HOLD THROTTLE":hold[0]>0?"RECOVERY   +2 s":"GO",20,gold);
            }
            GUI.matrix=old;
        }
    }
}

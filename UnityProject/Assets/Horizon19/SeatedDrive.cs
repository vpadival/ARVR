using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using Unity.XR.CoreUtils;
using Horizon18;

namespace Horizon19
{
    [DefaultExecutionOrder(90)]
    public class SeatedDrive : MonoBehaviour
    {
        public KestrelDrive car;
        public XROrigin rig;
        public Camera head;
        public Transform tracking;
        public TextMesh readout;
        public bool InSeat => head.enabled;
        public bool Live { get;private set; }
        public Vector3 offset;
        public float HandTurn{get;private set;}
        public int laps{get;private set;}
        public float last{get;private set;}
        readonly List<Action> release=new List<Action>();
        readonly List<XRDisplaySubsystem> displays=new List<XRDisplaySubsystem>();
        XRInputValueReader<float> rt,lt,lg,rg,lh,rh,center,recover,back,tracked;
        XRInputValueReader<Vector2> stick;
        XRInputValueReader<Vector3> lp,rp;
        bool wantCenter,gripped,wasCenter,wasRecover,inputOwned,lockout,hadHead;
        Vector2 neutral;
        Quaternion basis=Quaternion.identity;
        Vector3 calibrated;
        float yaw,pitch,handBase;
        int previous,gate,travel,displayValue=-1;
        float startTime;
        bool timed;
        Vector3 oldPosition;
        [NonSerialized] public bool simulated;
        public bool diagnostics;
        public bool forceFlat;
        public bool automated;
        public static bool Flag(string k)=>Array.IndexOf(Environment.GetCommandLineArgs(),k)>=0;
        XRInputValueReader<T> Axis<T>(string path) where T:struct
        {
            var reader=new XRInputValueReader<T>(path,XRInputValueReader.InputSourceMode.InputAction);
            reader.inputAction=new InputAction(type:InputActionType.Value,binding:path);
            reader.EnableDirectActionIfModeUsed();
            release.Add(()=>{reader.DisableDirectActionIfModeUsed();reader.inputAction.Dispose();});
            return reader;
        }
        void Awake()
        {
            diagnostics=Flag("-seat-check");
            automated=Flag("-horizon-test")||Flag("-horizon-views");
            forceFlat=Flag("-desktop")||diagnostics||automated;
            const string L="<XRController>{LeftHand}/",R="<XRController>{RightHand}/";
            rt=Axis<float>(R+"trigger");lt=Axis<float>(L+"trigger");
            lg=Axis<float>(L+"grip");rg=Axis<float>(R+"grip");
            lp=Axis<Vector3>(L+"devicePosition");rp=Axis<Vector3>(R+"devicePosition");
            lh=Axis<float>(L+"isTracked");rh=Axis<float>(R+"isTracked");
            stick=Axis<Vector2>(L+"thumbstick");center=Axis<float>(R+"primaryButton");
            recover=Axis<float>(L+"primaryButton");back=Axis<float>(R+"secondaryButton");
            tracked=Axis<float>("<XRHMD>/isTracked");
            offset=new Vector3(0,PlayerPrefs.GetFloat("H19height",0),PlayerPrefs.GetFloat("H19reach",0));
            oldPosition=car.transform.position;
            previous=gate=car.Nearest;
            readout.text="000";
            if(diagnostics)gameObject.AddComponent<SeatCheck>();
            if(Flag("-binding-check"))gameObject.AddComponent<BindingCheck>();
        }
        IEnumerator Start()
        {
            if(forceFlat){Debug.Log("S19 desktop selected");yield break;}
            var settings=XRGeneralSettings.Instance;
            if(settings&&settings.Manager){
                var manager=settings.Manager;
                if(!manager.isInitializationComplete&&!manager.activeLoader)
                    yield return manager.InitializeLoader();
                if(manager.activeLoader&&!DisplayActive())manager.StartSubsystems();
            }
            float until=Time.realtimeSinceStartup+2;
            while(!DisplayActive()&&Time.realtimeSinceStartup<until)yield return null;
            if(DisplayActive())SetSeat(true,true);
            else Debug.Log("S19 no running XR display. Desktop controls active.");
        }
        bool DisplayActive(){
            SubsystemManager.GetSubsystems(displays);
            foreach(var display in displays)if(display.running)return true;
            return false;
        }
        void OnDestroy(){
            foreach(var f in release)f();
        }
        public void SetSeat(bool seated,bool live=false)
        {
            Live=live&&seated;
            rig.enabled=Live;
            head.GetComponent<TrackedPoseDriver>().enabled=Live;
            head.stereoTargetEye=Live?StereoTargetEyeMask.Both:StereoTargetEyeMask.None;
            car.view.gameObject.SetActive(!seated);
            car.view.tag=seated?"Untagged":"MainCamera";
            head.tag=seated?"MainCamera":"Untagged";
            head.enabled=seated;
            head.GetComponent<AudioListener>().enabled=seated;
            if(seated!=car.Cockpit)car.SwitchView();
            if(!Live){head.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);Center();}
            yaw=pitch=0;gripped=inputOwned=hadHead=false;
            wantCenter=Live;
            Debug.Log($"S19 seated={seated} live={Live}");
        }
        public void Center()
        {
            Vector3 facing=Vector3.ProjectOnPlane(head.transform.localRotation*Vector3.forward,Vector3.up);
            if(facing.sqrMagnitude<.04f)return;
            basis=Quaternion.Inverse(Quaternion.LookRotation(facing,Vector3.up));
            calibrated=head.transform.localPosition;
            tracking.SetLocalPositionAndRotation(offset-basis*calibrated,basis);
            wantCenter=false;gripped=false;
        }
        public void SeatOffset(float height,float reach,bool persist=true)
        {
            offset=new Vector3(0,Mathf.Clamp(height,-.055f,.09f),Mathf.Clamp(reach,-.09f,.09f));
            tracking.localPosition=offset-basis*calibrated;
            if(persist){
                PlayerPrefs.SetFloat("H19height",offset.y);PlayerPrefs.SetFloat("H19reach",offset.z);
            }
        }
        public float Grip(Vector3 left,Vector3 right,bool held,float fallback)
        {
            Vector3 axis=basis*(right-left);
            Vector2 span=new Vector2(axis.x,axis.y);
            if(!held||span.sqrMagnitude<.0144f){
                gripped=false;HandTurn=fallback;
            }else{
                if(!gripped){neutral=span;handBase=fallback;gripped=true;}
                HandTurn=Mathf.Clamp(handBase-Vector2.SignedAngle(neutral,span)/75f,-1,1);
            }
            return HandTurn;
        }
        public void Feed(bool valid,bool both,float power,float stop,float thumb,bool squeeze,Vector3 a,Vector3 b,bool rev)
        {
            if(!valid){
                if(inputOwned){car.Command(0,0,1);lockout=true;}
                gripped=false;return;
            }
            if(lockout){
                car.Command(0,0,1);
                if(power<.04f&&stop<.04f&&!squeeze&&!rev){lockout=false;inputOwned=false;}
                return;
            }
            float turn=Grip(a,b,both&&squeeze,thumb);
            bool use=gripped||Mathf.Abs(thumb)>.08f||power>.035f||stop>.035f||rev;
            if(use)car.Command(turn,power,stop,rev);
            inputOwned=use;
        }
        void Update()
        {
            if(automated||diagnostics)return;
            var k=Keyboard.current;
            bool Hit(Key key)=>k!=null&&k[key].wasPressedThisFrame;
            bool Hold(Key key)=>k!=null&&k[key].isPressed;
            if(!Live&&Hit(Key.V))SetSeat(!InSeat);
            if(!InSeat)return;
            if(!car.Cockpit)car.SwitchView();
            float step=Time.unscaledDeltaTime*.09f;
            float height=offset.y+step*((Hold(Key.PageUp)?1:0)-(Hold(Key.PageDown)?1:0));
            float reach=offset.z+step*((Hold(Key.Equals)?1:0)-(Hold(Key.Minus)?1:0));
            if(height!=offset.y||reach!=offset.z)SeatOffset(height,reach);
            if(Hit(Key.Backspace))SeatOffset(0,0);
            if(!Live){
                var m=Mouse.current;
                if(m!=null&&m.rightButton.isPressed){
                    var delta=m.delta.ReadValue();yaw=Mathf.Clamp(yaw+.13f*delta.x,-105,105);pitch=Mathf.Clamp(pitch-.12f*delta.y,-50,50);
                }
                if(Hit(Key.F)){yaw=pitch=0;}
                Vector2 look=Gamepad.current?.rightStick.ReadValue()??Vector2.zero;
                head.transform.localRotation=Quaternion.Euler(pitch-look.y*35,yaw+look.x*80,0);
                return;
            }
            bool c=center.ReadValue()>.5f,r=recover.ReadValue()>.5f;
            if(Hit(Key.F)||(c&&!wasCenter))wantCenter=true;
            if(r&&!wasRecover)car.Recover(false);
            wasCenter=c;wasRecover=r;
            bool headGood=tracked.ReadValue()>.5f&&(simulated||DisplayActive());
            if(!headGood){
                car.Command(0,0,1);gripped=false;lockout=true;
                if(hadHead)wantCenter=true;
                hadHead=false;
                if(Hit(Key.V)&&!DisplayActive())SetSeat(false);
                return;
            }
            hadHead=true;
            bool left=lh.ReadValue()>.5f,right=rh.ReadValue()>.5f;
            Feed(left&&right,left&&right,rt.ReadValue(),lt.ReadValue(),stick.ReadValue().x,
                lg.ReadValue()>.52f&&rg.ReadValue()>.52f,lp.ReadValue(),rp.ReadValue(),back.ReadValue()>.5f);
        }
        void LateUpdate()
        {
            if(wantCenter&&hadHead)Center();
            var speed=Mathf.RoundToInt(car.Speed*3.6f);
            if(displayValue!=speed){displayValue=speed;readout.text=speed.ToString("000");}
        }
        void FixedUpdate()
        {
            int n=car.line.Length;int current=car.Nearest;
            int delta=(current-previous+n+n/2)%n-n/2;
            previous=current;
            Vector3 pos=car.transform.position;
            bool jump=(car.Speed<.02f&&previous!=gate&&timed&&car.ContactCount==0)||(pos-oldPosition).sqrMagnitude>16||Mathf.Abs(delta)>3;
            oldPosition=pos;
            if(jump||(pos-car.line[current]).sqrMagnitude>81){travel=0;timed=false;return;}
            int rel=(current-gate+n)%n;
            if(!timed){
                if(rel<=1&&car.Speed>.5f){timed=true;startTime=Time.fixedTime;travel=rel;}
                return;
            }
            travel+=delta;
            if(travel< -5){timed=false;return;}
            if(travel>=n){
                laps++;last=Time.fixedTime-startTime;travel-=n;startTime=Time.fixedTime;
                Debug.Log($"S19 LAP {laps} time={last:F2}");
            }
        }
        void OnGUI(){
            if(Live||Event.current.type!=EventType.Repaint)return;
            float s=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            var saved=GUI.matrix;GUI.matrix=Matrix4x4.Scale(Vector3.one*s);
            var label=new GUIStyle(GUI.skin.box){fontSize=17,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
            string clock=timed?(Time.fixedTime-startTime).ToString("0.00")+" s":"READY";
            GUI.Box(new Rect(36,144,340,37),$"   LAP {laps+1:00}    {clock}    "+(last>0?$"LAST {last:F2}":"PRACTICE"),label);
            if(InSeat)GUI.Box(new Rect(36,183,440,37),$"   SEAT   {offset.y*100:+0;-0;0} cm    REACH   {offset.z*100:+0;-0;0} cm    F   CENTER    V   EXIT",label);
            GUI.matrix=saved;
        }
    }
}


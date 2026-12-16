using UnityEngine;
using UnityEngine.InputSystem;

namespace Horizon24
{
    [RequireComponent(typeof(Rigidbody))]
    public partial class KestrelDrive : MonoBehaviour
    {
        public WheelCollider[] tires;
        public Transform[] wheels, uprights;
        public Transform steering, eye;
        public Renderer pilot;
        public GameObject[] segments;
        readonly int[] digits={84,6,91,79,102,109,125,7,80};
        int shown=-1;
        public Camera view;
        public AudioSource engine;
        public Vector3[] line;
        public MeshCollider raceway;
        Rigidbody body;
        Vector3 start;
        Quaternion facing;
        float steerInput, gas, brake, steer, speed, longitudinal, rpm, yaw, pitch;
        bool reverse, parked=true, cockpit, mouseMode, snap=true;
        int gear=1, nearest;
        float oldStep;
        public int ContactCount {get;private set;}
        public float Speed => speed;
        public int Nearest => nearest;
        public bool Cockpit => cockpit;
        public bool rival,road;
        public Sprint race;
        public bool Throttling=>gas>.1f;
        public bool Testing {get;set;}
        public void Command(float turn,float power,float stop,bool backwards=false)
        {
            steerInput=Mathf.Clamp(turn,-1,1);
            gas=Mathf.Clamp01(power);
            brake=Mathf.Clamp01(stop);
            reverse=backwards;
            if(gas>.03f) parked=false;
        }
        void Awake()
        {
            body=GetComponent<Rigidbody>();
            body.centerOfMass=new Vector3(0,.29f,-.31f);
            body.inertiaTensorRotation=Quaternion.identity;
            body.inertiaTensor=new Vector3(1050,1210,255);
            oldStep=Time.fixedDeltaTime;
            Time.fixedDeltaTime=.01f;
            start=body.position; facing=body.rotation;
            nearest=Closest(true);
            tires[0].ConfigureVehicleSubsteps(10,5,3);
            Application.targetFrameRate=90;
        }
        void OnDestroy()
        {
            Time.timeScale=1; Time.fixedDeltaTime=oldStep;
            AudioListener.pause=false;
            if(map)Destroy(map);
        }
        int Closest(bool all)
        {
            Vector3 point=body.position;
            int startAt=all?0:nearest-18, count=all?line.Length:37, best=nearest;
            float distance=float.MaxValue;
            for(int i=0;i<count;i++){
                int j=(startAt+i+line.Length)%line.Length;
                float sq=(line[j]-point).sqrMagnitude;
                if(sq<distance){best=j;distance=sq;}
            }
            return best;
        }
        public void Recover(bool grid){
            if(race && !rival){if(grid)race.StartLights();else race.Rescue(0);return;}
            Place(grid,-1);
        }
        public void Place(bool grid,int index,float side=0)
        {
            nearest=index>=0?index:Closest(true);
            int n=line.Length;
            Vector3 p=line[nearest],dir=line[(nearest+1)%n]-line[(nearest+n-1)%n];
            p+=Vector3.Cross(Vector3.up,dir).normalized*side;
            Vector3 normal=Vector3.up;
            if(raceway.Raycast(new Ray(p+Vector3.up*2,Vector3.down),out var hit,4)){normal=hit.normal;p=hit.point;}
            body.linearVelocity=body.angularVelocity=Vector3.zero;
            body.position=grid?start:p+normal*.08f;
            body.rotation=grid?facing:Quaternion.LookRotation(dir,normal);
            foreach(var t in tires){t.motorTorque=0;t.brakeTorque=2200;t.steerAngle=0;t.rotationSpeed=0;}
            nearest=Closest(true);
            parked=snap=true;
            steer=yaw=pitch=gas=brake=steerInput=speed=longitudinal=0;
            gear=1;reverse=false;
            body.WakeUp();
        }
        public void Tune(bool gt){
            road=gt;
            body.mass=gt?1360:815;
            body.centerOfMass=gt?new Vector3(0,.37f,-.12f):new Vector3(0,.29f,-.31f);
            body.inertiaTensorRotation=Quaternion.identity;
            body.inertiaTensor=gt?new Vector3(1540,1810,475):new Vector3(1050,1210,255);
        }
        public void SwitchView()
        {
            cockpit=!cockpit;
            pilot.enabled=!cockpit;
            yaw=pitch=0;snap=true;
        }
        void Update()
        {
            if(Testing||rival||race.menu.Blocked)return;
            var k=Keyboard.current;var g=Gamepad.current;var m=Mouse.current;
            bool Held(Key a)=>k!=null&&k[a].isPressed;
            bool Tap(Key a)=>k!=null&&k[a].wasPressedThisFrame;
            if(Tap(Key.C)||g?.buttonNorth.wasPressedThisFrame==true)SwitchView();
            if(Tap(Key.R)||g?.buttonWest.wasPressedThisFrame==true||Tap(Key.Home)){
                Recover(Tap(Key.Home));return;
            }
            if(Tap(Key.M))mouseMode=!mouseMode;
            float turn=g?.leftStick.x.ReadValue()??0;
            if(mouseMode&&m!=null)turn=Mathf.Clamp((m.position.x.ReadValue()/Screen.width-.5f)*2.6f,-1,1);
            if(Held(Key.A)||Held(Key.LeftArrow))turn=-1;
            if(Held(Key.D)||Held(Key.RightArrow))turn=1;
            bool back=Held(Key.B)||g?.buttonEast.isPressed==true;
            float drive=Held(Key.W)||Held(Key.UpArrow)||back?1:g?.rightTrigger.ReadValue()??0;
            float stop=Held(Key.S)||Held(Key.DownArrow)||Held(Key.Space)||g?.buttonSouth.isPressed==true?1:g?.leftTrigger.ReadValue()??0;
            Command(turn,drive,stop,back);
            Vector2 look=g?.rightStick.ReadValue()??Vector2.zero;
            if(m!=null&&m.rightButton.isPressed){
                var delta=m.delta.ReadValue();yaw=Mathf.Clamp(yaw+delta.x*.16f,-95,95);pitch=Mathf.Clamp(pitch-delta.y*.13f,-35,30);
            }else{
                yaw=Mathf.Lerp(yaw,look.x*88,Time.deltaTime*9);
                pitch=Mathf.Lerp(pitch,-look.y*30,Time.deltaTime*9);
            }
        }
        void FixedUpdate()
        {
            nearest=Closest(false);
            speed=body.linearVelocity.magnitude;
            longitudinal=Vector3.Dot(body.linearVelocity,transform.forward);
            if(!rival&&!Testing && (body.position.y < -80 || (line[nearest]-body.position).sqrMagnitude>10000)){
                Recover(false);return;
            }
            float direction=reverse?-1:1;
            float stopping=brake;
            if(gas>0&&direction*longitudinal<-.65f)stopping=1;
            if(speed<.35f&&stopping>.35f&&gas<.02f)parked=true;
            if(parked)stopping=1;
            float lockAngle=5+24/(1+.0028f*speed*speed);
            float target=steerInput*lockAngle;
            steer=Mathf.MoveTowards(steer,target,Time.fixedDeltaTime*(Mathf.Abs(target)<Mathf.Abs(steer)?105:58));
            float power=reverse?510:Mathf.Min(1080,30000/Mathf.Max(speed,1));
            if(road)power*=1.15f;
            if(speed>(reverse?11:80))power=0;
            ContactCount=0;
            for(int i=0;i<4;i++){
                WheelCollider t=tires[i];
                bool front=i<2;
                t.steerAngle=front?steer:0;
                float traction=1, abs=1;
                if(t.GetGroundHit(out var ground)){
                    ContactCount++;
                    traction=Mathf.Clamp01(1.3f-Mathf.Abs(ground.forwardSlip)*1.6f);
                    if(speed>4&&Mathf.Abs(ground.forwardSlip)>.38f)abs=.32f;
                }else traction=0;
                t.motorTorque=front||stopping>.01f?0:direction*gas*power*traction;
                t.brakeTorque=(front?1240:1000)*(road?1.32f:1f)*stopping*abs+(gas<.01f&&stopping==0?26:0);
            }
            body.AddForce(-body.linearVelocity*(.48f*speed));
            if(ContactCount>1)body.AddForce(-transform.up*((road?.68f:1.8f)*speed*speed));
            float km=speed*3.6f;
            if(gear<7&&km>gear*39+15)gear++;
            if(gear>1&&km<(gear-1)*39+7)gear--;
            rpm=Mathf.Clamp01(.12f+km/(gear*39+16)*.8f+.075f*gas);
        }
        void LateUpdate()
        {
            for(int i=0;i<4;i++){
                tires[i].GetWorldPose(out Vector3 point,out Quaternion rot);
                if(race.menu.Showcase){point=tires[i].transform.position-transform.up*.069f;rot=transform.rotation;} wheels[i].SetPositionAndRotation(point,rot);
                uprights[i].SetPositionAndRotation(point,transform.rotation*Quaternion.Euler(0,tires[i].steerAngle,0));
            }
            int current=reverse?8:parked?0:gear;
            if(!road&&shown!=current){
                shown=current;
                for(int j=0;j<7;j++)segments[j].SetActive((digits[shown]&(1<<j))!=0);
            }
            steering.localRotation=Quaternion.Euler(0,0,-steer*5.2f);
            if(engine){
                engine.pitch=Mathf.Lerp(engine.pitch,(road?.76f:1f)*(.53f+rpm*.97f),Time.deltaTime*8);
                engine.volume=Mathf.Lerp(engine.volume,(rival?.27f:cockpit?.39f:.52f)*(.42f+.58f*gas),Time.deltaTime*8);
            }
            if(rival||race.menu.Showcase)return;
            var look=Quaternion.Euler(pitch,yaw,0);
            if(cockpit){
                view.transform.SetPositionAndRotation(eye.position,transform.rotation*look);
                view.fieldOfView=77;
            }else{
                var frame=Quaternion.LookRotation(transform.forward,Vector3.up);
                var pivot=transform.position+transform.up*.72f;
                var desired=pivot+frame*look*new Vector3(0,1.78f,-6.6f);
                Vector3 pos=snap?desired:Vector3.Lerp(view.transform.position,desired,1-Mathf.Exp(-14*Time.deltaTime));
                var ray=pos-pivot;
                if(Physics.SphereCast(pivot,.16f,ray.normalized,out var h,ray.magnitude,1,QueryTriggerInteraction.Ignore))
                    pos=pivot+ray.normalized*Mathf.Max(.5f,h.distance-.15f);
                var focus=pivot+frame*look*Vector3.forward*3.5f;
                view.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(focus-pos,Vector3.up));
                view.fieldOfView=58+Mathf.Min(speed*.14f,9);
            }
            snap=false;
        }
    }
}





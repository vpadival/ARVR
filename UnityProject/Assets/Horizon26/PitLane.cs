using UnityEngine;

namespace Horizon26 {
public partial class Sprint {
    public int Compound {get;private set;}
    public float Fuel {get;private set;}
    public float Burned,Added,ServiceTime,Remaining,MaxPitSpeed,BoxError;
    public int Stops;
    public bool Requested,InLane,Servicing,Released,Reserve;
    public string Rubber=>Weekend.Compounds[Compound];
    public string PitStatus=>Servicing?"STOP  "+Remaining.ToString("0.0")+" s":
        InLane?(Released?"PIT EXIT":"PIT  60"):Reserve?"RESERVE":Requested?"BOX THIS LAP":Fuel.ToString("0.0")+" L";
    public float CompoundGrip(float wet){
        switch(Compound){
            case 0:return Mathf.Lerp(1.045f,.94f,wet);
            case 2:return Mathf.Lerp(.976f,.93f,wet);
            case 3:return Mathf.Lerp(.895f,1.19f,wet);
            default:return 1;
        }
    }
    public float WearRate=>Compound==0?1.72f:Compound==2?.63f:Compound==3?Mathf.Lerp(2.6f,.83f,menu.weather.Wet):1;
    const int Box=125;
    int planLap;
    float atBox,liters,releaseClock,baseFuel;
    Vector3 stoppedAt;
    float drift;
    public float Duration=>3.2f+liters/2;
    public bool TiresDone=>Servicing&&Remaining<=Duration-3.2f;
    public bool LimitZone=>InLane&&cars[0].Nearest>=62&&cars[0].Nearest<=279;
    public bool Merged=>releaseClock>0&&clock<releaseClock+2.5f;

    Rigidbody motor;
    void ResetPlan(){
        drift=0;ticks=0;Fuel=Trial?10:menu.StartLiters;Compound=menu.startTire;
        InLane=Servicing=Requested=Released=Reserve=false;
        planLap=Trial?0:menu.stopLap;
        Stops=0;Burned=Added=ServiceTime=Remaining=MaxPitSpeed=BoxError=releaseClock=0;
        motor=cars[0].GetComponent<Rigidbody>();
        SetMass();
    }
    void SetMass(){motor.mass=(cars[0].road?1360:815)+.745f*Fuel;}
    public void Request(){
        if(!Racing||Trial||Finished||InLane)return;
        Requested=!Requested;planLap=0;
        Debug.Log($"S26 request={Requested} lap={Lap} station={cars[0].Nearest}");
    }
    public bool ReadyForPit=>Requested||planLap==Lap;
    // Lateral offsets measured against the center strip of the original PitRoad FBX.
    public static float Offset(float j){
        if(j<8||j>=346)return 0;
        if(j<29)return 3.16f*Mathf.Pow((j-8)/21f,2);
        if(j<50)return Mathf.Lerp(3.16f,15.26f,(j-29)/21);
        if(j<72)return 24-8.74f*Mathf.Pow((72-j)/22,1.5f);
        if(j<272)return 24+2.15f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(24,6,Mathf.Abs(j-125)));
        if(j<293)return 24-4.07f*Mathf.Pow((j-272)/21,2);
        if(j<331)return Mathf.Lerp(19.93f,3.15f,(j-293)/38);
        return 3.15f*Mathf.Pow((346-j)/15,2);
    }
    void Consume(KestrelDrive car,float dt){
        if(Servicing)return;
        float flow=.0006f+car.Speed*(.00069f+.00038f*car.Load)+(car.road?.0025f:.0035f)*car.Load;
        float used=Mathf.Min(Fuel,dt*flow);
        Fuel-=used;Burned+=used;
        if(Fuel<=0&&!Reserve){
            Reserve=true;
            if(!Trial&&!InLane)Requested=true;
            Debug.Log("S26 emergency drive");
        }
        if(ticks++%25==0)SetMass();
    }
    int ticks;
    void PitUpdate(KestrelDrive car,int j,float dt){
        Consume(car,dt);
        if(Trial)return;
        if(planLap==Lap&&!InLane){Requested=true;planLap=0;}
        if(Requested&&j>=1&&j<=9&&Vector3.Dot(motor.linearVelocity,Forward(j))>0){
            Requested=false;InLane=true;Released=false;
            Debug.Log($"S26 entry lap={Lap} at={clock:F2} fuel={Fuel:F2}");
        }
        if(InLane&&Released&&j>=346){
            InLane=false;releaseClock=clock;
            Debug.Log($"S26 rejoin j={j} contacts={car.ContactCount} speed={car.Speed*3.6f:F1}");
        }
        if(!InLane)return;
        if(j%40==0&&last[0]!=j)Debug.Log($"S26 pit station {j} wheels={car.ContactCount} speed={car.Speed:F2}");
        if(j>=62&&j<=279){
            float cap=59.35f/3.6f;
            MaxPitSpeed=Mathf.Max(MaxPitSpeed,motor.linearVelocity.magnitude*3.6f);
            if(motor.linearVelocity.sqrMagnitude>cap*cap)motor.linearVelocity=motor.linearVelocity.normalized*cap;
        }
    }
    bool fitted;
    void Service(KestrelDrive car,float dt){
        car.Command(0,0,1);
        drift=Mathf.Max(drift,Vector3.Distance(motor.position,stoppedAt));
        Remaining=Mathf.Max(0,Remaining-dt);
        if(clock-atBox>=3.2f){
            if(!fitted){Compound=menu.nextTire;car.FitTires();fitted=true;}
            Fuel=baseFuel+Mathf.Clamp((clock-atBox-3.2f)*2,0,liters);
        }
        if(Remaining>0)return;
        if(!fitted){Compound=menu.nextTire;car.FitTires();}
        Fuel=baseFuel+liters;Added+=liters;SetMass();Reserve=Fuel<=0;
        ServiceTime+=clock-atBox;Stops++;Servicing=false;Released=true;
        Debug.Log($"S26 serviced {Rubber} drift={drift:F3} contacts={car.ContactCount} fuel={Fuel:F2} added={liters:F2} elapsed={clock-atBox:F2} tread={1-car.Wear[0]:F3}");
    }
    void Guide(KestrelDrive car,int j,float dt){
        if(Servicing){Service(car,dt);return;}
        float speed=motor.linearVelocity.magnitude;
        float dist=Vector3.Dot(path[Box]-motor.position,Forward(Box));
        if(!Released&&dist<.65f&&speed<.35f){
            float side=Vector3.Dot(motor.position-path[Box],Right(Box))-Offset(Box);
            BoxError=Mathf.Sqrt(dist*dist+side*side);
            stoppedAt=motor.position;motor.linearVelocity=Vector3.zero;motor.angularVelocity=Vector3.zero;
            fitted=false;baseFuel=Fuel;
            Servicing=true;atBox=clock;liters=Mathf.Min(16-Fuel,menu.AddLiters);
            Remaining=Duration;
            Debug.Log($"S26 box j={j} dist={dist:F2} speed={motor.linearVelocity.magnitude:F2} remaining={Remaining:F2} old={Rubber} wear={car.Wear[0]:F3}");
            car.Command(0,0,1);return;
        }
        float target=j>279?20:15.55f;
        if(!Released)target=Mathf.Min(target,Mathf.Sqrt(Mathf.Max(0,8.0f*(dist-.24f))));
        // Wait for a gap before crossing back over the right-hand track edge.
        if(j>=292&&j<313){
            for(int k=1;k<3;k++){
                float gap=Vector3.Dot(cars[k].transform.position-car.transform.position,Forward(j));
                if(gap<9&&gap>-46&&cars[k].Speed>speed+1)target=9;
            }
        }
        int a=j+Mathf.Clamp(Mathf.RoundToInt(speed*.23f+1.5f),3,7);
        Vector3 goal=car.transform.InverseTransformPoint(path[a]+Right(a)*Offset(a));
        float turn=Mathf.Atan2((car.road?5.5f:7.1f)*goal.x,goal.sqrMagnitude)*Mathf.Rad2Deg;
        float steerLimit=5+24/(1+.0028f*speed*speed);
        car.Command(turn/steerLimit,Mathf.Clamp01((target-speed)*.55f),Mathf.Clamp01((speed-target)*.48f));
    }
    public bool VerifyPlan(){
        bool stop=SeatedDrive.Flag("-box")||SeatedDrive.Flag("-call");
        bool valid=Mathf.Abs((Trial?10:menu.StartLiters)+Added-Burned-Fuel)<.02f&&Burned>0&&MaxPitSpeed<=60.1f;
        if(stop)valid&=Stops==1&&Compound==menu.nextTire&&BoxError<2&&drift<.3f&&ServiceTime>=3.19f&&Added>0&&Penalties==0&&(Laps==1||releaseClock>0);
        Debug.Log($"S26 plan stops={Stops} start={(Trial?10:menu.StartLiters)} used={Burned:F3} added={Added:F3} final={Fuel:F3} tires={Rubber} peakKph={MaxPitSpeed:F2} boxError={BoxError:F2} valid={valid}");
        return valid;
    }
}
}

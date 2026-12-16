using UnityEngine;

namespace Horizon26 {
public partial class KestrelDrive {
    // Effective speeds at redline integrate final drive, ratios and rolling radius.
    static readonly float[] Formula={78,112,146,181,217,256,301};
    static readonly float[] Coupe={72,110,148,187,226,267,313};
    float[] Ratios=>road?Coupe:Formula;
    public bool Manual=>!rival&&race.menu.manual&&!race.InLane;
    public bool ABS=>rival||race.menu.abs;
    public bool TC=>rival||race.menu.tc;
    public int Gear=>gear;
    public int Redline=>road?8200:14500;
    public int Revs=>Mathf.RoundToInt(rpm*Redline);
    public string DriveLabel=>reverse?"R":(Manual?"M":"A")+gear;
    public readonly float[] Heat=new float[4],Wear=new float[4],GripFactor=new float[4];
    public int Up,Down,AbsTicks,TcTicks,Refused;
    public float PeakHeat,PeakRevs;
    public float AbsLamp,TcLamp,ShiftLamp;
    float change,lockout,blip;
    bool limiter;
    public bool Limiting=>limiter;
    public int LimitTicks;
    public EngineVoice Synth=>voice;
    public bool Shift(int step){
        if(reverse||lockout>0||!race.Racing||race.Finished||race.menu.Blocked)return false;
        int next=gear+step;
        if(next<1||next>7)return false;
        if(step<0&&speed*3.6f>Ratios[next-1]*.985f){
            Refused++;ShiftLamp=.65f;return false;
        }
        if(step>0)Up++;else {Down++;blip=.12f;}
        gear=next;change=road?.105f:.058f;lockout=road?.29f:.21f;
        if(voice!=null)voice.Pulse();
        return true;
    }
    void ResetDrive(bool grid){
        change=lockout=blip=AbsLamp=TcLamp=ShiftLamp=0;
        limiter=false;rpm=road?.12f:.18f;
        if(!grid)return;
        Up=Down=AbsTicks=TcTicks=Refused=LimitTicks=0;PeakHeat=PeakRevs=0;
        FitTires();
    }
    public void FitTires(){
        for(int i=0;i<4;i++){Heat[i]=road?43:64;Wear[i]=0;GripFactor[i]=rival?1:race.CompoundGrip(race.menu.weather.Wet);}
    }
    float AvailableTorque(float dt){
        change=Mathf.Max(0,change-dt);lockout=Mathf.Max(0,lockout-dt);
        blip=Mathf.Max(0,blip-dt);AbsLamp-=dt;TcLamp-=dt;ShiftLamp-=dt;
        float km=Mathf.Abs(longitudinal)*3.6f;
        if(reverse&&speed<1)gear=1;
        if(!Manual&&!reverse){
            if(gear<7&&km>Ratios[gear-1]*.935f)Shift(1);
            else if(gear>1&&km<Ratios[gear-2]*.72f)Shift(-1);
        }
        float shaft=km/(reverse?43:Ratios[gear-1]);
        float idle=road?.118f:.18f;
        float clutch=Mathf.Lerp(idle+.24f*gas,idle,Mathf.Clamp01(km/42));
        rpm=Mathf.MoveTowards(rpm,Mathf.Clamp(Mathf.Max(shaft,clutch)+blip,idle,1),dt*5);
        PeakRevs=Mathf.Max(PeakRevs,Revs);
        limiter=shaft>(limiter?.982f:1);
        if(limiter)LimitTicks++;
        if(limiter||change>0||speed>(reverse?11:82))return 0;
        if(reverse)return 510;
        float curve=.85f+.18f*Mathf.Sin(rpm*3.14159f)-.11f*Mathf.InverseLerp(.86f,1,rpm);
        return (road?1310:1150)*Ratios[0]/Ratios[gear-1]*curve;
    }
    void ApplyTire(int i,float stopping,float direction,float power){
        var wheel=tires[i];
        bool front=i<2;
        float cut=1,pressure=1,slip=0,load=0;
        if(wheel.GetGroundHit(out var hit)){
            ContactCount++;
            float longitudinalSlip=Mathf.Abs(hit.forwardSlip);
            load=Mathf.Clamp(hit.force/(body.mass*2.45f),0,2);
            slip=Mathf.Min(1,longitudinalSlip+Mathf.Abs(hit.sidewaysSlip)*1.35f);
            if(TC&&!front&&gas>.02f&&stopping<=.01f&&longitudinalSlip>.19f){
                cut=Mathf.Clamp(1-(longitudinalSlip-.19f)*2.55f,.08f,1);
                TcLamp=.14f;TcTicks++;
            }
            if(ABS&&speed>3&&stopping>.01f&&longitudinalSlip>.24f){
                pressure=Mathf.Clamp(1-(longitudinalSlip-.24f)*3,.17f,1);
                AbsLamp=.14f;AbsTicks++;
            }
        }else cut=0;
        float dt=Time.fixedDeltaTime;
        if(race.Racing&&(!race.Finished||rival)){
            float wet=race.menu.weather.Wet;
            float work=load*Mathf.Min(2,speed/24f);
            float heating=work*(.32f+3.6f*slip+.75f*stopping*pressure);
            float cooling=(Heat[i]-(wet>0?25-6*wet:25))*(.005f+speed*.00014f+.009f*wet);
            Heat[i]=Mathf.Clamp(Heat[i]+dt*(heating-cooling),15,160);
            float hot=Mathf.InverseLerp(99,135,Heat[i]);
            Wear[i]=Mathf.Clamp01(Wear[i]+dt*work*(rival?1:race.WearRate)*(.00024f+.00145f*slip)*(1+hot*2));
            float cold=1-Mathf.InverseLerp(28,road?68:78,Heat[i]);
            GripFactor[i]=(rival?1:race.CompoundGrip(wet))*(1-.064f*cold-.16f*hot)*(1-.24f*Wear[i]*Wear[i]);
        }
        float drag=!front&&gas<.02f&&!reverse&&speed>1&&change<=0?34+rpm*72:0;
        wheel.motorTorque=front||stopping>.01f?0:direction*gas*power*cut;
        wheel.brakeTorque=((front?1240:1000)*(road?1.32f:1f)*stopping+drag)*pressure;
    }
    public bool VerifyDrive(){
        bool good=PeakRevs>Redline*.45f&&PeakRevs<=Redline&&Up>0&&(!Manual||Down>0||race.Stops>0);
        for(int i=0;i<4;i++){
            PeakHeat=Mathf.Max(PeakHeat,Heat[i]);
            good&=Heat[i]>=15&&Heat[i]<=160&&Wear[i]>0&&Wear[i]<1&&GripFactor[i]>0;
        }
        good&=(ABS||AbsTicks==0)&&(TC||TcTicks==0);
        Debug.Log($"S26 drive manual={Manual} ABS={ABS}/{AbsTicks} TC={TC}/{TcTicks} up={Up} down={Down} refused={Refused} peakRPM={PeakRevs} temp={string.Join(",",Heat)} wear={string.Join(",",Wear)} audioFrames={voice?.Frames} verified={good}");
        return good;
    }
}
}

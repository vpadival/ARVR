using System;
using UnityEngine;

namespace Horizon26 {
public partial class KestrelDrive {
    EngineVoice voice;
    AudioSource layer;
    void StartVoice(){
        if(rival||!engine)return;
        voice=new EngineVoice();
        var node=new GameObject("Cockpit harmonics");
        node.transform.SetParent(transform,false);
        layer=node.AddComponent<AudioSource>();
        layer.playOnAwake=false;layer.loop=true;layer.spatialBlend=0;layer.volume=.34f;
        layer.clip=AudioClip.Create("Induction and shift transients",44100,1,44100,true,voice.Fill);
        layer.Play();
    }
    void MixEngine(){
        if(!engine)return;
        float dt=Time.deltaTime;
        float load=limiter||change>0?0:gas;
        engine.pitch=Mathf.Lerp(engine.pitch,(road?.72f:1f)*(.49f+rpm*1.11f),dt*16);
        engine.volume=Mathf.Lerp(engine.volume,(rival?.26f:cockpit?.33f:.46f)*(.40f+.60f*load),dt*13);
        if(voice!=null){
            voice.Coupe=road;
            voice.Frequency=Mathf.Max(32,Revs/60f);
            voice.Load=load;
            layer.volume=cockpit?.37f:.26f;
        }
    }
}

// The audio thread reads only scalars. No Unity object access or per-buffer allocations.
public sealed class EngineVoice {
    public volatile float Frequency=45,Load;
    public volatile bool Coupe;
    public volatile int Frames;
    volatile float[] capture;
    volatile int length;
    public void Record(){length=0;capture=new float[44100*10];}
    public int Export(string path){
        int n=length;
        if(n==0)return 0;
        using(var w=new System.IO.BinaryWriter(System.IO.File.Create(path))){
            w.Write(0x46464952);w.Write(n*2+36);w.Write(0x45564157);
            w.Write(0x20746d66);w.Write(16);w.Write((short)1);w.Write((short)1);
            w.Write(44100);w.Write(88200);w.Write((short)2);w.Write((short)16);
            w.Write(0x61746164);w.Write(2*n);
            for(int i=0;i<n;i++){
                float fade=Math.Min(1,Math.Min(i,n-1-i)/882f);
                w.Write((short)(capture[i]*fade*32000));
            }
        }
        return n;
    }
    volatile int serial;
    int played;
    double phase,smooth=45,volume,attack;
    public void Pulse(){serial++;}
    public void Fill(float[] data){
        if(played!=serial){played=serial;attack=1;}
        double target=Frequency,gain=.18+.82*Load;
        bool gt=Coupe;
        for(int i=0;i<data.Length;i++){
            smooth+=(target-smooth)*.0019;
            volume+=(gain-volume)*.002;
            phase+=smooth*(Math.PI*2/44100);
            if(phase>Math.PI*2)phase-=Math.PI*2;
            double wave=gt?
                .24*Math.Sin(phase)+.23*Math.Sin(2*phase)+.12*Math.Sin(4*phase+.25)+.05*Math.Sin(7*phase):
                .09*Math.Sin(phase)+.22*Math.Sin(3*phase)+.14*Math.Sin(6*phase+.45)+.055*Math.Sin(9*phase);
            data[i]=(float)(wave*volume+.22*attack*Math.Sin(phase));attack*=.9987;
        }
        var buffer=capture;
        if(buffer!=null&&length<buffer.Length){
            int size=Math.Min(data.Length,buffer.Length-length);
            Array.Copy(data,0,buffer,length,size);length+=size;
        }
        Frames+=data.Length;
    }
}
}


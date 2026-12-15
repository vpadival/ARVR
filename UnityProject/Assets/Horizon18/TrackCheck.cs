using UnityEngine;
namespace Horizon18
{
    [DefaultExecutionOrder(-50)]
    public class TrackCheck : MonoBehaviour
    {
        KestrelDrive car;
        int ticks, last, progress, air;
        float maxError,peak,reverseSpeed,braked,held;
        void Start(){
            car=GetComponent<KestrelDrive>();Application.runInBackground=true;
            Time.timeScale=10;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            Debug.Log("H18 TEST BEGIN");
        }
        void End(bool ok,string note){
            Debug.Log($"H18 {(ok?"PASS":"FAIL")} {note} samples={progress} peak={peak:F2} m/s lateral={maxError:F2} m airborneSteps={air} reverse={reverseSpeed:F2} stop={braked:F3} hold={held:F3}");
            Application.Quit(ok?0:1);enabled=false;
        }
        void FixedUpdate(){
            ticks++;float v=car.Speed;
            if(ticks==100){held=v;Debug.Log("H18 hold "+v+" contacts "+car.ContactCount);}
            if(ticks<=100)return;
            if(ticks<400){car.Command(0,1,0);peak=Mathf.Max(peak,v);return;}
            if(ticks<710){car.Command(0,0,1);braked=v;return;}
            if(ticks<880){car.Command(0,1,0,true);reverseSpeed=Mathf.Max(reverseSpeed,-Vector3.Dot(GetComponent<Rigidbody>().linearVelocity,transform.forward));return;}
            if(ticks==880){car.Recover(true);car.SwitchView();return;}
            if(ticks<985)return;
            if(ticks==985){last=car.Nearest;car.SwitchView();Debug.Log($"H18 accel={peak} stop={braked} reverse={reverseSpeed}");}
            int n=car.line.Length,j=car.Nearest;
            progress+=(j-last+n+n/2)%n-n/2;last=j;
            Vector3 tangent=(car.line[(j+1)%n]-car.line[(j+n-1)%n]).normalized;
            float lateral=Mathf.Abs(Vector3.Dot(Vector3.Cross(Vector3.up,tangent).normalized,transform.position-car.line[j]));
            maxError=Mathf.Max(maxError,lateral);
            if(car.ContactCount==0)air++;
            if(ticks%1000==0)Debug.Log($"H18 step={ticks} v={v:F1} station={j} err={lateral:F2} contacts={car.ContactCount}");
            if(lateral>7.4f||ticks>26000||!float.IsFinite(v)){End(false,"off-line or stalled");return;}
            if(progress>=n){
                bool ok=held<.3f&&peak>12&&braked<.5f&&reverseSpeed>3&&air<30;
                car.Recover(false);End(ok,"lap");return;
            }
            Vector3 target=transform.InverseTransformPoint(car.line[(j+6)%n]);
            float turn=Mathf.Atan2(7.1f*target.x,target.sqrMagnitude)*Mathf.Rad2Deg;
            float factor=5+24/(1+.0028f*v*v);
            car.Command(turn/factor,Mathf.Clamp01((22-v)*.42f),Mathf.Clamp01((v-22)*.24f));
        }
    }
}

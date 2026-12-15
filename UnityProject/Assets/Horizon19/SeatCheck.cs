using System;
using System.Collections;
using UnityEngine;
using System.IO;
namespace Horizon19
{
    public class SeatCheck:MonoBehaviour
    {
        int failures;
        void Verify(bool ok,string message){
            if(!ok)failures++;
            Debug.Log("S19 "+(ok?"OK ":"FAIL ")+message);
        }
        void Capture(Camera cam,string name){
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Views"));
            Directory.CreateDirectory(folder);
            var target=RenderTexture.GetTemporary(1440,810,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            cam.targetTexture=target;cam.Render();RenderTexture.active=target;
            var tex=new Texture2D(1440,810,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,1440,810),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
            Destroy(tex);cam.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);
        }
        IEnumerator Start(){
            Application.runInBackground=true;
            var seat=GetComponent<SeatedDrive>();var car=seat.car;
            car.Testing=true;
            yield return new WaitForSeconds(.75f);
            seat.SetSeat(true);seat.SeatOffset(0,0,false);
            var h=seat.head.transform;
            h.SetLocalPositionAndRotation(new Vector3(.24f,1.31f,-.22f),Quaternion.Euler(0,34,0));seat.Center();
            yield return null;
            Verify(Vector3.Distance(h.position,car.eye.position)<.001f&&Vector3.Angle(h.forward,car.transform.forward)<.1f,"seated position and yaw calibration");
            Verify(!car.pilot.enabled&&seat.head.enabled&&!car.view.gameObject.activeSelf,"driver hidden and camera swap");
            h.localPosition+=Quaternion.Euler(0,34,0)*Vector3.right*.08f;
            Verify(Mathf.Abs(car.eye.InverseTransformPoint(h.position).x-.08f)<.001f,"80 mm lean");
            seat.SeatOffset(.22f,-.25f,false);
            Verify(Mathf.Abs(seat.offset.y-.09f)<.001f&&Mathf.Abs(seat.offset.z+.09f)<.001f,"seat comfort limits");
            seat.SeatOffset(0,0,false);
            h.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);seat.Center();
            Vector3 a=new Vector3(-.16f,1,.4f),b=new Vector3(.16f,1,.4f);
            float zero=seat.Grip(a,b,true,0);
            float right=seat.Grip(a,a+Quaternion.Euler(0,0,-37.5f)*(b-a),true,0);
            float left=seat.Grip(a,a+Quaternion.Euler(0,0,37.5f)*(b-a),true,0);
            Verify(Mathf.Abs(zero)<.001f&&Mathf.Abs(right-.5f)<.001f&&Mathf.Abs(left+.5f)<.001f,"two-hand wheel signs and scale");
            Verify(Mathf.Abs(seat.Grip(a,b,false,.35f)-.35f)<.001f,"stick fallback");
            seat.Feed(true,true,.94f,0,0,false,a,b,false);
            yield return new WaitForSeconds(2.75f);
            Verify(car.Speed>10&&car.ContactCount==4,"trigger accelerates on four wheels");
            Capture(seat.head,"Seated");
            h.localRotation=Quaternion.Euler(4,32,0);Capture(seat.head,"LookRight");
            seat.Feed(false,false,0,0,0,false,a,b,false);
            yield return new WaitForSeconds(3.2f);
            Verify(car.Speed<.25f,"lost hand tracking brake");
            seat.Feed(true,true,1,0,0,false,a,b,false);
            yield return new WaitForSeconds(.45f);
            Verify(car.Speed<.25f,"reacquisition throttle interlock");
            seat.Feed(true,true,0,0,0,false,a,b,false);
            seat.Feed(true,true,1,0,0,false,a,b,false);
            yield return new WaitForSeconds(.9f);
            Verify(car.Speed>2,"neutral release rearms");
            seat.SetSeat(false);yield return null;
            Verify(car.pilot.enabled&&car.view.gameObject.activeSelf&&!seat.head.enabled,"desktop return");
            Debug.Log("S19 seat check failures="+failures);
            Application.Quit(failures);
        }
    }
}

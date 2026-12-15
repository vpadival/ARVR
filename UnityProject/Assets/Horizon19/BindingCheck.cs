using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using TouchPad=UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile.OculusTouchController;
using System.Collections;

namespace Horizon19
{
    public class BindingCheck:MonoBehaviour
    {
        static void Set<T>(InputControl<T> input,T value) where T:struct
        {
            using(StateEvent.From(input.device,out var evt)){
                input.WriteValueIntoEvent(value,evt);
                InputState.Change(input.device,evt);
            }
        }
        int failures;
        void Verify(bool ok,string result){
            Debug.Log("S19 "+(ok?"OK ":"FAIL ")+result);
            if(!ok)failures++;
        }
        IEnumerator Start(){
            Application.runInBackground=true;
            Invoke(nameof(Timeout),25f);
            var seat=GetComponent<SeatedDrive>();
            var car=seat.car;
            yield return new WaitForSeconds(4);
            if(seat.Live){Debug.Log("S19 hardware active, skipping simulated input.");Application.Quit(2);yield break;}
            Verify(!seat.InSeat&&car.view.isActiveAndEnabled,"desktop fallback");
            InputSystem.RegisterLayout<TouchPad>();
            var l=InputSystem.AddDevice<TouchPad>();var r=InputSystem.AddDevice<TouchPad>();
            InputSystem.SetDeviceUsage(l,CommonUsages.LeftHand);InputSystem.SetDeviceUsage(r,CommonUsages.RightHand);
            var h=InputSystem.AddDevice<XRHMD>();
            seat.simulated=true;seat.SetSeat(true,true);
            yield return null;
            Set(h.trackingState,3);
            Set(h.isTracked,1f);
            Set(l.isTracked,1f);Set(r.isTracked,1f);
            Vector3 neutral=new Vector3(.1f,1.1f,.16f);
            InputSystem.QueueDeltaStateEvent(h.centerEyePosition,neutral);
            InputSystem.QueueDeltaStateEvent(h.centerEyeRotation,Quaternion.identity);
            yield return new WaitForSeconds(.4f);
            InputSystem.QueueDeltaStateEvent(h.centerEyePosition,neutral+Vector3.right*.06f);
            InputSystem.QueueDeltaStateEvent(h.centerEyeRotation,Quaternion.Euler(0,22,0));
            yield return new WaitForSeconds(.4f);
            var local=car.eye.InverseTransformPoint(seat.head.transform.position);
            Verify(Mathf.Abs(local.x-.06f)<.002f&&Mathf.Abs(Vector3.Angle(car.eye.forward,seat.head.transform.forward)-22)<.3f,"tracked pose driver translation and yaw "+local);
            Set(r.primaryButton,1f);
            yield return new WaitForSeconds(.2f);
            Verify(Vector3.Distance(car.eye.position,seat.head.transform.position)<.002f&&Vector3.Angle(car.eye.forward,seat.head.transform.forward)<.3f,"controller recenter");
            Set(r.primaryButton,0f);
            Set(r.trigger,.9f);
            yield return new WaitForSeconds(1.5f);
            Verify(car.Speed>4,"right trigger "+car.Speed);
            Set(r.trigger,0f);
            Set(l.trigger,1f);
            yield return new WaitForSeconds(1.7f);
            Verify(car.Speed<.3f,"left brake "+car.Speed);
            Set(l.trigger,0f);
            Set(l.thumbstick,new Vector2(.65f,0));
            yield return new WaitForSeconds(.5f);
            Verify(car.tires[0].steerAngle>8,"left stick "+car.tires[0].steerAngle);
            Set(l.thumbstick,Vector2.zero);
            Set(l.devicePosition,new Vector3(-.15f,1,.5f));
            Set(r.devicePosition,new Vector3(.15f,1,.5f));
            Set(l.grip,1f);Set(r.grip,1f);
            yield return new WaitForSeconds(.5f);
            Set(r.devicePosition,new Vector3(.1f,1.22f,.5f));
            yield return new WaitForSeconds(.5f);
            Verify(car.tires[0].steerAngle< -5,"two controller grip "+car.tires[0].steerAngle);
            Set(h.isTracked,0f);
            yield return new WaitForSeconds(.2f);
            Verify(car.tires[0].brakeTorque>500,"lost HMD brake");
            Debug.Log("S19 binding failures="+failures);Application.Quit(failures);
        }
        void Timeout(){Debug.LogError("S19 timeout");Application.Quit(5);}
    }
}


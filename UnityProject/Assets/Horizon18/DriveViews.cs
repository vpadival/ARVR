using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.IO;

namespace Horizon18
{
    public sealed class DriveViews:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch(){
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-horizon-views")<0)return;
            var car=Object.FindAnyObjectByType<KestrelDrive>();
            if(car)car.gameObject.AddComponent<DriveViews>();
        }
        static void Capture(Camera cam,string path){
            var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            var dest=cam.targetTexture;
            cam.targetTexture=target;
            cam.Render();
            RenderTexture.active=target;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1280,720),0,0);
            image.Apply();
            File.WriteAllBytes(path,image.EncodeToPNG());
            Destroy(image);
            cam.targetTexture=dest;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(target);
        }
        IEnumerator Start(){
            Application.runInBackground=true;
            var car=GetComponent<KestrelDrive>();
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Views"));
            Directory.CreateDirectory(folder);
            var key=InputSystem.AddDevice<Keyboard>();
            var pad=InputSystem.AddDevice<Gamepad>();
            yield return new WaitForSeconds(1);
            InputSystem.QueueStateEvent(key,new KeyboardState(Key.W));
            yield return new WaitForSeconds(2.4f);
            Debug.Log($"H18 key speed={car.Speed} contacts={car.ContactCount}");
            Capture(car.view,Path.Combine(folder,"Chase.png"));
            yield return new WaitForSeconds(.35f);
            InputSystem.QueueStateEvent(key,new KeyboardState(Key.C));
            yield return null;
            InputSystem.QueueStateEvent(key,new KeyboardState());
            yield return new WaitForSeconds(.4f);
            Debug.Log($"H18 cockpit={car.Cockpit}");
            Capture(car.view,Path.Combine(folder,"Cockpit.png"));
            yield return new WaitForSeconds(.35f);
            InputSystem.QueueStateEvent(pad,new GamepadState{leftTrigger=1});
            yield return new WaitForSeconds(3);
            Debug.Log($"H18 pad brake={car.Speed}");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.West));
            yield return new WaitForSeconds(.3f);
            InputSystem.QueueStateEvent(pad,new GamepadState{rightTrigger=.75f,leftStick=new Vector2(.4f,0)});
            yield return new WaitForSeconds(1.1f);
            Debug.Log($"H18 pad throttle={car.Speed} steer={car.tires[0].steerAngle}");
            Application.Quit();
        }
    }
}

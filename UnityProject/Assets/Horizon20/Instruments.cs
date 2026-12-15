using UnityEngine;
namespace Horizon20
{
    public partial class KestrelDrive
    {
        Texture2D map;
        Vector2 lower,span;
        GUIStyle font;
        static readonly Color Gold=new Color(1,.76f,.36f), Ink=new Color(.028f,.046f,.068f,.88f);
        Vector2 Project(Vector3 pt)=>new Vector2((pt.x-lower.x)/span.x*246+5,(pt.z-lower.y)/span.y*82+5);
        void BuildMap(){
            lower=Vector2.one*10000;Vector2 upper=-lower;
            foreach(var x in line){Vector2 p=new Vector2(x.x,x.z);lower=Vector2.Min(lower,p);upper=Vector2.Max(upper,p);}
            span=upper-lower;
            map=new Texture2D(256,92,TextureFormat.RGBA32,false);
            map.SetPixels32(new Color32[256*92]);
            foreach(var x in line){
                var p=Project(x);
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
                    map.SetPixel((int)p.x+i,(int)p.y+j,new Color(.86f,.88f,.91f,.8f));
            }
            map.Apply();
        }
        static void RectFill(float x,float y,float w,float h,Color c){
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Label(string t,float x,float y,int size,Color c,int width=450){
            font.fontSize=size;font.normal.textColor=c;
            GUI.Label(new Rect(x,y,width,size+10),t,font);
        }
        void OnGUI(){
            if(rival||race.seat.Live||Event.current.type!=EventType.Repaint)return;
            if(!map)BuildMap();
            if(font==null)font=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,padding=new RectOffset()};
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            var saved=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float W=Screen.width/scale,H=Screen.height/scale;
            RectFill(36,34,335,65,Ink);RectFill(36,34,4,65,Gold);
            Label("PROJECT   /   HORIZON",55,43,20,Gold);
            Label("SOUTHPOINT     •     SPRINT   /   01 LAP",55,70,14,Color.white);
            RectFill(W-325,34,289,125,Ink);GUI.DrawTexture(new Rect(W-309,50,256,92),map);
            for(int i=1;i<3;i++){
                var q=Project(race.cars[i].transform.position);
                RectFill(W-313+q.x,138-q.y,8,8,i==1?Color.cyan:new Color(1,.15f,.27f));
            }
            var p=Project(transform.position);RectFill(W-314+p.x,137-p.y,10,10,Gold);
            float x=W-326,y=H-164;
            RectFill(x,y,290,130,Ink);
            Label(Mathf.RoundToInt(speed*3.6f).ToString("000"),x+15,y+10,62,Color.white);
            Label("KM/H",x+133,y+51,17,Gold);
            Label(reverse?"R":parked?"N":gear.ToString(),x+219,y+10,60,Gold);
            for(int i=0;i<26;i++)RectFill(x+16+i*10,y+88,8,7,i<rpm*26?(i>22?new Color(1,.29f,.18f):Gold):Color.gray);
            Label("KESTREL   F09",x+16,y+104,13,Color.white);
            Label(cockpit?"COCKPIT":"CHASE",x+195,y+104,13,Gold);
            if((parked&&!race.Finished)||paused){
                RectFill(36,H-118,705,84,Ink);
                Label("W   DRIVE       S   BRAKE       A / D   STEER       B   REVERSE       C   VIEW",53,H-103,17,Color.white,680);
                Label("R   RECOVER       HOME   RESTART       M   MOUSE STEER       ESC   PAUSE",53,H-72,16,Gold,680);
            }
            if(mouseMode)Label("MOUSE STEERING",38,112,17,Gold);
            if(paused){
                RectFill(0,0,W,H,new Color(0,0,0,.65f));RectFill(W/2-195,H/2-64,390,128,Ink);
                Label("SPRINT PAUSED",W/2-155,H/2-41,32,Gold);
                Label("ESC   RESUME                  Q   QUIT",W/2-155,H/2+12,18,Color.white);
            }
            GUI.matrix=saved;
        }
    }
}

using UnityEngine;
namespace Horizon26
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
            if(rival||race.menu.Blocked||race.seat.Live||Event.current.type!=EventType.Repaint)return;
            if(!map)BuildMap();
            if(font==null)font=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,padding=new RectOffset()};
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            var saved=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float W=Screen.width/scale,H=Screen.height/scale;
            RectFill(36,34,335,65,Ink);RectFill(36,34,4,65,Gold);
            Label("PROJECT   /   HORIZON",55,43,20,Gold);
            Label(race.Trial?"SOUTHPOINT     /     TIME TRIAL":$"SOUTHPOINT     /     LAP  {race.Lap}  OF  {race.menu.laps}",55,70,14,Color.white);
            RectFill(W-325,34,289,125,Ink);GUI.DrawTexture(new Rect(W-309,50,256,92),map);
            if(!race.Trial)for(int i=1;i<3;i++){
                var q=Project(race.cars[i].transform.position);
                RectFill(W-313+q.x,138-q.y,8,8,i==1?Color.cyan:new Color(1,.15f,.27f));
            }
            var p=Project(transform.position);RectFill(W-314+p.x,137-p.y,10,10,Gold);
            float x=W-326,y=H-164;
            RectFill(x,y,290,130,Ink);
            Label(Mathf.RoundToInt(speed*3.6f).ToString("000"),x+15,y+10,62,Color.white);
            Label("KM/H",x+133,y+51,17,Gold);
            Label(reverse?"R":parked?"N":DriveLabel,x+196,y+15,46,Gold);
            RectFill(x,y-151,290,144,Ink);
            Label(Revs+" RPM",x+14,y-143,17,rpm>.91f?Color.red:Gold);
            Label(ABS?"ABS":"ABS OFF",x+135,y-143,14,!ABS?Color.gray:AbsLamp>0?Gold:Color.white);
            Label(TC?"TC":"TC OFF",x+215,y-143,14,!TC?Color.gray:TcLamp>0?Gold:Color.white);
            for(int i=0;i<4;i++){
                float px=x+14+(i%2)*137,py=y-109+(i/2)*41;
                Color tint=Heat[i]<55?Color.cyan:Heat[i]>106?new Color(1,.45f,.25f):new Color(.43f,.94f,.71f);
                Label((i==0?"FL":i==1?"FR":i==2?"RL":"RR")+"   "+Mathf.RoundToInt(Heat[i])+" C",px,py,16,tint);
                RectFill(px,py+24,120,5,Color.gray);RectFill(px,py+24,120*(1-Wear[i]),5,tint);
            }
            Label(ShiftLamp>0?"DOWNSHIFT BLOCKED":Limiting?"REV LIMIT":Manual?"Q / E    SHIFT     |    TREAD":"TIRE TEMP    /    TREAD",x+14,y-35,14,Gold);
            for(int i=0;i<26;i++)RectFill(x+16+i*10,y+88,8,7,i<rpm*26?(i>22?new Color(1,.29f,.18f):Gold):Color.gray);
            Label(road?"MERIDIAN   R7":"KESTREL   F09",x+16,y+104,13,Color.white);
            Label(cockpit?"COCKPIT":"CHASE",x+195,y+104,13,Gold);
            if(parked&&!race.Finished&&!race.InLane){
                RectFill(36,H-118,705,84,Ink);
                Label("W   DRIVE       S   BRAKE       A / D   STEER       B   REVERSE       C   VIEW",53,H-103,17,Color.white,680);
                Label("R   RECOVER       HOME   RESTART       M   MOUSE STEER       ESC   PAUSE",53,H-72,16,Gold,680);
            }
            if(mouseMode)Label("MOUSE STEERING",38,110,17,Gold);
            var weather=race.menu.weather;
            RectFill(36,249,335,44,Ink);
            Label(weather.Hour+"  /  "+weather.Status+"     "+Mathf.RoundToInt(weather.Wet*100)+"% WET",53,258,16,weather.Wet>.1f?Color.cyan:Gold);
            if(!race.Trial){
                RectFill(36,300,335,78,Ink);
                Label($"{race.Rubber}    /    {race.Fuel:F1} L",53,308,18,race.Fuel<3?Gold:Color.white);
                Label(race.Merged?"TAKE CONTROL":race.InLane?race.PitStatus:race.Requested?"PIT REQUESTED   /   P CANCEL":race.Reserve?"RESERVE   /   PIT NOW":"P   /   D-PAD UP     REQUEST PIT",53,341,15,Gold);
            }
            GUI.matrix=saved;
        }
    }
}

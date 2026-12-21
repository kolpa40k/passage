using UnityEngine;
using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Globalization;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

public partial class Passage : MonoBehaviour {
 [Serializable] public class Snapshot {
    public float x,z,h,v,wind,t,log,squall,boom,mainFill,jibFill;
    public int physics,reef;
    public float heel,leeway,aws,east,north,cog,sog,risk;
    public float[] loads,wear;
    public bool[] broken;
    public bool capsized;
    public int mode; public float anchor; public bool drop,lamp;
    public Person[] people;
    public Mark[] route;
    public float[] lines;
    public int[] owners;
    public int me,count;
    public bool done;
 }
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Load(){new GameObject("Passage").AddComponent<Passage>();}
 string address="127.0.0.1",code="";
 volatile string status=""; string packet;
 volatile string command=Idle;
 const string Idle="-1 0 0 0 0";
 string mark;
 int rigEvent;
 volatile bool running;
 volatile TcpClient socket;
 Snapshot s;
 int selected=-1;
 bool chart;
 float yaw,pitch=14;
 Transform hull;
 Camera cam;
 Transform[] sails=new Transform[2], ropes=new Transform[2];
 Transform wheel;
 Material mat;
 string[] names={"Штурвал","Грота-фал","Стаксель-фал","Гика-шкот","Правый шкот","Левый шкот","Швартов"};
 static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
 void Connect(){
    string host=address.Trim(),key=code.Trim().ToLowerInvariant();
    if(host.Length==0){status="Введи адрес сервера.";return;}
    if(key.Length!=6||!System.Text.RegularExpressions.Regex.IsMatch(key,"^[a-f0-9]{6}$")){
        status="Код — 6 знаков, цифры и латинские a–f.";return;
    }
    bool joined=false;
    packet=null; mark=null; rigEvent=0; running=true; status="Подключение…";
    new Thread(()=>{
        try{
            using(var tcp=new TcpClient()){
                socket=tcp; tcp.NoDelay=true; tcp.ReceiveTimeout=5000;
                if(!tcp.ConnectAsync(host,7777).Wait(6000))throw new TimeoutException();
                using(var stream=tcp.GetStream()){
                    var read=new StreamReader(stream);
                    var send=new StreamWriter(stream,System.Text.Encoding.ASCII){AutoFlush=true};
                    send.WriteLine("P24 "+key);
                    while(running){
                        string m=Interlocked.Exchange(ref mark,null);
                        int action=Interlocked.Exchange(ref rigEvent,0);
                        send.WriteLine(command+" "+(m??"-1 -1")+" "+action);
                        string line=read.ReadLine();
                        if(line==null){
                            status=joined?"Сервер закрыл соединение.":"Сервер отклонил вход. Нужен сервер 0.5.0.";
                            return;
                        }
                        if(line.StartsWith("ERR ")){
                            status=line=="ERR CODE"?"Неверный код. Сверь с CODE в окне сервера.":
                                line=="ERR FULL"?"Все 8 мест заняты.":"Версии клиента и сервера несовместимы.";
                            return;
                        }
                        joined=true;
                        packet=line;
                    }
                }
            }
        }catch(Exception ex){
            var cause=ex.GetBaseException();
            if(cause is SocketException sock)
                status="TCP 7777 / "+sock.SocketErrorCode.ToString();
            else if(cause is TimeoutException)status="Нет ответа от сервера на порту 7777.";
            else status=(joined?"Обрыв связи / ":"Ошибка входа / ")+cause.GetType().Name;
            UnityEngine.Debug.LogWarning("Passage network: "+ex.ToString());
        }
        finally{running=false;}
    }){IsBackground=true}.Start();
 }
 void OnDestroy(){running=false;socket?.Close();}
 Transform Part(Transform parent,V p,V scale,string color,PrimitiveType type=PrimitiveType.Cube){
    var g=GameObject.CreatePrimitive(type);
    Destroy(g.GetComponent<Collider>());
    var t=g.transform;t.SetParent(parent,false);t.localPosition=p;t.localScale=scale;
    var r=g.GetComponent<Renderer>();r.sharedMaterial=mat;r.material.color=C(color);
    return t;
 }
 void Span(Transform t,V a,V b,float width){
    t.localPosition=(a+b)/2;t.localScale=new V(width,width,(a-b).magnitude);
    t.localRotation=Quaternion.FromToRotation(V.forward,b-a);
 }
 void Island(float x,float z,int side){
    Part(null,new V(x,-2,z),new V(62,8,62),"E4C588",PrimitiveType.Sphere);
    Part(null,new V(x,0,z),new V(51,6,51),"769554",PrimitiveType.Sphere);
    Part(null,new V(x+side*29,.48f,z),new V(20,.32f,3),"945735");
    for(int i=0;i<5;i++)foreach(int j in new[]{-1,1})
        Part(null,new V(x+side*(22+i*4),.35f,z+j*1.4f),new V(.26f,2,.26f),"583D2C");
    Part(null,new V(x,5,z),new V(7,5,6),"D19355");
    Part(null,new V(x+side*3.52f,4.5f,z),new V(.1f,3,1.6f),"49332B");
    foreach(int j in new[]{-1,1})
        Part(null,new V(x,8,z+j*1.8f),new V(8,.45f,4.6f),"AD4334").localRotation=Quaternion.Euler(j*30,0,0);
    for(int i=0;i<12;i++){
        V p=new V(x+13*Mathf.Cos(i*2),3,z+16*Mathf.Sin(i*2));
        Part(null,p,new V(.6f,7,.6f),"72452C");
        Part(null,p+V.up*3,new V(4,4+i%4,4),"286F54",PrimitiveType.Sphere);
    }
 }
 void Start(){
    Application.runInBackground=true;
    command=Idle;
    foreach(var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))c.enabled=false;
    cam=new GameObject("Lookout").AddComponent<Camera>();cam.farClipPlane=1800;cam.nearClipPlane=.045f;cam.fieldOfView=73;
    cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C("A4D9ED");
    RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
    RenderSettings.fogStartDistance=130;RenderSettings.fogEndDistance=1250;RenderSettings.fogColor=cam.backgroundColor;
    RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=C("727F90");
    foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        if(light.type==LightType.Directional)light.enabled=false;
    sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=.82f;
    sun.transform.rotation=Quaternion.Euler(48,-36,0);
    var sample=GameObject.CreatePrimitive(PrimitiveType.Cube);
    mat=sample.GetComponent<Renderer>().sharedMaterial;Destroy(sample);
    Island(-42,0,1);Island(642,900,-1);
    hull=new GameObject("Sloop").transform;
    BuildBoat();
 }

 void LateUpdate(){
    string data=Interlocked.Exchange(ref packet,null);
    if(data!=null && running)s=JsonUtility.FromJson<Snapshot>(data);
    if(!running){s=null;selected=-1;command=Idle;}
    if(s!=null){
        hull.position=V.Lerp(hull.position,new V(s.x,0,s.z),Time.deltaTime*13);
        float swell=1+2*s.squall;
        hull.rotation=Quaternion.Euler(.8f*swell*Mathf.Sin(s.t),s.h,Mathf.Sin(s.t*1.6f)*swell+s.heel);
        Rig();
        OnDeck();
    }else{
        inside=false;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;chart=false;aboard=false;
        cam.transform.rotation=Quaternion.Euler(14,140,0);
        cam.transform.position=hull.position+V.up*2.6f-cam.transform.forward*15;
    }
    Ocean();
 }
 void Box(float x,float y,float w,float h,string color){
    GUI.color=C(color);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
 }
 void Label(float x,float y,string text,int size=17,string color="FFF5DE"){
    var style=new GUIStyle(GUI.skin.label){fontSize=size};
    style.normal.textColor=C(color);GUI.Label(new Rect(x,y,720,44),text,style);
 }
 void OnGUI(){
    GUI.matrix=Matrix4x4.Scale(new V(Screen.width/1280f,Screen.height/720f,1));
    if(s==null){
        Box(60,160,400,394,"102B3E");
        Label(90,185,"ДВА БЕРЕГА",35);Label(363,200,"0.5.0",17);Label(92,242,"Адрес капитана",16);
        address=GUI.TextField(new Rect(92,275,330,32),address,96);
        Label(92,323,"Код экипажа",16);
        code=GUI.TextField(new Rect(92,356,330,32),code,12);
        if(GUI.Button(new Rect(92,410,330,48),"НА БОРТ")&&!running)Connect();
        Label(82,484,status,14);return;
    }
    if(hideHelm&&!chart&&!paused&&!s.capsized&&!s.done&&s.physics==5)return;
    DeckUI();if(!chart)Compass();Watch();
    SailingPanel();
    Box(934,24,322,116,"102B3EEE");
    Label(952,35,$"Курс  {s.h:000}°     {s.v*1.944f:0.0} уз",24);
    Label(952,81,$"Ветер с {(s.wind>0?"правого":"левого")} борта  {Mathf.Abs(s.wind):0}°",16);
    if(chart)DrawPaper();
    if(s.done){Box(370,279,540,110,"103645");Label(405,312,"Маячный  /  Команда пришвартовалась",23);}
 }
}

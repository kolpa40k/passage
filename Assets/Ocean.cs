using UnityEngine;
using V=UnityEngine.Vector3;
public partial class Passage {
 const string SeaPath="PassageSea/";
 Transform waterRoot,beacon;
 Mesh oceanGrid;
 Material waterMat,skyMat,foamMat;
 Texture2D seaNoise;
 bool lightSea,muted;
 float seaTime,daylight,storm,clockHours;
 static readonly float[] waveX={.42f,-.62f,.97f,1.55f}, waveZ={-.38f,.28f,.83f,-1.16f},
    waveRate={1.62f,2.06f,-2.7f,3.3f},waveAmp={.129f,.06f,.032f,.017f};
 float Height(V p){
    float h=0;
    for(int j=0;j<4;j++)h+=waveAmp[j]*Mathf.Sin(p.x*waveX[j]+p.z*waveZ[j]+seaTime*waveRate[j]);
    return .055f+h*(1+1.25f*storm);
 }
 Material SeaMaterial(string name){
    Shader sh=Resources.Load<Shader>(SeaPath+name);
    if(sh==null||!sh.isSupported){Debug.LogWarning("Passage: unavailable shader "+name);return null;}
    return new Material(sh);
 }
 float Radius(int i){
    float u=Mathf.Abs((float)i);
    return Mathf.Sign(i)*(u<=48?u*.48f:23.04f*Mathf.Pow(1.153f,u-48));
 }
 void CreateSea(){
    seaNoise=new Texture2D(256,256,TextureFormat.RGBA32,true,true);
    var pixels=new Color32[256*256];
    var rand=new System.Random(174);
    for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32((byte)rand.Next(256),(byte)rand.Next(256),(byte)rand.Next(256),255);
    seaNoise.wrapMode=TextureWrapMode.Repeat;
    seaNoise.filterMode=FilterMode.Trilinear;
    seaNoise.SetPixels32(pixels);seaNoise.Apply(true,true);
    Shader.SetGlobalTexture("_PSNoise",seaNoise);
    waterMat=SeaMaterial("PassageWater");skyMat=SeaMaterial("PassageSky");foamMat=SeaMaterial("PassageFoam");
    waterRoot=Root(null,V.zero,"Open sea");
    const int size=160;
    var verts=new V[(size+1)*(size+1)];
    var indices=new int[size*size*6];int n=0;
    for(int j=0;j<=size;j++)for(int i=0;i<=size;i++){
        int a=j*(size+1)+i,b=a+size+1;
        verts[a]=new V(Radius(i-size/2),.055f,Radius(j-size/2));
        if(i==size||j==size)continue;
        indices[n++]=a;indices[n++]=b;indices[n++]=a+1;
        indices[n++]=a+1;indices[n++]=b;indices[n++]=b+1;
    }
    oceanGrid=new Mesh();oceanGrid.vertices=verts;oceanGrid.triangles=indices;oceanGrid.RecalculateNormals();
    oceanGrid.bounds=new Bounds(V.zero,new V(4500,6,4500));
    waterRoot.gameObject.AddComponent<MeshFilter>().sharedMesh=oceanGrid;
    var mr=waterRoot.gameObject.AddComponent<MeshRenderer>();
    mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    if(!waterMat){waterMat=new Material(mat);waterMat.color=C("165E74");}
    mr.sharedMaterial=waterMat;
    if(skyMat){RenderSettings.skybox=skyMat;cam.clearFlags=CameraClearFlags.Skybox;}
    Rod(null,new V(605,1,901),new V(605,5,901),.17f,"CD4933");
    beacon=Part(null,new V(605,5,901),V.one*.57f,"FFDC68",PrimitiveType.Sphere);
    var lamp=beacon.gameObject.AddComponent<Light>();lamp.color=C("FFBA58");lamp.range=16;lamp.intensity=5;
    if(foamMat)SetupWake();
    SetupAmbience();
 }
 void Ocean(){
    if(!waterRoot)CreateSea();
    if(Input.GetKeyDown(KeyCode.F8))lightSea=!lightSea;
    if(Input.GetKeyDown(KeyCode.F9))muted=!muted;
    float dt=Time.deltaTime;
    if(s==null)seaTime=Time.time;
    else if(Mathf.Abs(s.t-seaTime)>.45f||s.done)seaTime=s.t;
    else seaTime=Mathf.Lerp(seaTime+dt,s.t,dt*4);
    float t=s==null?0:s.t;
    storm=s==null?0:s.squall;
    clockHours=Mathf.Repeat(14+t/15,24);
    float a=(clockHours-6)*Mathf.PI/12;
    V toSun=new V(Mathf.Cos(a),Mathf.Sin(a)*.86f,Mathf.Sin(a)*.51f).normalized;
    daylight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.15f,.29f,toSun.y));
    float sunset=Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(toSun.y)*3.7f),2f);
    Color horizon=Color.Lerp(C("1E304D"),C("B7DEE4"),daylight);
    horizon=Color.Lerp(Color.Lerp(horizon,C("FFA271"),sunset),Color.Lerp(C("1B263C"),C("84959F"),daylight),storm*.92f);
    Color top=Color.Lerp(C("071125"),C("236699"),daylight);
    top=Color.Lerp(top,Color.Lerp(C("111827"),C("445D72"),daylight),storm);
    Color glow=Color.Lerp(Color.Lerp(C("8CADD5"),C("FFF2D6"),daylight),C("FFB06D"),sunset);
    sun.transform.rotation=Quaternion.LookRotation(toSun.y>=0?-toSun:toSun);
    sun.color=glow;
    sun.intensity=Mathf.Lerp(.17f,.91f,daylight)*(1-.47f*storm);
    RenderSettings.ambientLight=Color.Lerp(C("425378"),C("87929C"),daylight);
    RenderSettings.fogColor=cam.backgroundColor=horizon;
    RenderSettings.fogEndDistance=Mathf.Lerp(1250,245,storm);
    RenderSettings.fogStartDistance=RenderSettings.fogEndDistance*.13f;
    cam.clearFlags=skyMat&&!lightSea?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;
    Shader.SetGlobalVector("_PSSun",new Vector4(toSun.x,toSun.y,toSun.z,0));
    Shader.SetGlobalVector("_PSWeather",new Vector4(seaTime,storm,daylight,RenderSettings.fogEndDistance));
    Shader.SetGlobalColor("_PSHorizon",horizon);Shader.SetGlobalColor("_PSTop",top);
    Shader.SetGlobalColor("_PSLight",glow);
    waterRoot.position=new V(Mathf.Round(hull.position.x*2)/2,0,Mathf.Round(hull.position.z*2)/2);
    beacon.gameObject.SetActive(seaTime%3<2);
    if(foamMat)UpdateWake();
    UpdateAmbience();
 }
 void Watch(){
    if(chart||paused)return;
    int mins=(int)(clockHours*60);
    Box(401,82,478,29,"102B3ECC");
    Label(418,84,$"{mins/60:00}:{mins%60:00}     F8  {(lightSea?"Полный вид":"Упростить вид")}     F9  {(muted?"Включить звук":"Выключить звук")}",14);
 }
 void Compass(){
    float bearing=Mathf.Repeat(s.h+yaw,360);
    Box(401,17,478,63,"102B3EEA");
    for(int i=-8;i<=8;i++){
        int a=Mathf.RoundToInt(bearing/5)*5+i*5;
        float x=640+(a-bearing)*6;
        if(x<418||x>862)continue;
        int d=(a+360)%360;
        Box(x,25,2,d%15==0?15:7,"EAC48B");
        if(d%15==0)Label(x-13,43,d%90==0?new[]{"С","В","Ю","З"}[d/90]:d.ToString("000"),15,d==0?"FF9168":"FFF5DE");
    }
    Box(639,16,3,27,"FF8253");
 }
}

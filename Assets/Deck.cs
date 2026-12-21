using UnityEngine;
using System.Threading;
using V=UnityEngine.Vector3;

public partial class Passage {
 [System.Serializable] public class Person { public bool cabin; public int id,yaw,dx,dz; public float x,z; }
 [System.Serializable] public class Mark { public int x,y; }
 Transform[] crew=new Transform[9],arms=new Transform[9],legs=new Transform[18];
 Transform hand;
 bool aboard,external,paused;
 int focus=-1;
 V pos;
 void MakeCrew(){
    for(int i=1;i<=8;i++){
        Transform t=crew[i]=Root(hull,V.zero,"Sailor "+i);
        Part(t,new V(0,1.05f,0),new V(.44f,.38f,.32f),"203750",PrimitiveType.Capsule);
        Part(t,new V(0,1.19f,0),new V(.49f,.48f,.36f),dye[i-1]);
        Part(t,new V(0,1.15f,0),new V(.50f,.06f,.37f),"213341");
        Part(t,new V(0,1.59f,0),new V(.31f,.36f,.32f),"CA9168",PrimitiveType.Sphere);
        Part(t,new V(0,1.72f,.035f),new V(.35f,.15f,.44f),"142C42",PrimitiveType.Sphere);
        for(int j=0;j<2;j++)legs[2*i+j]=Part(t,V.zero,V.one,"23354A");
        Rod(t,new V(-.26f,1.37f,0),new V(-.28f,.81f,.09f),.13f,"29475E");
        arms[i]=Part(t,V.zero,V.one,"29475E");
        t.gameObject.SetActive(false);
    }
    hand=Part(hull,V.zero,V.one,"C18B63",PrimitiveType.Sphere);
    hand.gameObject.SetActive(false);
 }
 bool releaseLatch;
 void ReleaseSheet(int index){
    releaseLatch=true;
    Interlocked.Exchange(ref rigEvent,index+1);
 }
 void OnDeck(){
    Person me=null;
    for(int i=1;i<=8;i++)crew[i].gameObject.SetActive(false);
    foreach(var p in s.people){
        if(p.id==s.me)me=p;
        var t=crew[p.id];
        t.gameObject.SetActive(p.id!=s.me||external);
        V target=new V(p.x,p.cabin?CabinY:.91f,p.z);
        if(Mathf.Abs(target.y-t.localPosition.y)>2)t.localPosition=target;
        t.localPosition=V.Lerp(t.localPosition,target,aboard?Time.deltaTime*17:1);
        t.localRotation=Quaternion.Euler(0,p.yaw,0);
        float stride=p.dx==0&&p.dz==0?0:.26f*Mathf.Sin(Time.time*11);
        for(int j=0;j<2;j++)Span(legs[2*p.id+j],new V(.23f*j-.115f,.83f,0),new V(.23f*j-.115f,.07f,j==0?stride:-stride),.16f);
        int k=System.Array.IndexOf(s.owners,p.id);
        V grip=k<0?new V(.25f,.8f,.09f):t.InverseTransformPoint(hull.TransformPoint(Grip(k)));
        Span(arms[p.id],new V(.26f,1.36f,0),grip,.125f);
    }
    if(me==null)return;
    if(Input.GetKeyDown(KeyCode.Tab))hideHelm=!hideHelm;
    if(s.capsized){
        selected=-1;chart=false;paused=false;external=true;hideHelm=false;
        command=Idle;hand.gameObject.SetActive(false);
        Cursor.visible=true;Cursor.lockState=CursorLockMode.None;
        cam.transform.rotation=Quaternion.Euler(21,s.h+55,0);
        cam.transform.position=hull.position+V.up*1.4f-cam.transform.forward*17;
        if(Input.GetKeyDown(KeyCode.T))Interlocked.Exchange(ref rigEvent,12);
        return;
    }
    if(inside)external=false;
    if(!aboard){yaw=0;pitch=18;external=paused=false;aboard=true;pos=new V(me.x,.9f,me.z);}
    if(inside!=me.cabin){
        inside=me.cabin;external=false;selected=-1;chart=false;pitch=10;yaw=inside?0:180;
        pos=new V(me.x,inside?CabinY:.9f,me.z);
    }
    pos=V.Lerp(pos,new V(me.x,inside?CabinY:.9f,me.z),Time.deltaTime*19);
    if(Input.GetKeyDown(KeyCode.Escape)){if(chart)chart=false;else paused=!paused;}
    if(!paused&&Input.GetKeyDown(KeyCode.M)){chart=!chart;selected=-1;}
    bool free=chart||paused||!Application.isFocused;
    bool pointer=free||Input.GetKey(KeyCode.LeftAlt);
    Cursor.visible=pointer;Cursor.lockState=pointer?CursorLockMode.None:CursorLockMode.Locked;
    V move=V.zero;
    focus=-1;
    if(!free){
        if(!inside&&Input.GetKeyDown(KeyCode.V))external=!external;
        if(Input.GetKeyDown(KeyCode.C)&&(inside?pos.z<=-1.15f:Near(7))){
            selected=-1;Interlocked.Exchange(ref rigEvent,7);
        }
        if(inside&&Input.GetKeyDown(KeyCode.L))Interlocked.Exchange(ref rigEvent,8);
        if(!inside&&pos.z>=3.35f&&Input.GetKeyDown(KeyCode.H))Interlocked.Exchange(ref rigEvent,9);
        if(!pointer){
        yaw=Mathf.Repeat(yaw+Input.GetAxis("Mouse X")*2.6f,360);
        pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*2.6f,-80,85);
        }
        move=Quaternion.Euler(0,yaw,0)*new V(Key(KeyCode.D)-Key(KeyCode.A),0,Key(KeyCode.W)-Key(KeyCode.S));
        float best=-1;
        for(int i=0;i<7;i++){
            if(!Near(i))continue;
            V v=spots[i]-pos-V.up*1.6f;
            float aim=V.Dot(v.normalized,Quaternion.Euler(pitch,yaw,0)*V.forward)-.08f*v.magnitude;
            if(aim>best){best=aim;focus=i;}
            if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))selected=i;
        }
        if(Input.GetKeyDown(KeyCode.F))selected=selected<0?focus:-1;
        if(Input.GetKeyDown(KeyCode.Space))selected=-1;
    }
    if(free||selected>=0&&(!Near(selected)||s.owners[selected]!=0&&s.owners[selected]!=s.me))selected=-1;
    int u=free?0:Key(KeyCode.E)-Key(KeyCode.Q);
    if(u==0)releaseLatch=false;
    if(releaseLatch&&selected>=3&&selected<=5)u=0;
    command=$"{selected} {u} {Mathf.RoundToInt(move.x*100)} {Mathf.RoundToInt(move.z*100)} {Mathf.RoundToInt(yaw)}";
    int held=System.Array.IndexOf(s.owners,s.me);
    if(!free&&held==1&&selected==1&&Input.GetKeyDown(KeyCode.B))
        Interlocked.Exchange(ref rigEvent,10);
    if(!free&&held==selected&&held>=3&&held<=5){
        if(Input.GetKeyDown(KeyCode.K))Interlocked.Exchange(ref rigEvent,11);
        if(Input.GetKeyDown(KeyCode.R))ReleaseSheet(held);
        else if(held==3){
            if(Input.GetKeyDown(KeyCode.LeftArrow))Interlocked.Exchange(ref rigEvent,1);
            if(Input.GetKeyDown(KeyCode.DownArrow))Interlocked.Exchange(ref rigEvent,2);
            if(Input.GetKeyDown(KeyCode.RightArrow))Interlocked.Exchange(ref rigEvent,3);
        }
    }
    hand.gameObject.SetActive(held>=0&&!external);
    if(held>=0){hand.localPosition=Grip(held);hand.localScale=new V(.115f,.13f,.17f);}
    cam.transform.rotation=hull.rotation*Quaternion.Euler(external?Mathf.Clamp(pitch,10,68):pitch,yaw,0);
    cam.transform.position=external?hull.position+V.up*2.8f-cam.transform.forward*14:hull.TransformPoint(pos+V.up*1.61f);
 }
 V Grip(int k){return k==0?spots[0]+wheel.localRotation*V.right*.48f:spots[k]+drums[k].localRotation*new V(.2f,.21f,0);}
 int Key(KeyCode k){return Input.GetKey(k)?1:0;}
 bool Near(int k){if(inside)return k==7&&pos.z>=.6f;V d=pos-spots[k];return d.x*d.x+d.z*d.z<1.27f*1.27f;}
 void DeckUI(){
    Box(24,24,258,78,"102B3EEA");
    Label(40,34,$"Экипаж   {s.count} / 8     Вы №{s.me}",17);
    Label(40,64,$"Лаг   {s.log:0} м    ·    {s.t/60:0.0} мин",15);
    if(chart||s.capsized)return;
    if(paused){Label(480,320,"Esc   ·   вернуться на палубу",22);return;}
    if(s.squall>.35f&&Mathf.Abs(s.heel)<30)Label(548,118,"ШКВАЛ   /   ветер усилился",17,"FFD68B");
    Box(638,358,4,4,"FFFFFF");
    if(inside){
        Box(300,578,680,60,"102B3EF0");
        Label(319,594,pos.z<=-1.15f?"C   На палубу     ·     L   Освещение     ·     M   Карта":"L   Свет     ·     M   Карта     ·     Выход у трапа в корме",18);
        Label(42,116,"КАЮТА",18);
        return;
    }
    if(Near(7)||pos.z>=3.35f||s.anchor>0||s.drop){
        Box(24,110,337,Near(7)&&s.anchor>0?84:48,"102B3EEA");
        if(Near(7))Label(40,119,"C    Спуститься в каюту",17);
        if(pos.z>=3.35f||s.anchor>0||s.drop){
            string anchorHint=pos.z<3.35f?"Управление на носу":s.v>=1?"Снизь ход до 1,9 уз":s.drop?"H  Поднять":"H  Отдать";
            Label(40,Near(7)?155:119,$"Якорь {s.anchor*100:0}%  ·  {anchorHint}",16);
        }
    }
    for(int i=0;i<8;i++){
        if(external&&i!=selected&&!Input.GetKey(KeyCode.LeftAlt))continue;
        V p=cam.WorldToViewportPoint(hull.TransformPoint(spots[i]+V.up*.32f));
        if(p.z<0||p.x<0||p.x>1||p.y<0||p.y>1)continue;
        float x=p.x*1280-14,y=(1-p.y)*720-14;
        Box(x,y,29,28,Near(i)?"103B48":"102B3E88");
        Label(x+7,y,i==7?"M":(i+1).ToString(),16,dye[i]);
    }
    int k=selected<0?focus:selected;
    if(k==1){
        Box(391,530,498,38,"102B3EF5");
        Label(408,537,"B   Рифление грота      100%   /   69%   /   43%",16);
    }
    bool sheet=k>=3&&k<=5;
    if(sheet){
        int percent=Mathf.RoundToInt(100*Mathf.Clamp01(s.lines[k]));
        Box(457,441,366,36,"102B3EF5");
        Label(469,447,$"Натяжение: {percent}%",15);
        Box(628,455,182,8,"405765");
        if(percent>0)Box(628,455,182f*percent/100f,8,dye[k]);
        for(int tick=1;tick<4;tick++)Box(628+45.5f*tick,455,1,8,"102B3E");
    }
    if(selected>=3&&selected<=5&&s.owners[selected]==s.me){
        Box(300,481,680,96,"102B3EF0");
        Label(319,488,"Левый Alt для мыши   ·   E выбрать шкот после сброса",15);
        if(GUI.Button(new Rect(317,525,190,40),"R    Отвязать узел"))
            ReleaseSheet(selected);
        if(selected==3){
            string[] modes={"←  Влево","↓  По ветру","→  Вправо"};
            for(int j=0;j<3;j++){
                GUI.backgroundColor=s.mode==j-1?C("5BC8AE"):Color.white;
                if(GUI.Button(new Rect(519+149*j,525,145,40),modes[j]))Interlocked.Exchange(ref rigEvent,j+1);
            }
            GUI.backgroundColor=Color.white;
        }else Label(530,531,"Сброс только выбранного шкота",16);
    }
    Box(934,145,322,48,"102B3EEA");
    string direction=Mathf.Abs(s.boom)<1?"центр":s.boom<0?"влево":"вправо";
    Label(950,155,$"Гик   {Mathf.Abs(s.boom):0}° {direction}  ·  {(s.mode==0?"авто":"вручную")}",16);
    Box(300,578,680,60,"102B3EF0");
    if(k<0)Label(324,594,"Подойди к лебёдке или штурвалу. Номер обозначает снасть.",18);
    else{
        int o=s.owners[k];
        string hint=o==s.me?"Q / E   крутить     Пробел   отпустить":o==0?"F   взять":"Занято   №"+o;
        string value=sheet?"":$"{s.lines[k]*100:0}%";
        Label(322,594,$"{k+1}   {names[k]}   {value}     {hint}",18);
    }
    Box(24,652,1232,46,"102B3EEE");
    Label(42,661,"WASD   ходьба     F   взять     M   карта     V   обзор     Esc   курсор",16);
    Label(735,661,s.lines[6]<.99f?"7   Швартов   ·   держи E до 100%":"У пирса Б   ·   сбрось ход и закрепи швартов",16,"FFC678");
 }
 void DrawPaper(){
    Box(380,24,520,592,"EDD9AC");
    for(int i=0;i<=10;i++)Box(414+i*44,80,1,484,"CEB787");
    for(int i=0;i<=11;i++)Box(414,80+i*44,441,1,"CEB787");
    Label(412,36,"ПРОЛИВ    /    ЛИСТ 01                       ↑ С",20,"443727");
    Box(484,506,28,28,"64805E");Box(510,518,14,4,"74402B");
    Box(800,110,28,28,"64805E");Box(788,122,14,4,"74402B");
    Label(535,501,"А   Сосновый",18,"443727");Label(626,103,"Б   Маячный",18,"443727");
    Label(410,570,"Клетка 100 м   ·   восток вправо   ·   север вверх",16,"443727");
    Vector2 last=new Vector2(524,520);
    foreach(var pt in s.route){
        Vector2 next=new Vector2(pt.x,pt.y),delta=next-last;
        var old=GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,last);
        Box(last.x,last.y,delta.magnitude,2,"963F35");GUI.matrix=old;
        Box(next.x-4,next.y-4,8,8,"963F35");last=next;
    }
    Box(380,620,520,50,"102B3E");
    Label(395,630,Near(7)?"ЛКМ   точка     ПКМ   отменить     M   закрыть":"Для пометок подойди к столу M.   M   закрыть",16);
    var e=Event.current;
    if(Near(7)&&e.type==EventType.MouseDown&&new Rect(414,80,440,484).Contains(e.mousePosition)){
        Interlocked.Exchange(ref mark,e.button==1?"-2 0":$"{(int)e.mousePosition.x} {(int)e.mousePosition.y}");
        e.Use();
    }
 }
}

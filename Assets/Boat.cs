using UnityEngine;
using V=UnityEngine.Vector3;
using System.Collections.Generic;

public partial class Passage {
 readonly V[] spots={
    new V(0,1.88f,-3),new V(-.65f,1.35f,1.1f),new V(.65f,1.35f,1.1f),
    new V(0,1.35f,-1.65f),new V(1.45f,1.35f,-.75f),new V(-1.45f,1.35f,-.75f),
    new V(-1.45f,1.35f,-2.5f),new V(0,1.54f,-.35f)};
 string[] dye={"E6AA59","E46045","45AEC9","F6BC43","4EBE96","DD6661","EEE5CF","F3DFAF"};
 Transform[] drums=new Transform[7],leads=new Transform[6];
 Mesh[] cloth=new Mesh[2];
 const int N=16;
 V[][] fabric={new V[2*(N+1)*(N+1)],new V[2*(N+1)*(N+1)]};
 Light sun;
 Transform Root(Transform parent,V p,string name){
    var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=p;return t;
 }
 Transform Rod(Transform parent,V a,V b,float width,string color){
    var t=Part(parent,V.zero,V.one,color);Span(t,a,b,width);return t;
 }
 void BuildBoat(){
    BuildHull();
    BuildCabin();
    Part(hull,new V(0,1.19f,-.35f),new V(1.25f,.59f,1.27f),"FFF5DC");
    Part(hull,spots[7],new V(1.13f,.04f,.99f),"E9D19C");
    for(int i=-4;i<=4;i++)Part(hull,spots[7]+new V(i*.12f,.025f,0),new V(.004f,.005f,.97f),"987850");
    Part(hull,new V(0,6,1),new V(.13f,10.4f,.13f),"B4C2C4");
    Rod(hull,new V(0,11,1),new V(0,.96f,4.8f),.026f,"CFD8D5");
    foreach(int j in new[]{-1,1})Rod(hull,new V(0,11,1),new V(j*1.65f,1,.32f),.025f,"D2D8CC");
    wheel=Root(hull,spots[0],"Helm");
    Rod(hull,spots[0],new V(0,.9f,-3),.14f,"F3EBD4");
    Part(wheel,V.zero,new V(.19f,.19f,.16f),"DCA766",PrimitiveType.Sphere);
    for(int i=0;i<32;i++){
        V a=Quaternion.Euler(0,0,i*11.25f)*V.up*.49f;
        Rod(wheel,a,Quaternion.Euler(0,0,11.25f)*a,.044f,"793F23");
        if(i%4==0)Rod(wheel,V.zero,a,.025f,i==0?"FF4926":"CDCDBE");
    }
    for(int i=1;i<=6;i++){
        Part(hull,spots[i]-V.up*.25f,new V(.27f,.23f,.27f),"233C49",PrimitiveType.Cylinder);
        drums[i]=Root(hull,spots[i],"Winch");
        Part(drums[i],V.zero,new V(.24f,.084f,.24f),dye[i],PrimitiveType.Cylinder);
        foreach(float y in new[]{-.09f,.09f})
            Part(drums[i],V.up*y,new V(.295f,.012f,.295f),"AABFC9",PrimitiveType.Cylinder);
        for(int j=0;j<4;j++)Part(drums[i],V.up*(j*.04f-.06f),new V(.256f,.016f,.256f),dye[i],PrimitiveType.Cylinder);
        Rod(drums[i],V.up*.1f,new V(.2f,.1f,0),.04f,"173749");
        Rod(drums[i],new V(.2f,.1f,0),new V(.2f,.23f,0),.045f,"71472B");
        leads[i-1]=Part(hull,V.zero,V.one,dye[i]);
    }
    for(int k=0;k<2;k++){
        sails[k]=Root(hull,V.zero,"Cloth");
        var mesh=cloth[k]=new Mesh();mesh.MarkDynamic();mesh.vertices=fabric[k];
        var idx=new List<int>();
        for(int y=0;y<N;y++)for(int x=0;x<N;x++){
            int a=y*(N+1)+x,b=a+N+1;
            idx.AddRange(new[]{a,b,a+1,a+1,b,b+1});
        }
        int n=idx.Count;
        for(int j=n-1;j>=0;j--)idx.Add(idx[j]+fabric[k].Length/2);
        mesh.triangles=idx.ToArray();
        sails[k].gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=sails[k].gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
        r.material.color=C(k==0?"FFF3D6":"ED7850");
        ropes[k]=Part(hull,V.zero,V.one,k==0?"B8C4C5":"FFF3DB");
    }
    cam.transform.rotation=Quaternion.identity;
    MakeCrew();
    Fill(0,new V(0,3.1f,1),new V(0,11,1),new V(0,3.1f,-3),-.42f);
    Fill(1,new V(0,1,4.8f),new V(0,10.4f,1.23f),new V(-1,2,1.5f),-.29f);
 }
 void Fill(int k,V tack,V head,V clew,float belly){
    var points=fabric[k];
    V normal=V.Cross(head-tack,clew-tack).normalized;
    normal=-normal;
    float phase=Time.time*6.5f+k*2.1f;
    float lift=s==null?1f:s.lines[k+1];
    float load=s==null?1f:(k==0?s.mainFill:s.jibFill);
    float gust=s==null?1f:1f+.6f*s.squall;
    float flutter=lift*gust*Mathf.Lerp(.235f,.028f,load);
    float pulse=1+.055f*Mathf.Sin(phase*.56f);

    for(int j=0;j<=N;j++)for(int i=0;i<=N;i++){
        float u=(float)i/N,v=(float)j/N;
        V p=V.Lerp(V.Lerp(tack,clew,u),head,v);
        // Keep all three corners, the luff and the boom fixed.
        float envelope=u*u*4*v*(1-v);
        float wave=Mathf.Sin(phase-8*u+11*v)+.36f*Mathf.Sin(1.8f*phase-13*u-19*v);
        float camber=belly*pulse*4*u*(1-u)*(1-v)*(k==0?Mathf.Min(1,v*7):1);
        p+=normal*(camber+flutter*wave*envelope);

        int id=j*(N+1)+i;
        points[id]=points[id+points.Length/2]=p;
    }
    cloth[k].vertices=points;cloth[k].RecalculateNormals();cloth[k].RecalculateBounds();
 }
 readonly Transform[,] slack=new Transform[3,7];
 void Sheet(int index,V end,float width){
    int row=index-2;
    V start=spots[index+1],previous=start;
    bool snapped=s.broken!=null&&s.broken.Length==3&&s.broken[row];
    if(snapped)end=start+new V(.14f,-.39f,.24f);
    float loose=snapped ? .12f : 1-s.lines[index+1];
    for(int j=0;j<8;j++){
        float u=(j+1)/8f;
        float bend=4*u*(1-u)*loose*loose;
        V point=V.Lerp(start,end,u);
        point.y-=bend*(row==0 ? .82f : .35f);
        point.x+=bend*.065f*Mathf.Sin(Time.time*3+u*4+row);
        Transform segment=leads[index];
        if(j>0){
            if(!slack[row,j-1])slack[row,j-1]=Part(hull,V.zero,V.one,dye[index+1]);
            segment=slack[row,j-1];
        }
        Span(segment,previous,point,width);
        previous=point;
    }
 }
 void Rig(){
    var L=s.lines;
    wheel.localRotation=Quaternion.Euler(0,0,-L[0]*85);
    for(int i=1;i<=6;i++)drums[i].localRotation=Quaternion.Euler(0,L[i]*1080,0);
    float side=Mathf.Sign(s.wind);
    V mast=new V(0,3.1f,1),bow=new V(0,1,4.8f);
    float swing=-s.boom;
    V boom=mast+Quaternion.Euler(0,swing,0)*V.back*4;
    V jib=V.Lerp(bow,new V(-side*(1.86f-L[side>0?5:4]),2,1.5f),L[2]);
    float area=s.reef==1 ? .69f : s.reef==2 ? .43f : 1f;
    V top=mast+V.up*(.05f+7.85f*L[1]*area),front=V.Lerp(bow,new V(0,10.4f,1.23f),L[2]);
    float pressure=-side*Mathf.Clamp01((Mathf.Abs(s.wind)-30)/30)*(.5f+.12f*s.squall);
    Fill(0,mast,top,boom,pressure*L[1]*s.mainFill);Fill(1,bow,front,jib,pressure*L[2]*s.jibFill);
    Span(ropes[0],mast,boom,.1f);Span(ropes[1],new V(0,11,1),front,.025f);
    Span(leads[0],spots[1],new V(0,11,1),.023f);
    Span(leads[1],spots[2],new V(0,10.5f,1),.023f);
    Sheet(2,boom,.037f);
    for(int j=3;j<=4;j++)Sheet(j,jib,.028f);
    leads[5].gameObject.SetActive(L[6]<.99f);
    Span(leads[5],spots[6],hull.InverseTransformPoint(s.z>450?new V(603,1,900):new V(-3,1,0)),.053f);
    CabinAndAnchor();
 }
}

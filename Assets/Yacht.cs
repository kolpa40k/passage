using UnityEngine;
using V=UnityEngine.Vector3;
using System.Collections.Generic;

public partial class Passage {
    // The enclosed cabin is offset below the water mesh to keep waves out of the interior.
    const float CabinY=-7;
    bool inside;
    Transform anchorBody,chain;
    Light salon;
    float Beam(float z){
        if(z>1.6f)return Mathf.Max(.045f,1.86f-.325f*(z-1.6f)-.033f*(z-1.6f)*(z-1.6f));
        return 1.86f-.009f*z*z-.24f*Mathf.Max(0,-z-3.45f);
    }
    void BuildHull(){
        var shell=Root(hull,V.zero,"Hull · 10.6 m");
        float[] heights={-.95f,-.58f,-.16f,.11f,.16f,.67f,.72f,.865f,.93f};
        float[] beam={.05f,.57f,.86f,.93f,.94f,.992f,.997f,1,1};
        string[] finish={"702E2B","893B32","102D43","C59451","143853","E2C795","E9E6D7","916243"};
        const int count=48;
        for(int layer=0;layer<finish.Length;layer++){
            var vs=new List<V>();var ts=new List<int>();
            for(int i=0;i<=count;i++){
                float z=Mathf.Lerp(-5.12f,5.46f,i/(float)count);
                float rocker=Mathf.Pow(Mathf.Abs(z)/5.46f,4);
                for(int j=layer;j<=layer+1;j++){
                    float y=heights[j];
                    float w=beam[j]*Beam(z);
                    float lift=rocker*Mathf.Max(0,.58f-y)*.48f;
                    vs.Add(new V(-w,y+lift,z));
                    vs.Add(new V(w,y+lift,z));
                }
                if(i==0)continue;
                int a=(i-1)*4;
                ts.AddRange(new[]{a,a+4,a+2,a+2,a+4,a+6,a+1,a+3,a+5,a+3,a+7,a+5});
            }
            int e=count*4;
            ts.AddRange(new[]{0,2,1,1,2,3,e,e+1,e+2,e+1,e+3,e+2});
            var obj=Root(shell,V.zero,"Strake").gameObject;
            Mesh mesh=new Mesh();mesh.SetVertices(vs);mesh.SetTriangles(ts,0);mesh.RecalculateNormals();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.material.color=C(finish[layer]);
        }
        // Teak planks run fore and aft. Trim each pair at the bow.
        string[] wood={"AE7951","BF8C62","B88155","BB8359","A87048"};
        for(int i=-15;i<=15;i++){
            float x=i*.119f;
            float back=-5.12f,front=5.46f;
            while(Beam(front)<Mathf.Abs(x)+.055f)front-=.03f;
            while(Beam(back)<Mathf.Abs(x)+.055f)back+=.03f;
            Part(shell,new V(x,.855f,(back+front)*.5f),new V(.115f,.09f,front-back),wood[(i+15)%5]);
        }
        for(int i=0;i<54;i++){
            float z=-5.02f+.194f*i;
            Part(shell,new V(0,.789f,z),new V(Beam(z)*2,.058f,.197f),"473531");
        }
        foreach(int side in new[]{-1,1}){
            V last=V.zero;
            for(int j=0;j<=10;j++){
                float z=-5.04f+1.032f*j;
                V foot=new V(side*Beam(z),.93f,z);
                Rod(shell,foot,foot+V.up*.62f,.035f,"B8CAD0");
                if(j>0){
                    Rod(shell,last,foot,.063f,"7E4A2F");
                    Rod(shell,last+V.up*.32f,foot+V.up*.32f,.017f,"C4CFCE");
                    Rod(shell,last+V.up*.62f,foot+V.up*.62f,.029f,"CAD7D9");
                }
                last=foot;
            }
            for(int j=-2;j<=1;j++){
                float z=j*.88f;
                V p=new V(side*Beam(z)*.974f,.48f,z);
                Part(shell,p,new V(.077f,.245f,.52f),"B9C9C9",PrimitiveType.Sphere);
                Part(shell,p+side*V.right*.023f,new V(.068f,.192f,.45f),"091D29",PrimitiveType.Sphere);
            }
            V nav=new V(side*Beam(4.24f),1.53f,4.24f);
            Part(shell,nav,new V(.115f,.125f,.177f),side==1?"1DC989":"FF4833");
            if(side==1)for(int i=0;i<3;i++){
                float z=-5.2f-.2f*i;
                Part(shell,new V(0,.81f-.21f*i,z),new V(1.45f,.08f,.23f),"A57754");
            }
            Rod(shell,new V(side*.63f,.94f,-5),new V(side*.63f,.12f,-5.82f),.04f,"CAD7D9");
        }
        Part(shell,new V(0,.965f,2.64f),new V(.92f,.10f,.75f),"DBD5BF");
        Part(shell,new V(0,1.025f,2.64f),new V(.84f,.035f,.67f),"264452");
        Part(shell,new V(0,.985f,4.98f),new V(.2f,.09f,1.43f),"AFB8B8");
        anchorBody=Root(hull,new V(0,.73f,5.67f),"Anchor");
        Rod(anchorBody,V.zero,V.down*.55f,.067f,"74848D");
        Rod(anchorBody,V.down*.14f+V.left*.17f,V.down*.14f+V.right*.17f,.046f,"87979A");
        foreach(int side in new[]{-1,1}){
            Rod(anchorBody,V.down*.55f,new V(side*.27f,-.32f,0),.067f,"74848D");
            Part(anchorBody,new V(side*.25f,-.32f,0),new V(.15f,.14f,.08f),"A4ADAC").localRotation=Quaternion.Euler(0,0,45);
        }
        chain=Part(hull,V.zero,V.one,"4E585C");
        CabinAndAnchor();
    }
    void BuildCabin(){
        var room=Root(hull,V.up*CabinY,"Saloon");
        Part(room,new V(0,-.06f,0),new V(3.18f,.12f,4.9f),"764A33");
        for(int i=-7;i<=7;i++)Part(room,new V(i*.2f,.008f,0),new V(.012f,.013f,4.84f),"CA9968");
        Part(room,new V(0,2.2f,0),new V(3.18f,.12f,4.92f),"EAD7B6");
        foreach(int d in new[]{-1,1}){
            Part(room,new V(0,1.1f,d*2.4f),new V(3.2f,2.2f,.13f),"955D3C");
            Part(room,new V(1.51f*d,1.1f,0),new V(.12f,2.2f,4.85f),"DCC5A0");
            Part(room,new V(1.1f*d,.24f,-.1f),new V(.68f,.48f,3.22f),"7D492F");
            Part(room,new V(1.1f*d,.53f,-.1f),new V(.71f,.15f,3.22f),"27576A");
            Part(room,new V(1.36f*d,.84f,-.1f),new V(.14f,.62f,3.22f),"38687A");
            for(int i=-1;i<=1;i++){
                float z=i*1.42f;
                Part(room,new V(1.43f*d,1.57f,z),new V(.11f,.42f,.88f),"805932",PrimitiveType.Sphere);
                Part(room,new V(1.4f*d,1.57f,z),new V(.12f,.34f,.78f),"72A6B3",PrimitiveType.Sphere);
                Part(room,new V(0,2.07f,z),new V(3,.14f,.11f),"70422F");
            }
            Rod(room,new V(.37f*d,.04f,-2),new V(.37f*d,2,-2.29f),.07f,"DBB489");
        }
        for(int j=0;j<6;j++)Part(room,new V(0,.18f+j*.31f,-2-j*.045f),new V(.77f,.058f,.145f),"D4A06D");
        Part(room,new V(0,.49f,1.99f),new V(2.84f,.99f,.69f),"704832");
        Part(room,new V(0,1.025f,1.95f),new V(2.85f,.08f,.78f),"BB916C");
        Part(room,new V(0,1.076f,1.95f),new V(.86f,.02f,.57f),"EBDAA7");
        for(int i=-4;i<=4;i++)Part(room,new V(i*.084f,1.09f,1.95f),new V(.005f,.004f,.56f),"887358");
        Part(room,new V(0,1.96f,0),new V(.43f,.13f,.43f),"EECB87",PrimitiveType.Cylinder);
        salon=Root(room,new V(0,1.8f,0),"Cabin lamp").gameObject.AddComponent<Light>();
        salon.type=LightType.Point;salon.range=4.6f;salon.color=C("FFCB89");salon.intensity=2.5f;
    }
    void CabinAndAnchor(){
        if(salon!=null&&s!=null)salon.enabled=s.lamp;
        float depth=s==null?0:s.anchor;
        anchorBody.localPosition=new V(0,.72f-depth*4.65f,5.67f);
        Span(chain,new V(0,1.01f,5.67f),anchorBody.localPosition,.044f);
    }
}

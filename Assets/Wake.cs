using UnityEngine;
using V=UnityEngine.Vector3;

public partial class Passage {
    const int Rows=60,Cols=13,Drops=96,Base=Rows*Cols;
    struct Sample { public V stern,right; public float time,strength; }
    struct Drop { public V start,velocity; public float time,size; }
    readonly Sample[] track=new Sample[Rows];
    readonly Drop[] drops=new Drop[Drops];
    readonly V[] wakeVertices=new V[Base+4*Drops];
    readonly Color32[] wakeColors=new Color32[Base+4*Drops];
    Mesh wakeMesh;
    GameObject foamObject;
    int rowCount,dropIndex;
    float sprayBudget;
    static void Quad(int[] list,ref int n,int a,int b,int c,int d){
        list[n++]=a;list[n++]=b;list[n++]=c;list[n++]=c;list[n++]=b;list[n++]=d;
    }
    void SetupWake(){
        foamObject=new GameObject("Wake and spray");
        wakeMesh=new Mesh();wakeMesh.MarkDynamic();
        var uv=new Vector2[wakeVertices.Length];
        var indices=new int[((Rows-1)*(Cols-1)+Drops)*6];
        int n=0;
        for(int i=0;i<Rows;i++)for(int j=0;j<Cols;j++){
            int a=i*Cols+j;
            uv[a]=new Vector2(j/(float)(Cols-1),i/(float)(Rows-1));
            if(i+1<Rows&&j+1<Cols)Quad(indices,ref n,a,a+1,a+Cols,a+Cols+1);
        }
        for(int i=Base;i<wakeVertices.Length;i+=4){
            uv[i]=Vector2.zero;uv[i+1]=Vector2.right;uv[i+2]=Vector2.up;uv[i+3]=Vector2.one;
            Quad(indices,ref n,i,i+1,i+2,i+3);
        }
        wakeMesh.vertices=wakeVertices;wakeMesh.uv=uv;wakeMesh.colors32=wakeColors;wakeMesh.triangles=indices;
        foamObject.AddComponent<MeshFilter>().sharedMesh=wakeMesh;
        var mr=foamObject.AddComponent<MeshRenderer>();
        mr.sharedMaterial=foamMat;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void UpdateWake(){
        bool show=s!=null&&!lightSea&&!inside;
        foamObject.SetActive(show);
        if(!show){rowCount=0;return;}
        var heading=Quaternion.Euler(0,s.h,0);
        V f=heading*V.forward,r=heading*V.right;
        float speed=Mathf.Clamp01(s.v/4.7f);
        Sample now=new Sample{stern=hull.position-4.68f*f,right=r,time=Time.time,strength=speed};
        if(rowCount==0||Time.time-track[0].time>=.095f){
            System.Array.Copy(track,0,track,1,Rows-1);
            track[0]=now;rowCount=Mathf.Min(Rows,rowCount+1);
        }
        for(int i=0;i<Rows;i++){
            Sample p=i==0?now:track[Mathf.Min(i-1,rowCount-1)];
            float age=Time.time-p.time;
            float strength=Mathf.Clamp01(1-age/5.6f)*p.strength;
            if(i>=rowCount||i==Rows-1)strength=0;
            for(int j=0;j<Cols;j++){
                float u=j*2f/(Cols-1)-1;
                V v=p.stern+p.right*(u*(1.45f+age*(.48f+1.08f*p.strength)));
                v.y=Height(v)+.034f;
                int index=i*Cols+j;
                wakeVertices[index]=v;
                wakeColors[index]=new Color32(0,0,0,(byte)(strength*230));
            }
        }
        sprayBudget+=Mathf.Min(Time.deltaTime,.1f)*speed*speed*(72+storm*77);
        while(sprayBudget>=1){
            sprayBudget-=1;
            float side=dropIndex%2==0?1:-1;
            V start=hull.position+f*Random.Range(3.6f,4.75f)+side*r*.76f;
            start.y=Height(start)+.1f;
            drops[dropIndex]=new Drop{start=start,time=Time.time,size=Random.Range(.026f,.098f),
                velocity=side*r*Random.Range(1.1f,2.9f)+V.up*Random.Range(1.2f,3.2f+storm)+f*s.v*.48f};
            dropIndex=(dropIndex+1)%Drops;
        }
        V right=cam.transform.right,up=cam.transform.up;
        for(int i=0;i<Drops;i++){
            Drop p=drops[i];
            float age=Time.time-p.time;
            V center=p.start+p.velocity*age-V.up*(4.905f*age*age);
            bool live=p.size>0&&age<1&&center.y>Height(center);
            if(!live)center=hull.position;
            float radius=live?p.size*(1+age):0;
            for(int j=0;j<4;j++){
                int k=Base+i*4+j;
                wakeVertices[k]=center+radius*((j%2==0?-1:1)*right+(j<2?-1:1)*up);
                wakeColors[k]=new Color32(255,0,0,(byte)(live?195:0));
            }
        }
        wakeMesh.vertices=wakeVertices;wakeMesh.colors32=wakeColors;
        wakeMesh.bounds=new Bounds(hull.position,new V(120,16,120));
    }
}

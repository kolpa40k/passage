using UnityEngine;
public partial class Passage {
    AudioSource tide,windLoop,wood,splashes;
    AudioClip[] creaks;
    float nextCreak,nextSplash;
    AudioSource Sound(string file,bool loop){
        var source=cam.gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;source.loop=loop;source.spatialBlend=0;
        if(file!=null)source.clip=Resources.Load<AudioClip>(SeaPath+file);
        if(loop&&source.clip){source.volume=0;source.Play();}
        return source;
    }
    void SetupAmbience(){
        foreach(var listener in UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            listener.enabled=false;
        cam.gameObject.AddComponent<AudioListener>();
        tide=Sound("Tide",true);windLoop=Sound("Wind",true);
        wood=Sound(null,false);splashes=Sound("Spray",false);
        creaks=new[]{Resources.Load<AudioClip>(SeaPath+"Timber0"),Resources.Load<AudioClip>(SeaPath+"Timber1")};
        nextCreak=Time.time+4;
    }
    void UpdateAmbience(){
        float speed=s==null?0:Mathf.Clamp01(s.v/5);
        float gain=muted?0:(s==null ? .34f : 1);
        float fade=Time.deltaTime*2;
        tide.volume=Mathf.MoveTowards(tide.volume,gain*(inside ? .14f : .38f+.25f*speed),fade);
        windLoop.volume=Mathf.MoveTowards(windLoop.volume,gain*(inside ? .055f : .12f+.13f*speed+.32f*storm),fade);
        windLoop.pitch=.86f+.22f*storm+.08f*speed;
        wood.volume=gain*(inside ? .34f : .22f);
        splashes.volume=gain*(inside ? .06f : .21f)*speed;
        if(s==null||muted)return;
        if(Time.time>nextCreak){
            nextCreak=Time.time+Random.Range(5f,13f)/(1+storm+speed*.35f);
            wood.clip=creaks[Random.Range(0,2)];
            wood.pitch=Random.Range(.81f,1.08f);
            if(wood.clip)wood.Play();
        }
        if(speed>.32f&&Time.time>nextSplash){
            nextSplash=Time.time+Random.Range(1.45f,3.4f)/(speed+.35f);
            splashes.pitch=Random.Range(.8f,1.18f);
            if(splashes.clip)splashes.Play();
        }
    }
}

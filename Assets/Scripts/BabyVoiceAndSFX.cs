using UnityEngine;

[DefaultExecutionOrder(-100)]
public sealed class BabyVoiceAndSFX : MonoBehaviour
{
    AudioSource voice, effects;
    AudioClip laugh, pop, thump, oh;
    bool madeLaugh;
    float next;
    void Awake()
    {
        voice=gameObject.AddComponent<AudioSource>();
        effects=gameObject.AddComponent<AudioSource>();
        voice.playOnAwake=effects.playOnAwake=false;
        voice.spatialBlend=effects.spatialBlend=0;
        laugh=Resources.Load<AudioClip>("laugh");
        if(!laugh) { laugh=Sound("Hee hee",0,.79f); madeLaugh=true; }
        oh=Sound("Oh",1,.29f);
        pop=Sound("Bubble",2,.08f);
        thump=Sound("Plop",3,.15f);
    }

    static AudioClip Sound(string label,int kind,float length)
    {
        const int rate=24000;
        int n=Mathf.RoundToInt(rate*length);
        float[] samples=new float[n];
        float phase=0;
        var rng=new System.Random(87);
        for(int i=0;i<n;i++)
        {
            float t=i/(float)rate, u=t/length;
            float freq,env,air=0;
            if(kind==0)
            {
                int k=t<.21f?0:t<.394f?1:t<.577f?2:3;
                float start=k==0?0:k==1?.21f:k==2?.394f:.577f;
                u=Mathf.Clamp01((t-start)/(k==3?.209f:.156f));
                float pitch=k==0?410:k==1?482:k==2?445:374;
                freq=pitch+119*Mathf.Sin(u*Mathf.PI)-89*u+6*Mathf.Sin(42*t);
                env=Mathf.Pow(Mathf.Max(0,Mathf.Sin(u*Mathf.PI)),1.28f)*(1-.09f*k);
                air=(float)(rng.NextDouble()-.5)*.11f*(1-u);
            }
            else
            {
                freq=kind==1?338+170*Mathf.Sin(u*3.1f):kind==2?600+920*u:175-115*u;
                env=Mathf.Max(0,Mathf.Sin(Mathf.PI*u))*Mathf.Exp(-(kind==1?.6f:3)*u);
            }
            phase+=2*Mathf.PI*freq/rate;
            float tone=.58f*Mathf.Sin(phase)+.17f*Mathf.Sin(phase*2+.21f)+
                       .065f*Mathf.Sin(phase*3)+air;
            samples[i]=tone*env;
        }
        var result=AudioClip.Create(label,n,1,rate,false);
        result.SetData(samples,0);
        return result;
    }

    public void Say(bool happy)
    {
        if(Time.time<next || voice.isPlaying) return;
        next=Time.time+.35f;
        voice.pitch=Random.Range(.96f,1.055f);
        voice.PlayOneShot(happy?laugh:oh,.59f);
    }
    public void Effect(bool bubble)
    {
        effects.pitch=Random.Range(.87f,1.15f);
        effects.PlayOneShot(bubble?pop:thump,.65f);
    }
    void OnDestroy()
    {
        if(madeLaugh) Destroy(laugh);
        Destroy(oh); Destroy(pop); Destroy(thump);
    }
}

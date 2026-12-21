using UnityEngine;
using static Nursery;

[DefaultExecutionOrder(-200)]
public sealed class ProceduralVideoBaby : MonoBehaviour
{
    public enum Move { Idle, Walk, Run, Jump, Sit, Kick, Held, Sweep, Oh, Pout, Peek, Knee, Joy }
    public Transform Root { get; private set; }
    public Move Action { get; set; }
    public float Phase, Speed, Heading, Lean;
    const int Skin=0xDEA283, Hair=0x875738, Iris=0x39251B, Knit=0x685351,
              Rib=0x77412A, Bear=0xD18A52, Cream=0xFFE0AE, Ink=0x291B19;
    Transform hips, spine, head, mouth, lip;
    readonly Transform[] upper = new Transform[2], lower = new Transform[2],
        thigh = new Transform[2], calf = new Transform[2], foot = new Transform[2],
        eyes = new Transform[2], brows = new Transform[2], lids = new Transform[2];
    float blinkAt, gait, yaw, smile;
    Texture2D faceMap;
    Material faceMat;

    static Transform Oval(Transform parent,string name,float x,float y,float z,
                          float w,float h,float d,int color)
    {
        return Part(parent,name,new Vector3(x,y,z),new Vector3(w,h,d),color);
    }

    void Awake()
    {
        Root = Joint(transform,"Malish",Vector3.zero);
        hips = Joint(Root,"Hips",new Vector3(0,.54f,0));
        spine = Joint(hips,"Spine",Vector3.zero);
        Oval(spine,"Joggers",0,.01f,0,.412f,.205f,.308f,Knit);
        Oval(spine,"Sweatshirt",0,.278f,0,.492f,.56f,.343f,Knit);
        Oval(spine,"Hem",0,.093f,0,.439f,.105f,.322f,Rib);
        Oval(spine,"Neck",0,.54f,0,.188f,.14f,.177f,Skin);
        Oval(spine,"Collar",0,.511f,0,.299f,.079f,.253f,Rib);
        Teddy(spine,new Vector3(0,.341f,-.167f),true);
        head = Joint(spine,"Neck pivot",new Vector3(0,.57f,0));
        var skull = Oval(head,"Face",0,.203f,0,.397f,.437f,.396f,Skin);
        var portrait = Resources.Load<Texture2D>("face");
        if (portrait) ProjectFace(skull,portrait);
        Oval(head,"Short chestnut hair",0,.291f,.031f,.394f,.286f,.367f,Hair);
        for (int j=-3;j<=3;j++)
            Oval(head,"Fringe",.036f*j,.377f-.0028f*j*j,-.086f,.064f,.052f,.072f,Hair)
                .localRotation = Quaternion.Euler(0,0,-18);
        Oval(head,"Nose",0,.148f,-.188f,.056f,.044f,.052f,Skin);
        mouth = Oval(head,"Mouth",0,.095f,-.175f,.071f,.011f,.017f,0x762F34);
        lip = Oval(head,"Lower lip",0,.088f,-.172f,.058f,.013f,.016f,0xCF716B);
        for (int i=0;i<2;i++)
        {
            float s=i*2-1;
            Oval(head,"Ear",s*.194f,.158f,0,.068f,.105f,.058f,Skin);
            Oval(head,"Ear fold",s*.204f,.16f,-.025f,.032f,.054f,.012f,0xBE745C);
            float x=.073f*s;
            eyes[i] = Joint(head,"Blink",new Vector3(x,.185f,-.181f));
            var eye=eyes[i];
            eye.localRotation=Quaternion.Euler(0,-s*16,0);
            Oval(eye,"White",0,0,0,.084f,.052f,.039f,0xFFF4E4);
            Oval(eye,"Brown iris",-s*.004f,0,-.013f,.047f,.048f,.025f,Iris);
            Oval(eye,"Pupil",-s*.004f,0,-.023f,.029f,.034f,.012f,0x170F0C);
            Oval(eye,"Catchlight",-.009f,.009f,-.030f,.010f,.010f,.006f,0xFFFFFF);
            lids[i] = Oval(head,"Lid",x,.184f,-.188f,.073f,.006f,.009f,Hair);
            lids[i].localRotation=eye.localRotation;
            brows[i] = Oval(head,"Brow",x,.237f,-.184f,.075f,.011f,.012f,Hair);

            upper[i]=Joint(spine,"Shoulder",new Vector3(s*.207f,.426f,0));
            Oval(upper[i],"Sleeve",0,-.097f,0,.151f,.302f,.166f,Knit);
            lower[i]=Joint(upper[i],"Elbow",new Vector3(0,-.202f,0));
            Oval(lower[i],"Sleeve",0,-.078f,0,.144f,.242f,.147f,Knit);
            Oval(lower[i],"Cuff",0,-.18f,0,.129f,.081f,.127f,Rib);
            Oval(lower[i],"Hand",0,-.252f,0,.108f,.151f,.092f,Skin);
            Oval(lower[i],"Thumb",-s*.046f,-.245f,-.019f,.044f,.075f,.047f,Skin);
            for (int f=0;f<3;f++)
                Oval(lower[i],"Finger",(f-1)*.029f,-.302f,-.011f,.035f,.055f,.054f,Skin);
            thigh[i]=Joint(hips,"Hip",new Vector3(s*.107f,0,0));
            Oval(thigh[i],"Trousers",0,-.10f,0,.205f,.349f,.233f,Knit);
            if(i==1) Teddy(thigh[i],new Vector3(.018f,-.084f,-.112f),false);
            calf[i]=Joint(thigh[i],"Knee",new Vector3(0,-.232f,0));
            Oval(calf[i],"Jogger leg",0,-.078f,0,.177f,.289f,.195f,Knit);
            Oval(calf[i],"Ankle cuff",0,-.178f,0,.151f,.066f,.157f,Rib);
            foot[i]=Joint(calf[i],"Ankle",new Vector3(0,-.232f,0));
            Oval(foot[i],"Olive sock",0,.019f,0,.144f,.151f,.17f,0x788146);
            Oval(foot[i],"Navy",0,-.004f,-.054f,.155f,.139f,.228f,0x254375);
            Oval(foot[i],"Stripe",0,.002f,-.093f,.158f,.133f,.084f,0x9CC8E4);
            Oval(foot[i],"Orange toe",0,-.012f,-.147f,.157f,.122f,.114f,0xFF802B);
        }
        blinkAt=Time.time+1;
    }

    static void Teddy(Transform parent,Vector3 position,bool full)
    {
        var t=Joint(parent,"Terry bear",position);
        if (!full) t.localScale=Vector3.one*.54f;
        else
        {
            Oval(t,"Bear sweater",0,-.106f,0,.152f,.149f,.056f,Rib);
            for(int s=-1;s<=1;s+=2)
            {
                Oval(t,"Arm",s*.074f,-.097f,0,.055f,.089f,.042f,Bear);
                Oval(t,"Paw",s*.058f,-.151f,-.015f,.074f,.072f,.05f,Bear);
                Oval(t,"Pad",s*.058f,-.151f,-.038f,.046f,.047f,.013f,Cream);
            }
        }
        Oval(t,"Bear head",0,0,0,.183f,.151f,.062f,Bear);
        for(int s=-1;s<=1;s+=2)
        {
            Oval(t,"Bear ear",s*.078f,.043f,0,.065f,.066f,.045f,Bear);
            Oval(t,"Eye",s*.033f,.008f,-.031f,.016f,.020f,.012f,Ink);
        }
        Oval(t,"Muzzle",0,-.022f,-.029f,.097f,.064f,.026f,Cream);
        Oval(t,"Nose",0,-.009f,-.044f,.025f,.019f,.012f,Ink);
    }

    // Фронтальная проекция на выпуклую поверхность. Read/Write на PNG не нужен.
    void ProjectFace(Transform skull,Texture2D input)
    {
        const int n=384;
        var old=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(n,n,0,RenderTextureFormat.ARGB32);
        faceMap=new Texture2D(n,n,TextureFormat.RGBA32,true);
        try
        {
            // Полный референс 1024 x 1536 или квадратный портрет от макушки до подбородка.
            bool full=input.width*3==input.height*2;
            if(full) Graphics.Blit(input,rt,new Vector2(292f/1024,396f/1536),
                                   new Vector2(372f/1024,1-424f/1536));
            else Graphics.Blit(input,rt);
            RenderTexture.active=rt;
            faceMap.ReadPixels(new Rect(0,0,n,n),0,0,false);
        }
        finally { RenderTexture.active=old; RenderTexture.ReleaseTemporary(rt); }
        Color32[] pixels=faceMap.GetPixels32();
        Color baseTone=Tint(Skin);
        for(int i=0;i<pixels.Length;i++)
        {
            float x=(i%n+.5f)*2/n-1, y=(i/n+.5f)*2/n-1;
            float radius=x*x*1.28f+y*y*1.58f;
            float mask=Mathf.Clamp01((.91f-radius)*3.2f);
            // Убираем неподвижные глаза и рот под анимированными деталями.
            float ex=(Mathf.Abs(x)-.37f)/.34f, ey=(y+.12f)/.23f;
            float mx=x/.39f, my=(y+.67f)/.19f;
            mask*=Mathf.Clamp01((ex*ex+ey*ey-.57f)*2.1f);
            mask*=Mathf.Clamp01((mx*mx+my*my-.53f)*2);
            Color src=pixels[i];
            pixels[i]=Color.Lerp(baseTone,src,.79f*mask*src.a);
        }
        faceMap.SetPixels32(pixels);
        faceMap.wrapMode=TextureWrapMode.Clamp;
        faceMap.Apply(true,true);
        var mesh=skull.GetComponent<MeshFilter>().mesh;
        var v=mesh.vertices;
        var uv=new Vector2[v.Length];
        for(int i=0;i<v.Length;i++)
            uv[i]=v[i].z<0 ? new Vector2(v[i].x+.5f,v[i].y+.5f) : Vector2.zero;
        mesh.uv=uv;
        faceMat=skull.GetComponent<MeshRenderer>().material;
        faceMat.SetColor("_BaseColor",Color.white);
        faceMat.SetTexture("_BaseMap",faceMap);
    }

    void OnDestroy()
    {
        if(faceMap) Destroy(faceMap);
        if(faceMat) Destroy(faceMat);
    }

    static float Wave(float t,float a,float b)
    {
        float u=Mathf.Clamp01((t-a)/(b-a));
        return Mathf.Sin(u*Mathf.PI);
    }

    void LateUpdate()
    {
        float dt=Time.deltaTime, time=Time.time, p=Mathf.Clamp01(Phase);
        float a=Wave(p,0,1), beat=Mathf.Sin(time*3.1f);
        bool run=Action==Move.Run, held=Action==Move.Held;
        float stride=Mathf.Clamp01(Speed/.57f);
        gait+=dt*(run?15f:9f);
        float cycle=Mathf.Sin(gait);
        float turn=Heading, bow=beat*1.6f, roll=Lean*12, nod=0, tilt=0;
        float sit=0, grin=.09f, surprise=0, frown=0, shut=0, dip=0;
        switch(Action)
        {
            case Move.Idle: tilt=5*Mathf.Sin(time*1.7f); break;
            case Move.Run: bow=-9; grin=.7f; break;
            case Move.Sweep:
                roll+=14*a; nod=-12*a; grin=Wave(p,0,.76f); frown=Wave(p,.56f,1); break;
            case Move.Oh:
                surprise=Wave(p,0,.8f); tilt=16*surprise;
                nod=12*surprise-19*Wave(p,.64f,1); break;
            case Move.Pout:
                frown=a; roll=10*Wave(p,.35f,.83f); turn+=23*Wave(p,.56f,1); break;
            case Move.Peek:
                turn=63*Mathf.Sin(2*Mathf.PI*p)*a; dip=.112f*Wave(p,.08f,.55f);
                bow=-16*a; shut=Wave(p,.56f,1); tilt=-13*a; break;
            case Move.Knee: roll=-11*a; surprise=.6f*a; break;
            case Move.Joy:
                grin=Mathf.Min(1,2.1f*a); tilt=-19*Wave(p,.57f,1);
                dip=.058f*Wave(p,.63f,.89f); break;
            case Move.Held:
                roll+=7*Mathf.Sin(time*6); surprise=.7f; tilt=roll*.6f; break;
            case Move.Jump: grin=a; nod=13*a; break;
            case Move.Kick: roll=-11*a; nod=-13*a; break;
            case Move.Sit:
                sit=Mathf.SmoothStep(0,1,Mathf.Clamp01(p/.25f))*
                    (1-Mathf.SmoothStep(0,1,Mathf.Clamp01((p-.64f)/.36f)));
                bow=19*sit-24*Wave(p,.63f,.95f);
                surprise=Wave(p,0,.49f); grin=Wave(p,.35f,.96f); break;
        }
        yaw=Mathf.LerpAngle(yaw,turn,1-Mathf.Exp(-14*dt));
        Root.localRotation=Quaternion.Euler(0,yaw,0);
        spine.localRotation=Quaternion.Euler(bow,0,roll);
        head.localRotation=Quaternion.Euler(nod-bow*.36f,-yaw*.29f+4*beat,tilt-roll*.28f);
        float reach=0;
        for(int i=0;i<2;++i)
        {
            float s=i*2-1;
            float lift=Mathf.Max(0,s*Mathf.Cos(gait))*stride;
            float leg=s*cycle*stride*(run?44:26)+lift*20;
            float bend=lift*(run?61:31);
            float open=3+sit*9, across=0;
            float arm=-s*cycle*stride*(run?46:26), spread=12, elbow=9+stride*(run?55:16);
            float shrug=0;
            if(held) { leg=19+s*22*beat; bend=34; spread=54; arm=19; }
            if(Action==Move.Jump || Action==Move.Joy)
            { leg+=(24+s*13)*a; bend+=42*a; spread+=121*a; elbow+=19*a; }
            if(Action==Move.Joy && i==1) { arm+=33*a; elbow+=58*Wave(p,.55f,1); }
            if(Action==Move.Oh) spread-=9*a;
            if(Action==Move.Sweep)
            {
                if(i==1){ arm=55*a; spread=12-63*a; open+=22*a; }
                else arm=14*a;
            }
            if(Action==Move.Pout)
            {
                if(i==0) shrug=.064f*Wave(p,.23f,.84f);
                else { float w=Wave(p,.49f,1); arm=41*w; elbow+=39*w; spread-=45*w; }
            }
            if(Action==Move.Peek)
            {
                spread+=61*Wave(p,.4f,.78f);
                if(i==1) { float w=Wave(p,.09f,.59f); arm+=99*w; spread-=46*w; elbow+=41*w; }
                else { spread+=149*Wave(p,.54f,1); elbow+=41*a; arm+=26*a; }
                open+=16*a;
            }
            if(Action==Move.Knee)
            {
                float w=Wave(p,0,.49f)+Wave(p,.49f,1);
                spread+=69*w; arm+=30*a;
                if(i==0){ leg=91*w; bend=72*w; across=-23*w; }
            }
            if(Action==Move.Kick)
            {
                spread+=42*a;
                if(i==0) { leg=65*Wave(p,.15f,.93f)-29*Wave(p,0,.32f); bend=19*a; }
            }
            if(sit>0) { leg=84*sit; bend=0; spread+=42*sit; arm=39*sit; }
            if(dip>0) { float k=Mathf.Acos(Mathf.Clamp01(1-dip/.464f))*Mathf.Rad2Deg; leg+=k; bend+=2*k; }
            upper[i].localPosition=new Vector3(s*.207f,.426f+shrug,0);
            upper[i].localRotation=Quaternion.Euler(arm,0,s*spread);
            lower[i].localRotation=Quaternion.Euler(elbow,0,0);
            thigh[i].localRotation=Quaternion.Euler(leg,across,s*open);
            calf[i].localRotation=Quaternion.Euler(-bend,0,0);
            foot[i].localRotation=Quaternion.Euler(bend-leg,-s*6,-s*open);
            reach=Mathf.Max(reach,.232f*(Mathf.Cos(leg*Mathf.Deg2Rad)+Mathf.Cos((leg-bend)*Mathf.Deg2Rad)));
        }
        float h=Mathf.Max(.122f,.076f+reach);
        if(held || Action==Move.Jump || Action==Move.Joy) h=.54f-dip;
        if(Action==Move.Sit) h=Mathf.Max(h,.54f-.418f*sit)+.035f*Wave(p,.25f,.40f);
        hips.localPosition=new Vector3(0,h,0);
        spine.localScale=new Vector3(1,1+.009f*beat,1);

        if(time>blinkAt+.16f) blinkAt=time+Random.Range(1.7f,4.2f);
        float blink=Mathf.Max(shut,Wave(time,blinkAt,blinkAt+.16f));
        smile=Mathf.Lerp(smile,grin,1-Mathf.Exp(-22*dt));
        for(int i=0;i<2;i++)
        {
            float s=i*2-1;
            eyes[i].localScale=new Vector3(1,Mathf.Max(.015f,(1-blink)*(1+surprise*.17f-smile*.22f)),1);
            lids[i].gameObject.SetActive(blink>.68f);
            brows[i].localPosition=new Vector3(.073f*s,.237f+.017f*surprise-.009f*frown,-.184f);
            brows[i].localRotation=Quaternion.Euler(0,-s*16,s*(6+17*frown-11*surprise));
        }
        float gap=.009f+.044f*smile+.041f*surprise;
        mouth.localScale=new Vector3(.065f+.044f*smile-.025f*surprise-.022f*frown,gap,.023f);
        lip.localPosition=new Vector3(0,.095f-.45f*gap,-.17f-.018f*frown);
        lip.localScale=new Vector3(.058f+.02f*smile,.011f+.012f*frown,.018f);
    }
}

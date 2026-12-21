using UnityEngine;
using static Nursery;
using Move = ProceduralVideoBaby.Move;

public sealed class BabyBrainAndToys : MonoBehaviour
{
    DeviceOptimizer room;
    ProceduralVideoBaby baby;
    BabyVoiceAndSFX sound;
    Rigidbody ball;
    Transform shadow, ballShadow;
    PhysicMaterial rubber;
    Material glass, shade;
    const int Count=20;
    readonly Transform[] bubbles=new Transform[Count];
    readonly float[] ages=new float[Count], drift=new float[Count];
    int cursor, finger=-1, nextDance;
    float elapsed, duration, air, vertical, nextTilt;
    bool pursuing, kicked, caught, dragging, pressed, pending, tappedBaby, tappedBall;
    Vector2 start, tap;
    Vector3 destination, offset;
    float pressedAt, tapAt;
    float Limit => room.Edge-.365f;
    Transform Kid => baby.Root;

    void Start()
    {
        room=GetComponent<DeviceOptimizer>();
        baby=GetComponent<ProceduralVideoBaby>();
        sound=GetComponent<BabyVoiceAndSFX>();
        Decorate();
        MakeToys();
        Kid.position=new Vector3(-.12f,0,.03f);
        Play(Move.Sweep,1.08f);
    }

    // Окно с радугой, облака, ковёр и мягкие контактные тени.
    void Decorate()
    {
        var scene=Joint(transform,"Playroom",Vector3.zero);
        Part(scene,"Floor",new Vector3(0,-.077f,0),new Vector3(12,.15f,8),0xEAC59C,PrimitiveType.Cube);
        Part(scene,"Wall",new Vector3(0,1.9f,1.67f),new Vector3(12,5,.1f),0xB3DADD,PrimitiveType.Cube);
        Part(scene,"Skirting",new Vector3(0,.085f,1.535f),new Vector3(12,.17f,.12f),0xFFEBCC,PrimitiveType.Cube);
        Part(scene,"Rug border",new Vector3(0,.001f,0),new Vector3(2.28f,.012f,2.52f),0x579B99);
        Part(scene,"Rug piping",new Vector3(0,.006f,0),new Vector3(2.17f,.013f,2.39f),0xFFF0CB);
        Part(scene,"Soft rug",new Vector3(0,.012f,0),new Vector3(2.08f,.013f,2.29f),0x82C9B9);
        int[] rainbow={0xE88670,0xF5B254,0xFFDA85,0x69B8A7,0xB3DADD};
        for(int i=0;i<rainbow.Length;i++)
        {
            // Полукруглая арка из полос с общим центром.
            var arc=Joint(scene,"Arc",new Vector3(0,1.84f,1.54f-i*.013f));
            var line=arc.gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace=false;
            line.positionCount=45;
            line.startWidth=line.endWidth=.094f;
            line.numCapVertices=6;
            line.sharedMaterial=Clear(Tint(rainbow[i]));
            for(int j=0;j<45;j++)
            {
                float a=j*Mathf.PI/44;
                line.SetPosition(j,new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*(.62f-i*.087f));
            }
        }
        for(int s=-1;s<=1;s+=2)
        {
            var c=Joint(scene,"Cloud",new Vector3(s*.53f,1.79f,1.38f));
            for(int j=-1;j<=1;j++)
                Part(c,"Puff",new Vector3(.158f*j,j==0?.058f:0,0),new Vector3(.326f,j==0?.32f:.215f,.17f),0xFFF9E9);
        }
        for(int i=0;i<7;i++)
        {
            float x=(i-3)*.255f;
            float y=2.63f+.24f*x*x;
            Part(scene,"Bead",new Vector3(x,y,1.48f),new Vector3(.052f,.052f,.052f),0xFFF0CB);
            Part(scene,"Mobile",new Vector3(x,y-.088f,1.48f),new Vector3(.091f,.123f,.038f),
                 rainbow[i%4]).localRotation=Quaternion.Euler(0,0,45);
        }
        shade=Clear(new Color(.12f,.20f,.22f,.26f));
        shadow=Part(scene,"Foot shadow",Vector3.zero,Vector3.one,0xFFFFFF);
        ballShadow=Part(scene,"Ball shadow",Vector3.zero,Vector3.one,0xFFFFFF);
        shadow.GetComponent<MeshRenderer>().sharedMaterial=shade;
        ballShadow.GetComponent<MeshRenderer>().sharedMaterial=shade;
    }

    void MakeToys()
    {
        var t=Joint(transform,"Beach ball",new Vector3(.50f,.43f,-.21f));
        Part(t,"Ball",Vector3.zero,Vector3.one*.326f,0xF37450);
        Part(t,"Band",Vector3.zero,new Vector3(.346f,.175f,.346f),0xFFE7AF);
        Part(t,"Stripe",Vector3.zero,new Vector3(.352f,.073f,.352f),0x458CBA);
        for(int s=-1;s<=1;s+=2)
            Part(t,"Cap",Vector3.up*(s*.154f),new Vector3(.119f,.023f,.119f),0xFFC154);
        var col=t.gameObject.AddComponent<SphereCollider>();
        col.radius=.173f;
        rubber=new PhysicMaterial("Soft rubber");
        rubber.bounciness=.67f;
        rubber.bounceCombine=PhysicMaterialCombine.Maximum;
        rubber.dynamicFriction=.34f;
        col.sharedMaterial=rubber;
        ball=t.gameObject.AddComponent<Rigidbody>();
        ball.mass=.24f;
        ball.drag=.38f;
        ball.angularDrag=.68f;
        ball.interpolation=RigidbodyInterpolation.Interpolate;
        ball.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        glass=Clear(new Color(.59f,.93f,1,.34f));
        for(int i=0;i<Count;i++)
        {
            var root=Joint(transform,"Soap bubble",Vector3.zero);
            var orb=Part(root,"Film",Vector3.zero,Vector3.one,0xFFFFFF);
            orb.GetComponent<MeshRenderer>().sharedMaterial=glass;
            Part(root,"Glint",new Vector3(-.19f,.24f,-.381f),new Vector3(.19f,.095f,.035f),0xFFFDF1)
                .localRotation=Quaternion.Euler(0,0,27);
            Part(root,"Iridescence",new Vector3(.20f,-.27f,-.35f),new Vector3(.105f,.068f,.048f),0xFFB7CB);
            bubbles[i]=root;
            root.gameObject.SetActive(false);
        }
    }

    Vector3 AtDepth(Vector2 pt,float z)
    {
        Ray ray=room.View.ScreenPointToRay(pt);
        return ray.origin+ray.direction*((z-ray.origin.z)/ray.direction.z);
    }
    void Burst(Vector2 pt)
    {
        var center=AtDepth(pt,-.51f);
        center.y=Mathf.Clamp(center.y,.16f,2.41f);
        for(int j=0;j<10;j++)
        {
            int k=cursor++%Count;
            var t=bubbles[k];
            t.position=center+new Vector3(Random.Range(-.26f,.26f),Random.Range(-.17f,.17f),Random.Range(-.17f,.17f));
            t.localScale=Vector3.one*Random.Range(.085f,.204f);
            ages[k]=Random.Range(2.2f,4.0f);
            drift[k]=Random.Range(-.14f,.14f);
            t.gameObject.SetActive(true);
        }
        sound.Effect(true);
        if(air<=0) Play(Move.Joy,1.10f);
    }

    void Toys(float dt)
    {
        shadow.position=new Vector3(Kid.position.x,.024f,Kid.position.z);
        shadow.localScale=new Vector3(.59f,.005f,.42f)/(1+.58f*air);
        var b=ball.transform.position;
        ballShadow.position=new Vector3(b.x,.025f,b.z);
        ballShadow.localScale=new Vector3(.34f,.005f,.31f)/(1+.6f*b.y);
        for(int i=0;i<Count;i++)
        {
            var t=bubbles[i];
            if(!t.gameObject.activeSelf) continue;
            ages[i]-=dt;
            var v=t.position;
            v.y+=dt*(.31f+t.localScale.x+room.Tilt.y*.1f);
            v.x+=dt*(drift[i]+.14f*Mathf.Sin(3*ages[i]+i)+room.Tilt.x*.27f);
            v.x=Mathf.Clamp(v.x,-room.Edge+.04f,room.Edge-.04f);
            t.position=v;
            if(ages[i]<.17f) t.localScale*=Mathf.Exp(-10*dt);
            if(ages[i]<=0 || v.y>3.32f) t.gameObject.SetActive(false);
        }
    }

    void FixedUpdate()
    {
        if(!ball) return;
        if(room.Tilt.sqrMagnitude>.014f)
            ball.AddForce(new Vector3(room.Tilt.x,0,-room.Tilt.y)*4.1f,ForceMode.Acceleration);
        if(ball.position.y<-.4f || Mathf.Abs(ball.position.x)>room.Edge+.2f)
        {
            ball.position=new Vector3(0,.58f,-.56f);
            ball.velocity=Vector3.zero;
        }
    }

    void Play(Move move,float seconds)
    {
        baby.Action=move;
        baby.Phase=elapsed=0;
        duration=seconds;
        kicked=false;
        pursuing=false;
        if(move==Move.Joy) { hopRight=Kid.position.x<0; sound.Say(true); }
        if(move==Move.Oh) sound.Say(false);
    }

    void WalkTo(Vector3 goal,bool run,bool chase)
    {
        Play(run?Move.Run:Move.Walk,2.85f);
        pursuing=chase;
        destination=goal;
    }

    Vector3 StandByBall()
    {
        var b=ball.position;
        b.y=0;
        var away=Kid.position-b;
        away.y=0;
        if(away.sqrMagnitude<.01f) away=Vector3.forward;
        var t=b+away.normalized*.355f;
        t.x=Mathf.Clamp(t.x,-Limit,Limit);
        t.z=Mathf.Clamp(t.z,-.69f,.69f);
        return t;
    }

    void Decide()
    {
        int n=Random.Range(0,12);
        if(n<4) WalkTo(new Vector3(Random.Range(-Limit,Limit),0,Random.Range(-.67f,.67f)),n>=2,false);
        else if(n<6) WalkTo(StandByBall(),true,true);
        else if(n==6) Play(Move.Jump,.74f);
        else if(n==7) Play(Move.Sit,1.48f);
        else if(n==8) Play(Move.Idle,1.26f);
        else Dance();
    }

    void Dance()
    {
        int index=nextDance++%6;
        Play((Move)((int)Move.Sweep+index),index==2?1.84f:index==1?.76f:1.28f);
    }

    void Kick(bool direct)
    {
        Vector3 delta=ball.position-Kid.position;
        delta.y=0;
        if(!direct && (delta.magnitude>.62f || ball.position.y>.59f)) return;
        if(delta.sqrMagnitude<.004f) delta=Vector3.left;
        ball.velocity=delta.normalized*(direct?1.75f:2.62f)+Vector3.up*(direct?2.16f:2.83f);
        ball.angularVelocity=Random.onUnitSphere*11;
        sound.Effect(false);
    }

    void Think(float dt)
    {
        baby.Lean=room.Tilt.x;
        if(dragging) return;
        if(air>0)
        {
            vertical-=9.5f*dt;
            air=Mathf.Max(0,air+vertical*dt);
            Kid.position=new Vector3(Kid.position.x,air,Kid.position.z);
            if(air<=0)
            {
                sound.Effect(false);
                Play(vertical < -2.45f?Move.Sit:Move.Joy,1.26f);
                vertical=0;
            }
            return;
        }
        if(pressed && caught) return;
        elapsed+=dt;
        if(elapsed>=duration) Decide();
        float p=baby.Phase=Mathf.Clamp01(elapsed/duration);
        Move m=baby.Action;
        float speed=0;
        bool walking=m==Move.Walk || m==Move.Run;
        if(walking)
        {
            if(pursuing) destination=StandByBall();
            var diff=destination-Kid.position;
            bool nearBall=pursuing && Vector3.Distance(Kid.position,ball.position)<.49f;
            if(nearBall || diff.magnitude<.044f)
            {
                if(pursuing) Play(Move.Kick,.66f);
                else Play(Move.Idle,Random.Range(.32f,.92f));
            }
            else
            {
                speed=m==Move.Run?1.15f:.54f;
                baby.Heading=Mathf.Atan2(-diff.x,-diff.z)*Mathf.Rad2Deg;
                Kid.position=Vector3.MoveTowards(Kid.position,destination,speed*dt);
            }
        }
        else if(m==Move.Kick)
        {
            if(!kicked)
            {
                var d=ball.position-Kid.position;
                baby.Heading=Mathf.Atan2(-d.x,-d.z)*Mathf.Rad2Deg;
                if(p>=.42f) { Kick(false); kicked=true; }
            }
        }
        else baby.Heading=0;
        baby.Speed=Mathf.MoveTowards(baby.Speed,speed,dt*5);
        var pos=Kid.position;
        float prevY=pos.y;
        pos.y=0;
        if(m==Move.Jump || m==Move.Joy)
        {
            float q=Mathf.Clamp01((p-.11f)/.58f);
            pos.y=4*q*(1-q)*(m==Move.Jump?.36f:.195f);
            if(m==Move.Joy && pos.y>0) pos.x+=dt*.32f*(hopRight?1:-1);
            if(prevY>0 && pos.y==0) sound.Effect(false);
        }
        if(m==Move.Sit && p>=.25f && !kicked) { sound.Effect(false); kicked=true; }
        if(!walking && Mathf.Abs(room.Tilt.x)>.17f) pos.x+=room.Tilt.x*.38f*dt;
        pos.x=Mathf.Clamp(pos.x,-Limit,Limit);
        pos.z=Mathf.Clamp(pos.z,-.69f,.69f);
        Kid.position=pos;
        if(Mathf.Abs(room.Tilt.x)>.77f && Time.time>nextTilt && pos.y<=0 && m!=Move.Sit)
        {
            nextTilt=Time.time+3.4f;
            Play(Move.Sit,1.47f);
        }
    }
    bool hopRight;

    void Down(Vector2 pt)
    {
        pressed=true;
        start=pt; pressedAt=Time.time;
        var point=AtDepth(pt,Kid.position.z);
        offset=Kid.position-point;
        caught=Mathf.Abs(offset.x)<.36f && -offset.y>-.07f &&
               -offset.y<(baby.Action==Move.Sit?1.26f:1.62f);
        dragging=false;
    }

    void Drag(Vector2 pt)
    {
        if(!pressed || !caught) return;
        if(!dragging && ((pt-start).magnitude>Screen.width*.026f || Time.time-pressedAt>.31f))
        {
            dragging=true; pending=false;
            baby.Speed=0; baby.Heading=0; vertical=0;
            Play(Move.Held,1);
        }
        if(!dragging) return;
        var p=AtDepth(pt,Kid.position.z)+offset;
        p.x=Mathf.Clamp(p.x,-Limit,Limit);
        air=p.y=Mathf.Clamp(p.y,.056f,1.31f);
        Kid.position=p;
    }

    void Up(Vector2 pt,bool canceled)
    {
        if(!pressed) return;
        pressed=false;
        if(dragging) { dragging=false; vertical=0; return; }
        if(canceled || Time.time-pressedAt>.35f || Vector2.Distance(start,pt)>Screen.width*.067f) return;
        if(pending && Time.time-tapAt<.305f && (pt-tap).magnitude<Screen.width*.135f)
        {
            pending=false;
            Burst(pt);
            return;
        }
        for(int i=0;i<Count;i++)
        {
            var t=bubbles[i];
            if(t.gameObject.activeSelf && (AtDepth(pt,t.position.z)-t.position).magnitude<t.localScale.x*.8f)
            {
                t.gameObject.SetActive(false); sound.Effect(true); return;
            }
        }
        pending=true; tap=pt; tapAt=Time.time;
        tappedBall=Vector3.Distance(AtDepth(pt,ball.position.z),ball.position)<.204f;
        tappedBaby=caught;
    }

    void Controls()
    {
        if(Input.touchCount>0)
        {
            for(int i=0;i<Input.touchCount;i++)
            {
                var t=Input.GetTouch(i);
                if(t.phase==TouchPhase.Began && finger<0) { finger=t.fingerId; Down(t.position); }
                if(t.fingerId!=finger) continue;
                if(t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled)
                {
                    Up(t.position,t.phase==TouchPhase.Canceled); finger=-1;
                }
                else Drag(t.position);
            }
        }
        else
        {
            if(finger>=0) { Up(start,true); finger=-1; }
            Vector2 pt=Input.mousePosition;
            if(Input.GetMouseButtonDown(0)) Down(pt);
            if(Input.GetMouseButton(0)) Drag(pt);
            if(Input.GetMouseButtonUp(0)) Up(pt,false);
        }
        if(pending && Time.time-tapAt>=.305f && !pressed)
        {
            pending=false;
            if(air>0) return;
            if(tappedBall) { Kick(true); WalkTo(StandByBall(),true,true); }
            else if(tappedBaby) { if(Random.value<.47f) Play(Move.Oh,.78f); else Dance(); }
            else
            {
                Vector3 p=AtDepth(tap,0);
                if(p.y>1.55f) { Play(Move.Peek,1.2f); return; }
                float z=Mathf.Clamp(p.y*4.65f,-.67f,.67f);
                WalkTo(new Vector3(Mathf.Clamp(p.x,-Limit,Limit),0,z),true,false);
            }
        }
    }

    void Update()
    {
        float dt=Mathf.Min(Time.deltaTime,.05f);
        Controls();
        Think(dt);
        Toys(dt);
    }

    void OnApplicationFocus(bool focus)
    {
        if(!focus) { finger=-1; pressed=dragging=pending=false; }
    }

    void OnDestroy()
    {
        Destroy(glass); Destroy(rubber); Destroy(shade);
    }
}

using UnityEngine;
using static UnityEngine.Mathf;

internal sealed class DrakeFlight
{
    float yaw,speed,climb,phase,clock,effort,turn,roll,pitch,heave,fold,flare,turnLoad;
    float stepTime;
    Vector2 bell,angularSpeed;
    internal Vector3 Impact;
    internal float Bank=>roll;
    internal float Stroke=>phase;
    internal float Effort=>effort;

    static Transform Bone(string name,Transform joint,Vector3 local)
    {
        var bone=new GameObject(name).transform;
        bone.SetParent(joint,false);
        bone.localPosition=local;
        return bone;
    }

    // The bronze bell and the two gill fans share the head's draw. Bind by
    // emission order so facial hair and thin gill tissue can overlap freely.
    internal static void MountFace(Shape face,Transform parent,Vector3 neck,Material material,int bellStart,int gillsStart)
    {
        var head=Bone("Head",parent,neck);
        var bones=new[]{head,Bone("Bell",head,new(0,-.259f,.03f)),
            Bone("Left gills",head,new(-.123f,-.04f,0)),Bone("Right gills",head,new(.123f,-.04f,0))};
        var bind=new Matrix4x4[bones.Length];
        for(int j=0;j<bind.Length;j++)bind[j]=bones[j].worldToLocalMatrix*head.localToWorldMatrix;
        face.ShadeFolds();
        var mesh=face.Bake("Cantor");
        var points=mesh.vertices;
        mesh.SetUVs(1,points);
        var weights=new BoneWeight[points.Length];
        for(int j=0;j<points.Length;j++)
        {
            var p=points[j];
            bool gill=j>=gillsStart;
            float t=gill?SmoothStep(0,1,InverseLerp(.134f,.51f,Abs(p.x)-p.z*.37f)):j>=bellStart?1:0;
            weights[j]=new BoneWeight{boneIndex0=0,weight0=1-t,boneIndex1=gill?(p.x<0?2:3):1,weight1=t};
        }
        mesh.bindposes=bind;mesh.boneWeights=weights;
        var skin=head.gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh=mesh;skin.sharedMaterial=material;skin.bones=bones;skin.rootBone=head;
        skin.quality=SkinQuality.Bone2;
        var bounds=mesh.bounds;
        bounds.Expand(.61f);
        skin.localBounds=bounds;
    }

    // Skin veins, web and finger bones together. Keep the inner web attached
    // to the ribcage as the hand folds back against the slipstream.
    internal static void Mount(Shape wing,Transform parent,Material material,int side)
    {
        var shoulder=Bone("Wing",parent,new(.23f*side,1,0));
        var elbow=Bone("Elbow",shoulder,new(.46f*side,.22f,0));
        var wrist=Bone("Wrist",elbow,new(.509f*side,.497f,.13f));
        var tip=Bone("Fingers",wrist,new(.65f*side,-.08f,-.41f));
        var bones=new[]{shoulder,elbow,wrist,tip};
        var bind=new Matrix4x4[bones.Length];
        for(int i=0;i<bind.Length;i++)bind[i]=bones[i].worldToLocalMatrix*shoulder.localToWorldMatrix;
        var mesh=wing.Bake("Patagium");
        var vertices=mesh.vertices;
        // Use bind coordinates for pigment so veins stay on the web as it folds.
        mesh.SetUVs(1,vertices);
        var weights=new BoneWeight[vertices.Length];
        for(int j=0;j<vertices.Length;j++)
        {
            float x=Abs(vertices[j].x);
            float a=SmoothStep(0,1,InverseLerp(.18f,.7f,x));
            float b=SmoothStep(0,1,InverseLerp(.70f,1.26f,x));
            float c=SmoothStep(0,1,InverseLerp(1.31f,2.24f,x));
            weights[j]=new BoneWeight{boneIndex0=0,weight0=1-a,boneIndex1=1,weight1=a-b,
                boneIndex2=2,weight2=b-c,boneIndex3=3,weight3=c};
        }
        mesh.bindposes=bind;mesh.boneWeights=weights;
        var skin=shoulder.gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh=mesh;skin.sharedMaterial=material;skin.bones=bones;skin.rootBone=shoulder;
        skin.localBounds=new Bounds(new(.97f*side,0,-.48f),new(4.7f,5.8f,4.4f));
    }

    internal void Reset(float seed)
    {
        yaw=climb=turn=roll=pitch=fold=heave=flare=turnLoad=0;
        Impact=Vector3.zero;
        bell=angularSpeed=Vector2.zero;
        stepTime=0;
        speed=3.2f;clock=seed;phase=seed*1.71f;effort=.75f;
    }

    void Beat(float dt,float power,float tuck)
    {
        stepTime=Min(dt,.08f);
        clock+=dt;
        effort=MoveTowards(effort,power,dt*2.85f);
        fold=MoveTowards(fold,tuck,dt*3.1f);
        phase+=dt*(6.3f+3.1f*effort+.58f*Sin(clock*1.76f));
        heave=effort*(-.085f*Sin(phase-.55f)-.012f*Sin(2*phase));
    }

    void Throat(Transform head,float stroke,Vector3 impact)
    {
        // A 32 cm pendulum follows local apparent gravity. The change in
        // airflow on entering and exiting a dive carries the lip past rest.
        Vector3 down=head.InverseTransformDirection(Vector3.down);
        var target=new Vector2(Atan2(-down.z,-down.y)*Rad2Deg+speed*.67f-14*flare+6*stroke,
            Atan2(down.x,-down.y)*Rad2Deg-16*turnLoad);
        target+=new Vector2(impact.z,-impact.x)*24;
        angularSpeed+=((target-bell)*(9.81f/.32f)-angularSpeed*3.1f)*stepTime;
        bell=Vector2.ClampMagnitude(bell+angularSpeed*stepTime,37);
        head.GetChild(0).localRotation=Quaternion.Euler(bell.x,0,bell.y);
        for(int i=0;i<2;i++)
        {
            float side=i==0?-1:1;
            float spread=15*flare-19*fold+4*Sin(clock*3.13f+side*.48f)+4*stroke;
            head.GetChild(i+1).localRotation=Quaternion.Euler(5*stroke-3*side*turnLoad,
                -side*spread+5*turnLoad,side*spread*.29f);
        }
    }

    internal void Preview(Hunt.Mob m,float dt,bool action)
    {
        flare=MoveTowards(flare,m.windup>0?SmoothStep(0,1,m.tell*1.37f):0,dt*4);
        bool dive=m.attack>0;
        Beat(dt,dive?.04f:action?.94f:.46f,dive?.85f:0);
        roll=Sin(clock*1.5f)*(action?17:3);
        pitch=MoveTowards(pitch,dive?24:-17*flare,dt*104);
        m.root.position+=Vector3.up*(.059f*Sin(clock*2));
        m.root.rotation*=Quaternion.Euler(pitch+3*Sin(phase-.6f),0,roll);
        m.stride=phase;
    }

    internal void Pose(Hunt.Mob m,int i)
    {
        var joint=m.joints[i];
        var rest=m.bind[i];
        float side=Sign(rest.x);
        float hit=Time.time-m.lastHit;
        Vector3 impact=hit<.46f?Impact*(Sin(hit*17)*Exp(-hit*7)):Vector3.zero;
        joint.localPosition=rest+Vector3.up*heave+impact*.075f;
        // A quick power stroke and a longer recovery with a feathered wrist.
        float a=phase+.06f*side*Sin(clock*2.21f);
        float beat=Sin(a+.25f*Sin(a-PI));
        float recover=SmoothStep(0,1,Cos(a)*.71f+.42f)*effort;
        float feather=effort*Cos(a-.6f);
        // The bird draws its feet back on entry, then brings both talons
        // forward below the breast before banking away from the dive.
        float strike=m.attack>0?SmoothStep(0,1,InverseLerp(.15f,.42f,m.strikePhase))*
            (1-SmoothStep(0,1,InverseLerp(.72f,1,m.strikePhase))):0;
        switch(m.parts[i])
        {
            case "Wing":
                var elbow=joint.GetChild(0);var wrist=elbow.GetChild(0);var fingers=wrist.GetChild(0);
                // The inside hand spills air in the turn. Elbow, carpus and
                // the trailing fingers respond in succession to the load.
                float inside=Max(0,side*turnLoad);
                float stroke=effort*(1-.22f*inside);
                float check=inside*9+14*Max(0,-side*impact.x);
                joint.localRotation=Quaternion.Euler(4*feather-8*flare+impact.z*11,side*(7+18*fold+8*recover+check),
                    side*(-12+33*beat*stroke+2.8f*Sin(clock*2.6f)+7*flare)-roll*.12f);
                elbow.localRotation=Quaternion.Euler(0,side*(9*recover+8*fold-4*flare),
                    side*(10*Sin(a-.55f)*stroke+14*recover));
                wrist.localRotation=Quaternion.Euler(11*feather+9*flare,side*(17*recover+24*fold+check-8*flare),
                    side*(8*Sin(a-1.08f)*stroke-31*recover+5-4*inside));
                fingers.localRotation=Quaternion.Euler(5*feather+7*flare,side*(10*recover+9*fold+4*inside),
                    side*(-12*recover+10*Sin(a-1.53f)*stroke+3*Sin(clock*2.78f)-5*flare));
                break;
            case "Head":
                joint.localRotation=Quaternion.Euler(m.gaze-pitch*.72f-3*feather-14*flare+impact.z*24,
                    Clamp(turn*.17f,-19,19)+18*impact.x,-roll*.72f);
                Throat(joint,Sin(a-.91f)*effort,impact);
                break;
            case "Talon":
                joint.localRotation=Quaternion.Euler(-18+6*feather+48*fold-109*strike+5*side*turnLoad,
                    side*(9-7*strike),side*(4+12*strike));
                break;
            case "Rudder":
                joint.localRotation=Quaternion.Euler(7*Sin(a-1.4f)*effort-pitch*.38f-13*flare+10*strike,
                    -turnLoad*24+8*Sin(clock*2.82f),roll*.29f);
                break;
            default:joint.localRotation=Quaternion.identity;break;
        }
    }

    internal void Fly(Hunt.Mob m,Vector3 player,float dt,bool hunting)
    {
        var p=m.root.position;
        dt=Min(dt,.08f);
        float rate=m.ice>0?1-.64f*m.ControlFactor:1;
        float step=dt*rate;
        var radial=Vector3.ProjectOnPlane(p-(hunting?player:m.home),Vector3.up);
        float range=radial.magnitude;
        float radius=(hunting?7.9f:6.4f)+1.25f*Sin(clock*.76f);
        float sense=Sin(m.home.z*.73f)>0?1:-1;
        var outward=range>.1f?radial/range:Vector3.forward;
        var tangent=Vector3.Cross(Vector3.up,outward)*sense;
        var forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
        var desired=(tangent+outward*Clamp((radius-range)*.45f,-3,2)).normalized;
        bool swoop=m.attack>0, flaring=m.windup>0;
        if(swoop || flaring)desired=m.course;
        int mask=Physics.DefaultRaycastLayers & ~(1<<12);
        float ahead=Max(3,speed*.78f);
        bool obstacle=Physics.SphereCast(m.Center,.76f,forward,out var wall,ahead,mask,QueryTriggerInteraction.Ignore);
        if(obstacle)
        {
            var away=Vector3.ProjectOnPlane(wall.normal,Vector3.up);
            desired=(away*1.6f+Vector3.Cross(Vector3.up,away)*sense).normalized;
        }
        if(p.x<Marches.West+10 || p.x>Marches.East-10 || p.z<Marches.South+12 || p.z>Marches.North-9)
            desired=(desired+Vector3.ProjectOnPlane(m.home-p,Vector3.up).normalized*2).normalized;
        float error=DeltaAngle(yaw,Atan2(desired.x,desired.z)*Rad2Deg);
        float limit=swoop?44:flaring?154:106;
        turn=MoveTowards(turn,Clamp(error*3.5f,-limit,limit),step*243);
        turnLoad=Lerp(turnLoad,Clamp(turn/92,-1,1),1-Exp(-6*step));
        flare=MoveTowards(flare,flaring?SmoothStep(0,1,m.tell*1.37f):0,step*4);
        yaw+=turn*step;
        forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
        float cruise=hunting?5.8f:4.35f;
        float wanted=obstacle?2.1f:swoop?12.5f:flaring?3.6f:cruise+.64f*Sin(clock*1.36f);
        speed=MoveTowards(speed,m.stun>0?1:wanted,step*(swoop?16:5));
        var future=p+forward*Min(4,speed*.64f);
        float floor=Marches.Height(p.x,p.z);
        float grade=Marches.Height(future.x,future.z);
        float clearance=2.35f+.58f*Sin(clock*1.22f)+.28f*Sin(clock*2.04f);
        if(flaring)clearance=3.25f;
        if(swoop)clearance=.45f;
        float altitude=Max(floor,grade)+clearance+(obstacle?2.7f:0);
        float lift=Clamp((altitude-p.y)*(swoop?5:2.35f),-6.5f,4.6f);
        climb=MoveTowards(climb,lift,(swoop?24:11)*step);
        var velocity=(forward*speed+Vector3.up*climb)*rate+m.drift;
        m.drift=Vector3.MoveTowards(m.drift,Vector3.zero,dt*6);
        var shift=velocity*dt;
        if(Physics.SphereCast(m.Center,.51f,shift.normalized,out var block,shift.magnitude+.04f,mask,QueryTriggerInteraction.Ignore))
            shift=shift.normalized*Max(0,block.distance-.04f);
        p+=shift;
        p.x=Clamp(p.x,Marches.West+4,Marches.East-4);
        p.z=Clamp(p.z,Marches.South+4,Marches.North-4);
        p.y=Max(Marches.Height(p.x,p.z)+.27f,p.y);
        // Coordinated turns bank with lateral acceleration. Pitch follows climb.
        float bank=-Atan2(speed*turn*Deg2Rad,9.81f)*Rad2Deg;
        float rise=-Atan2(climb,Max(3,speed))*Rad2Deg;
        roll=Lerp(roll,Clamp(bank,-43,43),1-Exp(-5.7f*step));
        pitch=Lerp(pitch,Clamp(rise,-28,32),1-Exp(-5.2f*step));
        float power=Clamp01(.4f+.8f*Sin(clock*1.68f)+climb*.32f+Abs(turn)*.002f);
        Beat(step,swoop?.04f:flaring?1:power,swoop?.85f:0);
        m.stride=phase;
        m.gaze=Lerp(m.gaze,hunting?Clamp(Atan2(p.y-player.y,range)*Rad2Deg,0,28):0,1-Exp(-4*dt));
        m.root.SetPositionAndRotation(p,Quaternion.Euler(pitch+effort*2.6f*Sin(phase-.3f),yaw,roll));
    }
}

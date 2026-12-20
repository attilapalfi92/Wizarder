using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Wizard
{
    const float Thigh=.433f, Shin=.430f, Sole=.101f, HipRest=.952f;
    // Bind all embroidery in garment space so studs and seams move with
    // the fabric. The belt and ribs can rotate independently, and each
    // tail has a free end beyond the portion displaced by the thigh.
    readonly Transform[] panels=new Transform[6];

    void BindSkin(Mesh mesh,Transform garment,Transform origin,Transform[] bones,BoneWeight[] weights,Bounds bounds)
    {
        var bind=new Matrix4x4[bones.Length];
        for(int j=0;j<bind.Length;j++)bind[j]=bones[j].worldToLocalMatrix*garment.localToWorldMatrix;
        mesh.bindposes=bind;
        mesh.boneWeights=weights;
        var skin=garment.gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh=mesh;
        skin.sharedMaterial=material;
        skin.bones=bones;
        skin.rootBone=origin;
        // The Archive can pose and render several times before the next
        // Update. Keep clothing on the current pose each time.
        skin.forceMatrixRecalculationPerRender=true;
        skin.localBounds=bounds;
    }

    void BindGlove(Mesh mesh,int i)
    {
        static Transform Joint(Transform parent,Vector3 at,string name)
        {
            var bone=new GameObject(name).transform;
            bone.SetParent(parent,false);
            bone.localPosition=at;
            return bone;
        }
        var elbow=elbows[i]=Joint(arms[i],Vector3.down*.304f,"Forearm");
        // Both hands pivot at the carpus. The staff belongs to the palm
        // beyond that joint, so a thrust can clear the flared cuff.
        var wrist=wrists[i]=Joint(elbow,Vector3.down*Forearm,"Wrist");
        Transform[] bones;
        if(i==0)
        {
            knuckles=Joint(wrist,new(-.018f,-.055f,0),"Knuckles");
            fingertips=Joint(knuckles,new(.005f,-.04f,0),"Finger joints");
            pointer=Joint(wrist,new(-.018f,-.055f,.031f),"Index");
            pointerTip=Joint(pointer,new(.005f,-.04f,.012f),"Index tip");
            thumb=Joint(wrist,new(.023f,-.025f,.034f),"Thumb");
            bones=new[]{elbow,wrist,knuckles,fingertips,pointer,pointerTip,thumb};
        }
        else bones=new[]{elbow,wrist};
        var points=mesh.vertices;
        var weights=new BoneWeight[points.Length];
        for(int n=0;n<points.Length;n++)
        {
            var p=points[n];
            float hand=i==0?Smooth(InverseLerp(-.278f,-.312f,p.y)):
                Smooth(InverseLerp(-.253f,-.288f,p.y));
            if(i==1 && p.y>-.283f && p.x*p.x+p.z*p.z>.049f*.049f)hand=0;
            var w=new BoneWeight{boneIndex0=0,weight0=1-hand,boneIndex1=1,weight1=hand};
            if(i==0 && p.z>.038f && p.x>.022f && p.y<-.299f)
            {
                w.weight2=Smooth(InverseLerp(-.299f,-.322f,p.y));
                w.weight1=1-w.weight0-w.weight2;
                w.boneIndex2=6;
            }
            else if(i==0 && p.y<-.322f)
            {
                float bend=Smooth(InverseLerp(-.322f,-.346f,p.y));
                float tip=Smooth(InverseLerp(-.355f,-.376f,p.y));
                w.weight1=1-bend;
                int finger=p.z>Lerp(.021f,.034f,InverseLerp(-.326f,-.4f,p.y))?4:2;
                w.boneIndex2=finger;w.weight2=bend-tip;
                w.boneIndex3=finger+1;w.weight3=tip;
            }
            weights[n]=w;
        }
        if(i==1)OpenGlove(mesh);
        BindSkin(mesh,elbow,elbow,bones,weights,new Bounds(Vector3.down*.21f,Vector3.one*.54f));
        if(i==1)restGlove=elbow.GetComponent<SkinnedMeshRenderer>();
    }

    void BindCoat()
    {
        var cloth=new Shape();
        Doublet(cloth);
        Gorget(cloth);
        CoatTails(cloth);
        var mesh=cloth.Bake("Fitted riding coat");
        var skirt=new GameObject(mesh.name).transform;
        skirt.SetParent(root,false);
        skirt.localPosition=torso.localPosition;
        var bones=new Transform[8];
        bones[0]=waist;
        bones[7]=torso;
        for(int j=0;j<panels.Length;j++)
        {
            var panel=new GameObject(j<2?"Front hem":j<4?"Back hem":"Tail").transform;
            panel.SetParent(root,false);
            panel.localPosition=legs[j%2].localPosition;
            panels[j]=bones[1+j]=panel;
        }
        var points=mesh.vertices;
        var weights=new BoneWeight[points.Length];
        for(int i=0;i<weights.Length;i++)
        {
            var p=points[i];
            if(p.y>0)
            {
                float spine=Smooth(InverseLerp(.042f,.308f,p.y));
                weights[i]=new BoneWeight{boneIndex0=0,weight0=1-spine,boneIndex1=7,weight1=spine};
                continue;
            }
            int side=p.x>0?1:0;
            float drape=Smooth(InverseLerp(0,-.097f,p.y));
            float front=Smooth(InverseLerp(-.081f,.053f,p.z));
            float tail=Smooth(InverseLerp(-.219f,-.555f,p.y));
            weights[i]=new BoneWeight{
                boneIndex0=0,weight0=1-drape,
                boneIndex1=1+side,weight1=drape*front,
                boneIndex2=3+side,weight2=drape*(1-front)*(1-tail),
                boneIndex3=5+side,weight3=drape*(1-front)*tail};
        }
        SeatedTrain(mesh);
        BindSkin(mesh,skirt,root,bones,weights,new Bounds(Vector3.up*.9f,new Vector3(2.08f,1.88f,2.08f)));
        restCoat=skirt.GetComponent<SkinnedMeshRenderer>();
    }

    void Drape(float settle)
    {
        float yaw=gait.heading+gait.Swing*6-5*gait.turn;
        var face=Quaternion.Euler(0,yaw,0);
        float drag=Evade*Max(-.17f,bound.local.z);
        for(int k=0;k<2;k++)
        {
            var leg=Quaternion.Inverse(face)*legs[k].localRotation*Vector3.down;
            float bend=Atan2(-leg.z,-leg.y)*Rad2Deg;
            float flare=Asin(Clamp(leg.x,-.6f,.6f))*Rad2Deg;
            float side=k*2-1;
            float wave=Sin(Tau*(gait.phase-.14f)+k*PI);
            panels[k].localPosition=panels[k+2].localPosition=legs[k].localPosition;
            panels[k].localRotation=face*Quaternion.Euler(Clamp(bend*.94f-3,-66,-2),side*2,flare*.94f);
            float billow=Sin(Time.time*2.5f+k)+.42f*Sin(Time.time*4.1f+1.9f*k);
            float sweep=gait.sweep*(8+4*gait.run)+Evade*bound.local.x*10;
            float clear=Max(4,bend*.78f);
            panels[k+2].localRotation=face*Quaternion.Euler(clear+gait.trail*.58f+
                settle*8+1.3f*billow+drag*11,-sweep,flare*.71f-.49f*sweep);
            panels[k+4].localPosition=legs[k].localPosition;
            panels[k+4].localRotation=face*Quaternion.Euler(3+clear*.42f+gait.trail+
                5*wave*gait.pace+settle*14+2.3f*billow+drag*18,-sweep*1.35f,
                flare*.41f-.71f*sweep+side*gait.pace*(4+wave));
        }
    }

    struct Gait
    {
        public float phase,pace,jog,run,length,stance,heading,fall,landing,airTime;
        public Vector3 direction,delta;
        public bool backward,tracking,stepping,settling;
        public int lead,anchor;
        public float yaw,turn,turnPhase,braking,replant,reverse,trail,sweep;
        public float dt,hipY,brace;
        public bool heightKnown,nearFloor;
        // The pelvis reaches its forward limit just before the heel lands.
        public float Swing=>Cos(Tau*(phase+.038f))*pace*(1-2*reverse);
    }
    struct Foot
    {
        public Vector3 support,ankle,hip;
        public Quaternion rotation;
        public bool locked,placed;
        public float twist,rise,floor,grade;
        public Placement stride,stop;
    }
    struct Placement
    {
        public Vector3 offset;
        public Quaternion heading;
        public float pitch,lift;
    }
    Gait gait;
    readonly Foot[] feet=new Foot[2];

    // A dodge is one bounding step. Its air time and leading foot are
    // independent of the run cycle and of subsequent camera turns.
    struct Bound
    {
        public Vector3 travel,local;
        public float phase,weight;
        public bool active;
        public int lead;
        public float Air=>Smooth((phase-.1f)/.32f)*Smooth((.87f-phase)/.32f);
    }
    Bound bound;
    internal void Dash(float phase,Vector3 direction)
    {
        if(phase<0)
        {
            bound.active=false;
            return;
        }
        if(!bound.active)
        {
            var local=root.InverseTransformDirection(direction);
            bound.travel=direction.normalized;
            bound.lead=Abs(local.x)>.24f?(local.x>0?1:0):gait.phase<.5f?1:0;
        }
        bound.active=true;
        bound.phase=Clamp01(phase);
        bound.weight=Smooth(bound.phase/.31f);
    }

    internal float Phase=>gait.phase;
    internal bool NearGround=>gait.nearFloor;
    internal float HipHeight=>(legs[0].localPosition.y+legs[1].localPosition.y)*.5f;
    internal bool AtRest=>gait.pace==0 && gait.heading==0 && gait.fall==0 && !gait.settling && !bound.active;
    internal float PivotLift(int k)=>feet[k].rise;
    internal bool ContactError(out float error)
    {
        error=0;
        bool planted=false;
        for(int k=0;k<2;k++)
        {
            if(!feet[k].locked)continue;
            planted=true;
            error=Max(error,Vector3.Distance(shoes[k].position,root.TransformPoint(feet[k].ankle)));
        }
        return planted;
    }

    // Keep both shoes in place for a small look-around. For a larger turn,
    // replant the leading foot first and transfer the weight before the other.
    void Pivot(float yaw,float dt,bool moving)
    {
        float delta=gait.tracking?DeltaAngle(gait.yaw,yaw):0;
        gait.tracking=true;
        gait.yaw=yaw;
        gait.turn=Lerp(gait.turn,Clamp(delta/(240*dt),-1,1),1-Exp(-12*dt));
        for(int k=0;k<2;k++)
        {
            ref var foot=ref feet[k];
            foot.twist=moving?MoveTowards(foot.twist,0,dt*425):Clamp(foot.twist-delta,-60,60);
            foot.rise=MoveTowards(foot.rise,0,dt*.46f);
        }
        if(moving)
        {
            gait.stepping=false;
            return;
        }
        if(!gait.stepping)
        {
            float total=feet[0].twist+feet[1].twist;
            if(Abs(total)<52 && Abs(feet[0].twist-feet[1].twist)<17)return;
            gait.lead=Abs(feet[0].twist-feet[1].twist)>12?
                (Abs(feet[0].twist)>Abs(feet[1].twist)?0:1):(total<0?1:0);
            gait.stepping=true;
            gait.turnPhase=0;
        }
        ref var step=ref feet[gait.lead];
        float before=Smooth(gait.turnPhase);
        gait.turnPhase=Min(1,gait.turnPhase+dt*6.3f);
        step.twist*= (1-Smooth(gait.turnPhase))/Max(.0001f,1-before);
        step.rise=.059f*Sin(PI*gait.turnPhase);
        if(gait.turnPhase>=1)gait.stepping=false;
    }

    // Advance once per controller move. Orbiting the camera
    // or recomputing a shot can pose the same instant several times.
    public void Advance(Vector3 delta,float yaw,float dt,bool grounded)
    {
        if(dt<=0)return;
        gait.dt=dt;
        gait.delta=delta;
        float verticalSpeed=delta.y/dt;
        delta.y=0;
        float distance=delta.magnitude;
        float speed=Min(10,distance/dt);
        float active=SmoothStep(0,1,InverseLerp(.075f,1.24f,speed));
        // SimpleMove can briefly leave the floor while running down a grade.
        // Consult the last sole probes and require a sustained drop before
        // folding the knees. A missing contact must never freeze a stride.
        bool supported=grounded || gait.nearFloor && Abs(verticalSpeed)<Max(3.1f,speed*1.1f);
        gait.airTime=supported?0:gait.airTime+dt;
        bool falling=gait.airTime>.11f;
        if(!bound.active)
        {
            bound.phase=1;
            bound.weight=MoveTowards(bound.weight,0,dt*8.6f);
        }
        var inverse=Quaternion.Euler(0,-yaw,0);
        bound.local=inverse*bound.travel;
        if(gait.tracking)
        {
            // Casting turns the chest up to 1350 degrees per second without
            // changing a held course. Keep the feet in their previous world
            // frame until the next step, just as we do the direction.
            float turn=DeltaAngle(yaw,gait.yaw);
            gait.direction=Quaternion.Euler(0,turn,0)*gait.direction;
            if(active>=.01f && bound.weight<.08f)gait.heading+=turn*gait.pace;
        }
        // Let the shoulders decelerate after the controller stops. Rotate
        // the feet back to neutral while the passing foot is still clear.
        bool stopping=active<.01f && gait.pace>.01f;
        bool rotating=gait.tracking && Abs(DeltaAngle(yaw,gait.yaw))>2;
        if(active>=.01f || rotating || falling || bound.active)gait.settling=false;
        else if(stopping && !gait.settling && feet[0].placed)
        {
            gait.settling=true;
            gait.replant=0;
            gait.anchor=bound.weight>.2f?bound.lead:feet[0].stride.lift<feet[1].stride.lift?0:1;
            for(int k=0;k<2;k++)feet[k].stop=feet[k].stride;
        }
        if(gait.settling)
        {
            gait.replant=Min(1,gait.replant+dt*4.5f);
            if(gait.replant>=1)gait.settling=false;
        }
        Pivot(yaw,dt,active>.01f || falling || bound.active || gait.settling);
        gait.braking=MoveTowards(gait.braking,stopping?1:0,dt*(stopping?10:6));
        if(supported && gait.fall>.35f)gait.landing=gait.fall;
        gait.fall=MoveTowards(gait.fall,falling?1:0,dt*6);
        gait.landing=MoveTowards(gait.landing,0,dt*4.8f);
        if(active>0)
        {
            var course=inverse*(delta/distance);
            float speedBand=InverseLerp(4,8.7f,speed);
            if(gait.pace==0)
            {
                gait.phase=.19f;
                gait.direction=course;
                gait.run=speedBand;
                gait.jog=Smooth(speed/3.9f);
                gait.backward=course.z<-.13f;
                gait.reverse=gait.backward?1:0;
            }
            gait.direction=Vector3.MoveTowards(gait.direction,course,dt*14);
            // Change lead shortly beyond a sideways run. A little hysteresis
            // keeps a steady strafe from swapping forward and reverse poses.
            gait.backward=gait.direction.z<(gait.backward?-.02f:-.13f);
            gait.reverse=MoveTowards(gait.reverse,gait.backward?1:0,dt*7);
            gait.run=MoveTowards(gait.run,speedBand,dt*6.5f);
            gait.jog=MoveTowards(gait.jog,Smooth(speed/3.9f),dt*7);
            // Keep the distance spent on the ground close to one leg
            // length, even while changing from jog to sprint mid-stride.
            gait.length=Lerp(1.27f,2.43f,gait.jog)+2.03f*gait.run;
            gait.stance=(.69f+.129f*gait.jog+.06f*gait.run)/gait.length;
            // Meet the ground with the leading foot just as the dodge slows.
            // Advance the hidden cycle from there, ready to run out of a dash.
            if(bound.active && bound.phase>=.54f && bound.phase<.83f)
                gait.phase=Repeat(bound.lead*.5f+(bound.phase-.83f)*.7f,1);
            else gait.phase=Repeat(gait.phase+distance/gait.length*(1-.72f*gait.fall),1);
        }
        gait.pace=MoveTowards(gait.pace,active,dt*(active>gait.pace?9:6));
        // The free corners of the train coast a short way after a stop
        // or change of direction. A backwards bound lets the fabric fall
        // against the moving thigh instead of streaming ahead of it.
        float follow=1-Exp(-10*dt);
        var wind=Quaternion.Euler(0,-gait.heading,0)*gait.direction;
        gait.trail=Lerp(gait.trail,(9+11*gait.run)*gait.pace*Max(.14f,wind.z),follow);
        gait.sweep=Lerp(gait.sweep,gait.turn+.38f*gait.direction.x*gait.pace,follow);
        if(gait.pace==0)gait.run=0;
        var face=gait.backward?-gait.direction:gait.direction;
        const float maxTurn=78;
        float heading=Clamp(Atan2(face.x,Max(.08f,face.z))*Rad2Deg,-maxTurn,maxTurn)*gait.pace
            +.5f*(feet[0].twist+feet[1].twist);
        heading=Lerp(heading,22*bound.local.x,bound.weight);
        gait.heading=Clamp(MoveTowards(gait.heading,heading,dt*585),-maxTurn,maxTurn);
    }

    static float Smooth(float x)=>SmoothStep(0,1,x);

    // Relative foot speed equals negative ground speed at both ends of the
    // swing. Between these points the heel folds behind the moving pelvis,
    // the knee leads, and the lower leg unfolds for the next ground contact.
    static float Recovery(float u,float back,float front,float length,float run,float jog)
    {
        const float fold=.21f, extend=.85f;
        float rear=back+.025f+.072f*jog+.13f*run;
        float lead=front+.025f+.026f*jog+.029f*run;
        if(u<fold)
        {
            float t=u/fold;
            return -Lerp(back,rear,Smooth(t))-length*u*(1-t)*(1-t);
        }
        if(u>extend)
        {
            float t=(u-extend)/(1-extend);
            return Lerp(lead,front,Smooth(t))+length*(1-u)*t*t;
        }
        return Lerp(-rear,lead,Smooth((u-fold)/(extend-fold)));
    }

    void Step(int k,float brace,bool terrain)
    {
        ref var foot=ref feet[k];
        float side=k*2-1,pace=gait.pace;
        float phase=Repeat(gait.phase+.5f*k,1);
        float stance=Max(.18f,gait.stance);
        bool contact=phase<stance;
        float u=contact?phase/stance:(phase-stance)/(1-stance);
        float planted=stance*gait.length;
        float front=planted*Lerp(.455f,.392f,gait.jog),back=planted-front;
        float Travel(float t)=>contact?front-t*planted:
            Recovery(t,back,front,gait.length-planted,gait.run,gait.jog);
        float reach=Lerp(Travel(u),-Travel(1-u),gait.reverse);
        float toe=24+6*gait.jog+13*gait.run,heel=14-4*gait.jog-5*gait.run;
        float Roll(float t)=>contact?toe*Smooth((t-.58f)/.42f)-heel*(1-Smooth(t/.29f)):
            Lerp(toe,34+24*gait.jog+15*gait.run,Smooth(t/.235f))*(1-Smooth((t-.235f)/.52f))
            -heel*Smooth((t-.67f)/.23f);
        float pitch=Lerp(Roll(u),Roll(1-u),gait.reverse)*pace;
        float Heel(float t)=>t<.316f?Smooth(t/.316f):Smooth((1-t)/.684f);
        float lift=contact?0:Lerp(Heel(u),Heel(1-u),gait.reverse)*(.044f+.098f*gait.jog+.169f*gait.run);
        float flight=gait.fall;
        lift=pace*lift+flight*(.083f+.032f*side)+foot.rise;

        // Plant the back foot. Only the front foot takes a step to brace a
        // standing cast. It stays there through the downbeat and any repeats.
        float reachStep=k==0?0:Smooth(brace);
        if(k==1)lift+=Sin(PI*brace)*.049f*(1-pace);
        float width=Lerp(.121f+.064f*reachStep,.066f+.066f*Abs(gait.direction.x)+.029f*flight,pace);
        float angle=gait.heading+.5f*(foot.twist-feet[1-k].twist);
        var facing=Quaternion.Euler(0,angle,0);
        var offset=facing*new Vector3(side*width,0,side*(1-pace)*(.062f+.114f*reachStep));
        offset+=gait.direction*(reach*pace);
        // While the pelvis turns through a reversal, travel can run across
        // the stance. Keep each boot on its own side of the hips. Ease into
        // the limit over the last two centimetres to avoid snapping sideways.
        var across=facing*Vector3.right*side;
        float crossing=Max(0,.074f-Vector3.Dot(offset,across));
        offset+=across*(crossing<.022f?crossing*crossing/.044f:crossing-.011f);
        var heading=Quaternion.Euler(0,angle+side*Lerp(11,4,pace),0);
        if(bound.weight>0)
        {
            float t=bound.phase,w=bound.weight;
            bool leading=k==bound.lead;
            float spread=Abs(bound.local.x);
            // Extend the rear leg at take-off. The leading knee rises first,
            // then its heel reaches ahead to absorb the returning weight.
            float thrust=Smooth((t-.035f)/.38f);
            float land=Smooth((t-.84f)/.16f);
            float stride=leading?.092f+.307f*Smooth((t-.23f)/.51f)-.207f*land:
                -.08f-.331f*thrust+.204f*Smooth((t-.56f)/.44f);
            var target=bound.local*(stride*(1-.28f*spread))+Vector3.right*(.109f*side);
            // A fast turn can carry a fixed world-space bound across the
            // facing axis. Keep the take-off leg on its side of the hips
            // and fold the excess reach into a fore/aft stagger.
            float crossed=Max(0,.077f-target.x*side);
            target.x+=side*crossed;
            target.z+=(leading?1:-1)*.093f*Smooth(crossed/.18f);
            float arc=leading?Smooth(t/.4f)*Smooth((.845f-t)/.46f):
                Smooth((t-.14f)/.45f)*Smooth((1.05f-t)/.43f);
            lift=Lerp(lift,arc*(leading?.225f:.137f)+flight*.065f,w);
            offset=Vector3.Lerp(offset,target,w);
            float kick=leading?-13*arc:48*arc;
            pitch=Lerp(pitch,kick*bound.local.z+9*arc*spread,w);
            heading=Quaternion.Slerp(heading,Quaternion.Euler(0,side*12+bound.local.x*(leading?34:4),0),w);
        }
        if(gait.settling)
        {
            // Keep the landing foot down while the other comes home.
            // A stop must not reveal the mid-air run pose hidden by a dash.
            bool anchor=k==gait.anchor;
            float recover=anchor?Smooth((gait.replant-.49f)/.51f):Smooth(gait.replant/.49f);
            float drop=anchor?Smooth(gait.replant/.27f):recover;
            var home=Quaternion.Euler(0,foot.twist,0);
            var landing=home*new Vector3(side*(.121f+.064f*reachStep),0,side*(.062f+.114f*reachStep));
            offset=Vector3.Lerp(foot.stop.offset,landing,recover);
            float distance=Vector3.Distance(foot.stop.offset,landing);
            lift=(1-drop)*foot.stop.lift+Sin(PI*recover)*Min(.045f,distance*.29f);
            pitch=(1-drop)*foot.stop.pitch;
            heading=Quaternion.Slerp(foot.stop.heading,home*Quaternion.Euler(0,side*11,0),recover);
        }
        foot.placed=true;
        foot.stride=new Placement{offset=offset,heading=heading,lift=lift,pitch=pitch};

        // Anchor contact in the world through turns and speed changes. Release
        // the anchor if the step would overextend during a sudden reversal.
        var world=root.TransformPoint(offset);
        bool plant=contact && pace>.97f && flight<.05f && bound.weight<.08f;
        if(plant && foot.locked)
        {
            var error=foot.support-world;
            error.y=0;
            if(error.sqrMagnitude<.105f*.105f)world+=error;
            else plant=false;
        }
        foot.locked=plant;
        foot.support=world;
        float floor=0;
        foot.grade=0;
        var slope=Quaternion.identity;
        if(terrain && Physics.Raycast(world+Vector3.up*.35f,Vector3.down,out var ground,.78f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && ground.normal.y>.62f)
        {
            gait.nearFloor|=ground.point.y-world.y>-.163f;
            foot.grade=-(ground.normal.x*gait.delta.x+ground.normal.z*gait.delta.z)/ground.normal.y;
            floor=Clamp(ground.point.y-world.y,-.21f,.205f)*(1-flight);
            var normal=root.InverseTransformDirection(ground.normal);
            slope=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(Vector3.up,normal),1-Smooth(lift*6));
        }
        foot.floor=floor;
        offset=root.InverseTransformPoint(world);
        // Rotate about the part of the sole touching the ground, not the ankle.
        var pivot=new Vector3(0,-Sole,pitch>0?.178f:-.054f);
        var roll=Quaternion.Euler(pitch,0,0);
        foot.rotation=slope*heading*roll;
        foot.ankle=offset+Vector3.up*(floor+lift)+slope*heading*(pivot-roll*pivot+Vector3.up*Sole);
    }

    Vector3 PlantFeet(Stroke cue,float attack,bool terrain)
    {
        float pace=gait.pace;
        bool holding=(cue.weight>.045f || attack>.035f) && bound.weight<.08f;
        float brace=holding?1:0;
        gait.brace=terrain || studyTime>=0?
            MoveTowards(gait.brace,brace,(holding?6.8f:5.75f)*gait.dt):brace;
        float transfer=cue.weight*(1-pace)*Lerp(-1,1,cue.accent);
        // Take the weight on the outside hip, step through the cut and
        // catch it on the opposite side. The next cut starts on that leg.
        float sweep=attack>0?Vesper.Sweep(CutProgress):0;
        float blade=attack*(1-pace);
        float cross=blade*(Cut==1 || Cut==3?-1:1)*(1-2*sweep);
        float thrust=blade*Sin(PI*sweep);
        float weight=-Cos(Tau*(gait.phase-.5f*gait.stance))*pace;
        weight=Lerp(weight,(bound.lead*2-1)*Lerp(-1,1,Smooth(bound.phase)),bound.weight);
        weight+=(feet[0].rise-feet[1].rise)*11;
        float load=Cos(2*Tau*(gait.phase-.5f*gait.stance+.014f));
        float bounce=(.017f+.01f*gait.jog+.01f*gait.run)*load;
        float height=Lerp(HipRest,.919f-.02f*gait.jog-.015f*gait.run-bounce,pace)
            -cue.weight*cue.compression*(1-.54f*pace)-.016f*attack-.076f*gait.landing-.028f*gait.braking
            -.26f*(feet[0].rise+feet[1].rise)-.032f*Flinch
            -.019f*blade-(Cut==3?.048f:.027f)*thrust;
        height=Lerp(height,.737f+.056f*bound.Air-.049f*Bell((bound.phase-.89f)*9),bound.weight);
        var pelvis=Quaternion.Euler(0,gait.heading+gait.Swing*(7+gait.run)*(1-bound.weight)+9*cross,weight*3);
        var shift=Quaternion.Euler(0,gait.heading,0)*Vector3.right*(weight*(.03f-.012f*gait.jog));
        shift+=new Vector3(.029f*transfer+.034f*cross,0,.044f*transfer+.047f*thrust);
        gait.nearFloor=false;
        Step(0,gait.brace,terrain);
        Step(1,gait.brace,terrain);
        // The controller rides slightly above the contact surface. Carry the
        // same clearance into the aerial phase to prevent a hop at toe-off.
        height+=(feet[0].floor+feet[1].floor)*.5f;
        for(int k=0;k<2;k++)
        {
            ref var foot=ref feet[k];
            foot.hip=shift+pelvis*new Vector3((2*k-1)*.088f,0,0);
            // Lower the pelvis only as much as needed to reach the lower foot.
            var span=foot.ankle-foot.hip;
            float reach=Thigh+Shin-.002f;
            float limit=span.y+Sqrt(Max(0,reach*reach-span.x*span.x-span.z*span.z));
            // A passing foot can lift further. Only supporting feet may
            // pull the body down when crossing an uneven surface.
            if(foot.locked || pace<.97f)height=Min(height,Max(.69f,limit));
            else
            {
                // Round off extension before the knee would lock straight.
                // Zero angular velocity at the limit avoids a one-frame snap.
                const float soften=.042f;
                float excess=Max(0,height-limit+soften);
                feet[k].ankle.y+=excess<2*soften?excess*excess/(4*soften):excess-soften;
            }
        }
        // Limit jolts from steps relative to the grade. A fixed vertical
        // speed cap alone leaves the hips behind on a steep sprint or fall.
        float y=root.position.y;
        if(gait.heightKnown && Abs(y+height-gait.hipY)<.45f)
        {
            float grade=Abs(feet[0].grade+feet[1].grade)*.5f;
            float travel=Max(grade,Abs(gait.delta.y)*gait.fall);
            float limit=Max(2.05f*gait.dt,travel+1.12f*gait.dt);
            height=MoveTowards(gait.hipY,y+height,limit)-y;
        }
        gait.hipY=y+height;
        gait.heightKnown=terrain;
        // Re-aiming at the same instant must not integrate a second time.
        gait.dt=0;
        gait.delta=default;
        for(int k=0;k<2;k++)
        {
            var foot=feet[k];
            var hip=foot.hip+Vector3.up*height;
            var axis=foot.ankle-hip;
            float distance=Clamp(axis.magnitude,.12f,Thigh+Shin-.0001f);
            axis.Normalize();
            // The knee tracks the toes in the travel plane. The law of cosines
            // preserves both bone lengths even on a deeply flexed passing leg.
            var pole=Quaternion.Euler(0,gait.heading+(2*k-1)*(9+gait.brace*7),0)*Vector3.forward;
            var bend=Vector3.ProjectOnPlane(pole,axis).normalized;
            float along=(Thigh*Thigh-Shin*Shin+distance*distance)/(2*distance);
            var upper=axis*along+bend*Sqrt(Max(0,Thigh*Thigh-along*along));
            var lower=axis*distance-upper;
            var right=Vector3.Cross(bend,axis);
            legs[k].localPosition=hip;
            legs[k].localRotation=Quaternion.LookRotation(Vector3.Cross(right,-upper),-upper);
            boots[k].rotation=root.rotation*Quaternion.LookRotation(Vector3.Cross(right,-lower),-lower);
            shoes[k].rotation=root.rotation*foot.rotation;
        }
        return shift+Vector3.up*height;
    }
}

public sealed partial class Courtyard
{
    // SimpleMove's first gravity step is too short to follow even modest
    // downhill grades at sprint speed. Retain its collision response and
    // free fall, but follow a walkable surface by one step from support.
    void MoveWizard(Vector3 velocity)
    {
        bool supported=walker.isGrounded || mage.NearGround;
        var previous=walker.transform.position;
        velocity=NoriaDrive.SafeStroke(previous,walker,velocity);
        if(walker.SimpleMove(velocity) || !supported)return;
        var moved=walker.transform.position-previous;
        moved.y=0;
        if(moved.sqrMagnitude<.000001f)return;
        float angle=Min(67,walker.slopeLimit)*Deg2Rad;
        float reach=walker.stepOffset+Tan(angle)*moved.magnitude;
        var from=walker.transform.position+Vector3.up*.35f;
        if(!Physics.Raycast(from,Vector3.down,out var hit,.35f+reach,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.normal.y<Cos(angle))return;
        float grade=Max(0,Vector3.Dot(moved,hit.normal)/hit.normal.y);
        // A ledge ending in a flat floor is not a slope. Walk off the
        // edge normally if the drop exceeds a step on the detected plane.
        if(previous.y-hit.point.y>walker.stepOffset+grade)return;
        float drop=walker.transform.position.y-hit.point.y+walker.skinWidth+.02f;
        if(drop>0)walker.Move(Vector3.down*drop);
    }
}

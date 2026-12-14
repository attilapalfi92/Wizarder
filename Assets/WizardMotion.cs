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
        // The right hand pivots at the grip to maintain contact with the
        // staff. The left hand flexes at the wrist and both finger joints.
        var wrist=wrists[i]=Joint(elbow,Vector3.down*(i==0?.271f:.345f),"Wrist");
        Transform[] bones;
        if(i==0)
        {
            knuckles=Joint(wrist,new(-.018f,-.055f,0),"Knuckles");
            fingertips=Joint(knuckles,new(.005f,-.04f,0),"Finger joints");
            bones=new[]{elbow,wrist,knuckles,fingertips};
        }
        else bones=new[]{elbow,wrist};
        var points=mesh.vertices;
        var weights=new BoneWeight[points.Length];
        for(int n=0;n<points.Length;n++)
        {
            var p=points[n];
            float hand=Smooth(InverseLerp(-.278f,-.312f,p.y));
            var w=new BoneWeight{boneIndex0=0,weight0=1-hand,boneIndex1=1,weight1=hand};
            if(i==0 && p.y<-.322f && !(p.z>.04f && p.x>.023f))
            {
                float bend=Smooth(InverseLerp(-.322f,-.346f,p.y));
                float tip=Smooth(InverseLerp(-.355f,-.376f,p.y));
                w.weight1=1-bend;
                w.boneIndex2=2;w.weight2=bend-tip;
                w.boneIndex3=3;w.weight3=tip;
            }
            weights[n]=w;
        }
        BindSkin(mesh,elbow,elbow,bones,weights,new Bounds(Vector3.down*.21f,Vector3.one*.54f));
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
        BindSkin(mesh,skirt,root,bones,weights,new Bounds(Vector3.up*.9f,new Vector3(2.08f,1.88f,2.08f)));
    }

    void Drape(float settle)
    {
        float yaw=gait.heading+gait.Swing*6-5*gait.turn;
        var face=Quaternion.Euler(0,yaw,0);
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
            float sweep=gait.sweep*(8+4*gait.run);
            float clear=Max(4,bend*.78f);
            panels[k+2].localRotation=face*Quaternion.Euler(clear+gait.trail*.58f+
                settle*8+1.3f*billow+Evade*11,-sweep,flare*.71f-.49f*sweep);
            panels[k+4].localPosition=legs[k].localPosition;
            panels[k+4].localRotation=face*Quaternion.Euler(3+clear*.42f+gait.trail+
                5*wave*gait.pace+settle*14+2.3f*billow+Evade*18,-sweep*1.35f,
                flare*.41f-.71f*sweep+side*gait.pace*(4+wave));
        }
    }

    struct Gait
    {
        public float phase,pace,jog,run,length,stance,heading,fall,landing;
        public Vector3 direction;
        public bool backward,tracking,stepping;
        public int lead;
        public float yaw,turn,turnPhase,braking,reverse,trail,sweep;
        public float dt,hipY;
        public bool heightKnown;
        // The pelvis reaches its forward limit just before the heel lands.
        public float Swing=>Cos(Tau*(phase+.038f))*pace*(1-2*reverse);
    }
    struct Foot
    {
        public Vector3 support,ankle,hip;
        public Quaternion rotation;
        public bool locked;
        public float twist,rise,floor;
    }
    Gait gait;
    readonly Foot[] feet=new Foot[2];

    internal float Phase=>gait.phase;
    internal float HipHeight=>(legs[0].localPosition.y+legs[1].localPosition.y)*.5f;
    internal bool AtRest=>gait.pace==0 && gait.heading==0 && gait.fall==0;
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
        delta.y=0;
        float distance=delta.magnitude;
        float speed=Min(10,distance/dt);
        float active=SmoothStep(0,1,InverseLerp(.075f,1.24f,speed));
        Pivot(yaw,dt,active>.01f || !grounded);
        // Let the shoulders decelerate after the controller stops. Rotate
        // the feet back to neutral while the passing foot is still clear.
        bool stopping=active<.01f && gait.pace>.01f;
        gait.braking=MoveTowards(gait.braking,stopping?1:0,dt*(stopping?10:6));
        if(grounded && gait.fall>.35f)gait.landing=gait.fall;
        gait.fall=MoveTowards(gait.fall,grounded?0:1,dt*6);
        gait.landing=MoveTowards(gait.landing,0,dt*4.8f);
        if(active>0)
        {
            var course=Quaternion.Euler(0,-yaw,0)*(delta/distance);
            float speedBand=InverseLerp(4,8.7f,speed);
            if(gait.pace==0)
            {
                gait.phase=.19f;
                gait.direction=course;
                gait.run=speedBand;
                gait.jog=Smooth(speed/3.9f);
                gait.backward=course.z<-.55f;
                gait.reverse=gait.backward?1:0;
            }
            gait.direction=Vector3.MoveTowards(gait.direction,course,dt*14);
            gait.backward=gait.direction.z<(gait.backward?-.27f:-.55f);
            gait.reverse=MoveTowards(gait.reverse,gait.backward?1:0,dt*7);
            gait.run=MoveTowards(gait.run,speedBand,dt*6.5f);
            gait.jog=MoveTowards(gait.jog,Smooth(speed/3.9f),dt*7);
            // Keep the distance spent on the ground close to one leg
            // length, even while changing from jog to sprint mid-stride.
            gait.length=Lerp(1.27f,2.43f,gait.jog)+2.03f*gait.run;
            gait.stance=(.69f+.129f*gait.jog+.06f*gait.run)/gait.length;
            gait.phase=Repeat(gait.phase+distance/gait.length*(1-gait.fall),1);
        }
        gait.pace=MoveTowards(gait.pace,active,dt*(active>gait.pace?9:6));
        // The free corners of the train coast a short way after a stop
        // or change of direction. Only integrate in the controller step.
        float follow=1-Exp(-10*dt);
        gait.trail=Lerp(gait.trail,(9+11*gait.run)*gait.pace,follow);
        gait.sweep=Lerp(gait.sweep,gait.turn+.38f*gait.direction.x*gait.pace,follow);
        if(gait.pace==0)gait.run=0;
        var face=gait.backward?-gait.direction:gait.direction;
        float heading=Clamp(Atan2(face.x,Max(.08f,face.z))*Rad2Deg,-65,65)*gait.pace
            +.5f*(feet[0].twist+feet[1].twist);
        gait.heading=MoveTowards(gait.heading,heading,dt*585);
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

    void Step(int k,float draw,bool terrain)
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
        float brake=Sin(PI*pace)*gait.braking;
        lift=pace*lift+flight*(.083f+.032f*side)+foot.rise+(contact?.017f:.051f)*brake;

        float width=Lerp(.121f+.05f*draw,.066f+.066f*Abs(gait.direction.x)+.029f*flight,pace);
        float angle=gait.heading+.5f*(foot.twist-feet[1-k].twist);
        var facing=Quaternion.Euler(0,angle,0);
        var offset=facing*new Vector3(side*width,0,side*(1-pace)*(.062f+.074f*draw));
        offset+=gait.direction*(reach*pace);
        var heading=Quaternion.Euler(0,angle+side*Lerp(11,4,pace),0);

        // Anchor contact in the world through turns and speed changes. Release
        // the anchor if the step would overextend during a sudden reversal.
        var world=root.TransformPoint(offset);
        bool plant=contact && pace>.97f && flight<.05f;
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
        var slope=Quaternion.identity;
        if(terrain && Physics.Raycast(world+Vector3.up*.35f,Vector3.down,out var ground,.78f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && ground.normal.y>.62f)
        {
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

    Vector3 PlantFeet(float draw,float drive,bool terrain)
    {
        float pace=gait.pace;
        float weight=-Cos(Tau*(gait.phase-.5f*gait.stance))*pace;
        weight+=(feet[0].rise-feet[1].rise)*11;
        float load=Cos(2*Tau*(gait.phase-.5f*gait.stance+.014f));
        float bounce=(.017f+.01f*gait.jog+.01f*gait.run)*load;
        float height=Lerp(HipRest,.919f-.02f*gait.jog-.015f*gait.run-bounce,pace)
            -draw*(.048f-.021f*pace)-.023f*drive-.076f*gait.landing-.028f*gait.braking
            -.26f*(feet[0].rise+feet[1].rise)-.111f*Evade-.032f*Flinch;
        var pelvis=Quaternion.Euler(0,gait.heading+gait.Swing*(7+gait.run),weight*3);
        var shift=Quaternion.Euler(0,gait.heading,0)*Vector3.right*(weight*(.03f-.012f*gait.jog));
        Step(0,draw,terrain);
        Step(1,draw,terrain);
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
        // Bound abrupt changes between support surfaces, in world space.
        // A second pose for the same controller step must not integrate twice.
        float y=root.position.y;
        if(gait.heightKnown && Abs(y+height-gait.hipY)<.45f)
            height=MoveTowards(gait.hipY,y+height,2.05f*gait.dt)-y;
        gait.hipY=y+height;
        gait.heightKnown=terrain;
        gait.dt=0;
        for(int k=0;k<2;k++)
        {
            var foot=feet[k];
            var hip=foot.hip+Vector3.up*height;
            var axis=foot.ankle-hip;
            float distance=Clamp(axis.magnitude,.12f,Thigh+Shin-.0001f);
            axis.Normalize();
            // The knee tracks the toes in the travel plane. The law of cosines
            // preserves both bone lengths even on a deeply flexed passing leg.
            var pole=Quaternion.Euler(0,gait.heading+(2*k-1)*(9+draw*7),0)*Vector3.forward;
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

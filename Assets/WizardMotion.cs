using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Wizard
{
    const float Thigh=.415f, Shin=.417f, Sole=.101f;
    struct Gait
    {
        public float phase,pace,run,length,stance,heading,fall,landing;
        public Vector3 direction;
        public bool backward;
        // The left leg reaches forward at phase zero. Trailing arm follows a beat later.
        public float Swing=>Cos(Tau*(phase-.045f))*pace*(backward?-1:1);
    }
    struct Foot
    {
        public Vector3 support,ankle,hip;
        public Quaternion rotation;
        public bool locked;
    }
    Gait gait;
    readonly Foot[] feet=new Foot[2];

    internal float Phase=>gait.phase;
    internal float HipHeight=>(legs[0].localPosition.y+legs[1].localPosition.y)*.5f;
    internal bool AtRest=>gait.pace==0 && gait.heading==0 && gait.fall==0;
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

    // Advance once per controller move, even in first person. Changing camera
    // or recomputing a shot can pose the same instant several times.
    public void Advance(Vector3 delta,float yaw,float dt,bool grounded)
    {
        if(dt<=0)return;
        delta.y=0;
        float distance=delta.magnitude;
        float speed=Min(10,distance/dt);
        float active=SmoothStep(0,1,InverseLerp(.075f,1.24f,speed));
        if(grounded && gait.fall>.35f)gait.landing=gait.fall;
        gait.fall=MoveTowards(gait.fall,grounded?0:1,dt*6);
        gait.landing=MoveTowards(gait.landing,0,dt*4.8f);
        if(active>0)
        {
            var course=Quaternion.Euler(0,-yaw,0)*(delta/distance);
            if(gait.pace==0)
            {
                gait.phase=.19f;
                gait.direction=course;
            }
            gait.direction=Vector3.MoveTowards(gait.direction,course,dt*14);
            gait.backward=gait.direction.z<(gait.backward?-.27f:-.55f);
            gait.run=MoveTowards(gait.run,InverseLerp(4,8.7f,speed),dt*5);
            // Contact distance stays close to one leg length. Faster strides
            // gain most of their length during the flight between contacts.
            float jog=SmoothStep(0,1,speed/3.9f);
            gait.length=Lerp(1.28f,2.27f,jog)+1.76f*gait.run;
            gait.stance=Lerp(.55f,.36f,jog)-.138f*gait.run;
            gait.phase=Repeat(gait.phase+distance/gait.length*(1-gait.fall),1);
        }
        gait.pace=MoveTowards(gait.pace,active,dt*(active>gait.pace?9:6));
        if(gait.pace==0)gait.run=0;
        var face=gait.backward?-gait.direction:gait.direction;
        float heading=Clamp(Atan2(face.x,face.z)*Rad2Deg,-65,65)*gait.pace;
        gait.heading=MoveTowards(gait.heading,heading,dt*585);
    }

    static float Smooth(float x)=>SmoothStep(0,1,x);

    // A constant-velocity stance joins a curved recovery with matching
    // velocities at heel strike and toe-off. Reverse the roll for backpedalling.
    void Step(int k,float draw,bool terrain)
    {
        ref var foot=ref feet[k];
        float side=k*2-1,pace=gait.pace;
        float phase=Repeat(gait.phase+.5f*k,1);
        float stance=Max(.2f,gait.stance);
        bool contact=phase<stance;
        float u=contact?phase/stance:(phase-stance)/(1-stance);
        float reach=(.5f*stance-phase)*gait.length;
        if(!contact)reach=gait.length*(Smooth(u)-(1-stance)*u-.5f*stance);
        if(gait.backward)u=1-u;
        float toe=Lerp(31,43,gait.run),heel=Lerp(13,6,gait.run);
        float pitch=contact?toe*Smooth((u-.53f)/.47f)-heel*(1-Smooth(u/.32f)):
            Lerp(toe,-heel,Smooth((u-.19f)/.63f))+18*Sin(Tau*u);
        pitch*=pace;
        float lift=contact?0:Sin(PI*u)*Sin(PI*u)*(.185f+.195f*gait.run)*(1+.35f*Cos(PI*u));
        float flight=gait.fall;
        lift=pace*lift+flight*(.083f+.032f*side);

        float width=Lerp(.148f+.043f*draw,.091f+.045f*Abs(gait.direction.x),pace);
        var facing=Quaternion.Euler(0,gait.heading,0);
        var offset=facing*new Vector3(side*width,0,side*(1-pace)*(.062f+.074f*draw));
        offset+=gait.direction*(reach*pace);
        var heading=Quaternion.Euler(0,gait.heading+side*Lerp(12,5,pace),0);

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
        offset=root.InverseTransformPoint(world);
        // Rotate about the part of the sole touching the ground, not the ankle.
        var pivot=new Vector3(0,-Sole,pitch>0?.189f:-.058f);
        var roll=Quaternion.Euler(pitch,0,0);
        foot.rotation=slope*heading*roll;
        foot.ankle=offset+Vector3.up*(floor+lift)+slope*heading*(pivot-roll*pivot+Vector3.up*Sole);
    }

    Vector3 PlantFeet(float draw,float drive,bool terrain)
    {
        float pace=gait.pace;
        float weight=-Cos(Tau*(gait.phase-.5f*gait.stance))*pace;
        float load=Cos(2*Tau*(gait.phase-.5f*gait.stance));
        float bounce=(.045f+.026f*gait.run)*load;
        float height=Lerp(.927f,.858f-bounce,pace)-.049f*draw-.027f*drive-.086f*gait.landing;
        var pelvis=Quaternion.Euler(0,gait.heading+gait.Swing*(9+4*gait.run),-weight*4);
        var shift=Quaternion.Euler(0,gait.heading,0)*Vector3.right*(weight*.032f);
        for(int k=0;k<2;k++)
        {
            Step(k,draw,terrain);
            ref var foot=ref feet[k];
            foot.hip=shift+pelvis*new Vector3((2*k-1)*.088f,0,0);
            // Lower the pelvis only as much as needed to reach the lower foot.
            var span=foot.ankle-foot.hip;
            float reach=Thigh+Shin-.002f;
            float limit=span.y+Sqrt(Max(0,reach*reach-span.x*span.x-span.z*span.z));
            height=Min(height,Max(.706f,limit));
        }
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

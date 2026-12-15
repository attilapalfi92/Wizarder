using UnityEngine;
using static CreatureArt;
using static UnityEngine.Mathf;

// Root movement belongs to the hunt. This rig follows that displacement,
// including strafing, while its breath, startle and weight shifts keep their
// own clock. The same poses run on the Archive's stationary turntable.
internal sealed class BeastMotion
{
    const float Tau=2*PI;
    struct Limb
    {
        public Transform hinge,end;
        public Vector3 upper,lower,pole,support,correction;
        public float a,b,phase;
        public bool planted;
    }
    readonly Limb[] limbs;
    readonly bool heavy,crawl,ghost;
    readonly Renderer tide;
    float clock,gait,run,bank;
    Vector3 travel;
    internal Vector3 Impact;
    internal bool Planted(int i)=>limbs[i].planted;
    internal static float Cadence(Species species)=>Tau/(species switch {
        Species.Colossus=>1.36f, Species.Hart=>1.15f, Species.Tusk=>1.03f,
        Species.Weaver=>1.29f, Species.Scourge=>1.17f, Species.Witness=>1.19f, Species.Maw=>1.03f, _=>1.62f
    });

    internal BeastMotion(Hunt.Mob m)
    {
        limbs=new Limb[m.joints.Length];
        heavy=m.species==Species.Colossus;
        crawl=m.species==Species.Scourge || m.species==Species.Weaver;
        ghost=m.species==Species.Mourner;
        if(m.species==Species.Augur)
        {
            tide=m.root.Find("Brine").GetComponent<Renderer>();
            tide.enabled=false;
            tide.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        for(int i=0;i<limbs.Length;i++)
        {
            bool leg=m.parts[i]=="Leg";
            if(!leg && m.parts[i]!="Arm" && m.parts[i]!="Tail")continue;
            ref var l=ref limbs[i];
            l.hinge=m.joints[i].GetChild(0);
            l.end=l.hinge.GetChild(0);
            l.upper=l.hinge.localPosition;
            l.lower=l.end.localPosition;
            l.a=l.upper.magnitude;l.b=l.lower.magnitude;
            // Transport the authored bend plane to the target direction.
            l.pole=Vector3.ProjectOnPlane(l.upper,l.upper+l.lower).normalized;
            var rest=m.bind[i];
            l.phase=rest.x<0?.5f:0;
            if(crawl)
            {
                // Adjacent legs alternate, with a ripple along the abdomen.
                int index=RoundToInt(rest.z/(.39f*.46f)+1.6f);
                l.phase+=index*(m.species==Species.Weaver?.45f:.56f);
            }
            else if(rest.z>.1f)l.phase+=m.species==Species.Hart?.45f:.32f;
        }
    }

    internal void Reset(float seed)
    {
        clock=seed;
        gait=run=bank=0;
        travel=Vector3.forward;
        Impact=Vector3.zero;
        if(tide)tide.enabled=false;
        for(int i=0;i<limbs.Length;i++)
        {
            ref var l=ref limbs[i];
            if(!l.hinge)continue;
            l.hinge.localRotation=l.end.localRotation=Quaternion.identity;
            l.planted=false;
            l.correction=Vector3.zero;
        }
    }

    internal void Advance(Hunt.Mob m,Vector3 displacement,Vector3 previousForward,float dt)
    {
        displacement.y=0;
        float distance=displacement.magnitude;
        float yaw=Vector3.SignedAngle(previousForward,m.root.forward,Vector3.up)*Deg2Rad;
        float step=Max(distance,Abs(yaw)*(crawl?.98f:heavy?.42f:.51f));
        float speed=step/Max(.001f,dt);
        // The sprint lengthens into a bound. Scaling swing frequency linearly
        // with an 11 m/s charge would produce eleven strides per second.
        run=MoveTowards(run,InverseLerp(2.8f,7.7f,speed),dt*8);
        gait=MoveTowards(gait,Clamp01(speed/(m.data.Pace*.58f)),dt*(speed>.1f?9:6));
        bank=Lerp(bank,Clamp(yaw/Max(.001f,dt)*.41f,-1,1),1-Exp(-10*dt));
        if(distance>.00001f)
        {
            var local=m.root.InverseTransformDirection(displacement);
            local.y=0;
            travel=Vector3.Lerp(travel,local.normalized,1-Exp(-17*dt));
        }
        if(m.species==Species.Weaver && m.attack>0)return;
        m.stride+=Min(step*Cadence(m.species),dt*Tau*(heavy?1.26f:3.41f));
    }

    // World anchors are valid only during the load-bearing phase. In the
    // Archive the exactly matching return stroke runs in place instead.
    void Step(Hunt.Mob m,int i,Vector3 joint,float weight,float surge,float brace,float leap,
              bool terrain,Matrix4x4 toWorld,Matrix4x4 toLocal)
    {
        ref var l=ref limbs[i];
        var hip=m.joints[i];
        var rest=m.bind[i];
        float side=Sign(rest.x);
        bool front=rest.z>.1f;
        float phase=l.phase;
        if(!crawl && !heavy)
            phase+=surge*((front?.56f:0)+(side<0?.115f:0)-phase);
        float cycle=Repeat(m.stride/Tau+phase,1);
        float stance=heavy?.66f:crawl?.61f:Lerp(.55f,.251f,surge);
        float swing=InverseLerp(stance,1,cycle);
        float lift=Sin(swing*PI);
        float stride=Lerp(Tau/Cadence(m.species),3.4f,surge)/m.data.Size;
        float reach=Min(heavy?.287f:crawl?.39f:.362f,.5f*stance*stride);
        float slide=cycle<stance?1-2*cycle/stance:SmoothStep(-1,1,swing);
        var anchor=rest+l.upper+l.lower;
        float sole=anchor.y;
        var direction=terrain?travel:Vector3.forward;
        direction+=new Vector3(anchor.z,0,-anchor.x)*(bank*.36f);
        var p=anchor+direction*(slide*reach*weight);
        if(crawl)
        {
            p.x+=side*(lift*.083f*weight+.14f*brace-.273f*leap);
            p.z+=leap*rest.z*1.31f;
        }
        else if(!heavy)
            p.z+=(front?.082f:-.085f)*brace;
        else
            p.x+=side*.07f*brace;

        bool support=terrain && cycle<stance && weight>.2f && leap<=0;
        if(support)
        {
            var delta=l.planted?toLocal.MultiplyPoint3x4(l.support)-p:Vector3.zero;
            delta.y=0;
            l.correction=Vector3.ClampMagnitude(delta,crawl?.275f:.183f);
        }
        // Carry residual turn and strafe offsets through toe-off, then
        // release them before mid-swing. A leaping weaver tucks all feet.
        if(terrain)
            p+=l.correction*(1-SmoothStep(0,1,swing*2.35f))*Clamp01(weight*4);
        if(terrain && !m.distant && leap<=0)
        {
            var ground=p;
            ground.y-=sole;
            var world=toWorld.MultiplyPoint3x4(ground);
            world.y=Marches.Height(world.x,world.z);
            p=toLocal.MultiplyPoint3x4(world)+Vector3.up*sole;
        }
        l.planted=support;
        if(support)l.support=toWorld.MultiplyPoint3x4(p);
        p.y+=lift*weight*(heavy?.12f:crawl?.18f:.152f+.094f*surge)+.193f*leap;

        // Solve in the creature's rotated frame. When travel exceeds the
        // reach of a straight limb, let the shoulder give a few centimetres.
        Vector3 line=p-joint;
        float d=Clamp(line.magnitude,Abs(l.a-l.b)+.001f,l.a+l.b-.0008f);
        Vector3 axis=line.normalized;
        float along=(l.a*l.a-l.b*l.b+d*d)/(2*d);
        float bend=Sqrt(Max(0,l.a*l.a-along*along));
        var pole=Quaternion.FromToRotation(l.upper+l.lower,axis)*l.pole;
        var upper=axis*along+pole*bend;
        var lower=axis*d-upper;
        var thigh=Quaternion.FromToRotation(l.upper,upper);
        var shin=Quaternion.FromToRotation(l.lower,lower);
        hip.SetLocalPositionAndRotation(joint+Vector3.ClampMagnitude(line-d*axis,.092f),thigh);
        l.hinge.localRotation=Quaternion.Inverse(thigh)*shin;
        if(!crawl)
        {
            float toe=lift*(heavy?11:36)*weight*(1-1.5f*swing);
            l.end.localRotation=Quaternion.Inverse(shin)*Quaternion.Euler(toe,side*2,0);
        }
    }

    internal void Pose(Hunt.Mob m,bool moving,bool terrain,float dt)
    {
        clock+=dt*(m.ice>0?.29f:1);
        float attention=m.attention;
        float weight=terrain?gait:moving?1:0;
        float surge=terrain?run:0;
        float phase=m.stride;
        float breath=Sin(clock*(heavy?1.47f:ghost?1.84f:2.46f)+.18f*Sin(clock*3.1f));
        float twitch=SmoothStep(0,1,(Sin(clock*2.1f+.51f*Sin(clock*1.31f))-.75f)*5);
        float look=attention*(.92f+.08f*Sin(clock*2.23f));
        bool attack=m.attack>0;
        float t=attack?m.strikePhase:0;
        // Wind-up flows into the first frames of the attack without popping
        // back to the bind pose. Pulse attacks connect at 35% of duration.
        float release=SmoothStep(0,1,t/.35f);
        float warn=m.windup>0?SmoothStep(0,1,m.tell*1.31f):attack?1-release:0;
        float strike=release*(1-SmoothStep(0,1,InverseLerp(.43f,1,t)));
        float shock=Sin(PI*InverseLerp(.35f,.56f,t));
        float leap=m.species==Species.Weaver?Sin(t*PI):0;
        float landing=m.species==Species.Weaver?Sin(PI*InverseLerp(.8f,1,t)):0;
        float hit=Time.time-m.lastHit;
        float recoil=hit<.44f?Sin(hit*18)*Exp(-hit*7.5f)*(heavy?.46f:1):0;
        Vector3 push=Impact*recoil;
        float swing=Sin(phase)*weight;
        float load=Cos(2*phase)*weight;
        float drift=ghost?Sin(clock*1.49f):0;
        float sideStep=heavy?.078f*Sin(phase-.47f)*weight:ghost?.046f*drift:.016f*swing;
        float bob=heavy?-.094f-.036f*load:crawl?-.014f*load:ghost?.047f*breath:-.058f-.022f*load;
        float tilt=0;
        float yaw=(heavy?6.3f:crawl?1.7f:ghost?0:2.6f)*swing+4*bank;
        float roll=(heavy?-4:crawl?1.44f:1.93f)*swing-3*bank;
        float pitch=breath*.89f;
        float nod=0;
        float shift=-.077f*warn+.042f*strike;
        float pivotHeight=ghost?1.54f:crawl?.54f:.87f;
        switch(m.species)
        {
            case Species.Hart:
                bob-=.044f*warn;
                pitch+=4*warn+3*surge*Cos(phase);
                nod=look*(14-22*twitch)+30*warn+20*strike+3*load;
                tilt=-7+30*twitch;
                break;
            case Species.Tusk:
                bob-=.057f*warn;
                pitch+=3*look+3*warn-3*strike;
                nod=10*look+19*warn-17*strike+4*load;
                tilt=-4+13*twitch;
                yaw+=4*strike;
                break;
            case Species.Weaver:
                pitch+=4*look+10*warn-11*Sin(t*Tau);
                bob+=-.135f*warn+.033f*leap-.074f*landing;
                nod=-10*look-12*warn+16*strike;
                tilt=13*breath-12*twitch;
                break;
            case Species.Scourge:
                pitch+=3*warn-3*strike;
                bob-=.07f*warn+.054f*shock;
                nod=-9*warn+14*strike;
                tilt=6*breath;
                break;
            case Species.Colossus:
                pitch+=-11*warn+32*strike+4*shock;
                bob+=.027f*warn-.192f*strike-.033f*shock;
                yaw+=7*warn-5*strike;
                nod=6*look-14*warn+21*strike;
                tilt=4-7*twitch;
                break;
            case Species.Mourner:
                roll+=4*drift;
                pitch+=-3*look-10*warn+13*strike;
                yaw+=5*Sin(clock*1.16f);
                bob+=.108f*warn-.08f*strike;
                nod=-9*look-23*warn+16*strike;
                tilt=7+10*drift-33*twitch;
                break;
            case Species.Witness:
                pivotHeight=1.32f;
                sideStep=.089f*Sin(phase-.53f)*weight;
                bob+=.041f*warn-.121f*strike+.024f*Cos(phase*2)*weight;
                pitch+=5-9*warn+19*strike;
                roll+=4.1f*Sin(clock*1.4f)-3*swing;
                nod=7+8*look-9*warn+33*strike+4*Cos(phase-.3f)*weight;
                tilt=-13+9*Sin(clock*1.62f)+28*twitch;
                break;
            case Species.Maw:
                pivotHeight=.616f;
                bob+=.031f*breath-.062f*warn+.068f*strike;
                shift+=.079f*strike;
                pitch+=-5*warn+3*load;
                yaw+=5*swing;
                nod=-5-5*breath-8*look-21*warn-18*strike;
                break;
            case Species.Augur:
                pivotHeight=1.092f;
                bob=.091f*Sin(clock*2.14f)+.384f*warn-.126f*strike;
                roll+=6*breath-53*warn+17*strike;
                yaw+=14*Sin(clock*1.31f)-8*bank;
                pitch+=-4-8*look-11*warn+11*strike;
                nod=13*warn-21*strike;
                break;
        }
        var pivot=Vector3.up*pivotHeight;
        var body=Quaternion.Euler(pitch+push.z*13,yaw,roll-push.x*13);
        var offset=pivot-body*pivot+new Vector3(sideStep,bob+.011f*breath,shift)+push*.082f;
        var toWorld=m.root.localToWorldMatrix;
        var toLocal=m.root.worldToLocalMatrix;
        for(int i=0;i<m.joints.Length;i++)
        {
            var joint=m.joints[i];
            var rest=m.bind[i];
            var mount=body*rest+offset;
            float side=Sign(rest.x);
            switch(m.parts[i])
            {
                case "Body":
                    joint.SetLocalPositionAndRotation(offset,body);
                    break;
                case "Leg":
                    Step(m,i,mount,weight*(1-leap),surge,warn,leap,terrain,toWorld,toLocal);
                    break;
                case "Head":
                    float glance=6*Sin(clock*1.63f)*(1-attention)+10*bank;
                    if(m.species==Species.Maw || m.species==Species.Augur)
                    {
                        joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(nod,0,0));
                        break;
                    }
                    joint.SetLocalPositionAndRotation(mount,Quaternion.Euler(
                        nod+m.gaze+2*breath+22*push.z,glance+push.x*15,tilt-14*push.x));
                    break;
                case "Tress":
                    float sway=Sin(1.97f*clock+side)*7+side*swing*10;
                    joint.SetLocalPositionAndRotation(mount,Quaternion.Euler(
                        sway*(1-strike)-8*look-28*warn-51*strike,
                        -side*29*strike,side*(5+7*breath+52*warn)-9*bank));
                    break;
                case "Jaw":
                    joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                        3+3*breath+6*look+9*warn+9*strike,0,0));
                    break;
                case "Tongue":
                    float lash=Combat.Lash(t);
                    var aim=terrain && attack && m.lash.sqrMagnitude>.001f?
                        Quaternion.Inverse(m.root.rotation)*Quaternion.LookRotation(m.lash):body;
                    joint.SetLocalPositionAndRotation(mount,Quaternion.Slerp(body,aim,Clamp01(3*lash)));
                    joint.localScale=new Vector3(1-.23f*lash,1-.23f*lash,Lerp(.659f,Combat.TongueLength,lash));
                    break;
                case "Vane":
                    joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                        7*breath,side*(39-23*look-26*warn+13*strike+6*Sin(7*clock+side)),side*(8*breath+17*warn)));
                    break;
                case "Train":
                    joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                        5*Sin(clock*2.86f+side)-9*warn+14*strike,side*(11+10*breath+12*warn)-bank*21,-roll*.57f));
                    break;
                case "Feeler":
                    joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                        -16*look+12*Sin(clock*2.44f+side)-42*warn+12*strike,side*(15*breath-18*strike),side*(7+9*breath+19*warn)));
                    break;
                case "Brine":
                    tide.enabled=attack && t>.06f && t<.97f;
                    if(!tide.enabled)break;
                    float radius=Combat.Tide(t);
                    float swell=SmoothStep(0,1,InverseLerp(.06f,.12f,t))*SmoothStep(0,1,InverseLerp(.97f,.89f,t));
                    joint.localScale=new Vector3(radius,swell,radius);
                    break;
                case "Tail":
                    // Uncoil from the base outward. The flower carries its
                    // own damage volume all the way past the pincers.
                    float coil=6*Sin(clock*2.22f)+8*twitch+9*look;
                    float sweep=15*Sin(clock*1.21f)-12*bank;
                    float extend=SmoothStep(0,1,t/.29f)*(1-SmoothStep(0,1,InverseLerp(.43f,1,t)));
                    joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                        Lerp(coil-21*warn,99,extend)-6*shock+21*push.z,
                        sweep*(1-strike),7*breath*(1-strike)-11*push.x));
                    limbs[i].hinge.localRotation=Quaternion.Euler(
                        4*breath*(1-strike)-9*warn-22*extend,0,0);
                    limbs[i].end.localRotation=Quaternion.Euler(13*warn-47*strike+6*shock,-sweep*.4f*(1-strike),0);
                    break;
                case "Claw":
                    joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                        8*side*swing-10*look-12*warn+9*strike,side*(4-10*look+17*warn-8*strike),side*(17+6*breath)));
                    break;
                case "Arm":
                    ref var l=ref limbs[i];
                    float trail=Sin(clock*1.73f+side);
                    if(ghost)
                    {
                        float reach=(42+9*side)*look;
                        joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                            -6+9*trail-reach-19*strike,-side*13,side*(6+6*drift+9*look+47*warn+10*strike)));
                        l.hinge.localRotation=Quaternion.Euler(-8-8*trail-17*warn+21*strike,0,-side*4);
                        l.end.localRotation=Quaternion.Euler(12*breath+16*look-33*warn,side*(7+18*strike),-side*7);
                    }
                    else
                    {
                        var shoulder=body*Quaternion.Euler(
                            14*side*swing*(1-strike)-109*warn-43*strike,side*4,side*(4+2*breath+22*warn));
                        l.hinge.localRotation=Quaternion.Euler(-5+3*trail-31*warn+9*strike,0,0);
                        l.end.localRotation=Quaternion.Euler(10*warn-19*strike+12*shock,0,side*4);
                        // Compensate for the uneven shoulders and body slump
                        // so the extended fingers meet the floor together.
                        if(strike>0)
                        {
                            var claw=new Vector3(.139f*side,-1.35f,.39f)-l.upper-l.lower;
                            var tip=shoulder*(l.upper+l.hinge.localRotation*(l.lower+l.end.localRotation*claw));
                            float armRadius=Sqrt(tip.y*tip.y+tip.z*tip.z);
                            float goal=Acos(Clamp((mount.y-.034f)/armRadius,0,1));
                            float correction=Atan2(tip.z,-tip.y)-goal;
                            shoulder=Quaternion.Euler(correction*Rad2Deg*strike,0,0)*shoulder;
                        }
                        joint.SetLocalPositionAndRotation(mount,shoulder);
                    }
                    break;
            }
        }
    }
}

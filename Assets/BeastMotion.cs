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
        public float a,b,phase,load;
        public Vector3 pad;
        public bool planted;
    }
    readonly Limb[] limbs;
    readonly bool heavy,crawl,ghost;
    readonly Renderer tide;
    float clock,gait,run,bank,guard,braceSide;
    Vector3 travel;
    internal Vector3 Impact;
    internal bool Touchdown{get;private set;}
    internal Vector3 Contact{get;private set;}
    internal bool Planted(int i)=>limbs[i].planted;
    internal void ShadeFeet(Underfoot shade,Vector3 f,float size,float fade)
    {
        if(fade<=0)return;
        float width=(crawl?.148f:heavy?.303f:.186f)*size;
        foreach(var limb in limbs)
        {
            if(limb.load<=0)continue;
            shade.Patch(limb.pad+f*(crawl?0:.035f*size),f,width,width*(crawl?1:1.48f),
                .12f*size,limb.load*fade*(crawl?.55f:.67f));
        }
    }
    internal static float Cadence(Species species)=>Tau/(species switch {
        Species.Colossus=>1.36f, Species.Hart=>1.15f, Species.Tusk=>1.03f,
        Species.Weaver=>1.29f, Species.Scourge=>1.17f, Species.Witness=>1.19f, Species.Maw=>1.03f,
        Species.Pilgrim=>1.26f, Species.Husk=>.94f, Species.Mire=>1.07f,
        Species.Forester=>1.46f, Species.Jackal=>1.23f, Species.Ram=>1.37f, _=>1.62f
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
        gait=run=bank=braceSide=0;guard=1;
        travel=Vector3.forward;
        Impact=Vector3.zero;
        if(tide)tide.enabled=false;
        for(int i=0;i<limbs.Length;i++)
        {
            ref var l=ref limbs[i];
            if(!l.hinge)continue;
            l.hinge.localRotation=l.end.localRotation=Quaternion.identity;
            l.planted=false;l.load=0;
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
        if(m.attack>0 && !m.art.Live && m.species is Species.Weaver or Species.Jackal)return;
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
        if(!crawl && !heavy && m.species is not (Species.Pilgrim or Species.Husk or Species.Forester))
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
        float height=m.species==Species.Husk && side>0?.072f:heavy?.12f:crawl?.18f:.152f+.094f*surge;
        l.load=0;
        if(terrain && !m.distant && leap<=0)
        {
            var ground=p;
            ground.y-=sole;
            var world=toWorld.MultiplyPoint3x4(ground);
            world.y=Hunt.Sole(m,world);
            l.pad=world;
            l.load=SmoothStep(1,0,lift*weight*height/.14f);
            p=toLocal.MultiplyPoint3x4(world)+Vector3.up*sole;
            if(support && !l.planted && weight>.47f && !Touchdown)
            {
                Contact=world;
                Touchdown=true;
            }
        }
        l.planted=support;
        if(support)l.support=toWorld.MultiplyPoint3x4(p);
        p.y+=lift*weight*height+.193f*leap;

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
        Touchdown=false;
        clock+=dt*(m.ice>0?1-.71f*m.ControlFactor:1);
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
        bool inking=m.art.form==HuntingArt.Form.Blackfeather;
        float release=SmoothStep(0,1,t/(inking?m.art.SweepStart:.35f));
        float warn=m.windup>0?SmoothStep(0,1,m.tell*1.31f):attack?1-release:0;
        float strike=release*(1-SmoothStep(0,1,InverseLerp(.43f,1,t)));
        // The bearer raises the lamp, calls, then drops back to its usual
        // stoop. A committed rake keeps priority over the gesture.
        float cry=m.call>0?SmoothStep(0,1,(Hunt.Mob.CallTime-m.call)*3.3f)*
            SmoothStep(0,1,m.call*1.67f)*(1-warn-strike):0;
        float sweep=m.art.form==HuntingArt.Form.Meridian?warn+strike:0;
        float nova=m.art.form==HuntingArt.Form.Nova?warn+strike:0;
        float rayYaw=sweep>0 && !m.art.harder?m.art.Angle(t)*sweep:0;
        float shock=Sin(PI*InverseLerp(.35f,.56f,t));
        float leap=!m.art.Live && m.species is Species.Weaver or Species.Jackal?Sin(t*PI):0;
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
            case Species.Pilgrim:
                pivotHeight=.94f;
                yaw+=7*Cos(phase)*weight+(inking?-21*warn+25*strike:32*warn-39*strike);
                roll+=inking?4*warn-7*strike:-9*warn+6*strike;
                pitch+=4+5*look+(inking?-7*warn+15*strike:-11*warn+17*strike);
                bob+=.038f*warn-.081f*strike;
                shift+=.072f*strike;
                nod=6-7*look-5*warn+12*strike+3*load;
                tilt=-7+6*breath+13*twitch;
                break;
            case Species.Husk:
                pivotHeight=.9f;
                yaw+=10*Cos(phase)*weight-15*warn+14*strike;
                roll+=-7+6*swing+5*breath+9*warn;
                sideStep+=.047f*Sin(phase-.33f)*weight;
                pitch+=14+3*breath+6*swing-19*warn+18*strike-12*cry;
                bob+=.055f*swing-.085f*strike;
                shift+=.077f*strike;
                nod=12-14*look-17*warn+16*strike+7*swing-41*cry;
                tilt=14+5*breath-28*twitch;
                break;
            case Species.Mire:
                pivotHeight=.64f;
                bob+=.031f*breath+.072f*warn-.064f*strike;
                yaw+=3*swing;
                pitch+=-8*warn+6*strike;
                nod=-4-4*breath-8*look-29*warn-14*strike;
                roll+=2.8f*swing;
                break;
            case Species.Forester:
                pivotHeight=1.051f;
                pitch+=6-17*warn+26*strike;
                yaw+=7*Cos(phase)*weight-13*warn+18*strike;
                bob+=.036f*warn-.125f*strike;
                roll+=2*Sin(clock*1.23f)+5*warn-6*strike;
                nod=9-11*look+6*load-12*warn+19*strike;
                tilt=4+8*breath-9*twitch;
                break;
            case Species.Jackal:
                pivotHeight=.712f;
                bob+=-.112f*warn+.036f*leap;
                pitch+=3*look-6*warn-14*Sin(t*Tau);
                nod=-7+4*load+14*look-18*warn+15*strike;
                tilt=7*breath-18*twitch;
                shift-=.074f*warn;
                if(m.art.form==HuntingArt.Form.Fangs)
                {
                    pitch+=14*warn-17*strike;
                    nod+=19*warn-32*strike;
                    tilt+=18*warn-27*strike;
                }
                break;
            case Species.Ram:
                pivotHeight=.91f;
                bob-=.041f*warn+.043f*strike;
                pitch+=-6*warn+5*strike;
                nod=5*load+11*look-34*warn+17*strike+2*breath;
                tilt=-4+7*breath+14*twitch;
                if(m.art.form==HuntingArt.Form.Avalanche)
                {
                    // Weight settles onto the rear hooves, then both
                    // horns drop just as the ice runs out from the feet.
                    float slam=Sin(PI*InverseLerp(0,.32f,t));
                    bob+=.19f*warn-.27f*slam;
                    pitch+=-15*warn+23*slam;
                    nod+=-11*warn+38*slam;
                }
                else if(m.art.form==HuntingArt.Form.Crownfall)
                {
                    // Tip the crystal band to one side, then lift the
                    // horns together as the icicles descend.
                    tilt+=24*warn-17*strike;
                    nod+=46*warn-52*strike;
                    roll+=6*warn-5*strike;
                }
                else if(m.art.form==HuntingArt.Form.Snowslide)
                {
                    bob-=.16f*warn;
                    shift+=.21f*strike-.12f*warn;
                    pitch+=14*warn-16*strike;
                    nod+=52*warn-26*strike;
                }
                break;
            case Species.Warden:
                pivotHeight=1.75f;
                bob=.075f*Sin(clock*1.68f)+.237f*warn-.116f*strike+.37f*nova;
                pitch+=5*look-13*warn+8*strike+nova*(19*warn-23*strike);
                yaw+=5*Sin(clock*1.07f)+(11*warn-8*strike)*(1-sweep-nova)+.32f*rayYaw;
                roll+=1.8f*breath-2*bank;
                nod=-6*look-9*warn+9*strike+7*sweep;
                tilt=17*Sin(clock*.36f)-34*warn+29*sweep+54*nova;
                if(m.Legacy==Hunt.Measures && m.art.form==HuntingArt.Form.Scales)
                {
                    float left=Exp(-Pow((t-m.art.Fall(0))/.118f,2));
                    float right=Exp(-Pow((t-m.art.Fall(1))/.118f,2));
                    roll+=12*(left-right);
                    tilt+=22*warn-17*(left-right);
                }
                break;
            case Species.Hart:
                if(m.Legacy==Hunt.Barrow && m.art.form==HuntingArt.Form.Growth)
                {
                    // Raise the rack, fold the forelegs, then stamp in time
                    // with each successive ring around the chosen ground.
                    float pulse=0;
                    for(int j=0;j<m.art.Rings;j++)
                        pulse+=Exp(-Pow((t-m.art.Bud(j))/.052f,2));
                    bob+=.077f*warn-.118f*pulse;
                    pitch+=-13*warn+9*pulse;
                    nod=11*look-20*warn+28*pulse;
                    tilt=7*Sin(6*t)-4*warn;
                    break;
                }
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
                if(m.Legacy==Hunt.Kiln)
                {
                    // The blower draws a breath, holds the heavy visor
                    // level, then pitches forward as the glass leaves.
                    float inhale=m.windup>0?Sin(PI*m.tell):0;
                    float puff=attack?Sin(PI*Clamp01(t/.26f)):0;
                    bob+=.089f*inhale-.057f*puff;
                    shift+=-.082f*inhale+.136f*puff;
                    pitch+=-7*inhale+8*puff;
                    nod=-4-4*look-6*inhale+18*puff+12*strike;
                    tilt=3*drift*(1-warn)+5*strike;
                }
                break;
            case Species.Witness:
                pivotHeight=1.32f;
                sideStep=.089f*Sin(phase-.53f)*weight;
                bob+=.041f*warn-.121f*strike+.024f*Cos(phase*2)*weight;
                pitch+=5-9*warn+19*strike;
                roll+=4.1f*Sin(clock*1.4f)-3*swing;
                nod=7+8*look-9*warn+33*strike+4*Cos(phase-.3f)*weight;
                tilt=-13+9*Sin(clock*1.62f)+28*twitch;
                if(m.art.form==HuntingArt.Form.Iris)
                {
                    // Open the whole fan of eyes towards one point.
                    float focus=warn+strike;
                    tilt*=1-focus;
                    pitch-=14*strike;
                    nod=Lerp(nod,-7*warn+11*strike,focus);
                    roll*=1-.88f*focus;
                }
                break;
            case Species.Maw:
                pivotHeight=.616f;
                bob+=.031f*breath-.062f*warn+.068f*strike;
                shift+=.079f*strike;
                pitch+=-5*warn+3*load;
                yaw+=5*swing;
                nod=-5-5*breath-8*look-21*warn-18*strike;
                if(m.art.form==HuntingArt.Form.Surge)
                {
                    bob+=.12f*warn-.09f*strike;
                    shift-=.19f*strike;
                    nod+=13*strike;
                }
                break;
            case Species.Augur:
                pivotHeight=1.092f;
                bob=.091f*Sin(clock*2.14f)+.384f*warn-.126f*strike;
                roll+=6*breath-53*warn+17*strike;
                yaw+=14*Sin(clock*1.31f)-8*bank;
                pitch+=-4-8*look-11*warn+11*strike;
                nod=13*warn-21*strike;
                if(m.art.form==HuntingArt.Form.Undertide)
                {
                    // Reverse the shell's tilt to pull the brine in.
                    roll+=94*warn-52*strike;
                    bob+=.23f*strike;
                }
                break;
        }
        // Settle the weight over the leading foot before a defensive
        // step. Keep the head aimed at the threat during lateral travel.
        if(m.footwork.active || braceSide!=0)
        {
            braceSide=MoveTowards(braceSide,m.footwork.Lean,dt*8.7f);
            float down=Abs(braceSide);
            sideStep+=braceSide*(crawl?.056f:.09f);
            bob-=down*(crawl?.04f:.075f);
            yaw+=braceSide*14;
            roll-=braceSide*9;
            pitch+=down*11;
            nod-=down*8;
            tilt+=braceSide*5;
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
                        nod+m.gaze+2*breath+22*push.z,glance+push.x*15+rayYaw,tilt-14*push.x));
                    break;
                case "Reeds":
                    joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                        6*Sin(clock*1.6f+side)-16*warn+12*strike,4*breath,side*(6+5*breath+9*warn)));
                    break;
                case "Gullet":
                    float fill=.91f+.06f*breath+.31f*warn-.32f*strike;
                    joint.SetLocalPositionAndRotation(mount+body*Vector3.up*(.257f*(1-fill)),body);
                    joint.localScale=new(fill,fill,fill+.13f*look);
                    break;
                case "Brush":
                    joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                        13+7*breath+31*warn+18*strike,16*Sin(2.31f*clock)+14*swing-22*bank,7*breath));
                    break;
                case "Chime":
                    joint.SetLocalPositionAndRotation(mount,Quaternion.Euler(
                        7*Sin(3*clock)+12*swing+18*warn-19*strike,-6*breath,-12*bank+8*load));
                    break;
                case "Vane of stars":
                    joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                        -9+5*breath-11*warn,side*(8+5*breath-11*warn-6*strike)-yaw*.71f,
                        side*(-9+5*Sin(clock*1.44f)+19*warn-11*strike+nova*(35*strike-29*warn))-rayYaw*.19f));
                    break;
                case "Meridian":
                case "Ecliptic":
                    float sense=m.parts[i]=="Meridian"?1:-1;
                    joint.SetLocalPositionAndRotation(mount,Quaternion.Euler(
                        sense*(33+24*Sin(clock*1.19f))*(1-warn),
                        sense*(28+31*Cos(clock*.97f))*(1-warn),
                        sense*(clock*28+55*warn-31*strike+nova*71+rayYaw)));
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
                    float lash=m.art.form==HuntingArt.Form.Surge?0:Combat.Lash(t);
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
                    tide.enabled=attack && !m.art.Live && t>.06f && t<.97f;
                    if(!tide.enabled)break;
                    float radius=Combat.Tide(t);
                    float swell=SmoothStep(0,1,InverseLerp(.06f,.12f,t))*SmoothStep(0,1,InverseLerp(.97f,.89f,t));
                    joint.localScale=new Vector3(radius,swell,radius);
                    break;
                case "Tail":
                    // Uncoil from the base outward. The flower carries its
                    // own damage volume all the way past the pincers.
                    float coil=6*Sin(clock*2.22f)+8*twitch+9*look;
                    float tailSweep=15*Sin(clock*1.21f)-12*bank;
                    float extend=SmoothStep(0,1,t/.29f)*(1-SmoothStep(0,1,InverseLerp(.43f,1,t)));
                    joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                        Lerp(coil-21*warn,99,extend)-6*shock+21*push.z,
                        tailSweep*(1-strike),7*breath*(1-strike)-11*push.x));
                    limbs[i].hinge.localRotation=Quaternion.Euler(
                        4*breath*(1-strike)-9*warn-22*extend,0,0);
                    limbs[i].end.localRotation=Quaternion.Euler(13*warn-47*strike+6*shock,-tailSweep*.4f*(1-strike),0);
                    break;
                case "Claw":
                    joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                        8*side*swing-10*look-12*warn+9*strike,side*(4-10*look+17*warn-8*strike),side*(17+6*breath)));
                    break;
                case "Arm":
                    ref var l=ref limbs[i];
                    float trail=Sin(clock*1.73f+side);
                    if(m.species==Species.Pilgrim)
                    {
                        // The right wrist leads the blade out of a high
                        // guard. The empty arm counterbalances its weight.
                        bool sword=side>0;
                        float follow=Cos(phase-.16f)*weight*(1-warn-strike);
                        var shoulder=Quaternion.Euler(
                            -6+side*follow*(sword?14:22)+(sword?-132:21)*warn+(sword?-49:-68)*strike,
                            side*5+(sword?22:-15)*warn,
                            side*(8+2*breath)+(sword?31:-29)*warn+(sword?9:17)*strike);
                        if(inking && sword)
                        {
                            // Only the cleaver attack lifts the blade.
                            joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                                -6+14*follow+28*warn-11*strike,5-18*warn+16*strike,8+2*breath+18*warn+9*strike));
                            l.hinge.localRotation=Quaternion.Euler(-17+4*trail-21*warn-7*strike,0,0);
                            l.end.localRotation=Quaternion.Euler(49+4*breath-23*warn+2*strike,
                                24+16*warn-15*strike,10+6*trail-15*warn-8*strike);
                            break;
                        }
                        if(!sword && m.Legacy==Hunt.Rook)
                        {
                            // Raise the quill to the shoulder, then write
                            // the volley forward with a flick of the wrist.
                            // When winding up the cleaver, extend this arm
                            // low and wide instead so the skull stays clear.
                            joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                                -27+6*follow+(inking?-49*warn-47*strike:16*warn-12*strike),
                                -9-(inking?12:25)*warn+12*strike,-22+(inking?9*warn+14*strike:-16*warn)));
                            l.hinge.localRotation=Quaternion.Euler(-53+(inking?25*warn+34*strike:20*warn)+3*breath,0,-4);
                            l.end.localRotation=Quaternion.Euler(-6+32*warn-(inking?56*strike:0),
                                4*trail-(inking?9*warn+39*strike:47*warn),5);
                            break;
                        }
                        if(!sword && m.Legacy<0 && m.regalia)
                        {
                            guard=MoveTowards(guard,m.Shield?1:0,dt*4.6f);
                            shoulder=Quaternion.Slerp(shoulder,
                                Quaternion.Euler(-32+5*follow+31*warn,7,-4-37*warn-18*strike),guard);
                        }
                        joint.SetLocalPositionAndRotation(mount,body*shoulder);
                        l.hinge.localRotation=Quaternion.Euler(-17+4*trail+(sword?-11:-48)*warn+11*strike,0,0);
                        // Show the chipped face of the cleaver to a caster
                        // at the gate, then turn the edge into the stroke.
                        float open=sword?1-warn-strike:0;
                        l.end.localRotation=Quaternion.Euler((sword?41:9)+4*breath-19*warn-6*strike+22*shock+8*open,
                            24*open-13*strike,side*(2+6*trail-15*warn)+8*open);
                        if(!sword && m.Legacy<0 && m.regalia)
                        {
                            l.hinge.localRotation=Quaternion.Slerp(l.hinge.localRotation,Quaternion.Euler(-71+6*breath,0,4),guard);
                            m.regalia.transform.rotation=m.root.rotation*body*Quaternion.Euler(-7+6*breath,-14-39*warn,7*trail);
                        }
                    }
                    else if(m.species==Species.Husk)
                    {
                        float reach=(side<0?39:15)*look;
                        float hang=(1-warn-strike)*(-27+13*side+11*trail+8*side*swing-reach);
                        joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                            hang-58*warn-107*strike,side*(6+21*warn-8*strike),
                            side*(9+4*trail+29*warn-16*strike)));
                        l.hinge.localRotation=Quaternion.Euler(-14+8*trail-13*warn+8*strike,0,0);
                        l.end.localRotation=Quaternion.Euler(29+11*trail-15*warn-22*strike,side*8,side*(6+12*breath));
                        if(side>0 && m.Lantern)
                        {
                            joint.localRotation=Quaternion.Slerp(joint.localRotation,
                                body*Quaternion.Euler(-127,-7,41),cry);
                            l.hinge.localRotation=Quaternion.Slerp(l.hinge.localRotation,Quaternion.Euler(-19,0,-13),cry);
                            m.regalia.transform.rotation=m.root.rotation*Quaternion.Euler(
                                -4+16*Cos(phase)*weight+19*warn-23*strike,17*trail,-16+7*breath);
                        }
                    }
                    else if(m.species==Species.Forester)
                    {
                        float arc=side*Cos(phase-.36f)*weight*(1-warn-strike);
                        joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                            -11+14*arc-117*warn+8*strike,side*(8+9*warn),
                            side*(7+3*trail+23*warn-14*strike)));
                        l.hinge.localRotation=Quaternion.Euler(-12+3*trail-19*warn+11*strike,0,0);
                        l.end.localRotation=Quaternion.Euler(9+9*trail-23*warn-13*strike,side*6,-side*9*strike);
                    }
                    else if(m.species==Species.Warden)
                    {
                        float lift=Sin(1.89f*clock+side);
                        // A star call lifts both palms. The meridian reaches
                        // across one shoulder, the nova opens both hands.
                        float point=m.art.harder?0:side*rayYaw*.69f;
                        joint.SetLocalPositionAndRotation(mount,body*Quaternion.Euler(
                            -16+9*lift-64*warn-62*strike+sweep*13+point+nova*(28*warn+44*strike),
                            side*(19+13*lift-26*strike)+.61f*rayYaw,
                            side*(11+6*trail+67*warn+11*strike-37*sweep*warn+nova*(-68*warn+47*strike))));
                        l.hinge.localRotation=Quaternion.Euler(-23-9*side-13*lift-29*warn+23*strike+
                            point*.41f+nova*(23*strike-33*warn),0,side*8*warn);
                        l.end.localRotation=Quaternion.Euler(13*lift-29*warn+23*strike,side*(12+30*nova),side*16*strike);
                    }
                    else if(ghost && m.Legacy==Hunt.Kiln)
                    {
                        // The palm on the left cups the gather while
                        // the other marks the stroke. Both fan out in
                        // the direction of the spreading glass.
                        float inhale=m.windup>0?Sin(PI*m.tell):0;
                        float spread=attack?Sin(PI*InverseLerp(.17f,.94f,t)):0;
                        float cradle=side<0?1:0;
                        float lift=warn*(52+17*cradle)+16*inhale+39*strike;
                        float fan=(13+4*drift+9*look)+(49-39*cradle)*warn+61*spread;
                        var raise=body*Quaternion.Euler(-12+6*trail-lift,-side*(14+21*cradle*warn),side*fan);
                        joint.SetLocalPositionAndRotation(mount,raise);
                        l.hinge.localRotation=Quaternion.Euler(-23-10*breath-(31+16*cradle)*warn+24*spread,
                            -side*18*warn,-side*(13+14*inhale));
                        l.end.localRotation=Quaternion.Euler(6*breath-28*warn+14*strike,
                            side*(13+23*warn-11*spread),side*(26*inhale-34*strike));
                    }
                    else if(ghost)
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

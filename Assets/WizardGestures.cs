using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Wizard
{
    // Directions and staff angles are in the wizard's facing frame. Each
    // wrist target is in metres from its shoulder. This lets the shoulders
    // continue to counter-swing over the moving hips throughout a cast.
    struct Stroke
    {
        public Vector3 left,right,shaft,chest,hand;
        public Color light;
        public float curl,point,weight,accent,settle,compression;
        public Stroke(Vector3 left,Vector3 right,Vector3 shaft,Vector3 chest,float curl=.08f,float point=0)
        {
            this=default;
            this.left=left;this.right=right;this.shaft=shaft;this.chest=chest;
            this.curl=curl;this.point=point;
        }
        public static Stroke Between(Stroke a,Stroke b,float t)
        {
            return new Stroke(Vector3.Lerp(a.left,b.left,t),Vector3.Lerp(a.right,b.right,t),
                Vector3.Lerp(a.shaft,b.shaft,t),Vector3.Lerp(a.chest,b.chest,t),
                Lerp(a.curl,b.curl,t),Lerp(a.point,b.point,t)){
                hand=Vector3.Lerp(a.hand,b.hand,t),weight=Lerp(a.weight,b.weight,t),
                accent=Lerp(a.accent,b.accent,t),settle=Lerp(a.settle,b.settle,t),
                compression=Lerp(a.compression,b.compression,t),light=Color.Lerp(a.light,b.light,t)};
        }
    }
    Stroke previousStroke;
    int winding=-1,lastStrike=-1;
    bool counterStroke,counterRelease,interrupted;

    // Count completed spells, not clicks or render frames. An interrupted
    // cast must not consume the returning half of a pair.
    internal void Release(int spell)
    {
        counterRelease=counterStroke && winding==spell;
        lastStrike=spell;
        winding=-1;
        interrupted=false;
    }

    // Each phrase has an upstroke, a held shape and a downbeat. Curved
    // approach paths and the delayed turn of the wrist break up straight
    // interpolation. Fracture, the fire disc and the blade keep their own
    // timing contracts with the world effects.
    static Stroke Phrase(int spell,float charge,float elapsed,float pitch,bool counter)
    {
        bool gathering=charge>0;
        if(spell==Grimoire.Blade || !gathering && elapsed>=.76f)return default;
        bool quick=Grimoire.Automatic(spell);
        float beat=spell switch
        {
            Grimoire.Rime or Grimoire.Moths=>.064f,
            Grimoire.Meteor or Grimoire.Crush or Grimoire.Bell=>.157f,
            Grimoire.Funnel or Grimoire.Crown or Grimoire.Reverse=>.132f,
            _=>quick?.097f:.113f
        };
        float delay=spell==Grimoire.Halo?Pyre.MergeTime-beat:0;
        float t=gathering?0:Max(0,elapsed-delay);
        float strike=Smooth(t/beat);
        float recovery=Smooth((t-1.17f*beat)/(beat*3.14f));
        float weight=gathering?Smooth(charge/.82f):1-recovery;
        if(spell==Grimoire.Moths)weight*=strike;
        if(weight<=0)return default;
        float q=gathering?charge:1;
        float arc=Sin(PI*q),loop=Sin(Tau*q);
        float sway=Sin(Time.unscaledTime*4.3f)*q*q*(1-strike);
        float aim=Clamp(pitch,-55,57);
        float roll=Sin(PI*strike);
        Stroke ready,finish;
        switch(spell)
        {
            case Grimoire.Fracture:
                // Weigh the plane in one hand, then part it with the other.
                ready=new(new(.12f+.19f*arc,.06f+.18f*loop,.48f),new(.17f,.013f-.22f*arc,.38f),
                    new(-31+aim*.28f,-18+34*arc,34),new(-5,24-16*arc,-6),.1f,.76f);
                finish=new(new(-.36f,-.14f,.29f),new(.11f,.07f,.62f),new(aim+3,-6,-55),new(13,-26,5),0);
                break;
            case Grimoire.Halo:
                // Trace opposite edges of the forming disc. Both arms remain
                // open until its converging embers reach the travelling rim.
                ready=new(new(-.06f-.24f*arc,.12f+.18f*loop,.4f),new(.21f+.15f*arc,.08f-.19f*loop,.28f),
                    new(-36+21*arc,14+24*loop,76+36*arc),new(-6,16-20*arc,-4),.16f);
                finish=new(new(.11f,.03f,.49f),new(.075f,.12f,.59f),new(aim+7,-13,-38),new(12,-21,7));
                break;
            case Grimoire.Rime:
                ready=new(new(.11f,-.16f+.08f*arc,.34f),new(.1f,-.18f,.39f),
                    new(-43+aim*.22f,-11,10),new(-1,9,-3),.62f,.93f);
                finish=new(new(-.17f,-.14f,.43f),new(.12f,-.13f,.5f),new(-19+aim*.55f,-19,-24),new(5,-8,2),0);
                break;
            case Grimoire.Sky:
                ready=new(new(-.14f,.28f,.37f),new(.13f,.28f,.33f),
                    new(-71,-13+25*arc,17),new(-10,9,-5),.77f,1);
                finish=new(new(.07f,.19f,.46f),new(.15f,.1f,.53f),new(-24+aim*.59f,-18,-41),new(11,-14,4),.13f,1);
                break;
            case Grimoire.Crown:
                ready=new(new(.24f-.28f*arc,.14f-.35f*arc,.32f),new(.13f,.15f-.31f*arc,.32f),
                    new(-81,20+15*loop,8),new(-9,4,-2),.73f);
                finish=new(new(-.52f,-.04f,.12f),new(.54f,-.06f,.19f),new(-38,20,-41),new(6,-3,1),0);
                break;
            case Grimoire.Jet:
                // Keep Tidebreaker's reservoir visible left of the reticle.
                ready=new(new(.19f-.23f*arc,.06f+.09f*loop,.43f),new(.18f,-.04f-.18f*arc,.33f),
                    new(-41+aim*.29f,-35+15*arc,54),new(-4,19,-7),.55f);
                finish=new(new(.14f,-.04f,.5f),new(.11f,.1f,.59f),new(-19+aim*.56f,-32,-24),new(11,-23,5),0);
                break;
            case Grimoire.Shear:
                ready=new(new(.27f,.13f-.17f*arc,.32f),new(.37f,.18f-.38f*arc,.26f),
                    new(-40+9*arc,-22+27*loop,69),new(-1,30,-10),.39f,.93f);
                finish=new(new(-.34f,.06f,.35f),new(.018f,-.09f,.56f),new(aim+4,-47,-66),new(7,-31,10));
                break;
            case Grimoire.Funnel:
                float turn=Time.unscaledTime*5.8f;
                float circle=Cos(turn)*q*q;
                ready=new(new(-.05f+.13f*circle,.19f+.11f*sway,.41f),new(.18f-.14f*circle,.11f-.13f*sway,.36f),
                    new(-51+16*sway,-17+15*circle,37),new(-6,11+9*circle,-6*sway),.26f,.95f);
                finish=new(new(-.31f,-.23f,.26f),new(.23f,-.09f,.45f),new(-11,-21,-13),new(9,-4,6));
                break;
            case Grimoire.Hole:
                ready=new(new(.22f-.45f*arc,.04f+.16f*loop,.41f),new(.055f+.27f*arc,.08f-.11f*loop,.43f),
                    new(-21,-21+33*arc,12+38*arc),new(-3,6,-4),.84f);
                finish=new(new(.08f,.02f,.54f),new(.08f,.13f,.57f),new(-3+aim*.68f,-9,-42),new(16,-8,5),0);
                break;
            case Grimoire.Crush:
                ready=new(new(.08f-.27f*arc,.46f,.17f),new(.17f,.37f,.27f),
                    new(-53-19*arc,-26,10),new(-13,9,-4),.28f);
                finish=new(new(.12f,-.32f,.33f),new(.16f,-.27f,.44f),new(23,-19,-24),new(23,-9,7),.89f);
                break;
            case Grimoire.Wake:
                ready=new(new(.23f,-.29f+.36f*arc,.32f),new(.28f,-.24f,.27f),
                    new(14-59*arc,-27+16*arc,33),new(12,23,-7),.49f);
                finish=new(new(-.13f,.23f,.43f),new(.09f,.25f,.49f),new(-35,-18,-27),new(-8,-16,7),0);
                break;
            case Grimoire.Echo:
                ready=new(new(.03f+.16f*arc,.15f,.27f),new(.14f,.03f-.21f*arc,.38f),
                    new(-63+24*arc,8,9),new(-4,21,-4),.44f,.94f);
                finish=new(new(.11f,.06f,.47f),new(.08f,.02f,.56f),new(-9+aim*.72f,-9,-37),new(9,-16,7));
                break;
            case Grimoire.Reverse:
                ready=new(new(-.27f+.31f*arc,-.26f+.14f*loop,.29f),new(.33f,-.23f-.13f*loop,.23f),
                    new(3-21*arc,-12,33),new(10,7,-3),.33f);
                finish=new(new(.03f,.49f,.18f),new(.23f,.41f,.23f),new(-74,-13,-27),new(-13,-8,4),0,1);
                break;
            case Grimoire.Magma:
                ready=new(new(-.27f*arc,.23f-.21f*loop,.43f),new(.31f,.17f+.11f*loop,.21f),
                    new(-78+25*arc,16,29),new(-5,24,-9),.17f);
                finish=new(new(-.17f,.11f,.4f),new(.15f,-.3f,.48f),new(18,-19,-25),new(18,-25,11),.7f);
                break;
            case Grimoire.Moths:
                ready=new(new(.1f,-.25f,.32f),new(.1f,-.31f,.32f),new(-77,7,8),new(-2,7,-2));
                finish=new(new(-.24f,.045f,.33f),new(.17f,-.17f,.41f),new(-51+aim*.28f,-19,-6),new(4,-9,3),0);
                break;
            case Grimoire.Bell:
                ready=new(new(-.36f+.36f*arc,.03f+.19f*loop,.31f),new(.35f,.12f-.18f*loop,.29f),
                    new(-58+24*loop,-19,12),new(-8,8,-3),.18f);
                finish=new(new(.2f,.27f,.35f),new(.05f,.25f,.36f),new(-66,-37,-29),new(-2,-7,1),.74f);
                break;
            case Grimoire.Lance:
                ready=new(new(.06f-.29f*arc,.015f+.18f*arc,.44f),new(.13f,-.14f+.21f*arc,.31f),
                    new(-12+aim*.4f,3-18*arc,44),new(-3,24,-4),.61f,1);
                finish=new(new(-.21f,-.13f,.34f),new(.095f,.09f,.603f),new(aim,-7,-21),new(12,-23,5),.15f);
                break;
            case Grimoire.Meteor:
                // Follow the falling star with the left hand. The staff
                // strikes a lower beat as the far shoulder comes forward.
                ready=new(new(.03f-.33f*arc,.5f,.16f),new(.16f,.28f-.47f*arc,.24f),
                    new(-78+62*arc,-2+22*loop,18),new(-16,18-26*arc,-8),.75f,.96f);
                finish=new(new(.14f,-.25f,.44f),new(.24f,-.27f,.38f),new(26,-16,-24),new(24,-19,10),.9f);
                break;
            case Grimoire.Orbit:
                ready=new(new(.21f-.51f*arc,-.03f+.21f*loop,.33f),new(.13f+.1f*arc,.08f-.21f*loop,.38f),
                    new(-44+18*loop,-27+23*arc,31+48*loop),new(-4,11-19*arc,7*loop),.68f,.84f);
                finish=new(new(-.17f,.16f,.39f),new(.12f,.08f,.56f),new(-9+aim*.7f,-9,-25),new(9,-12,6),.06f);
                break;
            case Grimoire.Razor:
                ready=new(new(-.36f+.185f*arc,.15f+.16f*loop,.31f),new(-.11f,.01f-.15f*arc,.46f),
                    new(-28-11*arc,-61+12*arc,18),new(-3,-22,4),.3f,.91f);
                finish=new(new(.18f,.035f,.42f),new(.36f,.07f,.4f),new(aim*.6f,23,-24),new(6,25,-9));
                break;
            case Grimoire.Rain:
                ready=new(new(-.21f+.32f*arc,.36f+.13f*loop,.21f),new(.28f,.24f-.26f*arc,.28f),
                    new(-65+17*loop,-21+34*arc,38),new(-11,-3,6),.05f);
                finish=new(new(.03f,-.16f,.45f),new(.18f,.045f,.41f),new(-32,-26,-7),new(5,12,-3),.14f);
                break;
            case Grimoire.Brand:
                ready=new(new(.19f,-.02f+.15f*loop,.34f),new(.16f,.23f-.19f*arc,.28f),
                    new(-71+41*arc,-3,26),new(-4,13,-6),.78f,1);
                finish=new(new(.12f,-.27f,.32f),new(.15f,-.29f,.37f),new(-55,5,16),new(14,-8,9),.89f);
                break;
            case Grimoire.Thunder:
                ready=new(new(-.42f+.3f*arc,.08f-.21f*loop,.21f),new(.42f,.09f+.16f*loop,.24f),
                    new(-54+26*loop,11,37),new(-8,6,-3),.17f);
                finish=new(new(.21f,.04f,.46f),new(.05f,.04f,.55f),new(aim*.65f,-6,-21),new(16,-5,2),0);
                break;
            case Grimoire.Spring: // Springbolt. Scoop, turn the wrist, then send the water forward.
                // Open the left arm outside the coat in the shoulder view.
                // Keep the bright reservoir clear of the head and reticle.
                ready=new(new(.156f-.53f*arc,.02f-.17f*arc,.37f),new(.12f+.07f*arc,-.035f+.14f*loop,.38f),
                    new(-38+16*arc,-19+12*loop,48),new(-4,13-14*arc,-6),.36f,.75f);
                finish=new(new(-.215f,.04f,.407f),new(.16f,.04f,.55f),new(-8+aim*.7f,-12,-23),new(8,-17,4),0,1);
                break;
            default:return default;
        }

        if(counter)
        {
            // Answer the first cut on the return path. The conducting hand
            // leads the second pulse while the staff stays in the right hand.
            switch(spell)
            {
                case Grimoire.Spring:
                    ready=new(new(-.24f+.32f*arc,.16f-.22f*arc,.32f),new(.28f-.11f*arc,.11f-.13f*loop,.29f),
                        new(-48+19*arc,8-16*loop,-37),new(-5,-16+21*arc,7),.61f,.24f);
                    finish=new(new(.14f,.095f,.52f),new(.09f,-.055f,.49f),new(-13+aim*.7f,-29,32),new(9,12,-5),0,.27f);
                    break;
                case Grimoire.Lance:
                    ready=new(new(-.14f,.24f-.13f*loop,.32f),new(.25f,.17f-.27f*arc,.26f),
                        new(-55+43*arc,6-20*arc,-22),new(-5,-16,6),.73f,.31f);
                    finish=new(new(.145f,-.025f,.51f),new(.13f,-.09f,.54f),
                        new(-4+aim*.7f,-19,25),new(11,11,-6),.43f,1);
                    break;
                case Grimoire.Razor:
                    ready=new(new(.17f,.17f-.23f*arc,.37f),new(.31f,.13f+.09f*loop,.42f),
                        new(-14,24-10*arc,-22),new(-2,22,-6),.55f,.32f);
                    finish=new(new(-.36f,-.1f,.33f),new(-.06f,-.04f,.54f),
                        new(aim*.6f,-41,42),new(7,-24,5),0,.84f);
                    break;
                case Grimoire.Orbit:
                    ready=new(new(-.21f+.34f*arc,.21f-.13f*loop,.36f),new(.27f-.18f*arc,-.015f+.13f*loop,.31f),
                        new(-31-24*loop,9-31*arc,-27-23*loop),new(-4,-16+17*arc,-8*loop),.23f,.34f);
                    finish=new(new(.135f,-.081f,.46f),new(.12f,.185f,.51f),
                        new(-13+aim*.66f,-22,29),new(8,13,-6),.78f,1);
                    break;
                case Grimoire.Rime:
                    ready=new(new(-.125f,-.07f,.37f),new(.17f,-.05f,.36f),
                        new(-41+aim*.23f,7,-17),new(-1,-8,3),.55f,.25f);
                    finish=new(new(.11f,.02f,.46f),new(.085f,-.12f,.47f),
                        new(-18+aim*.53f,-29,19),new(6,8,-3),.56f,1);
                    break;
                default:
                    // Keep the larger effects aligned with their staff cues.
                    // The second upstroke loops from the opposite shoulder.
                    ready.left+=new Vector3(-.14f,.11f*loop+.07f,-.035f);
                    ready.right+=new Vector3(.05f,-.09f*loop-.07f,.048f);
                    ready.chest.y-=14;
                    ready.shaft.z-=39;
                    finish.left+=new Vector3(.06f,.115f,-.05f);
                    finish.shaft.z+=29;
                    finish.chest.z-=8;
                    break;
            }
        }
        var pose=Stroke.Between(ready,finish,strike);
        pose.light=Studies.Ink[Studies.School[spell]].linear;
        pose.weight=weight;
        pose.accent=strike;
        // The centre of mass follows the force of the spell. Lifting a
        // wave begins from a crouch. A falling weight lands in one.
        pose.compression=spell switch
        {
            Grimoire.Meteor or Grimoire.Magma or Grimoire.Crush or Grimoire.Brand=>Lerp(.026f,.112f,strike),
            Grimoire.Reverse or Grimoire.Wake=>Lerp(.098f,.019f,strike),
            Grimoire.Halo or Grimoire.Hole or Grimoire.Thunder=>Lerp(.066f,.088f,strike),
            Grimoire.Rain or Grimoire.Funnel or Grimoire.Sky=>Lerp(.022f,.058f,strike),
            _=>Lerp(.045f,.032f,strike)
        };
        pose.settle=Bell((t/beat-2.86f)*1.66f)*weight;
        // The baton trails the elbow by a fraction of the downbeat.
        pose.shaft=Vector3.Lerp(ready.shaft,finish.shaft,Smooth((t/beat-.105f)/.99f));
        pose.shaft+=new Vector3(2*sway,-6*roll,17*pose.settle+4*sway);
        pose.chest+=new Vector3(0,1.7f*sway,-3*roll);
        pose.left+=new Vector3((counter?.053f:-.055f)*roll,.013f*sway+.036f*roll,0);
        pose.right+=new Vector3(.061f*roll,.015f*sway,.059f*roll);
        pose.hand=new Vector3(-18+17*loop+9*strike,19*arc-16*strike+11*sway,-24*strike-15*loop);
        if(counter)pose.hand+=new Vector3(21,-24*arc,38*strike+24*loop);
        if(spell==Grimoire.Echo)
        {
            float echo=Bell((t-.319f)*29);
            pose.left.y+=.17f*echo;pose.hand.z+=29*echo;
        }
        return pose;
    }

    Stroke Conduct(int spell,int released,float charge,float elapsed,float pitch,bool field)
    {
        // An interrupted hold has no release notification. Nor should an
        // older spell's tail return when a dodge or a blade cut finishes.
        if(field && (bound.active || Cut>=0 || (charge<=0 && winding>=0)))interrupted=true;
        if(interrupted)elapsed=10;
        if(bound.active || Cut>=0)charge=0;
        if(released<0)released=spell;
        if(charge<=0)winding=-1;
        else if(winding!=spell)
        {
            winding=spell;
            counterStroke=field && spell==lastStrike && spell==released && elapsed<.54f
                && !counterRelease && Grimoire.Automatic(spell);
        }
        var next=Phrase(charge>0?spell:released,charge,elapsed,pitch,charge>0?counterStroke:counterRelease);
        if(charge>0 && charge<.86f && elapsed<.76f)
        {
            // The next click can arrive on the previous cast's release
            // frame. Continue that first motion into the new upstroke.
            var tail=Phrase(released,0,elapsed,pitch,counterRelease);
            if(tail.weight>0)
            {
                float blend=Smooth((charge-.094f)/.766f);
                float a=tail.weight*(1-blend),b=next.weight*blend;
                float weight=1-(1-tail.weight)*(1-next.weight);
                next=Stroke.Between(tail,next,b/Max(.0001f,a+b));
                next.weight=weight;
            }
        }
        if(field && charge<=0 && elapsed>=.76f && previousStroke.weight>0)
        {
            // Unwind through the pose actually reached. The motion step
            // is consumed once, even when the camera is aimed repeatedly.
            next=previousStroke;
            next.weight=MoveTowards(next.weight,0,gait.dt*8);
            next.settle=Min(next.settle,next.weight);
        }
        if(bound.active)next.weight=Min(next.weight,1-bound.weight);
        if(Cut>=0)next.weight=Min(next.weight,1-AttackWeight);
        return previousStroke=next;
    }

    // A short, tapered filament makes small conducting gestures readable
    // against the coat. Record the fingertip in the facing frame, so running
    // and turning the camera cannot draw a streak across the screen.
    struct ThreadPoint
    {
        public Vector3 tip;
        public Color light;
        public float age;
    }
    readonly ThreadPoint[] thread=new ThreadPoint[14];
    int threadCount,traceFrame;
    SpellMesh glint;

    void ClearThread()
    {
        if(threadCount==0)return;
        threadCount=0;
        glint.Flush();
    }

    void Trace(Stroke cue,float dt,Transform eye)
    {
        if(!eye || cue.weight<.035f || (interrupted && winding<0) || Cut>=0 || bound.active)
        {
            ClearThread();
            return;
        }
        var tip=pointerTip.TransformPoint(.023f,-.032f,.0075f);
        if((eye.position-tip).sqrMagnitude<.52f*.52f)
        {
            ClearThread();
            return;
        }
        glint??=new SpellMesh("Arc",eye);
        // Some stationary camera studies pose the spell directly without
        // moving the controller. They still have one render step per frame.
        if(dt==0 && traceFrame!=Time.frameCount)dt=Time.deltaTime;
        traceFrame=Time.frameCount;
        if(dt>0)
        {
            for(int i=Min(threadCount,thread.Length-1);i>0;i--)
            {
                thread[i]=thread[i-1];
                thread[i].age+=dt;
            }
            threadCount=Min(threadCount+1,thread.Length);
        }
        threadCount=Max(threadCount,1);
        var ink=cue.light*cue.weight;
        thread[0]=new ThreadPoint{tip=root.InverseTransformPoint(tip),light=ink};
        var gem=wrists[0].TransformPoint(-.028f,-.053f,.021f);
        glint.Glow(gem,.042f,ink*.32f);
        glint.Glow(tip,.063f,ink*.22f);
        glint.Glow(tip,.021f,ink*.84f);
        float distance=0;
        var previous=tip;
        for(int i=1;i<threadCount;i++)
        {
            var p=thread[i];
            if(p.age>.11f || distance>=.28f)break;
            var delta=root.TransformPoint(p.tip)-previous;
            float length=delta.magnitude;
            if(length<.001f)continue;
            var at=previous+delta*Min(1,(.28f-distance)/length);
            float energy=Smooth(1-p.age/.11f)*Smooth(1-distance/.28f);
            float moving=Smooth(length/Max(.001f,(p.age-thread[i-1].age)*1.6f));
            glint.Line(previous,at,.018f*energy,p.light*(.47f*moving*energy),.77f);
            distance+=length;
            previous=at;
        }
        glint.Flush();
    }

    void HoldStaff(Transform elbow,float casting)
    {
        // Roll the radius before bending the wrist. When the staff points
        // down the arm its projection is tiny, so ease the roll through
        // neutral rather than flipping between two opposite grip angles.
        var aim=focus.rotation;
        var shaft=focus.forward;
        float roll=Atan2(Vector3.Dot(elbow.right,shaft),Max(.24f,Vector3.Dot(elbow.forward,shaft)))*Rad2Deg;
        elbow.localRotation*=Quaternion.Euler(0,Clamp(roll,-72,72),0);
        float angle=Vector3.Angle(elbow.forward,shaft);
        // The grip runs diagonally across the glove. A short extension
        // through the palm keeps the staff outside the sleeve at full reach.
        float direct=Smooth((180-angle)/32);
        float bend=Clamp(angle-12,0,80)*direct;
        var turn=Quaternion.FromToRotation(elbow.forward,shaft);
        wrists[1].rotation=Quaternion.RotateTowards(Quaternion.identity,turn,bend)*elbow.rotation;
        if(casting>0 && angle>82)
        {
            // Stop a steep downbeat at the far side of the wrist. Beyond
            // this point the ferrule would have to pass through the arm.
            // Ease into the limit. Keep the authored blade arc untouched.
            float excess=angle-82;
            float ease=excess<12?excess*excess/24:excess-6;
            float correction=Min(ease,32)*Smooth(casting/.8f)*direct;
            aim=Quaternion.RotateTowards(Quaternion.identity,Quaternion.Inverse(turn),correction)*aim;
        }
        focus.rotation=aim;
    }

    // Solve wrist paths with constant humerus and forearm lengths. The elbow
    // pole points down and out so a high cue also opens the shoulder.
    void Reach(int k,Vector3 target,float weight)
    {
        const float upperLength=.304f;
        float forearmLength=k==0?Forearm:Forearm+Palm;
        float distance=Clamp(target.magnitude,.155f,upperLength+forearmLength-.01f);
        var axis=target.normalized;
        var pole=new Vector3(k==0?-.76f:.76f,-.98f,-.52f);
        var bend=Vector3.ProjectOnPlane(pole,axis).normalized;
        float along=(upperLength*upperLength-forearmLength*forearmLength+distance*distance)/(2*distance);
        var upper=axis*along+bend*Sqrt(Max(0,upperLength*upperLength-along*along));
        var lower=axis*distance-upper;
        var right=Vector3.Cross(axis,bend);
        var shoulder=root.rotation*Quaternion.LookRotation(Vector3.Cross(right,-upper),-upper);
        var elbow=root.rotation*Quaternion.LookRotation(Vector3.Cross(right,-lower),-lower);
        arms[k].rotation=Quaternion.Slerp(arms[k].rotation,shoulder,weight);
        elbows[k].localRotation=Quaternion.Slerp(elbows[k].localRotation,Quaternion.Inverse(shoulder)*elbow,weight);
    }
}

using UnityEngine;
using static UnityEngine.Mathf;
using static CreatureArt;

// Geometry shared by the telegraph, its moving front and the damage test.
// A single strike records its pattern, commit point and phase at wind-up.
// A phase change cannot replace a warning already visible to the player.
internal partial struct HuntingArt
{
    internal enum Form
    {
        None, Mortar, Furrow, Breath, Avalanche, Stars, Meridian, Nova, Knell, Fangs,
        Surge, Iris, Undertide, Crownfall, Snowslide, Refrain, Whirlpool, Arpeggio, Glassburst, Growth, Scales, Blackfeather
    }
    internal const float Commit=.58f;
    internal Form form;
    internal bool harder,assisting;
    internal Vector3 at,aim,launch,heading;
    internal float reach;
    int sequence;
    bool answered;
    // The early and mid-game guardians answer a sustained combo once
    // below half life. Never replace a tell the player has already seen.
    internal bool WoundedReply(Hunt.Mob m)=>m.Legacy is Hunt.Kiln or Hunt.Barrow or Hunt.Measures or Hunt.Rook &&
        !answered && 2*m.hp<=m.MaxHP;
    internal string Name=>form switch {
        Form.Avalanche=>"Avalanche",Form.Meridian=>"Meridian sweep",Form.Nova=>"Eclipse tide",_=>null
    };
    internal bool Live=>form!=Form.None;
    internal bool Ring=>form is Form.Nova or Form.Avalanche or Form.Knell or Form.Undertide;
    bool Strips=>form is Form.Blackfeather or Form.Furrow or Form.Fangs or Form.Surge or Form.Snowslide;
    internal bool Aimed=>Signature && !Strips || form is Form.Mortar or Form.Stars or Form.Crownfall or Form.Iris;
    // The tip of the giant pen finishes its stroke just in front of
    // the hand, outside the rib cage. Start all lanes at this radius.
    const float PenReach=.89f;
    internal float Radius=>form switch {
        Form.Mortar=>harder?2.72f:2.31f,Form.Crownfall=>harder?1.82f:1.52f,
        _=>harder?2.08f:1.79f
    };
    internal float ContactTime=>form switch {
        Form.Mortar=>.61f,Form.Iris=>.41f,Form.Glassburst=>BreakTime,Form.Growth=>Bud(0),
        Form.Scales=>BeamTime,
        Form.Blackfeather=>Lerp(SweepStart,SweepEnd,InverseLerp(PenReach,reach,(aim-at).magnitude)),
        _=>.53f
    };
    internal int Targets=>assisting?1:form switch {
        Form.Mortar=>harder?3:1,Form.Crownfall=>harder?5:3,Form.Iris=>1,_=>harder?7:4
    };
    internal int Lanes=>assisting?1:form switch {
        Form.Blackfeather=>harder?7:5,Form.Fangs=>harder?5:3,Form.Furrow=>harder?3:1,_=>1
    };
    internal float LaneWidth=>form switch {
        Form.Blackfeather=>.465f,Form.Fangs=>.76f,Form.Surge=>harder?1.49f:1.09f,Form.Snowslide=>harder?4.35f:3.04f,_=>1.06f
    };
    internal float EyeWidth=>harder?4.18f:3.26f;
    internal float EyeDepth=>harder?1.53f:1.17f;
    internal float Cone=>harder?39:29;

    internal Form Upcoming(Hunt.Mob m,float distance)
    {
        if(m.Legacy>=0)
        {
            bool answer=(sequence&1)==0 || WoundedReply(m);
            if(m.Legacy==Hunt.Kiln)return answer?Form.Glassburst:Form.Fangs;
            if(m.Legacy==Hunt.Barrow)return answer?Form.Growth:distance>6.7f?Form.Furrow:Form.None;
            if(m.Legacy==Hunt.Measures)return answer?Form.Scales:Form.Undertide;
            // Press inside the arc after a volley. A retreat all the
            // way across the court can draw another ranged answer.
            if(m.Legacy==Hunt.Rook)return answer || distance>9.25f?Form.Blackfeather:Form.None;
            if((sequence&1)==0)return m.Legacy switch {0=>Form.Refrain,1=>Form.Whirlpool,_=>Form.Arpeggio};
            if(m.Legacy==1)return (sequence&2)==0?Form.Undertide:Form.Iris;
            if(m.Legacy==2)return (sequence&2)==0?Form.Snowslide:Form.Crownfall;
        }
        return m.species switch
        {
            Species.Colossus when m.Elite && distance>4.8f=>Form.Knell,
            Species.Jackal when m.Elite && distance>6.85f=>Form.Fangs,
            Species.Jackal when m.assist>0 && distance>8.1f=>Form.Fangs,
            Species.Maw when m.RegionalGuardian && distance>5.8f=>Form.Surge,
            Species.Witness when m.RegionalGuardian && distance>2.81f=>Form.Iris,
            Species.Augur when m.RegionalGuardian && distance>8.7f=>Form.Undertide,
            Species.Mire=>Form.Mortar,
            Species.Forester=>Form.Furrow,
            Species.Ram when m.Elite && m.Level>=32 && (sequence&1)==1=>Form.Avalanche,
            Species.Ram when m.RegionalGuardian && distance>8.8f=>m.BaseLevel>=32?Form.Snowslide:Form.Crownfall,
            Species.Ram when m.assist>0 && distance>8.8f=>Form.Crownfall,
            Species.Ram=>Form.Breath,
            Species.Warden=>(sequence%3) switch {0=>Form.Stars,1=>Form.Meridian,_=>Form.Nova},
            _=>Form.None
        };
    }
    internal void Begin(Hunt.Mob m,float reach,Form form,float distance=0)
    {
        harder=m.Elite && (2*m.hp<=m.MaxHP || m.Ascended && sequence%3==0);
        assisting=m.assist>0;
        m.assist=0;
        this.reach=reach;
        this.form=form;
        // Keep close attacks at their normal scale. An engaged guardian
        // sends the far edge a few metres past the caster's opening range.
        // Fix that extent once so a retreat can still clear it.
        if(m.RegionalGuardian && !Aimed && Live && form!=Form.Breath && distance>0)
            this.reach=Max(reach,(distance+4)/(form==Form.Avalanche?1.18f:1));
        if(assisting && form is Form.Fangs or Form.Furrow)
            this.reach=Max(reach,distance+2);
        sequence++;
    }
    // The pattern advances on a successful release. Interrupting an early
    // tell buys a reprieve without skipping the entire sweep or tide.
    internal void Interrupted()
    {
        if(sequence>0)sequence--;
    }

    internal float SweepStart=>form switch {
        Form.Furrow=>.211f,Form.Fangs=>.12f,Form.Breath=>.146f,Form.Undertide=>.22f,
        Form.Snowslide=>.18f,_=>.14f
    };
    internal float SweepEnd=>form switch {
        Form.Furrow=>.84f,Form.Fangs=>.82f,Form.Breath=>.64f,Form.Undertide=>.91f,
        Form.Snowslide=>.89f,_=>.83f
    };
    // Only attacks that draw their predicted footprint use this lead.
    // Intersect the runner's path with the same expanding front that
    // drives the warning. Rings are already centred on the creature.
    internal Vector3 Predict(Vector3 offset,Vector3 speed,float wind,float duration,float range)
    {
        if(Aimed)return Vector3.ClampMagnitude(offset+speed*(wind+ContactTime*duration),range);
        if(form==Form.Meridian)return offset+speed*(wind+(SweepStart+SweepEnd)*.5f*duration);
        if(!Strips && form!=Form.Breath)return offset;
        float low=SweepStart,high=SweepEnd;
        for(int j=0;j<7;j++)
        {
            float t=(low+high)*.5f;
            float reachNow=Front(t);
            var target=offset+speed*(wind+t*duration);
            if(target.sqrMagnitude>reachNow*reachNow)low=t;
            else high=t;
        }
        return offset+speed*(wind+(low+high)*.5f*duration);
    }

    internal void Trace(Hunt.Mob m,Vector3 player)
    {
        at=m.root.position;
        aim=player;
        heading=m.course;
    }

    internal void Loose(Hunt.Mob m)
    {
        launch=m.head.TransformPoint(form switch
        {
            Form.Mortar=>new Vector3(0,.026f,.457f),
            Form.Surge=>new Vector3(0,-.18f,.73f),
            Form.Iris=>new Vector3(0,.018f,.794f),
            Form.Breath or Form.Avalanche=>new Vector3(0,-.182f,.465f),
            Form.Glassburst=>new Vector3(0,-.08f,.69f),
            _=>new Vector3(0,0,.27f)
        });
        if(form==Form.Glassburst)launch+=m.head.forward*.349f;
        if(form==Form.Blackfeather && m.quill)
            launch=m.quill.transform.TransformPoint(.014f,-.076f,-.242f);
        if(Signature && harder && WoundedReply(m)){answered=true;sequence|=1;}
    }

    internal Vector3 Target(int index)
    {
        if(index==0)return aim;
        if(form==Form.Mortar)return aim+Vector3.Cross(Vector3.up,heading)*(index==1?4.79f:-4.79f);
        if(form==Form.Crownfall)return aim+heading*(3.31f*((index+1)/2)*(index%2==1?1:-1));
        float angle=2*PI*(index-1)/(Targets-1f);
        return aim+new Vector3(Cos(angle),0,Sin(angle))*4.47f;
    }
    internal float QuillAngle=>harder?16.5f:19;
    internal Vector3 Lane(int index)
    {
        if(index==0)return heading;
        float angle=(form==Form.Blackfeather?QuillAngle:form==Form.Fangs?16:21)*((index+1)/2);
        return Quaternion.AngleAxis(index%2==1?angle:-angle,Vector3.up)*heading;
    }
    internal float Angle(float t)=>Lerp(-59,59,InverseLerp(SweepStart,SweepEnd,t));
    internal float Front(float t)=>form switch {
        Form.Blackfeather=>Lerp(PenReach,reach,InverseLerp(SweepStart,SweepEnd,t)),
        Form.Furrow or Form.Fangs or Form.Breath or Form.Surge or Form.Snowslide=>
            reach*InverseLerp(SweepStart,SweepEnd,t),
        Form.Undertide=>Lerp(reach,1.43f,InverseLerp(SweepStart,SweepEnd,t)),
        Form.Avalanche=>Lerp(.75f,reach*1.18f,InverseLerp(.16f,.84f,t)),
        Form.Knell=>reach*InverseLerp(.35f,.91f,t),
        _=>Lerp(2.62f,reach,InverseLerp(.154f,.86f,t))
    };
    // Evaluate the swept interval, including a step that crosses the whole
    // front. The caller applies the existing cover and dodge tests once.
    internal bool Contains(float previous,float t,Vector3 player)
    {
        // The Postmaster shares the same swept strips as the glass fangs.
        // The other signatures strike at detached marks around the caster.
        if(Signature && !Strips)return Caught(previous,t,player);
        var delta=player-at;
        delta.y=0;
        float d=delta.magnitude;
        if(Aimed)
        {
            if(previous>=ContactTime || t<ContactTime)return false;
            if(form==Form.Iris)
            {
                Vector3 from=player-aim;
                float u=Vector3.Dot(from,Vector3.Cross(Vector3.up,heading))/EyeWidth;
                float v=Vector3.Dot(from,heading)/EyeDepth;
                return u*u+v*v<=1;
            }
            for(int j=0;j<Targets;j++)
            {
                Vector3 to=Target(j)-player;to.y=0;
                if(to.sqrMagnitude<=Radius*Radius)return true;
            }
            return false;
        }
        if(form==Form.Meridian)
        {
            if(previous>SweepEnd || t<SweepStart || d>reach)return false;
            float angle=Vector3.SignedAngle(heading,delta,Vector3.up);
            float half=Atan2(.69f,Max(.4f,d))*Rad2Deg;
            return angle>=Angle(previous)-half && angle<=Angle(t)+half ||
                harder && -angle>=Angle(previous)-half && -angle<=Angle(t)+half;
        }
        if(Strips)
        {
            if(t<SweepStart || previous>SweepEnd)return false;
            float low=Front(previous)-.48f,high=Front(t)+.48f;
            for(int j=0;j<Lanes;j++)
            {
                Vector3 dir=Lane(j);
                float along=Vector3.Dot(delta,dir);
                if(along<low || along>high)continue;
                if(Abs(Vector3.Dot(delta,Vector3.Cross(Vector3.up,dir)))<=LaneWidth)return true;
            }
            return false;
        }
        if(form==Form.Breath)
        {
            return t>=SweepStart && previous<=SweepEnd && d>=Front(previous)-.87f && d<=Front(t)+.87f &&
                   Vector3.Angle(heading,delta)<=Cone;
        }
        if(form==Form.Knell)
            return t>=.35f && previous<=.91f && d>=Front(previous)-.58f && d<=Front(t)+.58f;
        if(form==Form.Undertide)
            return t>=SweepStart && previous<=SweepEnd && d>=Front(t)-.54f && d<=Front(previous)+.54f;
        if(!Ring || t<.154f || previous>.86f)return false;
        if(d>=Front(previous)-.49f && d<=Front(t)+.49f)return true;
        return harder && form==Form.Nova && d>=reach+2.62f-Front(t)-.49f &&
            d<=reach+2.62f-Front(previous)+.49f;
    }
}

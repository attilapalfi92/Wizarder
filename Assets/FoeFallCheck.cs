using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Hunt
{
    // Isolate support from steering and attack tells on the fixtures.
    // The opening guard below runs its complete field AI.
    internal static void SettleProbe(Mob m,Vector3 at,float dt)
    {
        if(dt==0)
        {
            m.ResetControl();
            m.stun=m.ice=0;
            m.drift=Vector3.zero;
            m.root.position=Floor(m,at);
        }
        else m.root.position=Settle(m,m.root.position,dt,Physics.DefaultRaycastLayers&~(1<<12),false);
    }
}

public sealed partial class Courtyard
{
    void CheckFallingGuard(System.Action<bool,string> verify)
    {
        StartJourney(TestSlot("undermined"),false);
        ResetCourt();
        var hunt=props.hunt;
        var first=hunt.At(10);
        // Reproduce the production order. Each independent Meteor
        // depresses the floor without dealing damage to the test actor.
        void Dig(Vector3 p)
        {
            p.y=Marches.Height(p.x,p.z);
            verify(props.GroundImpact(p,3.71f,new(Grimoire.Meteor,SpellDamage.Meteor,2)),"sentry excavation");
            Marches.ApplyCraters();
        }
        void Check(bool result,string detail)
        {
            Debug.Log($"Falling sentry {result} {detail}");
            verify(result,detail);
        }

        const float dt=1f/60;
        var start=first.root.position;
        float floor=start.y,worst=0;
        int flying=0;
        for(int frame=1;frame<=85;frame++)
        {
            if(frame is 1 or 12)
            {
                Dig(start);
                floor=Marches.Height(start.x,start.z);
            }
            hunt.Tick(Player,null,dt);
            float time=dt*frame;
            float expected=Max(floor,start.y-4.905f*time*time);
            worst=Max(worst,Abs(first.root.position.y-expected));
            if(first.Airborne)flying++;
        }
        float gap=start.y-floor;
        Check(first.watchGate && !first.layered && !first.lostSoil && !first.Airborne &&
            gap>2.5f && flying>34 && worst<.018f && Abs(first.root.position.y-floor)<.01f,
            $"opening pilgrim falls {gap:F2} m over {flying} frames, peak error {worst:F4} m");

        var spirit=hunt.Elites[5];
        var platform=hunt.Legacies[0];
        var bed=OnPath(new(-8,-168));
        Travel(bed.x,bed.z+6,180);
        var slab=new Masonry();
        slab.Block(Vector3.down*.21f,new(3,.42f,3),Color.gray);
        var ledge=slab.Build("Airborne support probe",stone);
        var deck=bed+Vector3.up*8;
        ledge.transform.position=deck;
        var bearing=props.buildings.Register(ledge,8);
        Physics.SyncTransforms();
        Hunt.SettleProbe(spirit,bed,0);
        Hunt.SettleProbe(platform,deck,0);
        float old=spirit.root.position.y;
        float high=platform.root.position.y;
        Dig(bed);
        float descent=0;
        bool anchored=true,gliding=true;
        for(int frame=1;frame<=90;frame++)
        {
            Hunt.SettleProbe(spirit,bed,dt);
            Hunt.SettleProbe(platform,deck,dt);
            anchored&=Abs(platform.root.position.y-high)<.005f && !platform.Airborne;
            float y=spirit.root.position.y;
            descent=Max(descent,old-y);
            gliding&=!spirit.Airborne && spirit.stun==0 && y<=old+.001f &&
                Abs(spirit.footing-Marches.Height(bed.x,bed.z))<.001f;
            old=y;
        }
        float clearance=old-Marches.Height(bed.x,bed.z);
        Check(gliding && Hunt.Hover(spirit)>0 && !spirit.lostSoil && descent>.04f && descent<.09f &&
            Abs(clearance-Hunt.Hover(spirit))<.01f,
            $"hover holds {clearance:F2} m clearance without a stun, max step {descent:F3} m");
        Check(anchored && platform.layered && !bearing.Broken && high>bed.y+7.99f,
            "a guardian on an intact raised deck holds its authored height");
        // Cut the actual supporting mesh after excavating beneath it.
        // Compare a grounded guardian and a passive spirit on that same
        // deck. A third and fourth actor receive opposite spell impulses
        // during the descent, once safely clear of the falling debris.
        var lady=hunt.Legacies[1];
        var bellows=hunt.Legacies[Hunt.Kiln];
        var weigher=hunt.Legacies[Hunt.Measures];
        Hunt.SettleProbe(lady,deck,0);
        Hunt.SettleProbe(bellows,deck,0);
        Hunt.SettleProbe(weigher,deck,0);
        bool present=weigher.root.gameObject.activeSelf;
        weigher.root.gameObject.SetActive(true);
        bool lost=props.Focus(bearing.collider,deck,Vector3.down,new(Grimoire.Meteor,SpellDamage.Meteor,3));
        Physics.SyncTransforms();
        float bottom=Marches.Height(deck.x,deck.z),walkError=0,glideError=0,slam=0,lift=0;
        bool passive=true,struck=false;
        int falling=0;
        for(int frame=1;frame<=180;frame++)
        {
            float before=bellows.root.position.y,beforeUp=weigher.root.position.y;
            if(frame==56)
            {
                Physics.SyncTransforms();
                passive&=bellows.lostSoil && weigher.lostSoil && !bellows.Airborne && !weigher.Airborne;
                bellows.Lift(-13);
                weigher.Lift(11);
            }
            Hunt.SettleProbe(platform,deck,dt);
            Hunt.SettleProbe(lady,deck,dt);
            Hunt.SettleProbe(bellows,deck,dt);
            Hunt.SettleProbe(weigher,deck,dt);
            float t=dt*frame;
            walkError=Max(walkError,Abs(platform.root.position.y-Max(bottom,high-4.905f*t*t)));
            glideError=Max(glideError,Abs(lady.root.position.y-Hunt.Hover(lady)-Max(bottom,high-4.8f*t)));
            passive&=!lady.Airborne && lady.stun==0 && Abs(lady.footing-bottom)<.01f;
            if(platform.Airborne)falling++;
            if(frame==56)
            {
                slam=before-bellows.root.position.y;
                lift=weigher.root.position.y-beforeUp;
                struck=bellows.Airborne && weigher.Airborne && bellows.stun>0 && weigher.stun>0;
            }
        }
        weigher.root.gameObject.SetActive(present);
        Check(lost && bearing.Broken && !ledge.activeSelf && falling>55 && !platform.Airborne &&
            walkError<.015f,$"fall through a destroyed gallery, airborne {falling} frames, error {walkError:F4} m");
        Check(passive && !lady.lostSoil && glideError<.015f,
            $"Lady of the Well glides {high-bottom:F2} m without a hit or stun, error {glideError:F4} m");
        Check(struck && !bellows.Airborne && !weigher.Airborne && Abs(slam-13*dt-4.905f*dt*dt)<.01f &&
            lift>.001f,$"mid-glide impacts remain effective, downward {slam:F4} m, upward {lift:F4} m");

        Travel(0,-6.35f,180);
        hunt.RemoveSlain(first.Id);
        BeginMeditation();
        if(restPose!=RestPose.SittingDown)
        {
            Check(false,"steady seat for respawn");
            return;
        }
        restTime=1;
        PoseAtRest(0);
        CompleteMeditation();
        Check(first.Alive && !first.lostSoil && !first.Airborne && first.root.gameObject.activeSelf &&
            Abs(first.root.position.y-floor)<.01f && Abs(Marches.Height(start.x,start.z)-floor)<.001f,
            "meditation revives the pilgrim directly on the surviving crater floor");
    }
}

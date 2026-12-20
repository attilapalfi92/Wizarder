using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class Courtyard
{
    IEnumerator FloorGuideCheck()
    {
        yield return null;
        StartJourney(TestSlot("floorGuide"),false);
        using var player=new FieldInput(this);
        bool ok=true;
        void Check(bool pass,string why)
        {
            ok&=pass;
            Debug.Log($"FloorGuide {pass} {why} at {Player:F1}, floor {game.pinFloor}, cue {FloorBearing(Player).cue}");
        }
        void Quiet()
        {
            for(int i=0;i<props.hunt.Count;i++)props.hunt.At(i).root.gameObject.SetActive(false);
        }
        void Visit(Vector3 p,float heading=180)
        {
            walker.enabled=false;walker.transform.position=p;walker.enabled=true;
            Physics.SyncTransforms();FieldTick();yaw=heading;pitch=-8;
        }
        void Mark(Vector3 p,int deck)=>Pin(new(p.x,p.z),deck+1);
        Quiet();
        yield return player.Tap(Key.L);
        Check(planOpen && survey.site==plans[Hunt.Rook] && survey.deck==1,
            "L opens the nearest plan from home");
        // Compare the small camera-free probe with the survey used for
        // real pin placement, including earth, stairs and raised spans.
        var local=new DungeonSurvey(probe:true);
        foreach(var site in plans)
        {
            int sampled=0,wrong=0;
            for(int i=0;i<site.floors.Length;i++)
            {
                OpenPlan(i,site);
                for(int x=1;x<14;x++)for(int y=1;y<14;y++)
                {
                    var at=site.Position(new(x/14f,y/14f),i);
                    at.x=Mathf.Round(at.x);at.z=Mathf.Round(at.z);
                    if(!site.Inside(at))continue;
                    bool ink=survey.Clear(site.UV(at));
                    bool holds=local.Standing(site,i,at,props.buildings);
                    if(ink!=holds)
                    {
                        wrong++;
                        Debug.Log($"FloorGuide probe discrepancy {site.title} floor {i} at {at:F2}, survey={ink} field={holds}");
                    }
                    sampled++;
                }
            }
            Check(sampled>30 && wrong==0,$"{site.title} {sampled} samples, {wrong} disagreements");
        }
        yield return player.Tap(Key.M);
        Vector3 low=Dawnwatch.P(0,0,39),bridge=Dawnwatch.P(0,10.08f,Dawnwatch.SpanAt);
        Mark(bridge,2);Visit(low);
        var up=FloorBearing(Player);
        Check(up.cue==StepCue.Up && up.room==plans[3].floors[1].room,"route over two floors");
        yield return player.Frame();
        yield return FieldPicture("FloorAscent");
        int readings=0,flips=0;
        void Follow(Vector3 a,Vector3 b,bool climbing)
        {
            for(int i=1;i<=18;i++)
            {
                var p=Vector3.Lerp(a,b,i*.05f);
                if((b-p).sqrMagnitude<1.1f)break;
                var aim=FloorBearing(p);
                if(aim.cue!=(climbing?StepCue.Up:StepCue.Down) ||
                    Vector3.Dot((b-p).normalized,(aim.lead-p).normalized)<.999f)flips++;
                readings++;
            }
        }
        var walk=Dawnwatch.Routes[2];
        Follow(walk[2],walk[3],true);
        Follow(walk[7],walk[8],true);
        Visit(bridge);
        Check(game.pin==0,"arrive only on the high span");
        Mark(low,0);Visit(bridge,0);
        var down=FloorBearing(Player);
        Check(down.cue==StepCue.Down && down.room==plans[3].floors[1].room,"return down to gallery");
        yield return player.Frame();
        yield return FieldPicture("FloorDescent");
        Follow(walk[8],walk[7],false);
        Follow(walk[3],walk[2],false);
        Check(flips==0 && readings>=64,$"{readings} incline readings and {flips} reversals");
        Mark(HangingAbbey.P(9,HangingAbbey.Top,106),3);
        var crypt=FloorBearing(HangingAbbey.P(-12,-10,62));
        Check(crypt.cue==StepCue.Up && crypt.room==plans[1].floors[1].room,"leave the crypt for the high processional");

        Vector3 foot=SunkenCrown.P(32,0,20),top=SunkenCrown.P(62,8,50);
        Mark(top,1);
        var before=FloorBearing(foot);
        var step=props.buildings.Find("Processional steps",SunkenCrown.P(44,4,20));
        if(step!=null)for(int i=0;i<3 && !step.Broken;i++)
            props.Focus(step.collider,SunkenCrown.P(46,4.66f,20),Vector3.down,new(Grimoire.Meteor,SpellDamage.Meteor,3));
        Physics.SyncTransforms();
        var after=FloorBearing(foot);
        Check(step is {Broken:true} && before.cue==StepCue.Up && after.cue==StepCue.Up &&
            (before.lead-SunkenCrown.P(56,8,20)).sqrMagnitude<.01f &&
            Vector3.Distance(before.lead,after.lead)>60,"switch entrance after losing a staircase");

        var centre=LanternKilns.P(0,LanternKilns.Gallery,30.5f);
        Mark(centre,1);Visit(LanternKilns.P(0,0,5),-90);
        Check(FloorBearing(Player).cue==StepCue.Up,"approach suspended gallery");
        yield return player.Tap(Key.L);
        Check(planOpen && survey.site==plans[0] && survey.deck==0,"L opens current storey when the target stands");
        yield return player.Tap(Key.M);
        var pier=props.buildings.Find(LanternKilns.Joint,LanternKilns.P(3.18f,LanternKilns.Gallery,27.15f));
        if(pier!=null)for(int i=0;i<3 && !pier.Broken;i++)
            props.Focus(pier.collider,LanternKilns.P(3.18f,LanternKilns.Gallery+1.73f,27.15f),Vector3.forward,
                new(Grimoire.Meteor,SpellDamage.Meteor,3));
        Physics.SyncTransforms();
        Visit(centre);
        Check(pier is {Broken:true} && game.pinFloor==2 && FloorBearing(Player).cue==StepCue.Missing &&
            !ReachedFloor(),"do not call a fall through the pin an arrival");
        Visit(LanternKilns.P(0,0,5),-90);
        yield return player.Frame();
        yield return FieldPicture("FloorMissing");
        yield return player.Tap(Key.L);
        Check(planOpen && survey.site==plans[0] && survey.deck==1 &&
            !survey.Clear(survey.site.UV(centre)),"L goes straight to the lost floor");
        yield return FieldPicture("FloorReplan");
        yield return player.Tap(Key.Backspace);
        Check(game.pin==0 && FloorBearing(Player).cue==StepCue.Direct,"dismiss warning with the pin");
        yield return player.Tap(Key.M);
        Mark(centre,1);
        ResetCourt();Physics.SyncTransforms();Quiet();
        Visit(LanternKilns.P(0,0,5),-90);
        Check(FloorBearing(Player).cue==StepCue.Up && game.pinFloor==2,"restored span carries the old pin");
        Debug.Log($"FloorGuide check passed={ok}");
        Application.Quit(ok?0:1);
    }
}

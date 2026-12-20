using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // Prove that an upper deck, its collapse and the resulting rest all
    // act on the same guard. This runs in a disposable local journey.
    IEnumerator PostCheck()
    {
        yield return null;
        StartJourney(TestSlot("posts"),false);
        var hunt=props.hunt;
        game.level=hunt.PlayerLevel=38;
        bool ok=true;
        void Check(bool test,string message)
        {
            ok&=test;
            Debug.Log($"Post {test} {message}");
        }
        var numbers=new int[Hunt.LegacyCount];
        var kits=new int[4];
        var lowest=System.Array.ConvertAll(numbers,_=>80);
        var highest=new int[Hunt.LegacyCount];
        var rook=new Hunt.Mob[Rookery.Watch.Length];
        int mismatch=0;
        for(int i=hunt.FirstOuter;i<hunt.Count;i++)
        {
            var m=hunt.At(i);
            var a=m.home;
            if(m.outfit>=0)kits[m.outfit]++;
            int id=Hunt.GuardianOf(ProvinceAt(a));
            if(i>=hunt.FirstPost)
            {
                if(plans[Hunt.Barrow].Inside(a))id=Hunt.Barrow;
                if(plans[Hunt.Measures].Inside(a))id=Hunt.Measures;
                if(Rookery.Contains(a))
                {
                    id=Hunt.Rook;
                    int post=System.Array.IndexOf(Rookery.Watch,a);
                    if(post>=0)rook[post]=m;
                    else mismatch++;
                }
                if(!Hunt.LayeredRegion(a))mismatch++;
            }
            if(id==Hunt.Kiln && (!Hunt.LayeredRegion(a) || i<hunt.FirstPost))
            {Debug.Log("Outside province "+a);mismatch++;continue;}
            numbers[id]++;
            highest[id]=Max(highest[id],m.Level);
            lowest[id]=Min(lowest[id],m.Level);
            if(i<hunt.FirstPost || Abs(m.footing-a.y)<.264f)continue;
            Debug.Log($"Bad footing {m.Title} at {a}, actual {m.footing}");
            mismatch++;
        }
        Check(numbers[Hunt.Kiln]==LanternKilns.Watch.Length && lowest[Hunt.Kiln]==7 && highest[Hunt.Kiln]==8,
            "Kiln watch occupies both floors in the fen");
        Check(numbers[Hunt.Barrow]==HeartwoodBarrow.Watch.Length && lowest[Hunt.Barrow]==16 && highest[Hunt.Barrow]==18,
            "Heartwood watch from the roots up to the crown");
        Check(numbers[Hunt.Measures]==Cistern.Watch.Length && lowest[Hunt.Measures]==20 && highest[Hunt.Measures]==22,
            "Cistern watch from the channel up to the high stepwell");
        Check(numbers[Hunt.Rook]==Rookery.Watch.Length && lowest[Hunt.Rook]==3 && highest[Hunt.Rook]==4,
            "Rookery watch on both gates, the vault floor and the high gallery");
        bool Covered(Hunt.Mob m,Vector3 player)
        {
            var feet=m.root.position;
            return !Hunt.Engage(m,player,feet,(player-feet).sqrMagnitude,.016f);
        }
        var postmaster=hunt.Legacies[Hunt.Rook];
        bool clear=postmaster.home==Rookery.Boss && postmaster.Level==5;
        for(int j=0;j<rook.Length;j++)
        {
            var m=rook[j];
            clear&=m!=null && m.layered && m.Level==(j<2?3:4) &&
                (m.home-postmaster.home).sqrMagnitude>12*12 && Covered(m,postmaster.home);
        }
        Physics.SyncTransforms();
        Check(clear && Covered(postmaster,Rookery.P(86,-30)) && !Covered(postmaster,Rookery.P(93,-30)),
            "six sentries leave the arena centre clear and the Postmaster waits for the approach");
        Check(rook[4]!=null && Covered(rook[4],Rookery.P(63,-38)) &&
            !Covered(rook[4],Rookery.P(63,-38,Rookery.Deck)),
            "aviary patrol sees the high walk and cannot target the underpass");
        var behind=Rookery.P(58,-21,Marches.Height(58,-21));
        Check(rook[2]!=null && Covered(rook[2],behind) && !Covered(rook[2],Rookery.P(65,-21)),
            "western vault sentry needs a sightline past the partition");
        for(int k=0;k<3;k++)Check(numbers[k]>80 && highest[k]-lowest[k]>=6,
            $"province {k}: {numbers[k]} guards, level {lowest[k]} to {highest[k]}");
        for(int k=0;k<kits.Length;k++)Check(kits[k]>=3,$"{Hunt.PatrolNames[k]} worn by {kits[k]}");
        Check(mismatch==0,$"{hunt.Count-hunt.FirstPost} fixed posts, {mismatch} level or province errors");
        // Sample the middle and two edges of the patrol strip. These
        // points include every V-shaped joint between individual planks.
        float drop=0;
        var across=Vector3.Cross(Westreach.OnBridge(1)-Westreach.OnBridge(0),Vector3.up).normalized;
        for(int side=-1;side<=1;side++)
        for(int i=8;i<=888;i++)
        {
            var p=Westreach.OnBridge(i/896f)+across*(side*1.14f);
            drop=Max(drop,p.y-Hunt.Support(p,p.y));
        }
        Check(drop<.23f,$"Riven Gorge guard crosses all 224 boards, largest drop {drop:F3} m");
        // Capture both approaches for a fresh view of how a guard reads
        // against the stone, and make sure it doesn't walk off the deck.
        foreach(int i in new[]{15,18,HangingAbbey.Watch.Length+10})
        {
            var m=hunt.At(hunt.FirstPost+i);
            Vector3 at=m.home;
            Travel(at.x,at.z,180);
            var look=at+new Vector3(17,-14,1);
            for(int j=0;j<120;j++)hunt.Tick(look,null,1f/30);
            Check(m.Alive && !m.Airborne && Abs(m.footing-at.y)<.57f &&
                (m.root.position-at).sqrMagnitude>.02f,$"roam {i} from {at} to {m.root.position}");
            var eye=m.root.position+(i==15?Vector3.back:Vector3.left)*4.8f+Vector3.up*1.59f;
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(m.Center-eye));
            Capture("Sentinel"+i,tick:false);
            yield return null;
        }
        var guard=hunt.At(hunt.FirstPost+17);
        guard.home=HangingAbbey.P(5,HangingAbbey.Loft,80);
        hunt.Reset();
        var floor=guard.home-Vector3.up*HangingAbbey.Loft;
        var target=guard.home+Vector3.left*2;
        Travel(floor.x,floor.z,180);
        var above=guard.root.position;
        Check(!Hunt.Engage(guard,floor,above,(floor-above).sqrMagnitude,.016f) &&
            Hunt.Engage(guard,target,above,(target-above).sqrMagnitude,.016f),
            "a gallery guard detects a player on its own storey only");
        var bearing=props.buildings.Find(HangingAbbey.Bearing);
        guard.stun=2.02f;
        props.Focus(bearing.collider,HangingAbbey.P(0,1.5f,78.96f),Vector3.back,
            new(Grimoire.Meteor,SpellDamage.Meteor,3));
        Physics.SyncTransforms();
        hunt.Tick(floor,null,.016f);
        float start=guard.root.position.y;
        Check(guard.Airborne && Abs(start-above.y)<.06f,"no instant teleport through the floor");
        for(int i=0;i<20;i++)hunt.Tick(floor,null,.0333f);
        float mid=guard.root.position.y;
        for(int i=0;i<43;i++)hunt.Tick(floor,null,.0333f);
        Check(!guard.Airborne && mid<start-1 && mid>floor.y+5 && Abs(guard.footing-floor.y)<.24f,
            $"gravity and landing {start:F2} {mid:F2} {guard.footing:F2}");
        hunt.Hit(guard.hitbox,20000,Vector3.up);
        foreach(var m in hunt.Legacies)
        {
            m.root.gameObject.SetActive(true);
            hunt.Hit(m.hitbox,200000,Vector3.up);
            Check(!m.Alive && game.Victory(Hunt.LegacyBit(m.Legacy)) && game.Valid(),
                $"{m.Title} grants victory {m.Legacy} without altering the ten");
        }
        Check(Defeated==0 && !game.finished && game.slain==1+Hunt.LegacyCount,
            $"one watchman and {Hunt.LegacyCount} independent optional victories");
        Travel(0,-6,180);
        combat.Reset();lastCombat=-60;
        using var driver=new FieldInput(this);
        yield return driver.For(.24f);
        yield return driver.Tap(Key.X);
        yield return Settle(driver);
        Check(Seated && guard.Alive && Abs(guard.footing-floor.y)<.21f && bearing.Broken,
            "meditation respawns the guard on the surviving floor");
        var saved=files.Read(files.Slot);
        foreach(var m in hunt.Legacies)
            Check(!m.Alive && saved!=null && saved.Victory(Hunt.LegacyBit(m.Legacy)),m.Title+" stays slain and saved");
        yield return driver.Tap(Key.Escape);
        yield return Settle(driver);
        ResetCourt();
        Check(!bearing.Broken && Abs(guard.footing-guard.home.y)<.21f,
            $"restored bridge reclaims patrol, expected {guard.home.y} actual {guard.footing}");
        hunt.SetCampaign(true,38,true);
        hunt.RestoreVictories(new Journey {ascended=true,victories=game.victories});
        foreach(var m in hunt.Legacies)Check(m.Alive && m.Level==m.BaseLevel+37,m.Title+" has an independent ascent");
        Debug.Log("Post check passed="+ok);
        Application.Quit(ok?0:1);
    }
}

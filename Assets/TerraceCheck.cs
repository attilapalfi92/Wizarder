using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static SunkenCrown;

internal sealed partial class Abyss
{
    // Inspect the committed trajectory. A fresh trace here would miss
    // discrepancies between the live cast, its effects and the preview.
    internal bool TideSample(float distance,float across,out Vector3 point)
    {
        point=default;
        foreach(var s in slots)
            if(s.kind==3)return s.tide.Point(distance,across,out point);
        return false;
    }
    internal int OutletMask(float floor)
    {
        foreach(var s in slots)
        {
            if(s.kind!=4)continue;
            for(int j=0;j<s.vents.Length;j++)
                if((s.activeVents&(1<<j))!=0 && Abs(s.vents[j].y-floor)>.18f)return -1;
            return s.activeVents;
        }
        return 0;
    }
}

public sealed partial class Courtyard
{
    internal IEnumerator TerraceCheck()
    {
        yield return null;
        bool ok=true;
        var walls=props.buildings;
        var hunt=props.hunt;
        const int healthy=500;
        void Check(bool passed,string message)
        {
            ok&=passed;
            Debug.Log($"Terrace {passed} {message}");
        }
        void Photo(string label,Vector3 eye,Vector3 look)
        {
            transform.position=eye;
            transform.LookAt(look);
            Capture("Terrace"+label,tick:false);
        }
        void Stage(Vector3 feet,float yaw)
        {
            ResetCourt();
            Travel(feet.x,feet.z,yaw);
            walker.enabled=false;
            walker.transform.position=feet+Vector3.up*.07f;
            walker.enabled=true;
            for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
            props.reactions.Enabled=false;
            Physics.SyncTransforms();
            PositionCamera();
        }
        Hunt.Mob Guard(int index,Vector3 foot)
        {
            var m=hunt.At(index);
            m.hp=healthy;
            m.ResetControl();
            m.root.SetPositionAndRotation(foot,Quaternion.identity);
            m.hitbox.enabled=true;
            m.root.gameObject.SetActive(true);
            hunt.Animate(m,false);
            Physics.SyncTransforms();
            return m;
        }
        var deck=walls.Find("The high meridian");
        var centre=P(0,16,86);
        var from=P(-11,16,86);
        var forward=Vector3.right;
        const float power=.17f;
        Stage(from,90);
        var top=Guard(11,P(-3,16,86));
        var below=Guard(10,P(-3,0,86));
        var timer=System.Diagnostics.Stopwatch.StartNew();
        abyss.Cast(3,new Ray(from+Vector3.up,forward),Player,Palm,power);
        timer.Stop();
        bool full=abyss.TideSample(26,0,out var end);
        Check(full && Abs(end.y-centre.y)<.08f && abyss.TideSample(12,3.36f,out var side) &&
            Abs(side.y-centre.y)<.08f,$"26 m strip and shoulders on upper span in {timer.Elapsed.TotalMilliseconds:F2}ms");
        yield return new WaitForSeconds(.68f);
        Check(healthy-top.hp==RoundToInt(SpellDamage.Reverse*power) && top.Airborne && below.hp==healthy &&
            !below.Airborne && deck.wear>0 && props.DamagedPatches==0,
            $"Tidal Reversal on the span, upper={healthy-top.hp}, lower={healthy-below.hp}, wear={deck.wear:F2}");
        Photo("Reversal",from+new Vector3(-3,4,4),centre+Vector3.up*1.45f);
        yield return new WaitForSeconds(.97f);
        Check(healthy-top.hp==RoundToInt(SpellDamage.Reverse*power)+RoundToInt(SpellDamage.Drop*power) &&
            below.hp==healthy,"one lift and one release only on the upper guard");

        Stage(from,90);
        top=Guard(11,centre);below=Guard(10,P(0,0,86));
        var origin=from+Vector3.up*1.52f;
        var aim=new Ray(origin,(top.Center-origin).normalized);
        Check(Physics.Raycast(aim,out var guard,14) && hunt.Owner(guard.collider)==top,
            "the upper guard is the reticle target");
        abyss.Cast(4,aim,Player,origin,.1f);
        int mask=abyss.OutletMask(centre.y);
        Check(mask==31,$"aiming at a guard commits all five vents to the upper deck, mask={mask}");
        yield return new WaitForSeconds(1.02f);
        Check(healthy-top.hp==RoundToInt(SpellDamage.Magma*.1f) && below.hp==healthy &&
            deck.wear>0 && props.DamagedPatches==0,
            $"Magma Choir hits upper guard once, upper={healthy-top.hp}, lower={healthy-below.hp}, wear={deck.wear:F2}");
        Photo("Choir",from+new Vector3(-2,6,4),centre+Vector3.up*2.76f);

        // The vertical crush is deliberately different. Reaching the
        // selected upper floor must retain its full column below.
        Stage(from,90);
        top=Guard(11,centre);below=Guard(10,P(0,0,86));
        abyss.Cast(1,aim,Player,origin,.12f);
        yield return new WaitForSeconds(.27f);
        Photo("Pressure",from+new Vector3(-1,4,4),centre+Vector3.up*1.69f);
        yield return new WaitForSeconds(.53f);
        Check(healthy-top.hp==RoundToInt(SpellDamage.Crush*.12f) && top.hp==below.hp,
            "Gravity Crush still reaches the full column");

        Stage(centre,180);
        abyss.Cast(3,new Ray(centre+Vector3.up,Vector3.back),Player,Palm,power);
        Check(abyss.TideSample(5,0,out _) && !abyss.TideSample(6,0,out _),
            "the low parapet itself stops a frontal cast before the drop");

        // Both directions over two twelve-metre runs, including the seam
        // where the upper landing faces back across the lower parapet.
        foreach(bool uphill in new[]{true,false})
        {
            var bottom=P(-27,8,55);
            var landing=P(-27,16,81);
            var start=uphill?bottom:landing;
            var target=uphill?landing:bottom;
            var dir=uphill?Vector3.back:Vector3.forward;
            Stage(start,uphill?180:0);
            abyss.Cast(3,new Ray(start+Vector3.up,dir),Player,Palm,power);
            bool reached=abyss.TideSample(26,0,out var destination);
            Check(reached && (destination-target).sqrMagnitude<.05f &&
                abyss.TideSample(13,0,out var middle) && Abs(middle.y-130)<.12f,
                $"wave follows two runs {(uphill?"up":"down")} to {destination:F2}, expected {target:F2}");
        }

        // Take away the crossing and let a new wave approach its broken
        // edge. The lower lane remains fifteen metres below the gap.
        from=P(-14,16,86);
        Stage(from,90);
        var west=walls.Find("West clock pier");
        props.Focus(west.collider,west.collider.bounds.center,forward,new(Grimoire.Meteor,SpellDamage.Meteor,4));
        walls.ClearDebris();
        Physics.SyncTransforms();
        below=Guard(11,P(-7,0,86));
        abyss.Cast(3,new Ray(from+Vector3.up,forward),Player,Palm,power);
        Check(deck.Broken && abyss.TideSample(1,0,out _) && !abyss.TideSample(3,0,out _),
            "wave terminates at a physically destroyed span");
        var drop=new Ray(from+new Vector3(0,5,2),new Vector3(0,-5,-2).normalized);
        abyss.Cast(4,drop,Player,drop.origin,.1f);
        mask=abyss.OutletMask(centre.y);
        Check(mask==21,$"a lost inner vent removes its outer branch over the gap, mask={mask}");
        yield return new WaitForSeconds(1.16f);
        Check(below.hp==healthy && props.DamagedPatches==0,"no jump into the exposed lower hall");
        Photo("Edge",from+new Vector3(-6,8,6),from+new Vector3(1,2,0));
        Stage(from,90);
        abyss.Cast(3,new Ray(from+Vector3.up,forward),Player,Palm,power);
        Check(!deck.Broken && abyss.TideSample(26,0,out _),"restoring the supports reopens the wave path");
        Debug.Log($"Terrace check passed={ok}");
        Application.Quit(ok?0:1);
    }
}

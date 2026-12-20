using System.Collections;
using UnityEngine;
using static Grimoire;

internal sealed partial class Reactions
{
    internal bool ReadSurface(Collider hit,out Vector3 point,out Vector3 face)
    {
        foreach(var mark in marks)
        {
            if(!mark.live || !mark.surface || mark.surface!=hit)continue;
            point=mark.At;
            face=mark.normal;
            return mark.surface==hit;
        }
        point=face=default;
        return false;
    }
}

public sealed partial class Courtyard
{
    // A volley can start with the bridge upright and finish with the
    // same planks horizontal. The crown and underside are separate faces.
    IEnumerator RuneCheck()
    {
        yield return null;
        StartJourney(TestSlot("travelling-rune"),false);
        bool ok=true;
        void Check(bool good,string message)
        {
            Debug.Log($"Rune {good} {message}");
            ok&=good;
        }
        var signals=props.reactions;
        var bridge=Rookery.Drawbridge;
        var plank=bridge.Span;
        var item=plank.obj.transform;
        const int mask=Physics.DefaultRaycastLayers&~(1<<12);
        int pair=-1;
        signals.OnReaction=(id,_)=>pair=id;
        void Sight(Vector3 from,Vector3 target,string name)
        {
            Marches.GroundView(from);
            transform.SetPositionAndRotation(from,Quaternion.LookRotation(target-from));
            Capture("Rune"+name,tick:false);
        }
        void Prepare()
        {
            ResetCourt();
            Travel(63,-38,90);
            for(int i=0;i<props.hunt.Count;i++)props.hunt.At(i).root.gameObject.SetActive(false);
            Physics.SyncTransforms();
            pair=-1;
        }
        bool Hit(out Ray ray,out RaycastHit hit)
        {
            var target=item.TransformPoint(-Vector3.right*5.361f+Vector3.forward*.33f);
            ray=new Ray(target-item.up*3.75f,item.up);
            return Physics.Raycast(ray,out hit,4,mask,QueryTriggerInteraction.Ignore) && hit.collider==plank.collider;
        }
        IEnumerator WaitFor(float seconds)
        {
            float end=Time.time+seconds;
            do yield return null;while(Time.time<end);
        }
        void Release()
        {
            props.Focus(bridge.Seal.collider,bridge.Target,Vector3.right,new(Spring,SpellDamage.Spring));
            Physics.SyncTransforms();
        }
        Prepare();
        Check(Hit(out var shot,out var wall),"the first ray reaches the upright deck, hit "+wall.collider?.name);
        if(!ok){Application.Quit(1);yield break;}
        var from=wall.point+wall.normal*.078f;
        var local=item.InverseTransformPoint(from);
        battle.Cast(Spring,shot,shot.origin,1);
        yield return WaitFor(.35f);
        Check(!plank.Broken && signals.ReadSurface(plank.collider,out var p,out var n) &&
            (p-from).sqrMagnitude<.003f && Vector3.Dot(n,wall.normal)>.99f,
            $"one Springbolt attaches to the oak at {from:F2}, wear {plank.wear}");
        Sight(shot.origin+Vector3.forward*.3f,wall.point,"Raised");
        Release();
        float deadline=Time.time+3.3f;
        float largest=0,tilt=1;
        int readings=0;
        while(!bridge.UpperOpen && Time.time<deadline)
        {
            yield return null;
            if(!signals.ReadSurface(plank.collider,out p,out n))break;
            largest=Mathf.Max(largest,Vector3.Distance(item.TransformPoint(local),p));
            tilt=Mathf.Min(tilt,Vector3.Dot(n,-item.up));
            readings++;
        }
        Check(bridge.UpperOpen && readings>=6 && largest<.059f && tilt>.989f,
            $"{readings} moving samples, error {largest*1000:F2} mm, normal alignment {tilt:F5}");
        Physics.SyncTransforms();
        Check(Hit(out var second,out var floor) && Vector3.Distance(wall.point,floor.point)>6 &&
            signals.ReadSurface(plank.collider,out p,out n) && n.y<-.99f &&
            Vector3.Distance(p,floor.point+floor.normal*.078f)<.06f,"rune reached the underside "+floor.collider?.name);
        Sight(second.origin+Vector3.left*1.2f,floor.point,"Below");

        // Touching the old point or shooting the other side of that
        // very same collider must not consume the mark below the deck.
        signals.Touch(Lance,from,1);
        Check(signals.Events==0,"no disembodied rune high over the gap");
        var upper=new Ray(floor.point+Vector3.up*1.54f,Vector3.down);
        bool blocked=plank.collider.Raycast(upper,out var top,2);
        if(blocked)signals.Touch(Lance,top.point+top.normal*.078f,1,surface:plank.collider,normal:top.normal);
        Check(blocked && signals.Events==0,"the dry upper face stays separate from the marked underside");
        battle.Cast(Lance,second,second.origin,1);
        yield return WaitFor(.3f);
        Check(signals.Events==1 && pair==Reactions.Steam && Vector3.Distance(signals.Origin,floor.point)<.22f,
            $"the second shot meets the first beneath the bridge, pairs {signals.Events}, last {pair}");
        Sight(second.origin+Vector3.left*1.2f,floor.point,"Steam");
        Prepare();
        Check(!signals.ReadSurface(plank.collider,out _,out _) && signals.Events==0,"reset clears the attachment");
        // Destroying a marked carrier must not send an old rune to a
        // recycled body, or pick up a different panel as it passes through.
        signals.Touch(Spring,from,1,surface:plank.collider,normal:wall.normal);
        for(int i=0;i<4 && !plank.Broken;i++)
            props.Focus(plank.collider,wall.point,shot.direction,new(Meteor,SpellDamage.Meteor,4));
        Physics.SyncTransforms();
        Check(plank.Broken && !signals.ReadSurface(plank.collider,out _,out _),"destroyed deck releases its mark");
        signals.Touch(Lance,from,1);
        Check(signals.Events==1 && pair==Reactions.Steam,"a follow-up still works at the break");
        Debug.Log($"Rune check passed={ok}");
        Application.Quit(ok?0:1);
    }
}

using System.Collections;
using UnityEngine;
using static Grimoire;
using static UnityEngine.Mathf;

// Test real cast, release and contact paths for every spell. Staged marks in
// the per-art loop isolate the second strike. The volleys use only play input.
public sealed partial class Courtyard
{
    IEnumerator ReactionCheck()
    {
        yield return null;
        bool ok=true;
        void Verify(bool valid,string message)
        {
            ok&=valid;
            Debug.Log($"Reaction {valid}  {message}");
        }
        var hunt=props.hunt;
        foreach(var cue in System.Enum.GetValues(typeof(WorldAudio.Cue)))
        {
            var clip=Resources.Load<AudioClip>("Audio/"+cue);
            Verify(clip && clip.loadState==AudioDataLoadState.Loaded && clip.samples>0 && clip.length>.05f,
                $"positional audio loaded for {cue}");
        }
        var subject=hunt.At(3);
        var reactions=props.reactions;
        reactions.Enabled=true;
        int depth=0,pair=-1;
        reactions.OnReaction=(id,n)=>{depth=n;pair=id;};
        void Stage(float range=11)
        {
            ResetCourt();Travel(0,-18,180);
            for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
            subject.hp=20000;
            subject.root.SetPositionAndRotation(new(0,Marches.Height(0,-18-range),-18-range),Quaternion.identity);
            subject.root.gameObject.SetActive(true);
            hunt.Animate(subject,false);Physics.SyncTransforms();
            depth=0;pair=-1;
            LookAtTarget(subject.Center);bodyYaw=yaw;bodyPitch=pitch;
            PositionCamera();
        }
        void Click(int art)
        {
            Choose(art);
            CastInput(true,true,false);
            if(Automatic(art) || art is Moths or Blade)CastInput(false,false,true);
        }
        IEnumerator Until(float duration,bool keep=false,bool reaction=false)
        {
            float stop=SpellClock.Now+duration;
            do
            {
                CastInput(false,keep,false);PositionCamera();
                yield return null;
            }while(SpellClock.Now<stop && (!reaction || reactions.Events==0));
        }
        IEnumerator Volley(float normal)
        {
            float start=SpellClock.Now,largest=0;
            while(SpellClock.Now-start<3 && reactions.Events<3)
            {
                CastInput(false,false,false);PositionCamera();
                yield return null;
                largest=Max(largest,Time.unscaledDeltaTime);
            }
            // Each of the four releases and the final contact can land
            // one frame after the nominal time, especially under GPU load.
            float elapsed=SpellClock.Now-start;
            Verify(elapsed<=normal+5*largest,$"volley duration {elapsed:F3}s, longest frame {largest:F3}s");
        }
        Stage();
        // Reproduce a four-art flick that used to expire before Orbit began.
        Click(Spring);Click(Lance);Click(Razor);Click(Orbit);
        yield return Volley(1.81f);
        Verify(battle.Released==4 && castQueue.Count==0 && reactions.Events==3 && depth==4,
            $"all four tap casts land, released={battle.Released}, reactions={reactions.Events}, depth={depth}");
        Capture("WeaveFourth",tick:false);
        Stage();
        Click(Spring);Click(Lance);Click(Spring);Click(Lance);
        yield return Volley(1.79f);
        Verify(battle.Released==4 && castQueue.Count==0 && reactions.Events==3 && depth==2,
            $"two-school alternation keeps all four taps, shots={battle.Released}, reactions={reactions.Events}, depth={depth}");
        Stage();
        Click(Spring);Click(Lance);Click(Spring);Click(Lance);
        for(int i=0;i<4;i++)
        {
            // No input updates for 630 ms. Don't freeze Unity's render or
            // simulation thread, just miss the nominal release frame.
            yield return new WaitForSecondsRealtime(.63f);
            CastInput(false,false,false);
        }
        yield return Until(.35f);
        Verify(battle.Released==4 && castQueue.Count==0 && reactions.Events==3,
            $"late release frames retain all clicks, shots={battle.Released}, reactions={reactions.Events}");
        Stage();
        Click(Blade);Click(Blade);Click(Blade);Click(Blade);Click(Spring);
        yield return Until(2.32f);
        Verify(blade.Swings==4 && battle.Released==1 && castQueue.Count==0 && !Charging,
            "a tap after four linked blade swings waits for the free hand");
        Stage();
        Click(Rain);
        yield return Until(1,true);CastInput(false,false,true);
        yield return Until(.43f);
        Click(Lance);yield return Until(1.62f);
        Verify(reactions.Events==1 && pair==Reactions.Steam,"a second rain pulse cannot detonate the same pair");
        Stage();
        Click(Brand);yield return Until(.62f);
        Click(Spring);yield return Until(1.1f);
        Verify(reactions.Events==1 && pair==Reactions.Steam,"ground seal placement and eruption share a single mark");
        Stage();
        int ring=reactions.Stroke();
        Vector3 near=Player+Vector3.up;
        reactions.Touch(Spring,subject.Center,1,subject);
        reactions.Touch(Crown,near,1,area:2,cast:ring);
        reactions.Touch(Crown,near,1,area:13,cast:ring);
        Verify(reactions.Events==1 && pair==Reactions.Steam,"expanding fire finds a later water mark");
        Stage();
        int slow=reactions.Stroke();
        reactions.Touch(Rain,subject.Center,1,subject,cast:slow);
        reactions.Touch(Lance,subject.Center,1,subject);
        reactions.Touch(Rain,subject.Center,1,subject,cast:slow);
        reactions.Touch(Orbit,subject.Center,1,subject);
        Verify(reactions.Events==2 && pair==Reactions.Nova && depth==3,"a recurrent effect cannot steal the next link");
        Stage();
        var backed=subject.Center;
        reactions.Touch(Spring,backed,1);
        yield return Until(Reactions.Lifetime+.15f);
        reactions.Touch(Lance,backed,1);
        Verify(reactions.Events==0,"an expired mark no longer reacts");
        for(int id=0;id<Book.Length;id++)
        {
            Stage(id switch {Blade=>2.73f,Crown or Thunder=>7.6f,Fracture=>7, _=>11});
            int seed=Studies.Attunement(id)==Studies.Water?Lance:Spring;
            int expected=Reactions.Match(Studies.Attunement(seed),Studies.Attunement(id));
            reactions.Touch(seed,subject.Center,1,subject);
            Click(id);
            bool hold=!Automatic(id) && id!=Blade && id!=Moths;
            if(hold)
            {
                yield return Until(Book[id].seconds+.105f,true);
                if(id!=Funnel)CastInput(false,false,true);
            }
            yield return Until(id is Hole or Moths or Bell or Meteor?2.4f:1.8f,id==Funnel,true);
            if(id==Funnel)CastInput(false,false,true);
            int count=reactions.Events;
            if(count>0)
            {
                yield return Until(.12f);
                Capture("WeaveSpell"+id,tick:false);
                yield return Until(.21f);
            }
            Verify(count==1 && reactions.Events==1 && pair==expected && depth==2,
                $"{Book[id].name} triggered {pair}, wanted {expected}, count {reactions.Events}, damage {20000-subject.hp}");
        }
        ClearEffects();
        Debug.Log($"Reaction check passed={ok}");
        Application.Quit(ok?0:1);
    }
}

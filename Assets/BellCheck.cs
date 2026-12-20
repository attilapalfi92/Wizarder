using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // Fire the two actual root spells from open ground. No contacts, school
    // marks or aim assists are injected into the normal spell simulation.
    IEnumerator BellCheck()
    {
        yield return null;
        StartJourney(TestSlot("bells"),false);
        bool ok=true;
        void Verify(bool valid,string message)
        {
            ok&=valid;
            Debug.Log($"Bell {valid} {message}");
        }
        void Tap(int art)
        {
            Choose(art);CastInput(true,true,false);CastInput(false,false,true);
        }
        int Total()
        {
            int total=game.xp;
            for(int j=1;j<game.level;j++)total+=Studies.Threshold(j);
            return total;
        }
        IEnumerator Advance(float duration)
        {
            // Projectiles and reaction marks both use scaled game time.
            // A synchronous first camera render can cost a long wall frame.
            float end=Time.time+duration;
            do
            {
                CastInput(false,false,false);PositionCamera();FieldTick();
                yield return null;
            }while(Time.time<end);
        }
        Earn(Studies.CostBetween(1,4));game.Meditate();
        for(int j=1;j<4;j++)ok&=game.Learn(Studies.Paths[j][0]);
        Verify(game.Roots==4 && game.Free==0 && game.level==4,"three levels buy the other three roots");
        int earned=Total();
        int normalRate=Application.targetFrameRate,sync=QualitySettings.vSyncCount;
        for(int i=0;i<WaysideBells.Count;i++)
        {
            var site=bells.Centre(i);
            var pair=Reactions.Pairs[i];
            Track(-i-1);SaveNow();
            Verify(goalIndex==Hearthfires.Summit+1+i && GoalPoint(goalIndex)==site &&
                files.Read(files.Slot)?.pin==-1-i,"track "+pair.title);
            Travel(site.x,site.z+7,180);FieldTick();
            Physics.SyncTransforms();
            bool clear=false;
            for(int j=0;j<32;j++)
            {
                var spot=site+Quaternion.Euler(0,j*137.5f,0)*bells.Target(i).transform.forward*7;
                spot.y=Marches.Height(spot.x,spot.z);
                if(Physics.CheckCapsule(spot+Vector3.up*.53f,spot+Vector3.up*1.54f,.36f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                var from=spot+Vector3.up*1.75f;
                if(!Physics.Raycast(from,site-from,out var h,13) || h.collider!=bells.Target(i))continue;
                Travel(spot.x,spot.z,0);FieldTick();
                LookAtTarget(site);bodyYaw=yaw;bodyPitch=pitch;PositionCamera();
                if(!Physics.Raycast(Aim(),out h,13) || h.collider!=bells.Target(i))continue;
                clear=true;break;
            }
            Verify(clear && bells.Near==i,$"{pair.title} in {bells.District(i)} site={site:F3} sight={Player:F2}");
            if(!clear)continue;
            yield return Advance(.15f);Capture($"Belfry{i}",tick:false);
            if(i==0){QualitySettings.vSyncCount=0;Application.targetFrameRate=12;}
            yield return null;
            int a=Studies.Paths[pair.a][0],b=Studies.Paths[pair.b][0];
            if(i%2!=0)(a,b)=(b,a);
            int before=battle.Released,firstFrame=Time.frameCount;
            float firstAt=Time.time;
            Tap(a);
            if(i==1)
            {
                // Opening a menu deliberately cancels pending gestures.
                // A mark already left by a real projectile must survive it.
                yield return Advance(.78f);
                Verify(battle.Released==before+1 && (battle.Contact-site).sqrMagnitude<1.96f &&
                    props.reactions.Events==0,"the first hit marks the bronze before pausing");
                SetPanel(Overlay.Menu);
                float stopped=Time.time,clock=SpellClock.Now;
                yield return new WaitForSecondsRealtime(Reactions.Lifetime+.15f);
                Verify(Abs(Time.time-stopped)<.003f && Abs(SpellClock.Now-clock)<.003f &&
                    !game.Rung(i),"the menu freezes the mark past its normal lifetime");
                SetPanel(Overlay.Field);
                Tap(b);
            }
            else
            {
                Tap(b);
                Verify(Charging && Selected==a && castQueue.Count==1 && castQueue.Peek()==b,
                    pair.title+" buffers the second click");
            }
            yield return Advance(1.18f);
            if(!game.Rung(i))yield return Advance(.58f);
            if(i==0)
            {
                float actual=(Time.frameCount-firstFrame)/Max(.001f,Time.time-firstAt);
                Debug.Log($"Scald input frame rate={actual:F1} fps");
                Application.targetFrameRate=normalRate;QualitySettings.vSyncCount=sync;
            }
            Verify(battle.Released==before+2 && !Charging && castQueue.Count==0 && releasedSpell==b &&
                Time.time-firstAt<Reactions.Lifetime && props.reactions.Events==1 &&
                (props.reactions.Origin-site).sqrMagnitude<1.96f && (battle.Contact-site).sqrMagnitude<1.96f,
                $"{pair.title} both casts reach bronze in time, shots={battle.Released-before} elapsed={Time.time-firstAt:F2}");
            earned+=WaysideBells.Rewards[i];
            Verify(game.Rung(i) && Total()==earned && game.pin==0 && files.Read(files.Slot)?.Rung(i)==true,
                $"{pair.title} reward at {props.reactions.Origin:F2}, impact={battle.Contact:F2}, total={Total()} expected={earned}, reactions={props.reactions.Events}");
            Capture($"Chime{i}",tick:false);
            yield return null;
            Tap(a);Tap(b);
            yield return Advance(1.17f);
            Verify(battle.Released==before+4 && Total()==earned,"no second reward for "+pair.title);
        }
        ChangeMode();yield return null;yield return null;
        Verify(game.practice && !bells.Target(0).gameObject.activeInHierarchy,"practice hides the belfries");
        ChangeMode();yield return null;yield return null;
        Verify(!game.practice && game.chimes==63 && game.reactions==63 && game.Valid() &&
            Total()==earned && files.Read(files.Slot)?.chimes==63,"all six retained on return");
        Debug.Log($"Bell check passed={ok}");Application.Quit(ok?0:1);
    }
}

using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Grimoire;

internal sealed partial class BattleSpells
{
    // Water checks clear the previous volley before each single shot.
    // Contact alone can still contain the last cast at the same target.
    internal float WaterHitAge(int spell)
    {
        foreach(var shot in shots)
            if(shot.live && shot.art==spell && shot.hit)return shot.After;
        return -1;
    }
}

// -waterCheck uses existing decks, banks, collision meshes and cast
// routines. No test colliders or simulated water levels are installed.
public sealed partial class Courtyard
{
    IEnumerator WaterCastAt(int spell,Vector3 p,System.Action<bool,string> check,float power=1)
    {
        var start=p+Vector3.up*2.71f;
        battle.Cast(spell,new Ray(start,Vector3.down),start,power);
        // A cold first frame may spend most of a fixed wait in loading
        // before LateUpdate advances the projectile. Photograph the same
        // point in each crest's life, timed from actual contact.
        int fired=Time.frameCount;
        // unscaledTime belongs to the frame's start. A route survey and
        // its readbacks can run for seconds before this shot is released.
        // Count only frames actually available to the projectile.
        double deadline=Time.realtimeSinceStartupAsDouble+1.08;
        do
        {
            yield return null;
            if(battle.WaterHitAge(spell)>=.14f)yield break;
        }while(Time.frameCount-fired<90 && (Time.frameCount-fired<16 || Time.realtimeSinceStartupAsDouble<deadline));
        check(false,$"water shot {spell} missed its impact window at {p:F2} after {Time.frameCount-fired} updates, hit age {battle.WaterHitAge(spell):F3}");
    }

    // Use the actual player renderer. Compare the centre of the same
    // patch twice in one frame, disabling only the water for the second
    // exposure. A dry bank must be identical and a flooded crater must
    // show water where the terrain was previously opaque.
    float FenWaterContrast(Vector3 at)
    {
        var surface=GameObject.Find("Black water")?.GetComponent<MeshRenderer>();
        if(!surface || !surface.enabled || !surface.sharedMaterial.shader.isSupported)return -1;
        var cam=GetComponent<Camera>();
        var previous=RenderTexture.active;
        var target=cam.targetTexture;
        var oldPosition=transform.position;
        var oldRotation=transform.rotation;
        var rt=RenderTexture.GetTemporary(320,200,24);
        var sample=new Texture2D(8,8,TextureFormat.RGB24,false);
        Color32[] Read()
        {
            cam.Render();
            RenderTexture.active=rt;
            sample.ReadPixels(new Rect(156,96,8,8),0,0,false);
            return sample.GetPixels32();
        }
        try
        {
            transform.SetPositionAndRotation(at+new Vector3(0,2.54f,.047f),Quaternion.Euler(88.94f,180,0));
            cam.targetTexture=rt;
            var a=Read();
            surface.enabled=false;
            var b=Read();
            int diff=0;
            for(int i=0;i<a.Length;i++)
                diff+=Abs(a[i].r-b[i].r)+Abs(a[i].g-b[i].g)+Abs(a[i].b-b[i].b);
            return (float)diff/(a.Length*3);
        }
        finally
        {
            surface.enabled=true;
            transform.SetPositionAndRotation(oldPosition,oldRotation);
            cam.targetTexture=target;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(sample);
        }
    }
    IEnumerator WaterCheck()
    {
        yield return null;
        bool ok=true;
        var audio=combat.audio;
        var reactions=props.reactions;
        var up=Vector3.up;
        const int structure=1<<11;
        const QueryTriggerInteraction ignore=QueryTriggerInteraction.Ignore;
        int result=-1;
        void Check(bool pass,string note)
        {
            Debug.Log($"Water {pass} {note}");
            ok&=pass;
        }
        void Clear()
        {
            audio.Reset();ClearEffects();
            reactions.Enabled=true;
            result=-1;
            reactions.OnReaction=(id,_)=>result=id;
        }
        void Enter(Vector2 site)
        {
            ResetCourt();Travel(site.x+9,site.y+9,220);
            for(int i=0;i<props.hunt.Count;i++)props.hunt.At(i).root.gameObject.SetActive(false);
            Physics.SyncTransforms();Clear();
        }
        void View(string title,Vector3 p,Vector3 offset,float lift=0)
        {
            var eye=p+offset;
            eye.y=Max(eye.y,Marches.Height(eye.x,eye.z)+.347f);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(p+up*lift-eye));
            Capture("Water"+title,tick:false);
        }
        static float Depth(Vector3 p)=>Marches.WaterDepth(p.x,p.z);
        static Vector3 Bed(Vector3 p)=>new(p.x,Marches.Height(p.x,p.z),p.z);
        static Vector4[] Rings()=>Shader.GetGlobalVectorArray("_ReedStep");
        static int Count()
        {
            int number=0;
            foreach(var w in Rings())if(w.w>0)number++;
            return number;
        }
        static bool Open(Vector3 bed,float radius)
        {
            return !Physics.CheckSphere(bed+Vector3.up*(radius+.27f),radius,
                Physics.DefaultRaycastLayers & ~(1<<12),QueryTriggerInteraction.Ignore);
        }

        // Find a broad, unobstructed stretch of each actual water body.
        // The bed is deep enough for a shot to have missed the former
        // fixed distance test on the two large lakes.
        foreach(var (name,site,minimum) in new (string,Vector2,float)[]{
            ("Spring",new(839,-291),.85f),("Lake",new(-31,-1082),.79f),("Fen",new(-188,-117),.25f)})
        {
            Enter(site);
            float best=float.NegativeInfinity;
            Vector3 ground=default;
            for(int x=-14;x<=14;x+=2)
            for(int z=-14;z<=14;z+=2)
            {
                var p=OnPath(site+new Vector2(x,z));
                float depth=Depth(p);
                float score=depth-.003f*(x*x+z*z);
                if(score<=best || depth<minimum || !Open(p,1.92f))continue;
                if(!Physics.Raycast(p+up*3,-up,out var floor,3.1f,Physics.DefaultRaycastLayers,ignore) ||
                    Abs(floor.point.y-p.y)>.015f)continue;
                ground=p;best=score;
            }
            Check(ground!=default,name+" has an open flooded bed");
            if(ground==default)continue;
            float wet=Depth(ground);
            var surface=ground+up*wet;
            var offset=name=="Lake"?new Vector3(-3.6f,1.81f,4.13f):new Vector3(-4,1.98f,2.34f);
            Check(WorldAudio.Ground(ground)==WorldAudio.Cue.Splash,$"{name} underfoot {wet:F2} m, at {ground:F2}");
            audio.Step(1,ground,false);
            Check(Count()==1,name+" footfall");
            float foot=Rings()[0].w;
            Clear();
            props.CutGrowth(surface+up*2,surface+up*2+Vector3.right,.34f,new(Spring,32));
            props.CutGrowth(ground-up*.34f,ground-up*.34f+Vector3.right*.1f,.36f,new(Spring,32));
            reactions.Touch(Lance,surface+up*1.17f,1);
            Check(Count()==0 && reactions.Events==0,name+" high and buried casts leave no wash or reaction");
            Clear();
            // A non-fiery bolt enters the free surface and hits the bed.
            yield return WaterCastAt(Spring,ground,Check);
            var weak=Rings()[0];
            var profile=Shader.GetGlobalVectorArray("_WaterRing")[0];
            Check(Count()==1 && weak.w>foot && Abs(profile.x-surface.y)<.013f &&
                Abs(profile.y-wet)<.048f && (battle.Contact-ground).sqrMagnitude<.148f,
                $"{name} Springbolt strength {weak.w:F2}, depth {profile.y:F2}, surface {profile.x:F2}");
            View(name+"Bolt",surface,offset,.23f);
            yield return new WaitForSeconds(.415f);
            View(name+"Rings",surface,offset+up*2);
            Clear();
            // The bed event is also enough on its own, e.g. a field
            // spell which never had a projectile crossing the surface.
            props.GroundImpact(ground,1.17f,new(Spring,SpellDamage.Spring,2.65f));
            float stronger=Rings()[0].w;
            Check(Count()==1 && stronger>weak.w*1.37f,$"{name} stronger stationary load {stronger:F2}");
            Clear();
            yield return WaterCastAt(Lance,ground,Check);
            Check(Count()==1 && reactions.Events==1 && result==Reactions.Steam,
                $"{name} one combined Lance and Scald front, waves={Count()} combos={reactions.Events}");
            View(name+"Steam",surface,offset,.29f);
            Clear();
            props.GroundImpact(ground,3.66f,new(Meteor,SpellDamage.Meteor,1.5f));
            Marches.ApplyCraters();
            yield return new WaitForSeconds(.346f);
            var ring=Shader.GetGlobalVectorArray("_WaterRing")[0];
            Check(Count()==1 && Rings()[0].w>stronger && Abs(ring.x-surface.y)<.015f &&
                Abs(ring.y-Depth(ground))<.018f,$"{name} displaced earth, water {ring.y:F2} m deep at {ring.x:F2}");
            View(name+"Plume",surface,offset*1.66f,.87f);
            yield return new WaitForSeconds(.732f);
            View(name+"Foam",surface,offset*1.94f+up*5);
        }

        // The broken jetty includes a real plank just above the water.
        // A weak bolt must leave it intact. A heavy blow opens the inlet.
        var pier=Vector2.Lerp(Glassmere.Pier,Glassmere.PierEnd,.438f);
        Enter(pier);
        bool found=false;
        for(int j=0;j<20 && !found;j++)
        {
            var p=OnPath(pier+new Vector2(.13f,j*.157f-1.46f));
            if(Depth(p)<.17f || !Physics.Raycast(p+up*1.56f,-up,out var deck,1.62f,structure,ignore) ||
                deck.collider.name!="Forsaken jetty" || deck.point.y<Glassmere.Level+.081f)continue;
            found=true;
            yield return WaterCastAt(Lance,deck.point,Check,.4f);
            Check((deck.point-battle.Contact).sqrMagnitude<.09f && deck.collider.enabled &&
                WorldAudio.Ground(deck.point)==WorldAudio.Cue.StepSlate && Count()==0 && reactions.Events==0,
                $"dry jetty shields actual Lance at {battle.Contact:F2} over {Depth(p):F2} m");
            View("Pier",deck.point,new(-3.83f,2.94f,-3.13f));
            Clear();
            props.CutGrowth(deck.point+up*.053f,deck.point+up*.116f,.45f,new(Spring,32));
            bool leaked=props.GroundImpact(deck.point,2,new(Lance,SpellDamage.Lance));
            audio.Play(WorldAudio.Cue.Splash,deck.point,.84f);
            Check(!leaked && Count()==0,"intact pier shields sweeps, ground force and splash audio");
            props.Focus(deck.collider,deck.point,Vector3.left,new(Meteor,SpellDamage.Meteor,2));
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.36f);
            Clear();
            reactions.Touch(Lance,p+up*.07f,1);
            Check(WorldAudio.Ground(p)==WorldAudio.Cue.Splash && Count()==1 &&
                reactions.Events==1 && result==Reactions.Steam,"exposed jetty bed can scald after collapse");
            yield return new WaitForSeconds(.19f);
            View("PierOpen",deck.point,new(-3.83f,2.94f,-3.13f));
        }
        Check(found,"used a real jetty plank");

        // Test a second deck at matching horizontal coordinates from above
        // and underneath. The culvert is open on the sides of the gallery.
        Enter(new(-235,-62));
        bool under=false;
        for(float s=25.5f;s<36 && !under;s+=.5f)
        {
            var top=LanternKilns.P(.37f,LanternKilns.Gallery+.81f,s);
            var bed=Bed(top);
            if(Depth(bed)<.21f || !Physics.Raycast(top,-up,out var slab,1.2f,structure,ignore) ||
                slab.collider.name!=LanternKilns.Span || !WaterContact.Probe(bed,.13f,.2f,out _))continue;
            under=true;
            yield return WaterCastAt(Lance,slab.point,Check,.51f);
            Check((battle.Contact-slab.point).sqrMagnitude<.093f && Count()==0 && reactions.Events==0 &&
                WorldAudio.Ground(slab.point)==WorldAudio.Cue.StepSlate,"dry glass gallery over flooded fen");
            Clear();
            yield return WaterCastAt(Lance,bed,Check,.51f);
            Check((battle.Contact-bed).sqrMagnitude<.116f && Count()==1 && reactions.Events==1 &&
                WorldAudio.Ground(bed)==WorldAudio.Cue.Splash,"wet culvert directly below dry gallery");
            View("Culvert",bed+up*Depth(bed),new(-.53f,1.37f,-3.42f),.17f);
        }
        Check(under,"used an intact gallery above water");

        Enter(new(-188,-117));
        bool basin=false;
        for(int k=0;k<1200 && !basin;k++)
        {
            var p=OnPath(new(-204+k%40,-128+k/40));
            if(p.y< -1.02f || p.y>-.67f || Depth(p)>.01f || !Open(p,1.43f))continue;
            basin=true;
            var centre=new Vector3(p.x,-1.25f,p.z);
            var view=new Vector3(1.9f,5.54f,5.2f);
            float dry=FenWaterContrast(centre);
            View("FenDry",centre,view);
            props.GroundImpact(p,3.3f,new(Meteor,SpellDamage.Meteor,1.65f));
            Marches.ApplyCraters();
            yield return new WaitForSeconds(1.87f);
            Check(Depth(p)>.3f && WorldAudio.Ground(Bed(p))==WorldAudio.Cue.Splash && Count()==1,
                $"new fen crater fills to the waterline at {p:F2}, depth {Depth(p):F2}");
            View("FenFlooded",centre,view);
            float flooded=FenWaterContrast(centre);
            Check(dry>=0 && dry<2 && flooded>dry+3,$"water visible only after excavation, RGB delta {dry:F2} to {flooded:F2}");
            ResetCourt();
            Check(Depth(p)==0 && Abs(Bed(p).y-p.y)<.001f && Count()==0,"restored bank and cleared wave pool");
        }
        Check(basin,"selected a dry bank in the fen");

        // Compare the exact pre-impact queries of Cinder Halo and
        // Tidebreaker against their old allocating equivalents. Expand
        // into the stair tower to exercise a saturated buffer, then repeat
        // a smaller hit to check that no neighbours leaked into it.
        var station=Eastreach.LiftWatch;
        Enter(new(station.x,station.z));
        var shock=new Debris.Shock();
        int halo=Physics.OverlapSphere(station,4.5f).Length;
        int tide=Physics.OverlapSphere(station,3.5f,Physics.DefaultRaycastLayers,ignore).Length;
        float radius=36;
        int dense=Physics.OverlapSphere(station,radius).Length;
        if(dense<97){radius=112;dense=Physics.OverlapSphere(station,radius).Length;}
        bool complete=shock.Gather(station,4.5f)==halo && shock.Gather(station,radius)==dense;
        long before=System.GC.GetTotalMemory(false);
        for(int i=0;i<8;i++)
        {
            complete&=shock.Gather(station,3.5f,Physics.DefaultRaycastLayers,ignore)==tide;
            complete&=shock.Gather(station,4.5f)==halo;
        }
        long delta=System.GC.GetTotalMemory(false)-before;
        Check(complete && dense>96,$"shock contacts Halo {halo}, Tidebreaker {tide}, dense {dense}, 16 warm probes heap change {delta} bytes");

        // Compare equal-energy cold and burning marks in the same light.
        Enter(new(480,-208));
        var cold=OnPath(new(476,-207));
        var hot=OnPath(new(482,-207));
        props.GroundImpact(cold,2.34f,new(Spring,74));
        props.GroundImpact(hot,2.34f,new(Lance,74));
        float low=DrawnScar(cold),high=DrawnScar(hot);
        Check(low is >.48f and <.82f && high>.82f,$"cold and hot ground values {low:F3}, {high:F3}");
        View("Ash",(cold+hot)*.5f,new(.46f,5.8f,5.94f));
        reactions.OnReaction=null;
        ResetCourt();
        Debug.Log($"Water check passed={ok}");
        Application.Quit(ok?0:1);
    }
}

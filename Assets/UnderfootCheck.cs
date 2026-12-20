using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    IEnumerator UnderfootCheck()
    {
        yield return null;
        StartJourney(TestSlot("underfoot"),false);
        var hunt=props.hunt;
        var shade=hunt.feet;
        bool ok=true;
        void Check(bool yes,string why)
        {
            ok&=yes;
            Debug.Log($"Footing {yes} {why}, {shade.Bodies} bodies and {shade.Pads} feet");
        }
        void Look(Vector3 eye,Vector3 point)=>transform.SetPositionAndRotation(eye,Quaternion.LookRotation(point-eye));
        var noise=FindOcclusion();
        void Photograph(string name,int minimum,Hunt.Mob caster=null)
        {
            // SSAO uses a different blue-noise pattern for every render,
            // even in the same frame. Isolate depth projection for the
            // numeric comparison, then restore SSAO for the actual photo.
            if(noise)noise.SetActive(false);
            shade.renderer.enabled=false;
            ReadFrame();
            var off=ReadFrame();
            var control=ReadFrame();
            if(caster!=null)
            {
                var modes=new ShadowCastingMode[caster.render.Length];
                for(int i=0;i<modes.Length;i++)
                {
                    modes[i]=caster.render[i].shadowCastingMode;
                    caster.render[i].shadowCastingMode=ShadowCastingMode.Off;
                }
                var bright=ReadFrame();
                int direct=0;
                for(int i=0;i<bright.Length;i++)if(bright[i].g-off[i].g>6)direct++;
                for(int i=0;i<modes.Length;i++)caster.render[i].shadowCastingMode=modes[i];
                Debug.Log($"Footing cast light {name}, {direct} pixels, {caster.render.Length} renderers, pass {caster.render[0].sharedMaterial.FindPass("ShadowCaster")}");
            }
            shade.renderer.enabled=true;
            var on=ReadFrame();
            if(noise)noise.SetActive(true);
            int darker=0,brighter=0,peak=0,ambient=0;
            for(int i=0;i<off.Length;i++)
            {
                if(Abs(off[i].g-control[i].g)>3)ambient++;
                int d=off[i].g-on[i].g;
                if(d>3)darker++;
                if(d< -3)brighter++;
                peak=Max(peak,d);
            }
            Check(darker>minimum && brighter<Max(25,darker/6) && peak>9 && ambient<24,
                $"{name} changed {darker} darker, {brighter} lighter, strongest contact {peak}, unshaded noise {ambient}");
            Capture("Underfoot"+name,tick:false);
        }
        using var input=new FieldInput(this);
        yield return input.Tap(Key.F12);
        yield return input.For(.35f);
        Check(Reviewing && shade.renderer.enabled && shade.Bodies>=hunt.Count-1 && shade.Pads>=2,"moving roster");
        var actor=hunt.At((int)CreatureArt.Species.Pilgrim);
        var pos=actor.root.position;
        Look(new(0,2.45f,YardZ+2),new(0,0,YardZ-21));
        Photograph("Court",260);
        Look(pos+new Vector3(1.3f,.94f,3.2f),pos+Vector3.up*.77f);
        Photograph("Pilgrim",350,actor);
        if(!Physics.Raycast(actor.home+Vector3.up,Vector3.down,out var pavement,2,1<<11) ||
           !props.buildings.Resolve(pavement.collider,out var tile) || tile.obj.name!="Inlaid court paving" ||
           !actor.layered || !actor.Alive){Check(false,"tile or actor missing");Application.Quit(1);yield break;}
        actor.root.position=tile.obj.transform.position;
        Physics.SyncTransforms();
        hunt.Tick(Player,null,.016f);
        float stone=actor.footing;
        for(int i=0;i<5 && !tile.Broken;i++)
            props.Focus(tile.collider,actor.root.position,Vector3.down,new(Grimoire.Meteor,SpellDamage.Meteor,3));
        Physics.SyncTransforms();
        hunt.Tick(Player,null,.016f);
        float drop=stone-actor.footing;
        Check(tile.Broken && Abs(stone)<.03f && Abs(actor.footing-Hunt.YardBed)<.02f &&
            Abs(actor.root.position.y-Hunt.YardBed)<.02f,$"drop {drop:F3} m after paving loss");
        props.buildings.ClearDebris();
        pos=actor.root.position;
        Look(pos+new Vector3(1,.84f,2.16f),pos+Vector3.up*.31f);
        Photograph("Bed",1100);
        int living=shade.Bodies;
        hunt.RemoveSlain(actor.Id);
        hunt.Tick(Player,null,0);
        Check(shade.Bodies==living-1 && !actor.root.gameObject.activeSelf,"dead creature removed");
        hunt.Reset();
        Check(!shade.renderer.enabled && shade.Bodies==0 && shade.Pads==0,"cleared with roster");
        yield return input.Tap(Key.R);
        yield return input.For(.27f);
        Check(!tile.Broken && actor.Alive && Abs(actor.footing)<.022f && shade.renderer.enabled,"restored floor and roster");
        yield return input.Tap(Key.F9);
        StartJourney(TestSlot("underfoot-slope"),false);
        Hunt.Mob sentry=null;
        for(int i=0;i<hunt.Count;i++)
        {
            var m=hunt.At(i);
            if(m.species!=CreatureArt.Species.Pilgrim || m.layered || m.home.z> -125)continue;
            float delta=Marches.Height(m.home.x+.5f,m.home.z)-Marches.Height(m.home.x-.5f,m.home.z);
            if(Abs(delta)>.06f && Abs(delta)<.4f){sentry=m;break;}
        }
        Check(sentry!=null,"slope guard");
        if(sentry!=null)
        {
            var here=sentry.home;
            Marches.GroundView(here);
            for(int j=0;j<13;j++)hunt.Tick(here,null,.017f);
            pos=sentry.root.position;
            Look(pos+new Vector3(2.72f,1.79f,2.25f),pos+Vector3.up*.81f);
            Check(shade.Pads>0 && shade.Bodies>0 && sentry.Alive,"walking on uneven land");
            Photograph("Slope",80,sentry);
        }
        Debug.Log("Underfoot check passed="+ok);
        Application.Quit(ok?0:1);
    }
}

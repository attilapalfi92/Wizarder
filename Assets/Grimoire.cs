using UnityEngine;
using static UnityEngine.Mathf;

// Spell IDs are persistent, independent of tree and quickbar order.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal static class Grimoire
{
    internal const int Fracture=0, Halo=1, Rime=2, Sky=3, Crown=4, Jet=5, Shear=6,
        Funnel=7, Hole=8, Crush=9, Blade=10, Wake=11, Echo=12, Reverse=13,
        Magma=14, Moths=15, Bell=16, Lance=17, Meteor=18, Spring=19,
        Orbit=20, Razor=21, Rain=22, Brand=23, Thunder=24;
    internal readonly struct Page
    {
        internal readonly string name,voice,action;
        internal readonly float seconds;
        internal Page(string name,string voice,float seconds,string action)
        {
            this.name=name;this.voice=voice;this.seconds=seconds;this.action=action;
        }
    }
    internal static readonly Page[] Book={
        new("Reality Fracture",null,.65f,"Part everything along a thirty-metre plane."),
        new("Cinder Halo",null,.65f,"Draw a ring of fire into a rolling disc."),
        new("Rime Swarm",null,.16f,"Slow a target in a shower of crystals."),
        new("Forked Sky",null,.29f,"Arc through three exposed targets."),
        new("Crown of Wildfire","Wildfire",.92f,"Send a wall of fire out in every direction."),
        new("Tidebreaker","Jet",.48f,"Punch through the air with a jet of water."),
        new("Galeshear","Shear",.38f,"Lash the target with a spinning gale."),
        new("Stormspire","Funnel",.86f,"Hold and steer the funnel. Release to disperse."),
        new("Black Hole","Horizon",.88f,"Launch a starved singularity through the crowd."),
        new("Gravity Crush","Crush",.69f,"Fold the sky down onto the aimed ground."),
        new("Vesper Blade","Blade",0,"Click to swing. Chain four cuts and repeat."),
        new("Winter's Wake","Floe",.71f,"Raise a running fracture of ice underfoot."),
        new("Cathedral Echo","Echo",.59f,"Bank sound off walls. Its echo strikes again."),
        new("Tidal Reversal","Reverse",.56f,"Overturn gravity along the street."),
        new("Magma Choir","Magma",.68f,"Open a spreading fan of volcanic vents."),
        new("Ashen Pilgrims","Moths",0,"Loose a brood of fire moths that hunt by sight."),
        new("The Drowned Bell","Bell",.78f,"Imprison a group in a rising globe of water."),
        new("Ember Lance","Lance",.34f,"Pierce the target with a fast lance of embers. Sparks scatter on contact."),
        new("Starfall","Meteor",1.10f,"Pull a meteor from orbit. Its shock wave hurls enemies and breaks stone."),
        new("Springbolt","Spring",.36f,"Concentrate water into a swift bolt. Click again during the cast to follow up."),
        new("Orbit","Orbit",.41f,"Collapse a knot of gravity on contact, pulling nearby enemies toward it."),
        new("Razorwind","Razor",.32f,"Send a crescent of air through a line of enemies. Stone stops its flight."),
        new("Bitter Rain","Rain",.77f,"Call down a freezing shower. Successive volleys slow enemies in the circle."),
        new("Furnace Brand","Brand",.55f,"Set a fiery seal on the ground. It erupts when an enemy enters."),
        new("Thunderclap","Thunder",.63f,"Drive a cone of compressed air through the crowd and throw enemies back.")
    };
    internal static bool Automatic(int kind)=>kind is Rime or Sky or Jet or Shear or Echo or Lance or Spring or Orbit or Razor or Brand;
    internal static string Mode(int kind)=>kind switch {
        Blade=>"Click to chain",Funnel=>"Hold to steer",Moths=>"Click to cast",
        _=>Automatic(kind)?"Click to cast":"Hold, then release"
    };
}

// Volumes and release notes are independent of the positional contact pool.
internal sealed class SpellVoices
{
    readonly AudioSource bed,wind;
    readonly AudioSource[] voices=new AudioSource[6];
    readonly AudioClip[] notes=new AudioClip[Grimoire.Book.Length];
    int voice;
    internal SpellVoices(Transform listener)
    {
        AudioSource Voice(AudioClip clip=null)
        {
            var a=listener.gameObject.AddComponent<AudioSource>();
            a.playOnAwake=false;a.loop=clip!=null;a.clip=clip;a.volume=0;return a;
        }
        for(int i=4;i<notes.Length;i++)notes[i]=Resources.Load<AudioClip>("Audio/Art"+Grimoire.Book[i].voice);
        for(int i=0;i<voices.Length;i++)voices[i]=Voice();
        bed=Voice(Resources.Load<AudioClip>("Audio/ArtGather"));wind=Voice(notes[Grimoire.Funnel]);
    }
    internal void Strike(int kind,float pitch=1)
    {
        if(kind==Grimoire.Funnel)return;
        var a=voices[voice++%voices.Length];
        a.Stop();a.clip=notes[kind];a.volume=.76f;a.pitch=pitch;a.Play();
    }
    internal void Fade(int holding,float charge)
    {
        void Cross(AudioSource s,float target,float pitch)
        {
            if(target>0 && !s.isPlaying)s.Play();
            s.volume=MoveTowards(s.volume,target,Time.unscaledDeltaTime*3);
            if(s.volume==0 && s.isPlaying)s.Stop();
            if(target>0)s.pitch=pitch;
        }
        bool channel=holding==Grimoire.Funnel && charge>=1;
        Cross(bed,holding<0 || channel?0:.12f+.26f*charge,.59f+.074f*(holding%6)+.33f*charge);
        Cross(wind,channel?.68f:0,1);
    }
    internal void Clear()
    {
        foreach(var v in voices)if(v)v.Stop();
        if(bed){bed.Stop();bed.volume=0;}
        if(wind){wind.Stop();wind.volume=0;}
    }
}

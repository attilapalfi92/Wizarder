using UnityEngine;
using static CreatureArt;

internal sealed partial class Hunt
{
    // These optional victories follow the ten original regional guardians
    // in each journey's save mask. The Last Lens keeps its own quest flag.
    internal const int LegacyCount=3;
    internal readonly Mob[] Legacies=new Mob[LegacyCount];
    internal static int LegacyBit(int id)=>Hearthfires.Summit+id;

    void SummonLegacy()
    {
        void Summon(int id,Species species,Vector3 seat,float size,int level,string title)
        {
            var m=Legacies[id]=Spawn(species,seat.x,seat.z);
            m.layered=true;
            m.home=seat;
            var data=m.data;
            m.data=new Definition(data.Title,data.Health,data.Pace,size,data.Height,data.Radius,data.Surface);
            m.root.localScale=Vector3.one*size;
            m.Elite=true;
            m.Legacy=id;
            m.Title=title;
            m.Level=level;
            m.regalia=LegacyRegalia(m,id);
            m.regalia.gameObject.layer=m.root.gameObject.layer;
            Variants.Add((m.species,m.regalia,m.Title,m.Level,true));
        }
        Summon(0,Species.Forester,HangingAbbey.Boss,1.55f,32,"The Broken Cantor");
        Summon(1,Species.Augur,SunkenCrown.Boss,1.6f,34,"Lady of the Well");
        Summon(2,Species.Ram,Dawnwatch.Boss,1.9f,38,"The Last Harp");
    }

    internal void RestoreVictories(Journey journey)
    {
        if(!campaign || Reviewing)return;
        for(int i=0;i<Elites.Length;i++)
            if(journey.Victory(i))RemoveSlain(Elites[i].Id);
        for(int i=0;i<Legacies.Length;i++)
            if(journey.Victory(LegacyBit(i)))RemoveSlain(Legacies[i].Id);
    }
}

using static UnityEngine.Mathf;

// Actual combat and the Grimoire share the unmodified damage of a hit.
// Preview individual packets at the player's power, before distance,
// cover, level difference, shields or the extra damage from reactions.
internal static class SpellDamage
{
    internal const int Fracture=118, Halo=143, HaloEdge=38, Rime=26, Sky=38, Arc=24,
        Crown=129, CrownEdge=74, Shear=62, Funnel=7, FunnelEdge=3, Hole=22, Collapse=174,
        Crush=216, Wake=91, Echo=28, Bounce=8, Reverse=61, Drop=42, Magma=119, Moths=11,
        Bell=18, Burst=81, Lance=38, Meteor=296, Spring=32, Orbit=31, Razor=27, Rain=21,
        Brand=104, Thunder=97;
    internal const float JetScale=.56f,EchoScale=.49f;
    internal const int Showers=5,Brood=9;
    internal static int Blade(int step)=>step switch {0=>54,1=>56,2=>69,_=>116};

    internal static string Preview(int id,float strength)
    {
        int D(float baseHit)=>RoundToInt(baseHit*strength);
        string Hit(int amount,int range)=>$"{D(amount)} damage    ·    {range} m";
        string Double(int a,int b,string extra)=>$"{D(a)} + {D(b)} damage    ·    {extra}";
        return id switch {
            Grimoire.Fracture=>Hit(Fracture,(int)Breakables.Reach),
            Grimoire.Halo=>$"Up to {D(Halo)} damage    ·    95 m",
            Grimoire.Rime=>Hit(Rime,(int)Elements.Book[0].range),
            Grimoire.Sky=>$"{D(Sky)} damage    ·    {D(Arc)} per arc",
            Grimoire.Crown=>$"{D(CrownEdge)}–{D(Crown)} damage    ·    11 m",
            Grimoire.Jet=>$"Up to {D(Halo*JetScale)} damage    ·    46 m",
            Grimoire.Shear=>Hit(Shear,56),
            Grimoire.Funnel=>$"{D(FunnelEdge)}–{D(Funnel)} per pulse    ·    31 m",
            Grimoire.Hole=>Double(Hole,Collapse,"47 m"),
            Grimoire.Crush=>Hit(Crush,43),
            Grimoire.Blade=>$"{D(Blade(0))} / {D(Blade(1))} / {D(Blade(2))} / {D(Blade(3))} per cut",
            Grimoire.Wake=>$"{D(Wake)} damage    ·    2.7 s chill",
            Grimoire.Echo=>$"{D(Echo)} + {D(Bounce)} per bounce, then up to {D(Halo*EchoScale)}",
            Grimoire.Reverse=>Double(Reverse,Drop,"26 m"),
            Grimoire.Magma=>$"{D(Magma)} damage    ·    1 hit per foe",
            Grimoire.Moths=>$"{Brood} moths    ·    {D(Moths)} damage each",
            Grimoire.Bell=>Double(Bell,Burst,"34 m"),
            Grimoire.Lance=>Hit(Lance,58),
            Grimoire.Meteor=>$"Up to {D(Meteor)} damage    ·    66 m",
            Grimoire.Spring=>Hit(Spring,52),
            Grimoire.Orbit=>$"Up to {D(Orbit)} damage    ·    36 m",
            Grimoire.Razor=>Hit(Razor,39),
            Grimoire.Rain=>$"{Showers} volleys    ·    up to {D(Rain)} each",
            Grimoire.Brand=>$"Up to {D(Brand)} damage    ·    42 m",
            Grimoire.Thunder=>Hit(Thunder,14),
            _=>throw new System.ArgumentOutOfRangeException(nameof(id))
        };
    }
}

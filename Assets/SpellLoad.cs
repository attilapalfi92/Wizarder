using static UnityEngine.Mathf;
using static Grimoire;

// One packet, measured in the same units as a hit before creature defences.
// The spell that landed supplies the power, even after a quickbar change.
internal readonly struct SpellLoad
{
    internal enum Material { Leaves, Glass, Wood, Iron, Stone, Rock, Ice }
    internal readonly int spell;
    internal bool Burning=>Reaction is Reactions.Spiral or Reactions.Nova || spell is Halo or Lance or Magma or Meteor or Crown or Brand or Moths;
    // Violent gravity impacts still throw solid ice. Sustained heat
    // and superheated water can take a thin section straight to vapour.
    internal bool Thaws=>Reaction is Reactions.Steam or Reactions.Spiral ||
        spell is Halo or Lance or Magma or Brand or Moths;
    internal readonly float energy;
    readonly byte reaction;
    internal int Reaction=>reaction-1;
    internal SpellLoad(int art,float amount,float power=1,int reaction=-1)
    {
        spell=art;
        this.reaction=(byte)(reaction+1);
        energy=Max(0,amount*power);
    }

    internal static Material Surface(string name)=>name switch {
        "Marigold" or "Moss" or "Ground cover" or "Bentgrass"=>Material.Leaves,
        "Lantern" or "The eclipsed star"=>Material.Glass,
        "Tree" or "Amber ash" or "Hartwood ash" or "Silver fir" or "Fen cypress" or "Log" or "Stump" or
            "Barrel" or "Cask" or "Pail" or "Coffer" or "Ladder"=>Material.Wood,
        "Court railing" or "Gaslight" or "Gate" or "Meridian" or "Sighting rings" or
            "Choir screens" or "Choir grille" or "Resonant bronze" or "Scald bell" or
            "Clapper" or "Resonator"=>Material.Iron,
        "Bedrock" or "Granite" or "Crag" or "Shale" or "Sandstone"=>Material.Rock,
        _=>Material.Stone
    };

    internal float Against(Material surface)
    {
        // Preserve the actual pair through distance falloff and terrain
        // contacts. Only environmental damage uses these material ratios.
        if(reaction!=0)
        {
            float response=Reaction switch {
                Reactions.Steam when surface==Material.Ice=>3.26f,
                Reactions.Frost when surface==Material.Glass=>2.23f,
                Reactions.Tide when surface is Material.Wood or Material.Leaves=>1.61f,
                Reactions.Spiral when surface is Material.Wood or Material.Leaves=>2.09f,
                Reactions.Nova when surface is Material.Ice or Material.Glass=>2.48f,
                Reactions.Rift when surface is Material.Rock or Material.Stone=>1.94f,
                _=>1
            };
            return energy*response;
        }
        // Heat readily chars a wooden frame. Focused blades cut along a
        // seam. Gravity and resonance carry deeply through mineral blocks.
        // A hot spell opens glacial ice quickly. Wind can break its
        // brittle edge while cold shards leave only shallow scores.
        if(surface==Material.Ice)
        {
            if(Burning)return energy*2.32f;
            return energy*(spell switch {
                Echo or Thunder=>2.15f,
                Rime or Wake=>.65f,
                Blade or Shear or Fracture or Crush=>1.58f,
                Hole or Reverse=>1.25f,
                _=>1
            });
        }
        bool fuel=surface is Material.Leaves or Material.Wood;
        bool mineral=surface is Material.Stone or Material.Rock;
        float ratio=spell switch {
            Blade=>2, Fracture=>1.48f, Shear=>1.63f, Razor=>fuel?2:1.21f,
            Halo or Crown or Moths or Brand or Lance=>fuel?1.8f:mineral?.76f:1,
            Jet or Wake=>mineral?1.28f:1.17f,
            Echo or Thunder=>surface==Material.Glass?3:mineral?1.53f:1.15f,
            Crush or Meteor or Magma or Hole or Reverse=>mineral?1.25f:1,
            Sky=>surface==Material.Iron?1.85f:1,
            _=>1
        };
        return energy*ratio;
    }

    // Pressure decreases towards the rim. Even a glancing hit leaves a
    // small amount of wear instead of requiring a single threshold hit.
    internal SpellLoad At(float relativeDistance)=>
        new(spell,energy*(1-.82f*SmoothStep(0,1,relativeDistance)),reaction:Reaction);
    internal float Push=>Clamp(Sqrt(energy/88),.34f,2.35f);
}

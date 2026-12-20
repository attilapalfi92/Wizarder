using UnityEngine;

internal sealed partial class ReviewObjects
{
    static partial void DawnAnnex(Annex a)
    {
        // Each study preserves all its original bearings and lighting.
        var origin=new Vector2(Dawnwatch.Boss.x,Dawnwatch.Boss.z);
        a.Group("Dawnwatch amphitheatre",10.47f,168,origin,0,.12f,55,
            "Harp aisle","Theatre benches","Dawn arcade","Upper passage","Morning loggia","Ivory keys",
            "Step torches","Choir shield");
        a.Group("Cantabile and chime vault",20.15f,168,origin,0,.204f,55,
            Dawnwatch.Bearing,"Orchestra steps",Dawnwatch.Bridge,"Chime vault","Hidden carillon",Dawnwatch.SecretDoors[0]);
        a.Group("The great lyre",30.11f,168,origin,0,.119f,55,
            "Lyre foot","Gilt antler","Lyre ice","Lyre finial","Sounding board","Harp neck",
            "Harp string","Harmonic","Tuning pegs","Sun of Dawnwatch");
        a.Group("Boreal tower",38.24f,168,origin+new Vector2(34.21f,3.58f),0,.183f,13,
            "Chorus tower","Boreal crown","Boreal heart","Boreal needle","Frozen diadem");
        a.Group(ArenaInlay.Dial,39,216,origin,0,.254f,.4f,ArenaInlay.Dial);
    }
}

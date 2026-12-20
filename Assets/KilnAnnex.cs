using UnityEngine;
using static LanternKilns;

internal sealed partial class ReviewObjects
{
    static partial void KilnAnnex(Annex a)
    {
        Vector2 Site(float north,float west)
        {
            var p=P(north,0,west);
            return new(p.x,p.z);
        }
        a.Group("Kilns · courtyard gate",-37,228,Site(0,0),90,.61f,5.3f,
            "Furnace portal","Glassmakers' eye","Gate cresset");
        a.Group("Kilns · fluted chimney",-28,228,Site(10,.1f),90,.356f,1,
            "Glass furnace","Melting pots","Fluted chimney","Caged chimney lantern");
        a.Group("Kilns · sawtooth wall",-19,228,Site(17.9f,-.23f),90,.527f,1,
            "Kiln sawtooth wall","Bottle glass");
        // Mount the local interlock too. Cutting the red trip chain here
        // cannot open the real shutter or consume a journey reward.
        var hoist=a.Group("Kilns · working hoist",-10,228,Site(-16,20),90,.689f,1.59f,
            KilnHoist.Frame,KilnHoist.Ballast,KilnHoist.Sheave,Chain,Lift);
        KilnHoist.Replica(hoist);
        a.Group("Kilns · blowpipes",10,228,Site(21.72f,13.62f),0,1.6f,1,
            "Glassmaker's bench","Blowpipes");
        a.Group("Kilns · lehr arch",19,228,Site(10,23.3f),90,.936f,1,
            "Lehr arch","Lehr signal");
        a.Group("Kilns · waterwheel",28,228,Site(-20.85f,47),180,.96f,1,
            "Sluice cradle","Sluice axle","Broken waterwheel");
        a.Group("Kilns · culvert",37,228,Site(5.78f,30),180,.97f,1,
            "Cooling culvert","Culvert light");
        a.Group("Kilns · hanging gallery",-36,240,Site(0,30.5f),180,.502f,7.5f,
            "Gallery abutment","Gallery landing","Annealing bow",LanternKilns.Joint,Span);
        a.Group("Kilns · high stairs",-23,240,Site(0,15.75f),180,.534f,8.31f,
            "Gallery abutment","Gallery landing","Kiln gallery stairs");
        a.Group("Kilns · towpath",-10,240,Site(8,22.1f),180,.773f,4.49f,
            "Kiln towpath","Cooling baffle");
        a.Group("Kilns · mandrel",10,240,Site(0,79.68f),90,.433f,8.83f,
            "Mandrel pier","Finishing brazier","Lehr mandrel","Mandrel glass","Mandrel core");
        a.Group("Kilns · crucible floor",23,240,Site(0,65),90,.306f,1,
            "Glassblower's mould","Glassblower's hub");
        a.Group("Kilns · retort house",36,240,Site(20,65),180,.866f,4.43f,
            "Glassmaker's vault","Glassmaker's vault walls","Retort roof",SecretDoors[0],"Glassmaker's lamp");
    }
}

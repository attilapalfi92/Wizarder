using UnityEngine;

internal sealed partial class ReviewObjects
{
    static partial void WestAnnex(Annex a)
    {
        var p=Westreach.Landmarks;
        a.Sample("Hartwood ash",-8.5f,60,"Hartwood ash",1.14f);
        a.Sample("Western granite",-16.3f,60,"Western granite",1.29f,23);
        a.Group("Antler gate",-26.4f,60,p[0],99,.54f,
            "Antler gate pier","The hart's antlers","The forester's star");
        a.Group("Ash circle",-37.7f,60,p[1],78,.337f,"Ash circle");
        a.Sample("Riven basalt",5.17f,60,"Riven basalt",.96f,19);
        a.Group("Hunting lodge",10.5f,60,p[2],85,.394f,
            "Hunting lodge truss","Hunting lodge wall","Lodge shingles","Lodge hearth",
            "Lodge closet","Lodge shutters",Westreach.Frieze,Westreach.Floor,Westreach.Settle);
        a.Sample("Abbey guidepost",15.8f,60,"Abbey guidepost",1,11);
        a.Group("The dry millwheel",23,60,p[3],21,.468f,"Mill bearing","The dry millwheel");
        a.Group("White Stair watch",35.9f,60,p[5],98,.212f,"White Stair watch","Stairwatch lantern");
        a.Group("High watercourse",-14,72,p[4],-58,.257f,"High watercourse pier","High watercourse");
        a.Group("Frost chapel",-33,72,p[6],-59,.419f,
            "Chapel lancet","Chapel side bay","Frost chapel rose","Chapel niche","Chapel seal");
        var crossing=(Westreach.BridgeFrom+Westreach.BridgeTo)*.5f;
        a.Group("Ravine footbridge",18.6f,72,crossing,-54.52f,.265f,"Ravine anchorage","Ravine footbridge");
        a.Group("South beacon",37.9f,72,p[8],-34,.443f,"South beacon","Six lanterns");
    }
}

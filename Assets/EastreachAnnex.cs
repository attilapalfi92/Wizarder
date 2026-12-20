using UnityEngine;

internal sealed partial class ReviewObjects
{
    static partial void EastAnnex(Annex a)
    {
        var sites=Eastreach.Landmarks;
        a.Group("Ember Gate",-37,84,sites[0],-86,.324f,"Wash gatehouse","Ember finial","Winged lintel");
        a.Group("Sirocco Window",-26,84,sites[1],-111,.234f,"Sirocco abutment","Sirocco window","Rain chimes");
        a.Group("Caravan market",-15,84,sites[3],24,.333f,"Basin arcade","Market vault","Caravan awning");
        a.Sample("Water jar",-6,84,"Water jar",1.44f);
        a.Sample("Date palm",8,84,"Date palm",.98f);
        a.Sample("Doum palm",20,132,"Doum palm",.84f);
        a.Group("Noria and windcatcher",17,84,sites[2],-58,.247f,"Windcatcher","Windcatcher shutters",
            "Noria bearing","Tide wheel","Lift channel");
        a.Group("Salt Gardens",26,84,sites[4],-14,.236f,"Salt colonnade","Spring arch","Lime steps");
        a.Group("Water calendar",37,84,sites[5],-104,.337f,"Solstice plinth","Calendar ring","Calendar needle");

        // Take three complete arches, including their four supporting feet.
        // Showing only a loose span would bypass the bearing relationships.
        var mid=(Eastreach.BridgeFrom+Eastreach.BridgeTo)*.5f;
        var flow=Eastreach.BridgeTo-Eastreach.BridgeFrom;
        float face=Mathf.Atan2(flow.x,flow.y)*Mathf.Rad2Deg-90;
        a.Group("Sun Canal",-36.5f,96,mid,face,.177f,26,"Sun canal pier","Sun canal span");
        a.Group("Canal archive",-25,96,sites[7],0,.386f,"Canal archive","Archive roof","Jade seal");
        a.Group("Mirror pavilion",-15,96,sites[10],0,.442f,"Mirror pavilion","Prism cupola","Mirror seal");
        a.Sample("Flood gauge",-6,96,"Flood gauge",1.13f);
        a.Sample("Century flower",5.9f,96,"Century flower",1.13f);
        a.Sample("Ribbon sandstone",10.7f,96,"Ribbon sandstone",1.13f);
        a.Sample("Wind pillar",16.2f,96,"Wind pillar",1.37f);
        a.Group("Flood keepers",25.7f,96,sites[8],116,.302f,"Flood keeper plinth","Flood keeper","Keeper's crown");
        a.Group("Intake sluice",37,96,sites[9],-61,.387f,"Sluice tower","Sluice beam","Sluice teeth");
    }
}

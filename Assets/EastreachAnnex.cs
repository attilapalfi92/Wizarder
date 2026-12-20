using UnityEngine;

internal sealed partial class ReviewObjects
{
    internal const string RyeBed="Dry rye",RushBed="Salt rushes";
    internal static bool GardenCheck(Breakables props,bool strike)
    {
        Physics.SyncTransforms();
        return props.InspectPlant(RyeBed,strike) && props.InspectPlant(RushBed,strike);
    }
    void GardenAnnex(Breakables props,Transform parent,Material stone,Material rye,Material rushes)
    {
        void Bed(string title,float x,bool wet,Material foliage)
        {
            if(!foliage)return;
            const int row=228;
            var site=new Vector3(x,0,North+row);
            var soil=wet?new Color(.107f,.147f,.096f):new Color(.517f,.311f,.174f);
            var pot=Masonry.YardPlanter(soil).Build("Planting bed",stone);
            pot.transform.SetParent(parent,false);
            pot.transform.position=site;
            var go=new GameObject(title);
            go.transform.SetParent(parent,false);
            go.transform.position=site+Vector3.up*.249f;
            var mesh=Eastreach.YardClump(title,wet,new(site.x,site.z),out var tips);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var draw=go.AddComponent<MeshRenderer>();
            draw.sharedMaterial=foliage;
            if(wet)
            {
                draw.sharedMaterial=new Material(foliage);
                draw.sharedMaterial.SetFloat("_Planter",1);
            }
            props.Plant(go,pot,tips);
            var study=new Exhibit{label=title,target=draw,aim=draw.bounds.center,stand=site-Vector3.forward*2.67f};
            study.pieces.Add(go);
            collection.Add(study);
            ExtraBays=Mathf.Max(ExtraBays,Mathf.CeilToInt((row+2-56)/8f));
        }
        Bed(RyeBed,-31.38f,false,rye);
        Bed(RushBed,-24.48f,true,rushes);
    }

    static partial void EastAnnex(Annex a)
    {
        var sites=Eastreach.Landmarks;
        a.Group("Ember Gate",-37,84,sites[0],-86,.324f,"Wash gatehouse","Ember finial","Winged lintel");
        a.Group("Sirocco Window",-26,84,sites[1],-111,.234f,"Sirocco abutment","Sirocco window","Rain chimes");
        a.Group("Caravan market",-15,84,sites[3],24,.333f,"Basin arcade","Market vault","Caravan awning");
        a.Sample("Water jar",-6,84,"Water jar",1.44f);
        a.Sample("Date palm",8,84,"Date palm",.98f);
        a.Sample("Doum palm",20,132,"Doum palm",.84f);
        NoriaDrive.FitStudy(a.Group("Noria and windcatcher",17,84,sites[2],-58,.247f,80,
            "Windcatcher","Windcatcher shutters",NoriaDrive.Bearing,NoriaDrive.Wheel,NoriaDrive.Flume,NoriaDrive.Pier,
            Eastreach.LiftSteps,Eastreach.LiftTurn,Eastreach.LiftGallery,Eastreach.LiftCase,Eastreach.LiftSeal));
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

internal static partial class Eastreach
{
    // Keep these small enough to fit the existing herbarium planters.
    // Each rooted cluster owns consecutive strips, including the heads
    // of reeds. The yard keeps them separate from the campaign mask.
    internal static Mesh YardClump(string title,bool wet,Vector2 site,out int[] tips)
    {
        var plant=new Leaves();
        var seed=new Seed(wet?891054:59341);
        int count=wet?8:17;
        tips=new int[count];
        for(int i=0;i<count;i++)
        {
            var p=new Vector3(Mathf.Lerp(-.95f,.95f,(float)i/(count-1)),0,.18f*Mathf.Sin(2.41f*i));
            if(wet)
                Reed(plant,seed,p,i%3==0?.73f:seed.Range(.91f,1.25f),seed.Range(.66f,1),seed.Value,i%3!=0);
            else
                Rye(plant,seed,p,seed.Range(.37f,.62f),Color.Lerp(new(.248f,.203f,.087f),new(.671f,.388f,.104f),seed.Value),inPot:true);
            tips[i]=plant.StripCount;
        }
        var mesh=plant.Bake(title);
        var anchors=new Vector2[mesh.vertexCount];
        System.Array.Fill(anchors,site);
        mesh.uv2=anchors;
        return mesh;
    }
}

using UnityEngine;

internal static partial class HeartwoodBarrow
{
    // The ring around the tree is split into separate studies. The whole
    // crown has its own bearings, with no miniature plinth under the bole.
    internal static void Studies(ReviewObjects.Annex a)
    {
        static Vector2 At(Vector3 p)=>new(p.x,p.z);
        static Vector2 Site(float x,float s)=>At(P(x,0,s));
        var wood=a.Group("Barrow · the ancient ash",-37,252,At(Ash),0,.129f,2.2f,Stump,Stem,Bough);
        if(wood!=null)
        {
            foreach(var pair in wood)
            {
                if(pair.Key.obj.name!=Bough)continue;
                foreach(Transform child in pair.Key.obj.transform)
                    if(child.name=="Ash sprays")
                    {
                        var copy=Object.Instantiate(child.gameObject,pair.Value.obj.transform,false);
                        copy.name=child.name;
                    }
            }
            TimberFall.Replica(wood);
        }
        var root=Ash+Quaternion.Euler(0,9.56f*22.5f,0)*Vector3.forward*14.97f;
        a.Group("Barrow · arching root",-28,252,At(root),9.56f*22.5f+90,.408f,1.74f,Root);
        a.Group("Barrow · first circle",-19,252,At((Ring(3)+Ring(4))*.5f),78.75f,.601f,3.7f,Pier,Deck);
        a.Group("Barrow · stair of offerings",-10,252,Site(-13,26.5f),0,.318f,11.78f,Steps,Pier);
        a.Group("Barrow · western bearer",10,252,At((Ring(11)+Ring(13))*.5f),-90,.427f,6.54f,Bridge,Pier);
        a.Group("Barrow · antler gate",19,252,At(Gate),0,.409f,6.08f,GateStone,GateHead);
        var axis=Quaternion.Euler(0,350,0)*Vector3.forward;
        a.Group("Barrow · oath stone",28,252,At(Boss+axis*17.899f),170,.971f,1.66f,Oath);
        a.Group("Barrow · nine rings",37,252,At(Boss),0,.241f,1.1f,Wheel);

        a.Group("Barrow · thorn seal",-37,264,Site(-9,97),0,.553f,3.26f,Doorpost,SecretDoors[0],Lintel);
        a.Group("Barrow · burial mound",-28,264,Site(-9,97),0,.469f,1.67f,Tomb,Sod);
        a.Group("Barrow · causeway lamps",-19,264,Site(0,8),0,.72f,4.34f,Path,Offering);
        a.Group("Barrow · cairn of leaves",-10,264,Site(-21,89),37,1,1.43f,Cairn);
        a.Group("Barrow · ashes of the dead",10,264,Site(16.3f,46.661f),0,1,1.97f,ChamberWall,AshUrn);
        a.Group("Barrow · mortuary",19,264,Site(22.234f,42),-90,.486f,5.11f,ChamberWall,Cap,AshUrn);
        a.Group("Barrow · hanging wisp",28,264,Site(41.126f,36.87f),0,.49f,5.29f,Pillar,Crossing);
        a.Group("Barrow · turf and shale",37,264,Site(19,32),-12,.553f,1.38f,Hill);
    }
}
internal sealed partial class ReviewObjects
{
    static partial void BarrowAnnex(Annex a)=>HeartwoodBarrow.Studies(a);
}

using UnityEngine;
using static BlueFault;

internal sealed partial class ReviewObjects
{
    static void FaultAnnex(Annex a)
    {
        a.Span(BlueFault.Title,-33,300,Bays[0],Bays[1],69,.365f,
            Flank,Arch,Crest,Claw,Keystone);
        a.Sample(Spire,-20,300,Spire,.562f,23);
        a.Group(Armillary,-9.5f,300,new Vector2(Star.x,Star.z),-77,1.144f,3,Plinth,Armillary,Sun);
        a.Group(Seal,9.5f,300,new Vector2(StarX,Z-13.45f),0,1,2,Sill,Seal,Sun,Spire,Crest);
        a.Sample(Waylight,20,300,Waylight,1.57f,-6);
    }
}

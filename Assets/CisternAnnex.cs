using UnityEngine;
using static Cistern;

internal sealed partial class ReviewObjects
{
    static partial void CisternAnnex(Annex a)
    {
        Vector2 Spot(float e,float s)
        {
            var p=P(e,0,s);
            return new(p.x,p.z);
        }
        a.Group("Pylons of the flood",-37,276,Spot(0,0),0,.436f,7,Pylon,Arc,Mast,Gnomon);
        a.Group(Pass,-27,276,Spot(17,16),-90,.77f,4.7f,Capital,Pass);
        a.Sample(Beam,-17,276,Beam,.86f,90);
        a.Group(Step,-7,276,Spot(0,5),90,.175f,6.3f,Step,Bench);
        a.Group(Shore,7,276,Spot(8.09f,34),0,.69f,6,Shore,Counting);
        a.Group(Ascent,17,276,Spot(-18,18),90,.272f,2,Ascent,Rail);
        a.Group(Return,27,276,Spot(22.54f,56.53f),0,.546f,1.3f,Return,Alcove,Flume);
        a.Group(Well,37,276,Spot(-24.18f,65),0,.318f,2,Well,Stage,Pearl,Strut);
        a.Group(Safe,-37,288,Spot(4,46),0,.67f,1,Safe,Slates,Reliquary,SecretDoors[0]);
        a.Group(Needle,-27,288,Spot(62.4f,42.314f),0,1.1f,2,Needle,Dipper);
        a.Group(Dial,-17,288,Spot(48,34),0,.248f,1,Keel,Dial);
        a.Group(Bend,-7,288,Spot(2.5f,44),0,.31f,8,Pile,Bend);
        a.Sample(Ramp,7,288,Ramp,.322f);
        a.Group(High,19,288,Spot(14,50),90,.367f,3.2f,Stilt,High);
        a.Group(Cistern.Span,34,288,Spot(20,34),-90,.51f,7.2f,Frame,Wheel,Link,Counterweight,Grille,Bar,Cistern.Span);
        a.Group(Cutwater,26.5f,288,Spot(-8.94f,39),90,.42f,1,Cutwater);
    }
}

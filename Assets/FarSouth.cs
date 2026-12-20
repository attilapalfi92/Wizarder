using UnityEngine;
using static UnityEngine.Mathf;

// On the far side of Starfall three tracks descend to an inland lake.
// The long route round the foot of the mountains skirts both outer valleys.
// The shorter spine climbs between them, exposed to the higher level packs.
internal static partial class FarSouth
{
    internal static readonly Vector2[] Fires={
        new(-164,-874),new(206,-1136),new(-650,-1510),new(674,-1502),
        new(18,-1458),new(-389,-1804),new(400,-1792),new(14,-1910),HighPass.CampSite
    };
    internal static readonly string[] Names={
        "Cinder Stair","Glassmere","Black Orchard","Ivory Steps",
        "Windharp Vale","Storm Glacier","The Pale Choir","Dawnwatch",HighPass.Haven
    };
    internal static string Region(float x,float z)
    {
        if((HighPass.CampSite-new Vector2(x,z)).sqrMagnitude<23*23)return HighPass.Haven;
        if(HighPass.ConvoyReserve(x,z,9))return HighPass.Fleet;
        if(KiteStair.Inside(x,z))return KiteStair.Title;
        if(BlueFault.Inside(x,z))return BlueFault.Title;
        if(z>-1352)return Names[z>-967+37*Sin(.015f*x)?0:1];
        if(z< -1840+64*Cos(.006f*x) && Abs(x)<255)return Names[7];
        if(z< -1640+32*Sin(.012f*x))return Names[x<0?5:6];
        return Names[x< -326?2:x>322?3:4];
    }
    static Vector3 K(float x,float z,float h)=>new(x,h,z);
    // The last number is a surveyed height. Matching knots are junctions.
    // Long switchbacks keep the uphill grade within a walkable range.
    internal static readonly Vector3[][] Roads={
        new[]{ K(-156,-680,72),K(-208,-737,78),K(-205,-788,77),K(-116,-825,64),K(-164,-874,55),
               K(-243,-908,73),K(-312,-942,84),K(-336,-1000,88) },
        new[]{ K(164,-680,80),K(203,-749,82),K(172,-802,69),K(91,-810,59),K(36,-868,48),
               K(-55,-887,50),K(-164,-874,55) },
        new[]{ K(203,-749,82),K(267,-821,92),K(234,-902,80),K(282,-968,78),K(336,-982,82) },
        new[]{ K(282,-968,78),K(288,-1039,77),K(206,-1136,59),K(140,-1171,56),
               K(83,-1254,69),K(-34,-1286,78),K(-104,-1236,64),K(-164,-1102,51),
               K(-243,-1066,66),K(-312,-1087,79),K(-336,-1000,88) },
        new[]{ K(-164,-874,55),K(-109,-928,46),K(-139,-992,39),K(-164,-1102,51) },
        new[]{ K(36,-868,48),K(74,-936,41),K(167,-984,39),K(148,-1052,47),K(206,-1136,59) },
        new[]{ K(-243,-1066,66),K(-284,-1157,73),K(-239,-1242,91),K(-292,-1318,106),
               K(-368,-1372,108),K(-467,-1420,107),K(-554,-1352,110) },
        new[]{ K(206,-1136,59),K(274,-1184,73),K(281,-1272,75),K(366,-1365,90),
               K(442,-1410,93),K(514,-1352,90) },
        new[]{ K(-34,-1286,78),K(-65,-1354,70),K(23,-1398,63),K(18,-1458,56),
               K(-83,-1494,61),K(-172,-1473,75),K(-253,-1381,98),K(-292,-1318,106) },
        new[]{ K(18,-1458,56),K(94,-1475,57),K(191,-1421,73),K(289,-1455,81),
               K(366,-1365,90) },
        new[]{ K(-893,-1352,132),K(-901,-1419,119),K(-806,-1493,96),K(-738,-1478,89),
               K(-650,-1510,80),K(-552,-1471,94),K(-467,-1420,107) },
        new[]{ K(-650,-1510,80),K(-591,-1581,74),K(-481,-1594,86),K(-397,-1500,89),K(-368,-1372,108) },
        new[]{ K(-397,-1500,89),K(-294,-1500,82),K(-259,-1556,73),K(-172,-1473,75) },
        new[]{ K(442,-1410,93),K(539,-1468,77),K(581,-1543,69),K(674,-1502,76),
               K(766,-1447,94),K(883,-1442,95),K(918,-1352,106) },
        new[]{ K(674,-1502,76),K(754,-1578,68),K(859,-1551,88),K(883,-1442,95) },
        new[]{ K(581,-1543,69),K(477,-1557,62),K(363,-1518,68),K(289,-1455,81) },
        new[]{ K(-901,-1419,119),K(-964,-1545,126),K(-882,-1634,120),K(-905,-1773,147),
               K(-831,-1855,156),K(-696,-1829,153),K(-608,-1914,174),K(-500,-1859,166),
               K(-389,-1804,151),K(-331,-1701,134),K(-354,-1637,119),K(-481,-1594,86) },
        new[]{ K(-882,-1634,120),K(-804,-1667,111),K(-706,-1635,94),K(-591,-1581,74) },
        new[]{ K(-696,-1829,153),K(-587,-1753,133),K(-604,-1691,120),K(-706,-1635,94) },
        new[]{ K(859,-1551,88),K(933,-1615,100),K(919,-1753,116),K(839,-1817,142),
               K(702,-1805,151),K(657,-1893,171),K(537,-1916,174),K(476,-1841,164),
               K(400,-1792,143),K(449,-1683,120),K(439,-1622,100),K(363,-1518,68) },
        new[]{ K(754,-1578,68),K(668,-1638,83),K(622,-1719,108),K(512,-1717,121),K(449,-1683,120) },
        new[]{ K(622,-1719,108),K(697,-1734,129),K(702,-1805,151) },
        new[]{ K(18,-1458,56),K(84,-1548,71),K(-16,-1593,89),K(-90,-1568,101),
               K(-168,-1617,113),K(-107,-1682,127),K(10,-1658,140),K(98,-1706,152),
               K(46,-1774,169),K(-62,-1751,185),K(-111,-1835,199),K(-14,-1852,213),K(14,-1910,218) },
        new[]{ K(-259,-1556,73),K(-250,-1630,94),K(-168,-1617,113) },
        new[]{ K(84,-1548,71),K(213,-1527,62),K(289,-1455,81) },
        new[]{ K(213,-1527,62),K(256,-1616,88),K(207,-1692,113),K(236,-1763,130),
               K(327,-1830,141),K(400,-1792,143) },
        new[]{ K(-389,-1804,151),K(-292,-1839,163),K(-211,-1795,184),K(-111,-1835,199) },
        new[]{ K(-292,-1839,163),K(-357,-1935,184),K(-205,-1961,204),K(-91,-1946,213),K(14,-1910,218) },
        new[]{ K(327,-1830,141),K(277,-1919,166),K(185,-1970,191),K(119,-1904,209),K(14,-1910,218) },
        // Between the two fins directly behind the Lens. Follow the
        // descending moraine to meet both valley paths at the lower fork.
        new[]{ K(-12,-680,74),K(-11,-711,71),K(18,-742,70),K(-21,-776,61),K(-40,-835,57),K(-55,-887,50) }
    };
    // A crystalline divide. Snow in the shaded grooves, jagged rock along
    // exposed crests. The lowest knolls around Glassmere break the surface.
    internal static readonly Vector4[] Peaks={
        new(-93,-737,88,96),new(113,-736,124,102),new(-310,-765,169,126),new(138,-901,86,79),
        new(-173,-1304,152,118),new(186,-1278,163,136),new(78,-1334,101,123),
        new(-792,-1575,139,109),new(-948,-1870,196,156),new(-504,-1705,185,158),
        new(-368,-1557,127,127),new(-197,-1714,283,143),new(-439,-1936,237,128),
        new(648,-1409,137,112),new(822,-1677,168,128),new(534,-1631,145,107),
        new(324,-1704,211,124),new(161,-1814,306,146),new(473,-1991,239,143),
        new(74,-2007,269,91),new(-75,-2020,215,83)
    };

    // Follow a bare track for the first few metres. Above the tree line
    // a rock buttress might rise sixty metres behind a bend. Blend the
    // surveyed grade out over its scree slope, with irregular toes and
    // gullies. At a lake retain the inlet, causeway and surveyed shallows.
    internal static float RoadBed(float x,float z,float h,float centre,float d)
    {
        if(d>=94)return h;
        float relief=h-centre;
        float cut=Abs(relief);
        float grade=centre+.15f*(PerlinNoise(.092f*x,.098f*z)-.5f);
        if(d<=4.7f)return grade;
        float fan=PerlinNoise(.021f*x+36,.016f*z+91)-.5f;
        float reach=Min(94,24+cut*(relief>0?.91f:1.07f)+fan*(9+21*Blend(4,56,cut)));
        float slope=Blend(4.7f,reach,d);
        if(slope>=1)return h;
        // Retain small undulations on the shoulders of a high road.
        float rock=PerlinNoise(.091f*x+fan,.043f*z-.021f*x)-.5f;
        float spur=4*slope*(1-slope)*(fan*2.72f+rock)*Blend(5,26,d)*Min(cut*.11f,6.4f);
        float road=Lerp(grade,h,slope)+spur;
        if(z< -900 && z> -1220 && Abs(x)<155)
            road=Lerp(Lerp(grade,h,Blend(6,25,d)),road,Blend(1.09f,1.49f,Lake(x,z)));
        return road;
    }
    internal static float Height(float x,float z,float road)
    {
        float warp=PerlinNoise(.0091f*x+714,.0086f*z+18)-.5f;
        float rift=PerlinNoise(.0172f*x+908,.022f*z+10)-.5f;
        float fold=1-Abs(2*PerlinNoise(.033f*x-.012f*z+64,.018f*z)-1);
        // Broken rock strata trace several differently angled crests.
        // Offset the headwalls from the centre of their catchments. Faces
        // on either side of a saddle overlap, leaving a shallower saddle
        // where snow can collect and sharper ribs high on the horns.
        float ridge=0;
        float fault=1-Abs(2*PerlinNoise(.011f*x+.023f*z+928,.009f*z+19)-1);
        foreach(var p in Peaks)
        {
            float dx=x-p.x+warp*34,dz=z-p.y+21*rift;
            if(Abs(dx)>p.w*1.53f || Abs(dz)>p.w*1.53f)continue;
            if(dx*dx+dz*dz>p.w*p.w*2.31f)continue;
            float tilt=p.x*.118f+.37f*p.w;
            float co=Cos(tilt),sn=Sin(tilt);
            float u=(dx*co+sn*dz)/p.w,v=(dz*co-sn*dx)/p.w;
            // Each massif has an arete, two asymmetric satellite horns
            // and an inclined hanging glacier. The lobes are deliberately
            // spaced wider than a coarse terrain triangle on the horizon.
            float fracture=Sin(p.y*.167f);
            float line=v-.29f*Abs(u)+.08f*fracture;
            float left=1-.84f*Abs(u+.14f)-1.07f*Abs(line+.14f*u);
            float right=.88f+.063f*fracture-.76f*Abs(u-.35f)-1.25f*Abs(line-.16f);
            float spur=.71f-.81f*Abs(u+.52f)-1.18f*Abs(line-.13f*fracture);
            float apron=.62f-.47f*Abs(u-.15f)-.68f*Abs(v+.36f);
            float rise=Max(Max(left,right),Max(spur,apron));
            if(rise<=0)continue;
            float extent=Blend(2.3f,1.23f,u*u+v*v);
            float crest=1-Abs(2*PerlinNoise(36+3.8f*u+2*line+tilt,13+.87f*line)-1);
            float breakage=2.31f*(fault-.57f)+1.81f*(fold-.51f)+1.39f*(crest-.53f);
            float flank=p.z*extent*Max(0,.84f*rise+Min(.11f,rise*.24f)*breakage+.14f*warp*rise);
            float saddle=Max(0,1-Abs(flank-ridge)/17);
            ridge=Max(flank,ridge)+4.25f*saddle*saddle*Min(1,flank*.11f);
        }
        float floor=Lerp(84,43,Blend(705,960,-z))+31*Blend(1100,1380,-z)+
            109*Blend(1510,1950,-z)+20*Blend(141,804,Abs(x));
        float noise=warp*28+rift*11+Sin(.024f*x+.014f*z)*4;
        float erode=Blend(1.8f,18,road);
        float h=floor+noise*(.25f+.75f*erode)+ridge;
        float lake=Lake(x,z);
        h=Lerp(h,28.6f+2.6f*fold+rift*1.4f,Blend(1.6f,.76f,lake));
        float detritus=1-Abs(2*PerlinNoise(.128f*x+rift,.128f*z+warp)-1);
        h+=erode*(.42f+1.27f*Blend(86,171,h)+Min(12,ridge*.137f))*(detritus-.5f);
        return Glassmere.Bed(x,z,h)+Blend(943,1008,Abs(x))*(49+fold*41)+Blend(1965,2024,-z)*(39+fold*52);
    }
    static float Blend(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
    internal static float Lake(float x,float z)
    {
        float u=(x-9)/90,v=(z+1057)/98;
        return Sqrt(u*u+v*v)+.061f*Sin(.064f*z+.012f*x)+.044f*Cos(.115f*x+.03f*z);
    }
}

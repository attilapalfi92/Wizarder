using UnityEngine;
using static UnityEngine.Mathf;

// On the far side of Starfall two goat tracks descend to an inland lake.
// The long route round the foot of the mountains skirts both outer valleys.
// The shorter spine climbs between them, exposed to the higher level packs.
internal static partial class FarSouth
{
    internal static readonly Vector2[] Fires={
        new(-164,-874),new(206,-1136),new(-650,-1510),new(674,-1502),
        new(18,-1458),new(-389,-1804),new(400,-1792),new(14,-1910)
    };
    internal static readonly string[] Names={
        "Cinder Stair","Glassmere","Black Orchard","Ivory Steps",
        "Windharp Vale","Storm Glacier","The Pale Choir","Dawnwatch"
    };
    internal static string Region(float x,float z)
    {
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
        new[]{ K(327,-1830,141),K(277,-1919,166),K(185,-1970,191),K(119,-1904,209),K(14,-1910,218) }
    };
    // A crystalline divide. Snow in the shaded grooves, jagged rock along
    // exposed crests. The lowest knolls around Glassmere break the surface.
    static readonly Vector4[] Peaks={
        new(-12,-719,156,129),new(-310,-765,169,126),new(138,-901,86,79),
        new(-243,-1247,165,105),new(196,-1263,181,119),new(47,-1289,93,123),
        new(-786,-1569,147,109),new(-930,-1810,196,156),new(-555,-1666,179,158),
        new(-368,-1557,127,127),new(-197,-1714,283,143),new(-439,-1936,237,128),
        new(665,-1444,145,92),new(869,-1650,168,109),new(530,-1617,162,101),
        new(316,-1720,211,108),new(161,-1814,315,128),new(539,-1983,239,143),
        new(74,-2007,269,91),new(-75,-2020,215,83)
    };
    internal static float Height(float x,float z,float road)
    {
        float warp=PerlinNoise(.0091f*x+714,.0086f*z+18)-.5f;
        float rift=PerlinNoise(.0172f*x+908,.022f*z+10)-.5f;
        float fold=1-Abs(2*PerlinNoise(.033f*x-.012f*z+64,.018f*z)-1);
        float ridge=0;
        foreach(var p in Peaks)
        {
            float dx=x-p.x+warp*37,dz=z-p.y+26*rift;
            float d2=(dx*dx+dz*dz)/(p.w*p.w);
            if(d2<1)ridge=Max(ridge,p.z*(1-Sqrt(d2)));
        }
        float floor=Lerp(84,43,Blend(705,960,-z))+31*Blend(1100,1380,-z)+
            109*Blend(1510,1950,-z)+20*Blend(141,804,Abs(x));
        float noise=warp*28+rift*11+Sin(.024f*x+.014f*z)*4;
        float erode=Blend(1.8f,18,road);
        float h=floor+noise*(.25f+.75f*erode)+ridge*(.68f+.34f*fold+.31f*warp);
        float lake=Lake(x,z);
        h=Lerp(h,28.6f+2.6f*fold+rift*1.4f,Blend(1.6f,.76f,lake));
        float detritus=1-Abs(2*PerlinNoise(.128f*x+rift,.128f*z+warp)-1);
        h+=erode*(.42f+1.27f*Blend(86,171,h))*(detritus-.5f);
        return Glassmere.Bed(x,z,h)+Blend(943,1008,Abs(x))*(49+fold*41)+Blend(1965,2024,-z)*(39+fold*52);
    }
    static float Blend(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
    internal static float Lake(float x,float z)
    {
        float u=(x-9)/90,v=(z+1057)/98;
        return Sqrt(u*u+v*v)+.061f*Sin(.064f*z+.012f*x)+.044f*Cos(.115f*x+.03f*z);
    }
}

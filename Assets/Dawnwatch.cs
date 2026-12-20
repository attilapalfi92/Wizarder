using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class Dawnwatch
{
    // The three high roads meet north of the amphitheatre, at the flame.
    // Blend out towards their old grades before the switchback begins.
    internal static Vector3 P(float x,float rise,float south)=>new(14+x,218+rise,-1910-south);
    internal static readonly Vector3 Boss=P(0,0,39);
    internal static float Shelf(float x,float z,float h)
    {
        float east=x-14,south=-1910-z;
        float d=Sqrt(east*east+Pow(Max(0,Abs(south-27)-19),2));
        if(south>47 && d>37)
        {
            // Between the twin summits, a hanging valley opens behind the
            // lyre. Keep the back of the chapel level and the flanks steep,
            // with an irregular lip between the snow shelf and the horizon.
            float fold=PerlinNoise(east*.04f+17,south*.051f+82)-.5f;
            float ridge=PerlinNoise(east*.11f+732,south*.097f+52)-.5f;
            float run=SmoothStep(0,1,InverseLerp(47,76,south));
            float lateral=Abs(east-3*Sin(south*.125f)-6*fold);
            float valley=1-SmoothStep(0,1,InverseLerp(17,65,lateral));
            float border=1-SmoothStep(0,1,InverseLerp(49,65,Abs(east)));
            float snow=207+16*SmoothStep(0,1,InverseLerp(97,114,south));
            float baffle=Min(43,lateral)*.223f+13*fold+7*ridge;
            h=Lerp(h,snow+baffle,valley*run*border);
            h+=run*border*(1-valley)*(21*ridge+2.7f*Sin(h*.286f+fold));
        }
        return Lerp(218,h,SmoothStep(0,1,InverseLerp(37,64,d)));
    }
}

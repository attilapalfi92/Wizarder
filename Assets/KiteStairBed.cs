using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class KiteStair
{
    // Grade the longer route into the rock independently of all breakable
    // masonry. The walk through the vault remains open if the deck falls.
    static readonly float[] Ground={91,88.4f,84,81.94f,79.75f,75.48f,67.8f,65,68.4f,69.74f,69,69.31f,70,66.89f,64};
    static float Fade(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
    static float Box(float x,float z,float a,float b,float u,float v)=>
        Max(0,Max(Abs(x-a)-u,Abs(z-b)-v));

    internal static bool Reserve(float x,float z,float r)
    {
        if(!Inside(x,z,r))return false;
        if(Box(x,z,-173,-1208,36,11)<2+r || Box(x,z,-175,-1191,8,6)<2+r ||
           Box(x,z,-146,-1219,5,11)<2+r)return true;
        return (x<-223 || x>-122) && Marches.RoadDistance(x,z)<7.22f+r;
    }
    internal static float Bed(int x,int z,float h,ref float road)
    {
        if(!Inside(x,z,16))return h;
        var p=new Vector2(x,z);
        float old=road;
        float reach=32,weight=0,grade=0;
        for(int i=1;i<Low.Length;i++)
        {
            var u=Low[i-1];
            var line=Low[i]-u;
            float t=Clamp01(Vector2.Dot(p-u,line)/line.sqrMagnitude);
            float d=(p-u-line*t).sqrMagnitude;
            if(d>=22*22)continue;
            reach=Min(reach,Sqrt(d));
            float ratio=1/(1+d);
            ratio*=ratio;
            grade+=Lerp(Ground[i-1],Ground[i],t)*ratio;
            weight+=ratio;
        }

        // Hollow a wind-scoured gully out to the south, dropping back
        // under the viaduct. Keep parts of its original snow cornice.
        float v=z-North;
        float rough=PerlinNoise(5.6f+.081f*x,.116f*z+1.78f)-.5f;
        float depth=Abs(v+2.2f*Sin(.211f*x)+3*rough);
        float side=Fade(-211,-196,x)*Fade(-134,-149,x);
        float gully=side*Fade(28,7,depth);
        float bottom=58+2.31f*rough+3.13f*Sin(.19f*x+.168f*v)+.023f*Pow(x+174,2);
        h=Lerp(h,bottom,gully);
        if(weight>0)
        {
            float gradeAt=grade/weight;
            h=Lerp(h,gradeAt+.084f*rough,Fade(18.51f,4.1f,reach)*Fade(4.68f,10.52f,old));
            road=Min(old,reach);
        }
        // The lower chamber and its forecourt sit on a single terrace.
        // Weather the lip of the terrace, leaving the road shoulders,
        // paved floor and stone stair unchanged.
        float rim=Fade(4.41f,8.45f,reach)*Fade(5.38f,12.47f,old);
        float court=Box(x,z,-175,-1187.5f,6.72f,10.55f);
        h=Lerp(h,65,Fade(6.85f+4.2f*rough*rim,.35f,court));
        road=Min(road,Box(x,z,-175,-1186,0,7));
        h=Lerp(h,81.94f,Fade(5.62f,0,Box(x,z,-202.5f,-1208,5.52f,4.56f)));

        // Bed for the two flights and their east landing. Each stone
        // nosing is above this support so no grass pierces an intact step.
        float tEast=Clamp01((-z-1210)/16f);
        float ramp=80.54f-8*tEast;
        float footing=Box(x,z,-146,-1215,4.67f,10.51f);
        float edge=Fade(-1206,-1203,z)*Fade(-137,-145,x);
        h=Lerp(h,ramp,Fade(4.33f+edge*rim*(1.91f+rough*4.1f),0,footing));
        h=Lerp(h,73.91f,Fade(3.91f,.04f,Box(x,z,-146,-1227.5f,3.85f,2.51f)));
        float leave=Box(x,z,-140.5f,-1226,5.5f,0);
        h=Lerp(h,Lerp(73.91f,70,Clamp01((x+142)/7f)),Fade(6.67f,3.16f,leave));
        // Cut back the east face to the spring line of the retaining
        // wall. The rock carries the steps without covering the stone
        // courses or interfering with the lower path around the foot.
        float face=Fade(-142,-140,x)*Fade(-135,-138,x)*Fade(6.6f+rough,3.46f,Abs(z+1207));
        h=Lerp(h,Min(h,69.41f+rough*.976f+.19f*Abs(z+1207)),face);
        road=Min(road,leave);
        return h;
    }
}

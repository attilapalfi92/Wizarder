using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;

internal static partial class KiteStair
{
    internal const string Cairn="Falcon trail cairn",Beacon="Terrace fire";
    internal static readonly int[] Turns={5,7,9,10};

    // The terrace winds around a steep cut. Keep the fires on the open
    // shoulder, outside the guard's starting position and the low lane.
    internal static Vector3 Shoulder(int k)
    {
        var d=(Low[k+1]-Low[k-1]).normalized;
        var normal=Vector2.Perpendicular(d);
        var centre=Low[k]-(k==7?d*6.4f:Vector2.zero);
        float y=Marches.Height(centre.x,centre.y);
        float best=float.PositiveInfinity;
        Vector3 at=default;
        for(int j=-3;j<=3;j++)
        for(int t=0;t<4;t++)
        {
            var p=centre+d*(.675f*j)+normal*(3.854f+.417f*t);
            float gap=Marches.RoadDistance(p.x,p.y);
            float grade=Marches.Height(p.x,p.y);
            float rise=0;
            for(int i=0;i<8;i++)
            {
                float a=i*PI/4;
                rise=Max(rise,Abs(Marches.Height(p.x+.624f*Cos(a),p.y+.624f*Sin(a))-grade));
            }
            float cost=Abs(grade-y)*.57f+Abs(gap-4.41f)*.39f+Abs(j)*.068f+
                5.41f*rise+11*Max(0,3.71f-gap);
            if(cost>=best)continue;
            best=cost;
            at=new(p.x,grade,p.y);
        }
        return at;
    }

    sealed partial class Perch
    {
        static void CairnLayer(Masonry m,Vector3 p,float size,float h,int seed,Color c)
        {
            const int n=7;
            var before=new Vector3[n];var after=new Vector3[n];
            for(int j=0;j<n;j++)
            {
                float a=2*PI*j/n+.772f*seed;
                var u=(X*Cos(a)+Z*Sin(a))*(size*(.81f+.164f*Sin(seed+2.682f*j)));
                before[j]=p+u-Y*.051f;
                after[j]=p+u*.833f+Y*(h+.055f*Sin(seed+3.713f*j));
            }
            Solid(m,before,after,c);
        }

        void TrailCairn(int k)
        {
            var at=Shoulder(k);
            var m=new Masonry();
            CairnLayer(m,-Y*.571f,.814f,.71f,k,Coal);
            for(int i=0;i<4;i++)
            {
                var p=Y*(.145f+i*.177f);
                CairnLayer(m,p,.793f-.058f*i,.193f,k*3+i,i%2==0?Stone:Slate);
            }
            Round(m,Y*.873f,.669f,.173f,Patina,.743f,7);
            var stone=Set(m,Cairn,at,2,material:Fabric.Rock);

            var light=new Masonry();
            var halo=new LanternGlass();
            var pin=Y*1.316f;
            Round(light,Y*.993f,.538f,.17f,Bronze,.947f,6);
            Round(light,pin,.34f,.549f,Cold,.758f,7);
            Round(light,Y*1.611f,.523f,.166f,Enamel,.833f,7);
            for(int j=0;j<3;j++)
            {
                float a=j*(2*PI/3)+k;
                var outwards=X*Cos(a)+Z*Sin(a);
                var foot=Y*1.016f+outwards*.254f;
                var crest=Y*1.54f+outwards*.183f;
                Bar(light,foot,crest,.071f,.088f,Brass,.813f);
                var end=Y*(j==1?2.146f:1.963f)+outwards*.462f;
                Feather(light,crest,end,.289f,outwards,Enamel,Turquoise);
            }
            halo.Add(pin,1.447f,new(.172f,1.49f,1.678f),LanternGlass.Kind.Halo);
            Set(light,Beacon,at,1,stone,Fabric.Iron,halo);
        }
    }
}

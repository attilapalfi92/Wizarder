using UnityEngine;
using static UnityEngine.Mathf;

// The fan rises to meet the bronze bell in short, separately breakable
// courses. Each open joint has its own side faces for a later recut.
internal static partial class Glassmere
{
    internal const string Flight="Stair of the sounding tide";
    internal const int Rows=52;
    internal static Vector3 Approach(float s,float edge=0)
    {
        var p=Island+Bank*s+new Vector2(Bank.y,-Bank.x)*edge;
        return World(p,LandingBed(s));
    }
    static void Fan(Breakables props,Transform parent,Material stone)
    {
        var turn=Quaternion.LookRotation(World(Bank,0));
        const float run=(EndFlight-StartFlight)/Rows;
        Color gilt=new(.461f,.328f,.093f),blue=new(.095f,.216f,.258f);
        for(int section=0;section<Rows;section+=4)
        {
            var m=new Masonry();
            float pivot=StartFlight+run*(section+2);
            var centre=Approach(pivot);
            for(int k=section;k<section+4;k++)
            {
                float t=StartFlight+run*k;
                // Sit a finger above the skewed plinth at the belfry, then
                // lower the bedding as the grade increases. Even the curved
                // edge stays below a 22 cm step if a lower block is lost.
                float top=LandingBed(t+run*.49f)+Lerp(.114f,.09f,Fade(StartFlight,9.7f,t))-centre.y;
                Vector3 Point(float u,float s,float y)
                {
                    float half=Lerp(2.53f,2.789f,s/EndFlight);
                    return new(half*u,y,s-pivot-.231f*u*u);
                }
                void Piece(float u0,float u1,float near,float far,float h,float drop,Color tone)
                {
                    var ring=new[]{Point(u0,near,h),Point(u1,near,h),Point(u1,far,h),Point(u0,far,h)};
                    var inside=(ring[0]+ring[2])*.5f-U*(drop*.5f);
                    float tag=tone.r>.39f && tone.b<.11f?-5:-2;
                    m.Polygon(ring,inside,tone,tag);
                    var lower=new Vector3[4];
                    for(int i=0;i<4;i++)lower[i]=ring[i]-U*drop;
                    m.Polygon(lower,inside,Slate,-2);
                    for(int i=0;i<4;i++)
                    {
                        int j=(i+1)%4;
                        m.Polygon(new[]{ring[i],lower[i],lower[j],ring[j]},inside,Schist,-2);
                    }
                }
                int number=k%2==0?9:8;
                for(int i=0;i<number;i++)
                {
                    float near=i*2f/number-1;
                    float far=(i+1)*2f/number-1;
                    // Stagger the central joints so a footfall on the
                    // leading line always lands on a real slab.
                    if(number==8)
                    {
                        float joint=k%4==1?.037f:-.037f;
                        if(i==3)far=joint;
                        if(i==4)near=joint;
                    }
                    float wear=Sin(k*17.624f+i*3.174f);
                    if((i==0 || i==number-1) && wear<-.802f)continue;
                    float sink=.008f*wear;
                    Color tint=i==0 || i==number-1?Schist:Color.Lerp(Granite,Snow,.178f+.136f*wear);
                    Piece(near+.002f,far-.002f,t+.003f,t+run-.006f,top+sink,.582f,tint);
                }
                // Two brass lines and a broken chain of blue lozenges lead
                // into the bell's brass clapper. Missing stones expose soil.
                var stripe=top+.013f;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    if((k+19*sign)%11==0)continue;
                    float mark=sign*.619f;
                    Piece(mark-.039f,mark+.039f,t+.014f,t+run-.024f,stripe,.043f,blue);
                    Piece(mark-.008f,mark+.008f,t+.026f,t+run-.041f,stripe+.004f,.034f,gilt);
                    if(k%8==0)continue;
                    int length=4-Abs(4-k%8);
                    float width=.092f*length;
                    float u=sign*width;
                    Piece(u-.056f,u+.056f,t+.019f,t+run-.036f,stripe,.05f,k%4==0?gilt:blue);
                }
            }
            Place(m,Flight,stone,parent,props,centre,turn,3);
        }
    }
}

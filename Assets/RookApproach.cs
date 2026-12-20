using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class Rookery
{
    internal const string Tread="Treads of the registry",Curb="Inkstone rail",
        Beacon="Courier’s beacon",Spindle="Dispatch wicket",Die="Die of the post";
    internal sealed partial class Works
    {
        internal void Approaches()
        {
            BankSteps(P(48,-31,Deck),1);
            BankSteps(P(128,-30,Deck),-1);
        }

        // Seven separate flights lie flush with the cut bank. The stone
        // wears lowest in the middle, leaving the tread ends and nosings
        // visible on the less travelled edges. Losing a flight exposes a
        // gentle ground ramp instead of a floating stair or a blind pit.
        void BankSteps(Vector3 start,int sign)
        {
            var descent=sign*E*2-U*(Rise/7);
            for(int bay=0;bay<7;bay++)
            {
                var p=start+bay*descent;
                var stair=new Masonry();
                var low=-.128f*U;
                Band(stair,low,low+descent,.33f*U,5.343f*N,Ashlar);
                for(int side=-1;side<=1;side+=2)
                {
                    var line=N*(1.315f*side)+.037f*U;
                    Band(stair,line,line+descent,.017f*U,.111f*N,Basalt);
                    line+=N*(.122f*side);
                    Band(stair,line,line+descent,.017f*U,.041f*N,Gold);
                    for(int j=0;j<5;j++)
                    {
                        var step=descent*(j/5f)+N*(2.09f*side)+E*(sign*.2f);
                        stair.Block(step-.072f*U,new(.402f,.225f,1.169f),j%2==0?Stone:Smoke);
                        stair.Block(step+.022f*U+E*(sign*.17f),new(.067f,.067f,1.17f),Chalk);
                    }
                }
                var support=Place(stair,Tread,p,3);
                for(int side=-1;side<=1;side+=2)
                {
                    var wall=new Masonry();
                    var bottom=-.035f*U;
                    Band(wall,bottom,bottom+descent,.662f*U,.477f*N,Basalt);
                    Band(wall,.318f*U,descent+.318f*U,.141f*U,.549f*N,Chalk);
                    Band(wall,.854f*U,descent+.854f*U,.098f*U,.116f*N,Brass);
                    Band(wall,.934f*U,descent+.934f*U,.072f*U,.15f*N,Iron);
                    for(int j=0;j<4;j++)
                    {
                        var bar=descent*((j+.5f)*.25f);
                        Rod(wall,bar+.372f*U,bar+.869f*U,.054f,.033f,Iron,6);
                    }
                    var x=p+side*2.431f*N;
                    var rail=Place(wall,Curb,x,2,support);
                    if(bay is 1 or 4)
                    {
                        var post=new Masonry();
                        post.Block(.615f*U,new(.352f,1.248f,.352f),Smoke,.814f,8);
                        post.Block(1.236f*U,new(.388f,.117f,.388f),Brass,1,8);
                        post.Block(1.542f*U,new(.243f,.515f,.243f),sign*side>0?Amber:Blue,1.19f,8);
                        post.Block(1.816f*U,new(.368f,.123f,.368f),Gold,1,8);
                        post.Block(2.027f*U,new(.366f,.326f,.366f),Iron,.192f,8);
                        var light=Place(post,Beacon,x,1,rail,Mat.Glass);
                        var glass=new LanternGlass();
                        glass.Add(1.519f*U,.436f,(sign*side>0?Amber:Blue)*.419f,LanternGlass.Kind.Halo);
                        glass.Attach(glow,light.obj.transform,11);
                    }
                }
            }
            if(sign<0)Wicket(start);
        }

        void Wicket(Vector3 p)
        {
            Part left=null,right=null;
            for(int s=-1;s<=1;s+=2)
            {
                var m=new Masonry();
                Pier(m,default,4.28f,.459f);
                m.Block(4.619f*U,new(1.294f,.727f,1.294f),Ashlar,.868f,8);
                m.Block(5.031f*U,new(1.277f,.162f,1.277f),Brass,1,8);
                m.Block(6.409f*U,new(1.422f,2.614f,1.422f),Slate,.078f,8);
                Ring(m,8.068f*U,N,U,.318f,.43f,.157f,Gold,14);
                m.Block(8.788f*U,new(.19f,.641f,.19f),Gold,.119f,6);
                var stand=Place(m,Spindle,p+s*3.238f*N,4);
                if(s<0)left=stand;else right=stand;
            }
            var arch=new Masonry();
            Pointed(arch,U*4.112f,N,5.737f,3.433f,.424f,.76f,Smoke);
            Pointed(arch,U*4.112f,N,5.692f,3.412f,.106f,.95f,Gold);
            Ring(arch,5.66f*U,N,U,1.04f,1.277f,.413f,Brass,28);
            Ring(arch,5.66f*U,N,U,.984f,1.038f,.419f,Gold,28);
            Rook(arch,U*5.69f,.644f,true);
            var wheel=Place(arch,Die,p,3);
            props.buildings.CarryBetween(wheel,2,left,right);
        }
    }
}

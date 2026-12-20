using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;
using Section=Structures.Section;

internal static partial class HangingAbbey
{
    sealed partial class Works
    {
        // A weathered precinct of short independent bays. Blow through a
        // merlon or remove its wall without dropping the entire curtain.
        void Wall(Vector3 p,float angle,float width,float h,int pattern,bool ornament)
        {
            var wall=new Masonry();
            wall.Block(U*(h*.48f-.33f),new(width,h+.78f,1.87f),Grey,.998f);
            wall.Block(U*.79f,new(width+.02f,1.67f,2.58f),Flint,.88f);
            wall.Block(U*h*.82f,new(width+.03f,.41f,2.23f),Bone,1.04f);
            wall.Block(U*h,new(width+.024f,.5f,2.26f),Ash,.96f);
            int teeth=Max(2,RoundToInt(width/2.7f));
            for(int i=0;i<teeth;i++)
            {
                var q=R*((i+.5f)/teeth-.5f)*width;
                if((i+pattern)%7!=3)
                    wall.Block(q+U*(h+.71f),new(width/teeth*.594f,1.09f,2.03f),Grey,.89f);
                if(ornament && i%2==1)
                {
                    var crest=q+U*h*.594f;
                    float r=Min(.938f,.345f*width/teeth);
                    Stone(wall,Flint,F*1.989f,q+U*1.406f,crest+R*r,crest+U*h*.17f,crest-R*r);
                    Lancet(wall,crest,r,h*.17f,.183f,2.306f,Bone,5);
                    foreach(int side in Sides)
                        wall.Block(q+R*side*(r+.08f)+U*h*.383f,new(.176f,h*.432f,2.146f),Bone);
                    Stone(wall,Gold,F*2.051f,crest-U*h*.28f,crest+R*.235f,
                        crest+U*h*.074f,crest-R*.235f);
                }
                if(i%2!=0)continue;
                wall.Block(q+U*(h*.5f),new(1.03f,h+.5f,3.23f),Ash,.78f);
                wall.Block(q+U*(h*.721f),new(1.12f,.28f,3.02f),Bone);
                Needle(wall,q+U*h,.556f,(i+pattern)%3==0?3.7f:2.04f);
            }
            Place(wall,"Abbey curtain",p,6,angle);
        }
        void Curtain(float a,float b,float cross,bool broad,float h,int index)
        {
            int n=Max(1,CeilToInt((b-a)/14));
            for(int i=0;i<n;i++)
            {
                float mid=Lerp(a,b,(i+.5f)/n);
                float height=h+(i+index)%4*.21f;
                if((index*5+i)%11==3)height*=.68f;
                Wall(broad?P(mid,0,cross):P(cross,0,mid),broad?0:90,(b-a)/n,height,index+i,
                    broad && (cross==6 || cross==163));
            }
        }
        void Postern(float x,float s,float turn)
        {
            var work=new Masonry();
            foreach(int k in Sides)
            {
                var pier=R*k*6.33f;
                Pier(work,pier,5.11f,1.18f,Grey);
                Needle(work,pier+U*5.2f,1.01f,6.61f);
                work.Block(pier+U*4.31f,new(2.9f,.427f,3.49f),Bone);
                if((x<0 && s==40) || (x>0 && s==117))
                {
                    var face=x<0?F:-F;
                    StairRelief.Add(work,pier+U*2.626f+face*1.401f,face,U,1.71f,false);
                }
            }
            Lancet(work,U*4.73f,5.86f,5.38f,1.02f,2.32f,Grey);
            Lancet(work,U*4.73f,5.68f,5.31f,.29f,2.68f,Bone);
            Column(work,U*11.72f,.49f,1.64f,Gold,.018f);
            Place(work,"Abbey postern",P(x,0,s),6,turn);
        }

        void Tower(float x,float south,float height,float radius,int rhythm,string title)
        {
            var low=new Masonry();
            float h=height*.426f;
            Column(low,U*(.5f*h-.31f),radius,h+.68f,Ash,.966f);
            Column(low,U,1.24f*radius,2.41f,Grey,.88f);
            foreach(float band in new[]{.16f,.58f,.946f})
            {
                Column(low,U*(h*band),1.066f*radius,.74f,Bone);
                Column(low,U*(h*band-.44f),1.084f*radius,.2f,Flint);
            }
            for(int j=0;j<8;j++)
            {
                var q=Arm(j*PI*.25f)*radius;
                Column(low,q+U*h*.51f,.179f*radius,h*1.02f,Grey,.72f);
                Column(low,q+U*h*.88f,.225f*radius,.3f,Gold);
            }
            var basePart=Place(low,title,P(x,0,south),9);
            var high=new Masonry();
            float loft=height*.203f;
            var glow=new LanternGlass();
            for(int j=0;j<8;j++)
            {
                var q=Arm(j*PI*.25f)*(.835f*radius);
                Pier(high,q,loft,radius*.119f,Bone);
                high.Rib(q+U*loft*.53f,q*.16f+U*loft,.106f*radius,.075f*radius,Flint,6);
                if(j%2==0)Needle(high,q*1.26f+U*loft,.217f*radius,.131f*height);
            }
            Column(high,U*loft,1.07f*radius,.81f,Bone);
            Column(high,U*(loft-.52f),1.021f*radius,.69f,Ash,1.12f);
            Column(high,U*.17f,radius*1.125f,.61f,Flint,.947f);
            float neck=loft*.61f;
            Column(high,U*neck,radius*.42f,loft*.56f,Gold,.43f,12);
            Column(high,U*(loft*.31f),radius*.488f,.57f,Iron,.82f,12);
            high.Rib(U*neck,U*(loft-.5f),.16f,.104f,Iron,6);
            Light(high,glow,U*(loft*.234f),radius*.54f,rhythm%2==0?Fire:Opal);
            var balcony=Place(high,"Thorn belfry",P(x,h,south),6,below:basePart,emit:glow);
            var roof=new Masonry();
            float cap=height-loft-h;
            Column(roof,U*cap*.051f,1.19f*radius,.11f*cap,Slate,.79f);
            Column(roof,U*cap*.491f,.903f*radius,cap*.811f,Slate,.041f);
            for(int i=0;i<8;i++)
                roof.Rib(Arm((i+.5f)*PI*.25f)*radius*.97f+U*cap*.095f,U*cap*.918f,.144f,.062f,Iron);
            Needle(roof,U*(cap*.87f),.34f,cap*.229f);
            var tip=U*(cap*1.115f);
            Hoop(roof,tip,1.01f,.117f,.16f,Gold,16);
            roof.Block(tip,new(.103f,3.93f,.123f),Gold,.46f);
            roof.Block(tip,new(2.51f,.159f,.189f),Gold);
            Place(roof,"Cloister spire",P(x,h+loft,south),5,below:balcony);
        }

        partial void BuildCurtain()
        {
            Processional();
            foreach(int k in Sides)
            {
                Tower(13*k,6,k<0?53:67,4.5f,k+1,"Processional tower");
                foreach(int end in new[]{6,163})
                    Tower(79*k,end,end==163?42:32,3.51f,k*end,"Abbey bartizan");
                Curtain(k<0?-76:17,k<0?-17:76,6,true,8.12f,2*k+6);
                float gap=k<0?55:126;
                Curtain(10,gap-7,80*k,false,8.22f,7+k);
                Curtain(gap+7,161,80*k,false,8.54f,12-k);
                Postern(80*k,gap,90);
                Curtain(k<0?-76:17,k<0?-17:76,163,true,9.54f,9+k);
                Curtain(k<0?-76:64,k<0?-64:76,40,true,6.12f,4+k);
                Curtain(k<0?-50:30,k<0?-30:50,40,true,6.16f,14-k);
                Postern(k*57,40,0);
            }
            var entry=new Masonry();
            var glow=new LanternGlass();
            foreach(int sign in Sides)
            {
                var at=R*8.3f*sign;
                Pier(entry,at,9.67f,1.31f,Bone);
                entry.Block(at+U*4.16f+F*1.3f,new(.78f,.47f,1.83f),Iron);
                Light(entry,glow,at+U*5.03f+F*1.94f,1.18f,Opal);
                Needle(entry,at+U*10.12f,1.09f,8.83f);
            }
            Lancet(entry,U*8.75f,7.72f,10.79f,1.61f,3.33f,Grey,14);
            Lancet(entry,U*8.612f,7.26f,10.56f,.44f,3.63f,Bone,14);
            Lancet(entry,U*8.526f,7.11f,10.49f,.173f,3.87f,Gold,14);
            Rose(entry,U*21.54f,3.25f,9,true);
            Needle(entry,U*24.63f,.52f,5.89f);
            Place(entry,"Porta Vespera",P(0,0,6),9,emit:glow);
            // A second wall makes the rear of the choir navigable from
            // the east, and a half-collapsed one leaves a return to the west.
            Curtain(31,50,117,true,7.57f,10);
            Curtain(64,77,117,true,8.7f,14);
            Postern(57,117,0);
            Curtain(-78,-64,111,true,6.91f,6);
            Curtain(-50,-30,111,true,5.92f,5);
            Postern(-57,111,0);
        }
    }
}

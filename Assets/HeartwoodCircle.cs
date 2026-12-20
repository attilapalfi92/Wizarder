using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class HeartwoodBarrow
{
    const string Oath="Oath stone",Wheel="Nine rings of ash",Cairn="Cairn of leaves";
    sealed partial class Builder
    {
        // Each of the nine ages of the tree is cut into a nine-part
        // surface. All raised metalwork remains beneath the warning marks
        // the stag traces through the roots in combat.
        void CourtFloor(int index)
        {
            const float arc=Tau/9,half=arc/2,reach=13.33f;
            var m=new Masonry();
            var top=new Vector3[10];
            var bottom=new Vector3[10];
            top[0]=U*.011f;
            bottom[0]=-U*.17f;
            for(int j=0;j<9;j++)
            {
                var d=Rad(-half+j*arc/8);
                top[j+1]=top[0]+d*reach;
                bottom[j+1]=bottom[0]+d*(reach+.076f);
            }
            Close(m,bottom,top,index%2==0?Bark:Wood);
            float[] bands={1.41f,2.87f,4.611f,6.02f,7.834f,9.349f,10.29f,12.284f,13.22f};
            for(int j=0;j<bands.Length;j++)
            {
                float w=j==5 || j==8?.116f:.043f;
                Hoop(m,U*.009f,N,X,bands[j],w,.012f,j==5 || j==8?Brass:DarkGold,7,-half,arc);
            }
            void Edge(Vector3 a,Vector3 b,float w,Color c)
            {
                var d=(b-a).normalized;
                var x=Vector3.Cross(U,d)*(w*.5f);
                Vector3[] Line(float h)=>new[]{a+x+U*h,a-x+U*h,b-x+U*h,b+x+U*h};
                Close(m,Line(-.021f),Line(.018f),c);
            }
            // A three-tined branch set into each wedge of the outer rim.
            var middle=N*10.15f;
            Edge(N*9.37f,N*12.179f,.171f,Brass);
            for(int sign=-1;sign<=1;sign+=2)
            {
                var x=X*sign;
                var start=middle+x*.29f;
                var tip=middle+x*1.74f+N*1.521f;
                Edge(middle,start+x*1.02f+N*.66f,.169f,Brass);
                Edge(start+x*1.02f+N*.61f,tip,.129f,Gold);
                Edge(middle+x*.737f+N*.324f,middle+x*.871f+N*1.33f,.1f,Gold);
                Edge(N*11.79f,N*11.377f+x*.46f,.09f,Brass);
                var d=Rad(sign*half);
                Edge(d*1.43f,d*9.314f,.039f,DarkGold);
                Edge(d*9.41f,d*13.17f,.076f,Brass);
            }
            Hoop(m,N*2.138f+U*.007f,N,X,.36f,.093f,.021f,Brass,12);
            Place(m,Wheel,Boss,2,yaw:40*index);
        }

        void StandingStone(float angle,int i)
        {
            var m=new Masonry();var lights=new LanternGlass();
            float h=i switch {0=>7.45f,1=>4.92f,2=>6.76f,3=>3.89f,
                4=>8.7f,5=>5.05f,6=>7.12f,7=>4.78f,_=>4.46f};
            bool high=i==0 || i==4 || i==6;
            float lean=.219f*Sin(i*2.673f);
            Menhir(m,-U*.26f,.892f,3.281f,2.774f,Shale,.951f);
            Menhir(m,U*.441f,h-.391f,2.613f,2.11f,i%2==0?Lichen:Limestone,
                .633f,lean,0,.147f);
            var head=U*h+X*(lean*1.201f);
            m.Block(head-U*.167f,new(1.931f,.347f,1.628f),Moss,.969f);
            var eye=U*(2.72f)+N*.908f;
            Hoop(m,eye,X,U,.872f,.162f,.302f,DarkGold,17);
            Hoop(m,eye+N*.139f,X,U,.649f,.074f,.122f,Gold,15);
            for(int j=0;j<=i;j++)
            {
                var d=X*Sin(Tau*j/9)+U*Cos(Tau*j/9);
                Rod(m,eye+d*.424f,eye+d*.617f+N*.173f,.073f,.132f,j==i?Honey:Brass);
            }
            var bowl=N*1.372f+U*1.318f;
            Rod(m,bowl-N*.729f,bowl,.29f,.231f,Oxide,6);
            Flame(m,lights,bowl+U*.201f,.86f,i%3==0);
            for(int j=0;j<4;j++)
            {
                var motes=N*(1.5f+2.22f*Sin(i*5.5f+j))+U*(1.1f+Sin(j*7.1f)+1.26f*j)
                    +X*(1.76f*Cos(i+j*1.813f));
                lights.Add(motes,.146f,Honey*.39f,LanternGlass.Kind.Moth);
            }
            if(high)
            {
                Antlers(m,lights,head+U*.258f,.877f,i==0);
                Votive(m,head+N*.913f-U*.116f,2.436f,.881f,Oxide);
            }
            else Flame(m,lights,head+U*.141f,1.181f,true);
            var at=Boss+Rad(angle*Deg2Rad)*17.899f;
            Place(m,Oath,at,5,lights:lights,yaw:angle+180);
        }

        // Flat shale laid by generations of pilgrims. The strata rotate
        // slightly, so the mossy margins catch the last of the sun.
        void Grave(float x,float s,float size,float yaw)
        {
            var m=new Masonry();var lamps=new LanternGlass();
            float phase=x+s;
            for(int j=0;j<5;j++)
            {
                float radius=(1.466f-.182f*j)*size;
                var p=U*(j*.284f*size)+X*(.132f*size*Sin(phase+j*5.55f));
                m.Block(p,new(radius*1.87f,.327f*size,radius*1.73f),
                    j%2==0?Shale:Lichen,.868f,6+j%3,phase+j*29);
                if(j%2==0)
                    m.Block(p+U*.173f*size,new(radius*1.699f,.071f*size,radius*1.614f),
                        j==4?Moss:Grass,.892f,6+j%3,phase+j*29);
            }
            var top=U*1.358f*size;
            Rod(m,top,top+U*.636f*size,.399f*size,.219f*size,Limestone,8);
            var symbol=top+U*.924f*size;
            Hoop(m,symbol,X,U,.453f*size,.086f*size,.127f*size,Brass,14);
            Rod(m,symbol-U*.246f*size,symbol+U*.246f*size,.079f*size,.067f*size,Wisp);
            lamps.Add(symbol,.67f*size,Wisp*.51f,LanternGlass.Kind.Halo);
            Place(m,Cairn,P(x,0,s),3,lights:lamps,yaw:yaw);
        }
        internal void RingCourt()
        {
            // Openings line up with the east walk, rear gate, covered
            // stair and low route from the heart of the standing ash.
            float[] angles={350,23,56,104,138,211,244,277,333};
            for(int i=0;i<9;i++)
            {
                CourtFloor(i);
                StandingStone(angles[i],i);
            }
            Grave(41,82,1.153f,245);Grave(36,88,.876f,264);Grave(43,92,1.318f,280);
            Grave(30,95,.883f,276);Grave(20,101,1.277f,2);Grave(8,101,.936f,34);
            Grave(2,99,1.086f,7);Grave(-21,89,1.42f,37);Grave(-26,85,.836f,43);
            Grave(-22,82,.721f,13);Grave(-18,3,1.16f,64);Grave(-13,5,.764f,51);
            Grave(11,6,.88f,-53);Grave(16,5,1.191f,-19);Grave(9,20,1.09f,-63);
            Grave(-23,14,1.07f,82);Grave(-19,19,1.29f,62);Grave(-22,29,.891f,67);
            Grave(-24,24,.814f,138);Grave(33,23,1.142f,258);Grave(39,18,.953f,208);
        }
    }
}

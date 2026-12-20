using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class HangingAbbey
{
    sealed partial class Works
    {
        static readonly Color Wick=new(1.11f,2.63f,2.718f), Enamel=new(.064f,.449f,.526f);

        // Low individual flagstones over the actual earth. The brass and
        // enamel seams belong to their slab, even at a bend in the path.
        void Paving(int ix,int iz)
        {
            const float w=8,h=8.5f;
            float x=-20+ix*w,s=50.25f+iz*h;
            var floor=new Masonry();
            var at=-U*.108f;
            var east=R*4;
            var north=F*(h*.5f);
            var slate=(ix+iz)%3==1?new Color(.19f,.177f,.18f):new Color(.139f,.155f,.183f);
            CutStone(floor,slate,-9-((ix+iz*7)%11)*.031f,U*.238f,
                at-east-north,at+east-north,at+east+north,at-east+north);
            // Each strip is clipped to a single slab, leaving no orphaned
            // metal floating over an impact crater.
            void Inlay(float left,float right,float start,float end,Color tint)
            {
                float a=Max(-w*.5f,left-x),b=Min(w*.5f,right-x);
                float c=Max(-h*.5f,s-end),d=Min(h*.5f,s-start);
                if(b-a<.012f || d-c<.012f)return;
                CutStone(floor,tint,-10,U*.014f,new(a,.014f,c),new(b,.014f,c),new(b,.014f,d),new(a,.014f,d));
            }
            void Course(float offset,float half,Color tint)
            {
                float start=62+offset;
                float end=98+offset;
                Inlay(-23.7f,-offset-half,start-half,start+half,tint);
                Inlay(-offset+half,23.7f,end-half,end+half,tint);
                Inlay(-offset-half,-offset+half,start-half,end+half,tint);
            }
            foreach(int side in Sides)
            {
                float d=side*.536f;
                Course(d,.045f,Gold);
                Course(d*.712f,.021f,Enamel);
                // A broken, narrower third line branches to the hidden seal.
                for(int i=0;i<5;i++)
                    Inlay(d*.54f-.034f,d*.54f+.034f,54.68f+i*1.38f,55.43f+i*1.38f,
                        i==1 || i==4?Enamel:Gold);
                float dx=side*(w*.5f-.163f);
                floor.Block(R*dx+U*.012f,new(.088f,.008f,h),Iron);
                floor.Block(F*side*(h*.5f-.16f)+U*.012f,new(w-.44f,.008f,.094f),Iron);
            }
            Place(floor,"Processional floor",P(x,-10,s),3);
        }

        // The crypt stairs are carved out of the earth. Separate jambs at
        // both ends of the cutting carry its lamps and directional relief.
        void DescentPosts(int side)
        {
            int south=side<0?62:98;
            foreach(int edge in Sides)
            foreach(bool foot in new[]{false,true})
            {
                var post=new Masonry();
                var glow=new LanternGlass();
                post.Block(U*.118f,new(1.544f,1.183f,1.478f),Flint,.872f);
                post.Block(U*.754f,new(1.412f,.187f,1.31f),Bone,.963f);
                post.Block(U*1.729f,new(1.241f,1.988f,1.024f),Grey,.956f);
                post.Block(U*2.683f,new(1.148f,.131f,1.094f),Gold);
                post.Block(U*2.862f,new(1.289f,.352f,1.203f),Bone,1.117f);
                foreach(int face in Sides)
                    StairRelief.Add(post,U*1.741f+F*face*.51f,F*face,U,1.381f,face<0);
                Light(post,glow,U*3.446f,1.036f,foot?Fire:Wick);
                var p=P(side*(foot?22.63f:52.17f),foot?-10:0,south+edge*3.814f);
                Place(post,"Ossuary stair post",p,3,90*side,emit:glow);
            }
        }

        // Families of the choir set up their cinerary urns on high stone
        // shelves. A missing vessel or a row of broken lids varies each bay.
        static void Urns(Masonry m,Vector3 at,float space,int seed)
        {
            for(int i=0;i<3;i++)
            {
                var ledge=at+U*(1.294f+i*1.089f);
                m.Block(ledge,new(2*space,.147f,.662f),Grey,.91f);
                for(int j=-1;j<=1;j++)
                {
                    int type=(seed+7*i+12*j+17)%9;
                    if(type==2 || type==7)continue;
                    float radius=Min(.229f,.244f*space);
                    float height=type==3?.267f:.57f+.083f*Sin(seed+j);
                    var p=ledge+R*(j*space*.611f)+U*.068f;
                    Column(m,p+U*height*.49f,radius*.68f,height,type<3?Jade:Ash,1.427f,6);
                    Column(m,p+U*height*.87f,radius,.071f,Gold,.967f,6);
                    if(type!=3)Column(m,p+U*(height+.048f),radius,.156f,Bone,.193f,6);
                }
            }
        }
        void Charnel(Vector3 baseAt,float yaw,float width,int index)
        {
            var m=new Masonry();
            var light=new LanternGlass();
            m.Block(U*4.344f,new(width,9.147f,.839f),Ash);
            m.Block(U*.483f,new(width,1.127f,1.468f),Flint,.814f);
            m.Block(U*1.053f,new(width,.263f,1.347f),Grey);
            m.Block(U*6.428f,new(width,.291f,1.149f),Bone,.917f);
            m.Block(U*6.726f,new(width,.361f,1.323f),Flint);
            const int alcoves=3;
            bool pier=Abs(Abs(baseAt.x-P(0,0,0).x)-10)<1;
            float pitch=width/alcoves;
            for(int i=0;i<alcoves;i++)
            {
                float r=pitch*.412f;
                var q=R*((i+.5f-alcoves*.5f)*pitch)+F*.459f;
                var apex=q+U*4.627f;
                var recess=new Color(.106f,.102f,.116f);
                m.Block(q+U*2.821f,new(2*r,3.65f,.117f),recess);
                Stone(m,recess,F*.112f,apex-R*r,apex+R*r,apex+U*1.487f);
                Lancet(m,apex,r,1.487f,.152f,.696f,Grey,5);
                foreach(int side in Sides)
                {
                    var p=q+R*(r+.065f)*side;
                    m.Block(p+U*2.76f,new(.137f,3.766f,.559f),Grey);
                    m.Block(p+U*4.585f,new(.263f,.228f,.726f),Bone,.891f);
                }
                int key=index*3+i;
                if(i==(pier?0:alcoves/2))
                {
                    var shrine=q+F*.436f;
                    m.Block(shrine+U*2.104f,new(1.147f,2.173f,.948f),Grey,.626f,8);
                    Column(m,shrine+U*3.121f,.628f,.319f,Bone,.726f);
                    Column(m,shrine+U*3.356f,.316f,.248f,Gold,1.29f);
                    var flame=shrine+U*3.992f;
                    Color hue=index%3==0?Fire:Wick;
                    Light(m,light,flame,1.145f,hue);
                    light.Add(flame+F*.531f,4.88f,hue*.099f,LanternGlass.Kind.Halo);
                    Hoop(m,shrine+U*5.247f,.536f,.071f,.134f,Gold,12);
                    m.Block(shrine+U*5.091f,new(.074f,1.649f,.116f),Gold);
                }
                else if(!pier || i!=1)Urns(m,q+F*.229f,r*.908f,key);
                var seal=q+U*7.684f;
                Stone(m,Flint,F*.126f,seal-U*.654f,seal+R*r*.862f,seal+U*.696f,seal-R*r*.862f);
                var tablet=seal+F*.116f;
                Stone(m,key%4==0?Gold:Bone,F*.163f,tablet-U*.478f,tablet+R*.214f,tablet+U*.478f,tablet-R*.214f);
            }
            Place(m,"Ossuary niche",baseAt,5,yaw,emit:light);
        }

        void Undercroft()
        {
            for(int i=0;i<6;i++)
                for(int j=0;j<8;j++)
                    Paving(i,j);
            int index=0;
            void Walls(float lo,float hi,int count,int side,bool end=false)
            {
                float span=(hi-lo)/count;
                for(int i=0;i<count;i++)
                {
                    float mid=lo+(i+.5f)*span;
                    var p=end?P(mid,-10,side>0?113.75f:46.25f):P(side*23.66f,-10,mid);
                    Charnel(p,end?(side>0?0:180):-90*side,span,index++);
                }
            }
            Walls(-24,24,5,1,true);
            Walls(-24,-4.58f,2,-1,true);
            Walls(4.58f,24,2,-1,true);
            // Leave a twelve-metre-wide throat to each descent.
            Walls(46,56,1,-1);
            Walls(68,114,5,-1);
            Walls(46,92,5,1);
            Walls(104,114,1,1);
            foreach(int side in Sides)DescentPosts(side);
        }
    }
}

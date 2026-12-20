using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Fabric=SpellLoad.Material;

internal static partial class HangingAbbey
{
    sealed partial class Works
    {
        static readonly Color Sapphire=new(.046f,.21f,1.21f), Peacock=new(.011f,.694f,.953f),
            Garnet=new(1.29f,.032f,.093f), Citrine=new(1.48f,.591f,.054f),
            PearlGlass=new(1.71f,1.54f,.99f), Iris=new(.35f,.084f,.618f);
        const float Pane=-7;
        readonly Material glints=new(Resources.Load<Shader>("AbbeyGlass"));

        // Same two circular arcs as the archivolt. Fill only the spandrels,
        // leaving the inside free so that a shattered pane opens a real hole.
        static Vector3 Arc(float x,float y,int side,float t)
        {
            float a=t*PI/3;
            return R*(side*x*(2*Cos(a)-1))+U*(y*Sin(a)/.8660254f);
        }
        static void Spandrels(Masonry m,Vector3 p,float w,float rise,float span,float depth,int steps)
        {
            foreach(int side in Sides)
            {
                Vector3 End(Vector3 q)=>R*(side*span)+U*q.y;
                var last=R*(side*w);
                for(int i=1;i<=steps;i++)
                {
                    var next=Arc(w,rise,side,i/(float)steps);
                    Stone(m,Grey,F*depth,p+last,p+next,p+End(next),p+End(last));
                    last=next;
                }
            }
        }

        // A full-depth splayed opening, with separate sill, jambs and
        // projecting hood moulding. Adjacent windows share their stone pier.
        static void Arcade(Masonry m,float left,float right,float low,float high,float depth,
            float sill,float h,float w,float[] centres)
        {
            void Ashlar(float a,float b,float foot,float head)
            {
                if(b-a>.001f)m.Block(new((a+b)*.5f,(foot+head)*.5f,0),new(b-a,head-foot,depth),Grey);
            }
            if(centres.Length==0){Ashlar(left,right,low,high);return;}
            float rise=1.29f*w,top=sill+h;
            Ashlar(left,right,low,sill);
            Ashlar(left,right,top+rise,high);
            float last=left;
            foreach(float x in centres)
            {
                Ashlar(last,x-w,sill,top);
                Ashlar(last,x-w-.097f,top,top+rise);
                last=x+w+.097f;
                Ashlar(x+w,last,sill,top);
                Vector3 at=R*x+U*sill;
                Spandrels(m,at+U*h,w,rise,w+.097f,depth,6);
                Lancet(m,at+U*h,w-.018f,rise-.021f,.222f,depth+.394f,Bone,6);
                Lancet(m,at+U*h,w+.205f,rise+.272f,.102f,depth+.581f,Flint,6);
                foreach(int side in Sides)
                {
                    var post=at+R*((w+.083f)*side);
                    m.Block(post+U*(h*.5f),new(.206f,h,depth+.278f),Bone);
                    m.Block(post+U*(h-.04f),new(.39f,.231f,depth+.567f),Ash,.93f);
                }
                m.Block(at-U*.116f,new(2*w+.625f,.266f,depth+.734f),Bone,1.055f);
            }
            Ashlar(last,right,sill,top+rise);
        }

        // Tracery, jewels and the lead matrix share one glass collider. The
        // lancet drops out of the stone reveal on the first solid impact.
        void Window(Section wall,float x,float sill,float w,float h,Color field,Color border,int sun)
        {
            var m=new Masonry();
            var outline=new Vector3[15];
            outline[0]=-R*w;
            outline[1]=R*w;
            for(int j=0;j<=12;j++)
                outline[j+2]=U*h+Arc(w,1.29f*w,j<=6?1:-1,1-Abs(j-6)/6f);
            CutStone(m,field,Pane,F*.138f,outline);
            var centre=U*(.618f*h);
            float r=.63f*w;
            foreach(int side in Sides)
            {
                Vector3 a=R*(side*w*.78f);
                CutStone(m,border,Pane,F*.153f,a,a+R*(side*w*.173f),a+R*(side*w*.173f)+U*h,a+U*h);
                m.Block(a+U*h*.5f,new(.061f,h,.201f),Iron);
                Beam(m,a+U*h,centre+U*r,.081f,.274f,Iron);
                Beam(m,a+U*.218f*h,centre-U*r,.085f,.217f,Iron);
                m.Block(U*(h*(.619f+.404f*side)),new(2*w,.082f,.215f),Iron);
            }
            // Stylised four-petalled blossom repeated in the rose above the gate.
            var hub=centre;
            Hoop(m,hub,r,.085f,.298f,Gold,12);
            for(int i=0;i<4;i++)
            {
                Vector3 d=Ring(i*PI*.5f)*r,t=Vector3.Cross(F,d);
                CutStone(m,border,Pane,F*.199f,hub,hub+d*.54f+t*.27f,hub+d,hub+d*.54f-t*.27f);
            }
            CutStone(m,PearlGlass,Pane,F*.242f,hub-R*r*.26f,hub+U*r*.42f,hub+R*r*.26f,hub-U*r*.42f);
            foreach(int side in Sides)
            {
                var q=centre+U*(h*(side>0?.377f:-.393f));
                CutStone(m,PearlGlass,Pane,F*.232f,q-U*.62f,q+R*.17f,q+U*.62f,q-R*.17f);
            }
            var owner=wall.obj.transform;
            var part=Place(m,"Clerestory glass",owner.TransformPoint(new Vector3(x,sill,0)),1,
                owner.eulerAngles.y,wall,Fabric.Glass);
            if(sun!=0)Sunshaft(part.obj.transform,sun,w,h+1.29f*w,field);
        }

        // Bounds of a prism following the sun, clipped by scene depth in
        // AbbeyGlass. Parenting also removes projected light on destruction.
        void Sunshaft(Transform pane,int sun,float w,float h,Color tint)
        {
            var travel=(sun>0?new Vector3(.47f,-.55f,.69f):new Vector3(.69f,-.55f,-.47f))*35;
            var volume=new Masonry();
            tint.a=h;
            CutStone(volume,tint,sun*w,travel,travel*.5f-R*w,travel*.5f+R*w,
                travel*.5f+R*w+U*h,travel*.5f-R*w+U*h);
            var shaft=volume.Build("Light through clerestory",glints);
            shaft.layer=14; // The shafts fade inside the 235 m scenery radius.
            shaft.transform.SetParent(pane,false);
            var renderer=shaft.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }

        // Filled gable around a round opening. The lower and upper portions
        // have different outer edges where they meet the paired side lights.
        static void Gable(Masonry wall)
        {
            const float y=24.46f,r=7.57f;
            Spandrels(wall,U*5.9f,5.27f,7.11f,7.07f,2.51f,12);
            wall.Block(U*((13.01f+y-r)*.5f),new(14.14f,y-r-13.01f,2.51f),Grey);
            foreach(int sign in Sides)
            {
                void Fill(float first,float last,int pieces,bool upper)
                {
                    Vector3 Rim(float a)=>U*(y+r*Sin(a))+R*(sign*r*Cos(a));
                    Vector3 Outer(float level)=>U*level+R*sign*(upper?(39-level)*.835f:7.16f);
                    var a=Rim(first);
                    for(int i=1;i<=pieces;i++)
                    {
                        var b=Rim(Lerp(first,last,i/(float)pieces));
                        Stone(wall,Grey,F*2.51f,a,b,Outer(b.y),Outer(a.y));
                        a=b;
                    }
                }
                float joint=Asin((21.5f-y)/r);
                Fill(-PI*.5f,joint,7,false);
                Fill(joint,PI*.5f,11,true);
                Beam(wall,R*sign*12.58f+U*21.51f,U*36.72f,.174f,2.68f,Flint);
            }
            float x=(39-y-r)*.835f;
            Stone(wall,Grey,F*2.51f,U*(y+r)-R*x,U*(y+r)+R*x,U*39);
            Hoop(wall,U*y,r-.13f,.47f,2.91f,Bone,36);
            Hoop(wall,U*y,r+.35f,.22f,3.03f,Ash,36);
            Hoop(wall,U*y,r+.61f,.11f,2.79f,Gold,36);
            Lancet(wall,U*5.9f,5.27f,7.11f,1.47f,2.86f,Ash,14);
            Lancet(wall,U*5.86f,5.161f,6.993f,.36f,3.1f,Gold,13);
            Lancet(wall,U*5.9f,5.67f,7.64f,.48f,3.04f,Bone,13);
            Lancet(wall,U*5.9f,6.63f,8.906f,.219f,3.23f,Bone,13);
            foreach(int sign in Sides)
            {
                Vector3 q=R*(sign*5.239f);
                wall.Block(q+U*2.95f,new(.38f,5.9f,2.99f),Flint);
                wall.Block(q+R*sign*.394f+U*3,new(.44f,6,3.066f),Bone);
                wall.Block(R*sign*6.113f+U*5.926f,new(2.114f,.447f,3.61f),Bone,1.095f);
                for(int i=0;i<9;i++)
                {
                    Vector3 a=U*5.9f+Arc(6.44f,8.64f,sign,(i+.5f)/9);
                    Vector3 b=U*5.9f+Arc(6.11f,8.19f,sign,(i+.5f)/9);
                    Beam(wall,a,b,.153f,3.01f,Gold);
                }
                var bud=U*14.57f+R*(sign*4.91f);
                Hoop(wall,bud,1.085f,.158f,2.92f,Bone,12);
                Hoop(wall,bud,.821f,.127f,2.79f,Gold,12);
                foreach(int hand in Sides)
                    Beam(wall,bud-U*.827f,bud+R*hand*.78f,.142f,3.02f,Bone);
            }
            Stone(wall,Bone,F*3.44f,U*13.24f,U*14.91f+R*.712f,U*16.17f,U*14.91f-R*.712f);
            Stone(wall,Gold,F*3.58f,U*13.97f,U*14.91f+R*.381f,U*15.59f,U*14.91f-R*.381f);
        }

        void Fanlight(Section wall)
        {
            var m=new Masonry();
            Vector3 centre=U*7.62f;
            float start=Asin((centre.y-5.9f)*.8660254f/7.11f)*3/PI;
            foreach(int sign in Sides)
            {
                var a=U*5.9f+Arc(5.27f,7.11f,sign,start);
                for(int i=0;i<6;i++)
                {
                    var b=U*5.9f+Arc(5.27f,7.11f,sign,Lerp(start,1,(i+1)/6f));
                    CutStone(m,i%2==0?Sapphire:Peacock,Pane,F*.169f,centre,a,b);
                    Beam(m,centre,a,.128f,.337f,Iron);
                    var flower=Vector3.Lerp(centre,(a+b)*.5f,.72f);
                    var d=(flower-centre).normalized;
                    var t=Vector3.Cross(F,d)*.317f;
                    CutStone(m,Citrine,Pane,F*.25f,flower-d,flower+t,flower+d*.68f,flower-t);
                    a=b;
                }
            }
            Beam(m,centre,U*12.97f,.139f,.351f,Gold);
            m.Block(centre,new(10.28f,.179f,.547f),Gold);
            Place(m,"Clerestory glass",wall.obj.transform.position,1,wall.obj.transform.eulerAngles.y,wall,Fabric.Glass);
        }

        static void Wheel(Masonry m,Vector3 centre)
        {
            const float r=7.62f;
            Hoop(m,centre,r*.942f,r*.063f,1.02f,Gold,36);
            Hoop(m,centre,r*.827f,r*.035f,.635f,Flint,36);
            Hoop(m,centre,r*.221f,r*.046f,.796f,Bone,24);
            Hoop(m,centre,r*.164f,r*.024f,.869f,Gold,24);
            for(int i=0;i<12;i++)
            {
                float angle=Tau*i/12;
                var d=Ring(angle)*r;
                var t=Vector3.Cross(F,d);
                var a=Ring(angle-PI/12)*r;
                var b=Ring(angle+PI/12)*r;
                CutStone(m,Sapphire,Pane,F*.153f,centre,centre+a,centre+d,centre+b);
                var heart=centre+d*.571f;
                CutStone(m,i%2==0?Garnet:Iris,Pane,F*.196f,
                    centre+d*.226f,heart-t*.144f,centre+d*.884f,heart+t*.144f);
                CutStone(m,Citrine,Pane,F*.234f,centre+d*.276f,heart-t*.087f,centre+d*.815f,heart+t*.087f);
                CutStone(m,Peacock,Pane,F*.28f,centre+d*.332f,heart-t*.066f,centre+d*.773f,heart+t*.066f);
                Beam(m,centre+a*.246f,centre+a*.96f,.156f,.52f,Bone);
                var oculus=centre+a*.743f;
                Hoop(m,oculus,.811f,.149f,.496f,Gold,10);
                CutStone(m,Garnet,Pane,F*.241f,oculus-a*.141f,oculus-t*.085f,oculus+a*.141f,oculus+t*.085f);
                CutStone(m,PearlGlass,Pane,F*.32f,oculus-a*.069f,oculus-t*.045f,oculus+a*.069f,oculus+t*.045f);
                CutStone(m,i%2==0?Peacock:Citrine,Pane,F*.269f,centre,centre+d*.187f,centre+t*.05f+d*.069f);
            }
            Hoop(m,centre,.424f,.084f,.97f,Gold,12);
            CutStone(m,PearlGlass,Pane,F*.789f,centre-U*.636f,centre+R*.444f,centre+U*.636f,centre-R*.444f);
        }
    }
}

using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class LanternKilns
{
    sealed partial class Works
    {
        internal void Crucible()
        {
            Stack(-17.8f,64,16,.93f,Amber);
            Stack(-13.17f,78,26,1.11f,Turquoise);
            Stack(13.17f,78,28,1.11f,Amber);
            Stack(0,82.54f,39,1.06f,Amber);
            Floor();
            Mandrel();
            Glasshouse();
        }

        // Twelve separate moulds, each with a narrow inlay of cooled
        // coloured glass. The dark centre keeps spell telegraphs legible.
        void Floor()
        {
            var matte=new Color(.108f,.111f,.104f,.8f);
            var bottle=new Color(.026f,.096f,.089f,.6f);
            var pewter=new Color(.192f,.227f,.198f,.6f);
            for(int i=0;i<12;i++)
            {
                var m=new Masonry();
                float span=PI/6;
                float start=i*span-span*.5f;
                var trim=i%3==0?Gilt:pewter;
                void Arc(float min,float max,Color tint,float high=.054f)
                {
                    Rim(m,U*(high-.047f),N,W,min,max,.094f,tint,6,start,span);
                }
                Arc(1.36f,12.7f,i%2==0?Slate:matte,.041f);
                Arc(1.39f,1.53f,trim);
                Arc(10.71f,12.53f,bottle);
                Arc(10.67f,10.89f,Gilt,.058f);
                Arc(12.32f,12.58f,trim,.058f);

                var radial=Rad(i*span);var along=Rad(i*span+PI*.5f);
                Vector3 At(float forward,float across)=>radial*forward+along*across;
                // A breath of glass and its long steel blowpipe.
                void Inlay(Vector3 a,Vector3 b,float foot,float head,Color c,int level=0)
                {
                    var axis=Vector3.Cross(U,b-a).normalized;
                    Vector3[] Stripe(float y)=>new[]{a-axis*foot+U*y,a+axis*foot+U*y,
                        b+axis*head+U*y,b-axis*head+U*y};
                    Loft(m,Stripe(-.031f),Stripe(.052f+level*.006f),c);
                }
                Inlay(At(1.42f,0),At(5.14f,0),.029f,.071f,trim);
                Inlay(At(5.1f,0),At(8.99f,0),.073f,1.182f,bottle);
                Inlay(At(8.99f,0),At(10.69f,0),1.182f,.13f,bottle);
                for(int side=-1;side<=1;side+=2)
                {
                    Inlay(At(5.13f,side*.081f),At(8.99f,side*1.21f),.043f,.051f,trim,1);
                    Inlay(At(8.99f,side*1.21f),At(10.7f,side*.13f),.051f,.041f,trim,1);
                }
                Inlay(At(8.54f,0),At(9.44f,0),.404f,.031f,trim,1);
                for(int k=-2;k<=2;k++)
                {
                    var d=Rad(i*span+k*.091f);
                    Inlay(d*11.17f,d*(k==0?12.096f:11.63f),.051f,.089f,Gilt,1);
                }
                Place(m,"Glassblower's mould",Boss,3);
            }
            var centre=new Masonry();
            Drum(centre,-.24f,.284f,1.37f,1.37f,bottle,36);
            Ring(centre,.028f*U,1.28f,.183f,.061f,pewter,24);
            Ring(centre,.023f*U,.556f,.076f,.067f,Gilt,12);
            Place(centre,"Glassblower's hub",Boss,2,null,Mat.Iron);
        }

        // A giant spinning mould is braced between two brick piers at
        // the rear of the hall. Separate petals keep their own load and
        // can be shattered individually without removing the iron wheel.
        void Mandrel()
        {
            var at=P(0,0,79.68f);
            Part left=null,right=null;
            foreach(int side in new[]{-1,1})
            {
                var m=new Masonry();
                var pier=N*8.47f*side;
                Box(m,U*3.99f,3.31f,10.96f,2.18f,Red,.791f);
                Box(m,U*.823f,3.71f,4.62f,2.74f,Basalt,.88f);
                Box(m,U*3.12f,3.54f,.283f,2.91f,Chalk);
                Box(m,U*9.27f,3.11f,.574f,2.84f,Scorch);
                Box(m,U*9.64f,3.29f,.283f,3.04f,Buff);
                Box(m,U*9.98f,3.52f,.496f,3.15f,Copper,.78f);
                Rod(m,L(0,3.07f,-1.14f),L(0,9.44f,-1.06f),.44f,.331f,Copper,8);
                // The two mould bearings wear matching brass collars.
                for(int k=0;k<3;k++)
                {
                    float y=3.52f+k*2.361f;
                    Drum(m,L(0,y,-1.128f),.204f,.51f,.517f,Gilt,10);
                    Drum(m,L(0,y+.197f,-1.128f),.087f,.482f,.487f,Brass,10);
                }
                for(int k=-1;k<=1;k+=2)
                {
                    var p=-W*1.053f+N*(1.004f*k);
                    Rod(m,p+U*3.19f,p+U*9.23f,.243f,.217f,Buff,8);
                    Rod(m,L(k*1.29f,3.32f,-1.116f),L(k*.29f,4.17f,-1.28f),.146f,.095f,Gilt,5);
                    Rod(m,L(k*1.144f,9.15f,-1.116f),L(k*.29f,8.14f,-1.28f),.159f,.101f,Gilt,5);
                }
                var post=Place(m,"Mandrel pier",at+pier,5);
                if(side<0)left=post;else right=post;
                var fire=new Masonry();
                var embers=new LanternGlass();
                Drum(fire,0,.94f,1.12f,1.53f,Gilt,12);
                Drum(fire,.89f,.31f,1.53f,1.59f,Copper,12);
                Drum(fire,1.16f,.128f,1.334f,1.237f,Ruby,12);
                for(int k=0;k<7;k++)
                {
                    var p=Rad(Tau*k/7)*.93f;
                    Rod(fire,p*1.56f+U*.77f,p*1.72f+U*1.79f,.149f,.013f,Brass,6);
                    embers.Add(p+U*1.76f,.79f,Amber,LanternGlass.Kind.Brazier,1.67f);
                    embers.Add(p*.83f+U*2.43f,.088f,Flame,LanternGlass.Kind.Cinder);
                }
                Place(fire,"Finishing brazier",at+pier+U*10.131f,2,post,Mat.Iron,embers);
            }
            var centre=at+U*7.68f-.653f*W;
            var mould=new Masonry();
            Rim(mould,default,N,U,5.84f,6.94f,1.24f,Scorch,36);
            Rim(mould,-W*.571f,N,U,5.71f,6.12f,.314f,Copper,36);
            Rim(mould,-W*.597f,N,U,6.67f,7.05f,.36f,Gilt,36);
            Rim(mould,-W*.599f,N,U,6.29f,6.363f,.141f,Brass,36);
            Rim(mould,-W*.144f,N,U,1.07f,1.62f,.711f,Copper,18);
            Rim(mould,-W*.537f,N,U,1.199f,1.304f,.112f,Brass,36);
            Rod(mould,.346f*W,-.676f*W,1.183f,1.24f,Iron,18);
            for(int i=0;i<12;i++)
            {
                float angle=i*PI/6;
                var d=N*Cos(angle)+U*Sin(angle);
                Rod(mould,d*1.332f,d*6.14f,.146f,.174f,Gilt,6);
                Rod(mould,d*6.444f,d*7.56f,.384f,.119f,Copper,6);
                Rod(mould,d*6.518f-W*.381f,d*6.518f-W*.853f,.251f,.172f,Brass,6);
            }
            var frame=Place(mould,"Lehr mandrel",centre,6,left,Mat.Iron);
            right.above.Add(frame);
            for(int i=0;i<12;i++)
            {
                float a=(i+.5f)*PI/6;
                var d=N*Cos(a)+U*Sin(a);var tangent=U*Cos(a)-N*Sin(a);
                var m=new Masonry();
                var lamp=new LanternGlass();
                var p=d*4.14f;
                Color tint=i%3==0?Turquoise:i%3==1?Amber:Ruby;
                // Bottle glass gets darker towards the hub behind the
                // Glassblower. Reserve high values for the boss's attack.
                Color dim=new(tint.r*.173f+.016f,tint.g*.159f+.021f,tint.b*.164f+.018f,.2f);
                Color root=new(dim.r*.57f,dim.g*.57f,dim.b*.61f,.2f);
                var low=d*1.47f;var high=d*5.78f;
                Rod(m,low,p,.076f,.983f,root,8);
                Rod(m,p,high,.983f,.221f,dim,8);
                // Two spun collars and a longitudinal seam follow the
                // actual curvature of each separately breakable flask.
                Rim(m,p,tangent,W,.884f,1.033f,.173f,Gilt,8,PI/8);
                Rim(m,d*3.179f,tangent,W,.556f,.709f,.119f,Copper,8,PI/8);
                Rim(m,d*5.289f,tangent,W,.368f,.538f,.133f,Brass,8,PI/8);
                for(int side=-1;side<=1;side+=2)
                {
                    var edge=p-.099f*W+.968f*side*tangent;
                    Rod(m,low,edge,.082f,.105f,Brass);
                    Rod(m,edge,high,.105f,.083f,Brass);
                    var seam=p-W*.833f+tangent*(side*.435f);
                    Rod(m,low-W*.059f,seam,.047f,.061f,Gilt,5);
                    Rod(m,seam,high-W*.161f,.061f,.043f,Gilt,5);
                }
                lamp.Add(p-W*.93f,1.628f,tint*.179f,LanternGlass.Kind.Halo);
                Place(m,"Mandrel glass",centre,1,frame,Mat.Glass,lamp);
            }
            var core=new Masonry();
            var heat=new LanternGlass();
            Rod(core,-W*.62f,-W*1.107f,.908f,.139f,new(1.176f,.421f,.069f,.21f),12);
            Rim(core,-W*.891f,N,U,.363f,.499f,.089f,Copper,12);
            heat.Add(-W*1.09f,2.63f,Amber*.58f,LanternGlass.Kind.Halo);
            var heart=Place(core,"Mandrel core",centre,1,frame,Mat.Glass,heat);
            fires.Add(heart,-W*1.207f,3.1f);
        }

        void Glasshouse()
        {
            var vault=Arch(P(16,0,65),1.616f,2.147f,"Glassmaker's vault",true);
            var chamber=new Masonry();
            foreach(int side in new[]{-1,1})
            {
                var p=W*side*3.66f;
                Box(chamber,p+1.39f*U,7.71f,5.71f,.774f,Red);
                Box(chamber,p+.237f*U,7.92f,3.41f,1.11f,Scorch);
                Box(chamber,p+U*4.29f,8.03f,.293f,1.083f,Chalk);
                Box(chamber,L(-3.69f,1.55f,3.229f*side),1.08f,5.81f,1.77f,Red);
                Rod(chamber,L(-3.91f,.161f,3.69f*side),L(-3.91f,4.36f,3.69f*side),.36f,.263f,Copper);
            }
            Box(chamber,L(3.163f,1.69f,0),.53f,5.781f,7.43f,Scorch);
            // Copper flues and the old master's assay marks frame the
            // reliquary. They belong to this room's load-bearing shell.
            var wall=L(2.848f,2.36f,0);
            Rim(chamber,wall,W,U,1.357f,1.589f,.152f,Copper,24);
            Rim(chamber,wall-.071f*N,W,U,1.361f,1.403f,.076f,Brass,24);
            for(int i=0;i<12;i++)
            {
                var d=W*Cos(i*PI/6)+U*Sin(i*PI/6);
                Rod(chamber,wall+d*1.67f,wall+d*1.29f,.091f,.016f,Gilt,5);
                var hub=wall+d*1.211f;
                Rod(chamber,hub+N*.105f,hub-N*.082f,.105f,.079f,
                    i%3==0?new Color(.212f,.112f,.031f,.2f):Copper,6);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var foot=L(2.51f,.066f,2.589f*side);
                Drum(chamber,foot,3.99f,.238f,.198f,Copper,8);
                for(int i=0;i<4;i++)Drum(chamber,foot+U*(i*1.248f),.198f,.294f,.294f,Gilt,8);
                Box(chamber,L(-.62f,.39f,3.25f*side),6.51f,.716f,.36f,Basalt);
                Box(chamber,L(-.62f,.772f,3.21f*side),6.53f,.097f,.46f,Gilt);
            }
            for(int i=-1;i<=1;i++)
                Rim(chamber,L(i*2.216f,.964f,0),W,U,3.051f,3.326f,.198f,Copper,14,0,PI);
            Box(chamber,U*4.42f,7.92f,.582f,8.22f,Basalt);
            Box(chamber,U*4.86f,8.23f,.287f,8.52f,Gilt);
            Box(chamber,U*5.54f,8.44f,1.18f,8.68f,Copper,.54f);
            var body=Place(chamber,"Glassmaker's vault walls",Secrets[0],5);
            body.above.Add(vault);
            var flask=new Masonry();
            var light=new LanternGlass();
            Drum(flask,0,.39f,2.17f,1.89f,Gilt,10);
            Drum(flask,.28f,1.577f,1.67f,1.347f,Turquoise,10);
            for(int i=0;i<10;i++)
            {
                var d=Rad(i*PI/5);
                Rod(flask,d*1.87f+U*.18f,d*1.63f+U*1.84f,.151f,.092f,Gilt);
            }
            Drum(flask,1.78f,.149f,1.86f,1.85f,Brass,10);
            Drum(flask,1.91f,1.748f,1.9f,.378f,Copper,10);
            Drum(flask,3.62f,1.473f,.316f,.047f,Gilt,8);
            light.Add(U*1.086f,3.41f,Turquoise,LanternGlass.Kind.Halo,1.081f);
            Place(flask,"Retort roof",Secrets[0]+U*6.056f,2,body,Mat.Glass,light);

            var seal=new Masonry();
            var amber=new LanternGlass();
            Box(seal,U*1.139f,.329f,2.54f,3.29f,Copper);
            Rod(seal,U*2.11f+N*.164f,U*2.11f-N*.164f,1.613f,1.615f,Copper,18);
            var face=U*1.806f-N*.213f;
            Rim(seal,face,W,U,.998f,1.262f,.212f,Gilt,16);
            Rim(seal,face,W,U,.906f,1.049f,.213f,Turquoise,16);
            for(int side=-1;side<=1;side+=2)
                Box(seal,L(-.211f,1.212f,1.41f*side),.222f,2.574f,.201f,Gilt);
            Lantern(seal,amber,face-N*.206f,1.014f,Amber);
            var badge=Place(seal,SecretDoors[0],P(16,0,65),1,vault,Mat.Iron,amber);
            fires.Add(badge,face-N*.49f,1.42f);
            var pendant=new Masonry();
            var hidden=new LanternGlass();
            Rod(pendant,U*.576f,U*1.488f,.043f,.043f,Gilt);
            Lantern(pendant,hidden,default,.815f,Turquoise);
            var prize=Place(pendant,"Glassmaker's lamp",Secrets[0]+U*2.958f,1,body,Mat.Glass,hidden);
            fires.Add(prize,default,-1.86f);
        }
    }
}

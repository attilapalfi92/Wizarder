using UnityEngine;
using static UnityEngine.Mathf;
using Part=Structures.Section;
using Mat=SpellLoad.Material;

internal static partial class LanternKilns
{
    sealed partial class Works
    {
        internal void Foundry()
        {
            var lintel=Arch(P(0,0,0),3.92f,4.74f,"Furnace portal",large:true);
            var crest=new Masonry();
            var lamps=new LanternGlass();
            var front=-W*1.17f+U*9.54f;
            // The old glassmakers' sign. Three coloured droplets held in
            // a copper eye, with its hollow centre open to the daylight.
            Rim(crest,front,N,U,1.92f,2.33f,.47f,Copper,24);
            Rim(crest,front-.23f*W,N,U,1.92f,2,.094f,Brass,24);
            Rim(crest,front-.23f*W,N,U,2.24f,2.32f,.094f,Gilt,24);
            for(int i=-1;i<=1;i++)
            {
                float drop=i==0?.83f:1.31f;
                var p=front+i*N*1.13f;
                Rod(crest,p+U*.4f,p+U*2.08f,.05f,.069f,Brass);
                Lantern(crest,lamps,p+U*(drop-1.3f),i==0?1.52f:.87f,i==0?Amber:Turquoise);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Rod(crest,front+N*side*1.72f,front+W*1.17f+N*side*5.6f-U*3.1f,.213f,.066f,Copper);
                Rod(crest,front+N*side*2.16f,front+W*1.17f+N*side*4.29f-U*2.65f,.072f,.18f,Gilt);
            }
            Place(crest,"Glassmakers' eye",Gate,2,lintel,Mat.Iron,lamps);
            foreach(int side in new[]{-1,1})
            {
                Stack(side*10,.1f,side>0?23:31,1.01f,side>0?Amber:Turquoise);
                Bay(P(17.9f*side,0,-.23f),0,12.04f,side>0?3.9f:4.62f,side<0,false);
                // The centre of the doorway remains open to the main stairs.
                var hooks=new Masonry();
                var light=new LanternGlass();
                var at=P(4.59f*side,0,0);
                Rod(hooks,L(0,4.29f,-.51f),L(0,4.29f,-1.93f),.098f,.108f,Copper);
                Rod(hooks,L(0,3.66f,-.63f),L(0,4.29f,-1.61f),.073f,.051f,Gilt);
                var centre=L(0,3.13f,-1.79f);
                Rod(hooks,centre+.97f*U,centre+1.27f*U,.042f,.043f,Iron);
                Lantern(hooks,light,centre,1.24f,Amber);
                var pendant=Place(hooks,"Gate cresset",at,1,lintel,Mat.Glass,light);
                fires.Add(pendant,centre,2.52f);
            }
            // One glass house has lost part of its roof. The broken wings
            // cast alternate bands of green daylight across the towpath.
            for(int i=0;i<7;i++)
            for(int side=-1;side<=1;side+=2)
            {
                int seed=i+(side<0?5:0);
                Bay(P(23.8f*side,0,6+12*i),-90*side,12.05f,3.59f+.49f*(seed%4),
                    seed%2==0,seed is 1 or 4 or 8 or 10);
            }
            Bay(P(-17.61f,0,83.51f),180,12.5f,4,false,true);
            Bay(P(17.61f,0,83.51f),180,12.5f,4.7f,false,false);
            Bay(P(0,0,83.51f),180,23.5f,5.6f,true,false);
        }

        Part Arch(Vector3 at,float gap,float spring,string name,bool cross=false,bool large=false)
        {
            Vector3 x=cross?W:N;
            Vector3 z=cross?N:W;
            var m=new Masonry();
            float width=large?1.36f:.86f,depth=large?1.68f:1.18f;
            int stones=large?19:13;
            var crown=U*spring;
            void Block(Vector3 p,float w,float h,float d,Color c)
            {
                if(cross)Box(m,p,d,h,w,c);else Box(m,p,w,h,d,c);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var root=x*(gap+.5f*width)*side;
                Block(root+U*((spring-1.52f)*.5f),width,spring+1.52f,depth,Red);
                Block(root-.47f*U,width+.36f,2.15f,depth+.29f,Basalt);
                Block(root+.64f*U,width+.22f,.18f,depth+.21f,Chalk);
                Block(root+U*(spring-.26f),width+.36f,.43f,depth+.43f,Buff);
                Block(root+U*(spring+.039f),width+.44f,.16f,depth+.44f,Slate);
                for(int face=-1;face<=1;face+=2)
                {
                    var foot=root+z*(face*depth*.5f);
                    Rod(m,foot+.52f*U,foot+U*(spring-.31f),width*.17f,width*.15f,Copper,8);
                }
            }
            for(int i=0;i<stones;i++)
            {
                bool key=i==stones/2;
                Rim(m,crown,x,U,gap-(key?.13f:0),gap+width+(key?.19f:0),
                    depth+(key?.24f:.013f*(i%2)),key?Chalk:i%2==0?Clay:Red,
                    1,i*PI/stones,PI/stones);
            }
            for(int face=-1;face<=1;face+=2)
            {
                var p=crown+z*(face*depth*.5f);
                Rim(m,p,x,U,gap-.065f,gap+.19f,.184f,Buff,stones,0,PI);
                Rim(m,p,x,U,gap+width-.15f,gap+width+.056f,.17f,Scorch,stones,0,PI);
            }
            return Place(m,name,at,large?7:4);
        }

        // A sawtooth bay. Its lattice and wall are different breakable
        // sections. Pane edges sit in the frame, even in the ruined roof.
        void Bay(Vector3 at,float yaw,float width,float eaves,bool blue,bool ruined)
        {
            float half=width*.5f,h=eaves;
            var wall=new Masonry();
            var glass=new Masonry();
            var lamp=new LanternGlass();
            Box(wall,U*.12f,width,3.17f,.88f,Scorch);
            Box(wall,U*1.21f,width,.99f,.92f,Red);
            Box(wall,U*1.68f,width,.21f,1.13f,Chalk);
            Box(wall,U*1.85f,width,.203f,.989f,Slate);
            float top=ruined?h-.36f:h;
            for(int side=-1;side<=1;side+=2)
            {
                var centre=N*(half-.29f)*side;
                float tall=ruined && side>0?2.52f:top+.61f;
                Box(wall,centre+U*((tall-1.46f)*.5f),.57f,tall+1.46f,1.4f,Red);
                Box(wall,centre+U*tall,.61f,.21f,1.56f,Chalk);
                Box(wall,centre+U*.18f,.64f,3.26f,1.69f,Basalt,.81f);
                Box(wall,centre+U*1.89f,.721f,.207f,1.54f,Buff);
            }
            int count=width>18?10:5;
            float panel=(width-1.09f)/count;
            for(int i=0;i<count;i++)
            {
                float n=-half+.545f+panel*(i+.5f);
                var p=N*n;
                float peak=top+2.4f*(1-Abs(n+half*.36f)/(half*1.36f));
                if(n< -half*.36f)peak=top+2.4f*(n+half)/(half*.64f);
                if(ruined && i>=2)peak=2.29f+.734f*Sin(i*4.51f);
                float y=Max(2.21f,peak-.16f);
                var foot=p-N*(panel*.5f);
                Box(wall,foot+U*((y+1.85f)*.5f),.233f,y-1.85f,.732f,Clay);
                Box(wall,p+U*y,panel+.22f,.373f,.794f,Scorch);
                Box(wall,p+U*(y+.24f),panel+.26f,.16f,1.01f,Copper);
                if(y<3)continue;
                var mid=p+.5f*(1.9f+y)*U;
                float tall=y-1.92f;
                var tint=(i%3+1) switch {1=>blue?Turquoise:Amber,2=>blue?Indigo:Ruby,_=>Amber};
                // Dark, bottle-green panes hold a narrow ribbon of furnace light.
                float strong=i%3==1?.38f:.136f;
                tint=new(tint.r*strong,tint.g*strong,tint.b*strong,.21f);
                Box(glass,mid,panel-.18f,tall,.119f,tint);
                Box(glass,mid,.087f,tall,.19f,Iron);
                Box(glass,mid,panel-.18f,.116f,.207f,Copper);
                for(int side=-1;side<=1;side+=2)
                {
                    var r=N*(panel*.382f*side);
                    Rod(glass,mid+r,mid+U*(tall*.49f),.086f,.086f,Gilt,4);
                    Rod(glass,mid+r,mid-U*(tall*.49f),.086f,.086f,Gilt,4);
                }
                if(i%3==1)lamp.Add(mid+W*.16f,1.77f,tint,LanternGlass.Kind.Halo,1.42f);
            }
            var frame=Place(wall,"Kiln sawtooth wall",at,5);
            frame.obj.transform.rotation=Quaternion.Euler(0,yaw,0);
            var panes=Place(glass,"Bottle glass",at,1,frame,Mat.Glass,lamp);
            panes.obj.transform.rotation=frame.obj.transform.rotation;
        }

        void Stack(float n,float s,float height,float size,Color tint)
        {
            var at=P(n,0,s);
            var kiln=new Masonry();
            Drum(kiln,-1.45f,2.17f,3.36f*size,3.19f*size,Basalt,12);
            Drum(kiln,.69f,.47f,3.28f*size,3.28f*size,Chalk,12);
            Drum(kiln,1.09f,4.38f,2.84f*size,2.68f*size,Scorch,12);
            Drum(kiln,5.43f,.56f,2.93f*size,3.17f*size,Red,12);
            Drum(kiln,5.92f,.24f,3.21f*size,3.21f*size,Copper,12);
            var grate=new Masonry();
            var light=new LanternGlass();
            for(int i=0;i<12;i++)
            {
                var outwards=Rad(i*Tau/12);
                var a=outwards*size;
                var axis=Vector3.Cross(outwards,U);
                if(i%3==0)
                {
                    var opening=a*2.87f+U*2.61f;
                    Rod(grate,opening-outwards*.29f,opening+outwards*.076f,.89f*size,.89f*size,Flame,10);
                    Rim(grate,opening+.086f*outwards,axis,U,.791f*size,1.044f*size,.269f,Gilt,12);
                    for(int tooth=-2;tooth<=2;tooth++)
                    {
                        var q=opening+outwards*.19f+axis*(tooth*.281f*size);
                        float longSide=Sqrt(.86f*.86f-tooth*tooth*.281f*.281f)*size;
                        Rod(grate,q-U*longSide,q+U*longSide,.053f,.071f,Iron,4);
                    }
                    light.Add(opening+outwards*.197f,2.42f,Amber,LanternGlass.Kind.Halo);
                }
                else
                {
                    var foot=Rad((i+(i%3==1?-.18f:.18f))*Tau/12)*size;
                    Rod(kiln,foot*2.9f+U*.87f,foot*2.68f+U*5.68f,.39f*size,.292f*size,Red,6);
                }
            }
            var basePart=Place(kiln,"Glass furnace",at,6);
            var pots=Place(grate,"Melting pots",at,2,basePart,Mat.Glass,light);
            fires.Grille(pots,size);

            var shaft=new Masonry();
            float length=height-6;
            Drum(shaft,0,2.8f,3.11f*size,1.87f*size,Red,12);
            Drum(shaft,2.65f,.41f,2.11f*size,2.11f*size,Chalk,12);
            Drum(shaft,3,length-3,1.82f*size,1.21f*size,Clay,12);
            for(int i=0;i<12;i++)
            {
                var a=Rad(i*PI/6)*size;
                var q=a*1.86f+U*3;var end=a*1.22f+U*length;
                Rod(shaft,q,end,.222f*size,.14f*size,i%3==0?Buff:Scorch,6);
                Rod(shaft,a*2.981f+U*.036f,q,.269f*size,.203f*size,Scorch,6);
            }
            for(int i=0;i<3;i++)
            {
                float f=.05f+i*.405f;
                float r=Lerp(2.064f,1.437f,f)*size;
                Drum(shaft,3+f*(length-3),.32f,r,r,Copper,12);
                Drum(shaft,3+f*(length-3)+.137f,.081f,r+.034f,r+.034f,Gilt,12);
            }
            var stem=Place(shaft,"Fluted chimney",at+6*U,5,basePart);

            var crest=new Masonry();
            var lanterns=new LanternGlass();
            Drum(crest,-.43f,.71f,1.37f*size,1.91f*size,Rust,12);
            Drum(crest,.23f,.28f,2*size,2*size,Copper,12);
            Drum(crest,.51f,2.41f,1.21f*size,.99f*size,tint,12);
            for(int i=0;i<12;i++)
            {
                var a=Rad(i*PI/6)*size;
                Rod(crest,a*1.74f+U*.47f,a*1.48f+U*2.89f,.153f,.171f,Gilt,5);
                var p=Rad((i+.5f)*PI/6)*size*1.68f+U*1.91f;
                Rod(crest,p,a*1.48f+U*2.91f,.119f,.109f,Copper,4);
                Rod(crest,p,Rad((i+1)*PI/6)*size*1.48f+U*2.91f,.119f,.109f,Copper,4);
            }
            Drum(crest,2.86f,.25f,1.95f*size,1.93f*size,Gilt,12);
            Drum(crest,3.11f,1.14f,1.95f*size,1.16f*size,Copper,12);
            Drum(crest,4.24f,.27f,1.19f*size,1.21f*size,Brass,12);
            Ring(crest,U*4.97f,1.13f*size,.195f,.97f,Scorch,12);
            Ring(crest,U*5.52f,1.217f*size,.296f,.37f,Copper,12);
            Drum(crest,4.53f,.041f,.94f*size,.94f*size,Ruby,12);
            for(int i=0;i<6;i++)
            {
                var a=Rad(i*PI/3);
                Rod(crest,a*size*1.041f+U*5.22f,a*size*1.263f+U*(i%2==0?6.74f:6.19f),.16f,.023f,Gilt);
                lanterns.Add(a*1.35f*size+U*1.57f,3.34f,tint*.69f,LanternGlass.Kind.Halo);
                lanterns.Add(a*.69f*size+U*5.89f,.34f+i*.07f,Amber,LanternGlass.Kind.Brazier,2.21f);
                lanterns.Add(a*.62f*size+U*6.68f,.111f,Flame,LanternGlass.Kind.Cinder);
            }
            Place(crest,"Caged chimney lantern",at+U*height,3,stem,Mat.Iron,lanterns);
        }
    }
}

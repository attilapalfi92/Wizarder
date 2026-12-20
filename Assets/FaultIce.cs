using UnityEngine;
using static UnityEngine.Mathf;
using Fabric=SpellLoad.Material;
using Section=Structures.Section;

internal static partial class BlueFault
{
    internal const string Flank="Glacier buttress",Arch="Arch of blue ice",Crest="Wind blade",
        Claw="Hanging icicles",Keystone="Glacier key",Spire="Ice needle";
    internal static readonly float[] Bays={-277,-268,-260,-251,-242,-235,-227,-219,-211,-202,-193,-184,-174,-165};
    internal static void Build(Breakables world,Transform parent)
    {
        var craft=new Cuttings(world.buildings,parent);
        craft.Iceworks();
        craft.Sanctuary();
    }

    sealed partial class Cuttings
    {
        readonly Structures world;
        readonly Transform parent;
        readonly Material ice,rock,brass,lantern;
        readonly System.Random dice=new(17033);
        float Range(float a,float b)=>LerpUnclamped(a,b,(float)dice.NextDouble());
        static Color Azure(float tint)=>new(tint,.64f,.82f);
        static readonly Vector3 U=Vector3.up,X=Vector3.right,N=Vector3.forward;
        internal Cuttings(Structures world,Transform parent)
        {
            this.world=world;
            this.parent=parent;
            ice=new Material(Resources.Load<Shader>("Glacier")){name="Blue glacier"};
            rock=new Material(Resources.Load<Shader>("Abbey")){name="Frosted ashlar"};
            brass=new Material(Resources.Load<Shader>("EastreachStone")){name="Star metal"};
            brass.SetFloat("_North",1);
            lantern=new Material(Resources.Load<Shader>("SouthBeacon"));
        }
        Section Set(Masonry m,string title,Vector3 at,Material finish,int strength,
            Section support=null,Fabric type=Fabric.Ice,LanternGlass lamps=null)
        {
            var go=m.Build(title,finish);
            go.transform.SetParent(parent,false);
            go.transform.position=at;
            lamps?.Attach(lantern,go.transform);
            return world.Register(go,strength,support,type);
        }
        // Rings share vertices exactly. Triangulate the warped side
        // planes separately so their cold, fractured facets catch light.
        void Needle(Masonry m,Vector3 from,Vector3 axis,float width,float breadth,float tip,int n=8)
        {
            Vector3 centre=from,lean=new(Range(-.29f,.29f)*width,0,Range(-.26f,.26f)*breadth);
            float yaw=Range(-.22f,.22f);
            var lo=new Vector3[n];
            var hi=new Vector3[n];
            for(int row=0;row<5;row++)
            {
                float h=row switch {0=>0,1=>.29f,2=>.67f,3=>.87f,_=>1};
                float ratio=row switch {0=>1,1=>1.027f,2=>Lerp(1,tip,.37f),3=>Lerp(1,tip,.69f),_=>tip};
                Vector3 c=from+axis*h+lean*(h*(1-h)*4);
                for(int i=0;i<n;i++)
                {
                    float angle=yaw+.081f*h+2*PI*i/n;
                    var ray=new Vector3(width*Cos(angle),0,breadth*Sin(angle));
                    hi[i]=c+ray*(ratio*Range(.866f,1.084f));
                }
                if(row==0 || row==4)
                    m.Polygon(hi,from+axis*.5f,Azure(row==0?.31f:.92f),-2);
                if(row>0)
                {
                    for(int i=0;i<n;i++)
                    {
                        int j=(i+1)%n;
                        var color=Azure(Range(.32f,.82f));
                        m.Polygon(new[]{lo[i],lo[j],hi[i]},(c+centre)*.5f,color,-2);
                        m.Polygon(new[]{hi[i],lo[j],hi[j]},(c+centre)*.5f,color,-2);
                    }
                }
                (hi,lo)=(lo,hi);
                centre=c;
            }
        }

        // The two haunches spring from separate abutments. The wedge
        // between them drops when either side of the arch is removed.
        // Neighbouring spans meet on the same parametric surface.
        static float Seat(float x,int sign)=>sign>0?7.93f+.45f*Sin(x*.27f):-Width(x)-10.77f*StarBay(x);
        static Vector3 Vault(float x,float t,float top)
        {
            float z=Lerp(Seat(x,-1),Seat(x,1),t);
            float chamber=Hat(-261,-238,-218,-191,x);
            float low=Lerp(4.66f,8.62f,t)+1.36f*chamber;
            float wave=Sin(.347f*x+.187f*z)+.64f*Sin(.634f*x-.573f*z);
            float depth=4*t*(1-t);
            float high=low+(4.27f+4.51f*chamber)*depth+.6f*wave+.168f*Cos(.12f*x+1.82f*z);
            float cap=high+3.48f+1.48f*Cos(.107f*x+.351f*z)+.6f*wave;
            return Here(x,Lerp(high,cap,top),z);
        }
        Section Sheet(int bay,float a,float b,string name,int hp,Section root)
        {
            var m=new Masonry();
            float left=Bays[bay],right=Bays[bay+1];
            Vector3 centre=Vault(.5f*(left+right),.5f*(a+b),.5f);
            const int n=6;
            int layers=name==Keystone?2:6;
            var grid=new Vector3[n+1,layers+1,2];
            for(int i=0;i<=n;i++)
            for(int j=0;j<=layers;j++)
            for(int k=0;k<2;k++)
            {
                float x=Lerp(left,right,(float)i/n);
                float u=Lerp(a,b,(float)j/layers);
                grid[i,j,k]=Vault(x,u,k)-centre;
            }
            void Side(Vector3 p,Vector3 q,Vector3 r,Vector3 s,Vector3 outward)
            {
                var tint=Azure(Range(.41f,.78f));
                m.Polygon(new[]{p,q,r},p-outward,tint,-2);
                m.Polygon(new[]{p,r,s},p-outward,tint,-2);
            }
            for(int i=0;i<n;i++)
            for(int k=0;k<2;k++)
            {
                for(int j=0;j<layers;j++)
                    Side(grid[i,j,k],grid[i+1,j,k],grid[i+1,j+1,k],grid[i,j+1,k],k==0?-U:U);
                int row=k*layers;
                Side(grid[i,row,0],grid[i+1,row,0],grid[i+1,row,1],grid[i,row,1],k==0?-N:N);
            }
            for(int j=0;j<layers;j++)
            for(int k=0;k<2;k++)
            {
                int i=n*k;
                Side(grid[i,j,0],grid[i,j+1,0],grid[i,j+1,1],grid[i,j,1],k==0?-X:X);
            }
            return Set(m,name,centre,ice,hp,root);
        }

        Section Buttress(int bay,int sign)
        {
            float x=(Bays[bay]+Bays[bay+1])*.5f;
            var top=Vault(x,sign>0?1:0,.28f);
            var basePoint=new Vector3(x,Floor-1.33f,top.z+sign*.82f);
            var m=new Masonry();
            var axis=top-basePoint;
            Needle(m,Vector3.zero,axis+U*.68f,3.15f,1.89f,.89f,10);
            for(int k=0;k<4;k++)
            {
                float h=Range(.51f,1.08f);
                var at=X*(Sign(k-1.5f)*Range(1.51f,2.94f))+N*(sign*Range(.16f,.91f));
                Needle(m,at,axis*h+X*Range(-1.18f,1.18f),Range(.84f,1.47f),Range(.62f,1.66f),Range(.19f,.72f),7);
            }
            return Set(m,Flank,basePoint,ice,7,null);
        }

        // Hang every icicle by its own root on the lower face of the
        // actual curved sheet. Clearance increases over the two footpaths.
        void Teeth(int bay,float mid,Section sheet,bool north)
        {
            var m=new Masonry();
            var pivot=Vault(mid,north?.84f:.27f,0);
            for(int i=0;i<17;i++)
            {
                float x=Lerp(Bays[bay]+.41f,Bays[bay+1]-.41f,(i+Range(.04f,.96f))/17);
                float u=north?Range(.655f,.974f):Range(.083f,.36f);
                var root=Vault(x,u,0)+U*.53f;
                float drip=Min(root.y-Floor-4.81f,Range(1.26f,4.74f)*(.68f+.46f*Sin(.571f*x+bay)));
                if(drip<.776f)drip=.776f;
                float r=Range(.082f,.187f)*drip;
                Needle(m,root-pivot,new(.063f*Sin(i*3.2f),-drip,.052f*Cos(i*1.8f)),r,r*1.33f,.049f,5);
            }
            Set(m,Claw,pivot,ice,2,sheet);
        }

        void Seracs(int bay,float x,Section parent,bool north)
        {
            var m=new Masonry();
            float t=north?.867f:.179f;
            var foot=Vault(x,t,1);
            float angle=.62f*Sin(x*.0731f);
            int count=Range(.1f,1)>.61f?4:3;
            for(int i=0;i<count;i++)
            {
                float start=Lerp(Bays[bay]+1.54f,Bays[bay+1]-1.54f,(i+.5f)/count);
                var at=Vault(start,t,1)-U*1.14f;
                float h=Range(4.15f,11.34f)+4.11f*Sin(.13f*x+i*.6f);
                float width=Range(1.4f,2.62f);
                Needle(m,at-foot,new(h*angle,h+2,h*(north?.26f:-.24f)),width,width*1.39f,Range(.106f,.51f));
            }
            Set(m,Crest,foot,ice,6,parent);
        }

        void Approach(float x,int sign,float scale)
        {
            float z=Z+Inlet(x)+sign*(7.94f+.92f*Cos(.31f*x));
            float h=Marches.Height(x,z);
            var m=new Masonry();
            for(int k=-2;k<=2;k++)
            {
                float high=(10.15f-2.81f*Abs(k))*Range(.77f,1.43f)*scale;
                float width=Range(.64f,1.49f)*scale;
                var dir=new Vector3(Range(-1.67f,1.41f),high,sign*Range(-.67f,1.47f));
                float u=x+k*1.32f;
                float v=z+sign*Range(-.51f,.52f);
                var start=new Vector3(u-x,Marches.Height(u,v)-h-1.41f,v-z);
                Needle(m,start,dir+U*1.64f,width,width*1.23f,Range(.069f,.31f),7);
            }
            Set(m,Spire,new(x,h,z),ice,6);
        }

        internal void Iceworks()
        {
            for(int k=0;k<2;k++)
            {
                int sign=k==0?-1:1;
                Approach(-310+3*sign,sign,.624f);
                Approach(-293,sign,.916f);
                Approach(-137,sign,.96f);
                // The north bank meets the descending spine obliquely.
                // Leave the last twenty metres of that fork open.
                Approach(sign>0?-128:-124,sign,.57f);
            }
            for(int bay=0;bay<Bays.Length-1;bay++)
            {
                float x=(Bays[bay]+Bays[bay+1])*.5f;
                bool eye=bay==5;
                var south=Buttress(bay,-1);
                var left=Sheet(bay,0,eye?.28f:.43f,Arch,10,south);
                if(!eye && bay%3!=2)Teeth(bay,x,left,false);
                if(bay%2==0)Seracs(bay,x,left,false);
                // The north face has a pair of natural windows onto the
                // valley and an open shaft above the brass instrument.
                if(bay==2 || bay==9)continue;
                var north=Buttress(bay,1);
                var right=Sheet(bay,eye?.84f:.59f,1,Arch,10,north);
                if(!eye && bay%3!=1)Teeth(bay,x,right,true);
                if(bay%3!=2)Seracs(bay,x,right,true);
                if(eye)continue;
                var key=Sheet(bay,.43f,.59f,Keystone,3,left);
                right.above.Add(key);
            }
        }
    }
}

using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

internal sealed partial class Marches
{
    // A broken solar observatory and the fossil galleries beyond the old southern ridge.
    void Basin(Material glass)
    {
        InitState(839);
        var limestone=new Color(.41f,.248f,.14f);
        var trim=new Color(.55f,.41f,.25f);
        var bronze=new Color(.092f,.046f,.027f);
        Structures.Section Install(Masonry m,string id,float x,float z,int strength,LanternGlass glow=null)
        {
            var item=m.Build(id,stone);
            item.transform.position=At(x,z,-.25f);
            glow?.Attach(glass,item.transform,14);
            if(strength>0)return props.buildings.Register(item,strength);
            props.Add(item);
            return null;
        }
        void Column(float x,float z,float h,int section)
        {
            var col=new Masonry();
            void Ring(float y,float d,float thickness,float taper=1)
                =>col.Block(Vector3.up*y,new(d,thickness,d),trim,taper,12);
            col.Block(Vector3.up*.34f,new(2.12f,.75f,2.12f),limestone);
            for(int k=0;k<5;k++)Ring(.73f+k*.134f,1.96f-.125f*k,.147f,.96f);
            for(int k=0;k<9;k++)
            {
                float size=1.27f-.033f*k;
                col.Block(Vector3.up*(1.34f+(k+.5f)*h/9),new(size,h/9,size),limestone,.98f,16);
                Ring(1.34f+k*h/9,size+.042f,.051f);
            }
            for(int j=0;j<10;j++)
            {
                float a=j*PI/5;
                var u=new Vector3(Cos(a),0,Sin(a));
                col.Rib(u*.63f+Vector3.up*1.16f,u*.47f+Vector3.up*(1.31f+h),.093f,.06f,trim);
            }
            for(int j=0;j<4;j++)Ring(h+1.38f+j*.17f,1.1f+j*.19f,.19f,1.18f);
            col.Block(Vector3.up*(h+2.17f),new(2.22f,.34f,2.22f),limestone);
            var pillar=Install(col,"Solar column",x,z,6);
            if(section%4==0)
                props.buildings.Register(place("Sentinel",pillar.obj.transform.position+Vector3.up*(h+2.34f),1.02f,section*15+180),2,pillar);
        }

        for(int j=0;j<24;j++)
        {
            if(j==0 || j==12 || j==4 || j==7) continue;
            float a=j*PI/12;
            Column(22*Sin(a),-319+22*Cos(a),j%5==0?Range(.58f,3.6f):Range(7.1f,8.1f),j);
        }
        for(int j=0;j<6;j++)
        foreach(int sign in new[]{-1,1})
        {
            float x=sign*6,z=-261-j*6;
            var brazier=new Masonry();
            var fire=new LanternGlass();
            for(int layer=0;layer<4;layer++)
                brazier.Block(Vector3.up*(.21f+layer*.26f),new(1.3f-.16f*layer,.29f,1.3f-.16f*layer),limestone,.91f,8);
            brazier.Block(Vector3.up*1.38f,new(.53f,.87f,.53f),trim,.76f,8);
            brazier.Block(Vector3.up*1.97f,new(.39f,.41f,.39f),bronze,2.71f,12);
            for(int i=0;i<9;i++)
            {
                float a=i*2*PI/9;
                Vector3 arm=new Vector3(Cos(a),0,Sin(a));
                brazier.Rib(Vector3.up*1.78f+arm*.176f,Vector3.up*2.21f+arm*.53f,.069f,.036f,bronze,7);
                brazier.Rib(Vector3.up*2.21f+arm*.53f,Vector3.up*2.51f+arm*.5f,.044f,.003f,bronze,7);
                var p=insideUnitCircle*.34f;
                float fuel=Range(.32f,.72f);
                var coal=new Vector3(p.x,2.174f,p.y);
                brazier.Block(coal,new(.23f,fuel*.17f,.24f),new Color(.177f,.046f,.025f),.63f,6);
                float rise=fuel*.77f;
                fire.Add(new Vector3(p.x*.77f,2.168f+rise,p.y*.77f),rise*.67f,
                    new(1.27f,.53f,.166f),LanternGlass.Kind.Brazier,1.54f);
                fire.Add(coal,.016f+.031f*fuel,new(3.1f,.81f,.07f),LanternGlass.Kind.Cinder,2.13f);
                fire.Add(coal+arm*.073f+Vector3.up*.14f,.024f,new(2.3f,.45f,.09f),LanternGlass.Kind.Cinder,1.79f);
            }
            fire.Add(Vector3.up*2.48f,1.74f,new(1.56f,.31f,.062f),LanternGlass.Kind.Halo);
            Install(brazier,"Censer",x,z,0,fire);
        }

        // Nested bronze meridians, each a separate target with its own collision surface.
        var axis=new Masonry();
        axis.Block(Vector3.up*4,new(1.91f,8,1.91f),bronze,.24f,8);
        var amber=new Color(2.3f,.61f,.085f);
        axis.Block(Vector3.up*7.98f,new(.18f,2.04f,.18f),amber,13.5f,8);
        axis.Block(Vector3.up*10.02f,new(2.43f,2.04f,2.43f),amber,.074f,8);
        for(int k=0;k<16;k++)
        {
            float a=PI*k/8;
            var radial=new Vector3(Cos(a),0,Sin(a));
            var belt=Vector3.up*9+radial*1.35f;
            var next=Vector3.up*9+new Vector3(Cos(a+PI/8),0,Sin(a+PI/8))*1.35f;
            axis.Rib(belt,next,.083f,.083f,bronze,8);
            if(k%2==0)
            {
                axis.Rib(belt,Vector3.up*11.23f,.082f,.044f,bronze,8);
                axis.Rib(belt,Vector3.up*6.77f,.082f,.044f,bronze,8);
            }
        }
        var aura=new LanternGlass();
        aura.Add(Vector3.up*9,7.4f,new(1.4f,.486f,.149f),LanternGlass.Kind.Halo);
        var hub=Install(axis,"Sunstone",-1,-319,5,aura);
        for(int j=0;j<3;j++)
        {
            var dial=new Masonry();
            float r=8-j*1.44f;
            Vector3 P(float a,float radius)=>Vector3.up*9+Quaternion.Euler(0,32*j,18*j)*new Vector3(Cos(a)*radius,Sin(a)*radius,0);
            for(int k=0;k<96;k++)
            {
                float a=k*PI/48;
                dial.Rib(P(a,r),P(a+PI/48,r),.285f,.285f,bronze,8);
                dial.Rib(P(a,r-.29f),P(a+PI/48,r-.29f),.078f,.078f,trim,6);
                dial.Rib(P(a,r),P(a,r+(k%4==0?1.19f:.45f)),.149f,.014f,trim,5);
            }
            hub.above.Add(Install(dial,"Meridian",-1,-319,5));
        }

        for(int k=0;k<22;k++)
        {
            var rib=new Masonry();
            float h=4+6*Sin(k*PI/22);
            float s=k%2==0?1:-1;
            Vector3 Point(float a)=>new(s*(Sin(a)*h*.4f-a*a*h*.057f),h*(1-Cos(a))*.49f,a*.22f);
            for(int j=0;j<14;j++)rib.Rib(Point(j*.224f),Point((j+1)*.224f),.56f-.035f*j,.525f-.035f*j,trim,10);
            Install(rib,"Fossil arch",57+s*4,-280-k*3.4f,3);
        }
        for(int j=0;j<120;j++)
        {
            float x=Range(-115f,115f),z=Range(-383f,-252f);
            if(Abs(x)<11 || Abs(x-57)<7 || (Abs(x)<30 && Abs(z+319)<32))continue;
            OffRoad(ref x,ref z);
            float s=Range(.62f,2.3f);
            Prop("Crag",x,z,s,Range(0,360),-.37f*s,false);
        }
        for(int j=0;j<17;j++)
        {
            float x=-49+12*Sin(j*.78f),z=-270-6.1f*j;
            if(RoadDistance(x,z)<6.5f)z+=RoadDistance(x,z+9)>RoadDistance(x,z-9)?9:-9;
            var shrine=new Masonry();
            float h=Range(3f,16f);
            for(int k=0;k<5;k++)
            {
                var p=insideUnitCircle*2.6f;
                float b=h*Range(.48f,1.16f);
                shrine.Block(new(p.x,b*.49f,p.y),new(2.8f,b,2.8f),bronze,Range(.14f,.97f),6);
            }
            Install(shrine,"Basalt stack",x,z,5);
        }
    }
}

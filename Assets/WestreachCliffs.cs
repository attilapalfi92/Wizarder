using UnityEngine;
using static UnityEngine.Mathf;

internal static partial class Westreach
{
    // The bridge cuts across a band of columnar basalt. Each exposed fan
    // is one breakable mass. Snow catches along its upper joints.
    static Mesh Basalt(Sequence dice)
    {
        var cliff=new Masonry();
        var rake=Radial(dice.Unit*PI)*dice.Range(.17f,.58f);
        for(int col=0;col<5;col++)
        {
            bool front=col>2;
            var foot=new Vector3((front?col-3.5f:col-1)*.85f,0,front?.51f:-.19f);
            float height=(front?2.3f:4.19f)*dice.Range(.67f,1.21f);
            float grain=dice.Range(.49f,.79f);
            var shape=new Vector3[6];
            for(int i=0;i<6;i++)
                shape[i]=Radial((i+.5f)*PI/3)*dice.Range(.47f,.6f);
            var lower=new Vector3[6];
            for(int j=0;j<6;j++)
            {
                float y=j switch{0=>-2.14f,1=>-.21f,2=>height*.48f,3=>height*.49f,4=>height-.13f,_=>height};
                var centre=foot+y*Vector3.up+rake*(y/4.3f);
                var upper=new Vector3[6];
                for(int i=0;i<6;i++)
                {
                    var side=shape[i]*(j==5?.78f:j==3?.94f:1.04f);
                    side.y=side.x*.21f-side.z*.31f;
                    upper[i]=centre+side;
                }
                var paint=new Color(grain*(j==3?.56f:1),0,.039f,j<4?.14f:.97f);
                if(j==0)cliff.Polygon(upper,foot,paint,-2);
                else for(int i=0;i<6;i++)
                {
                    int k=(i+1)%6;
                    cliff.Polygon(new[]{lower[i],lower[k],upper[k],upper[i]},centre,paint,-2);
                }
                if(j==5)cliff.Polygon(upper,foot,paint,-2);
                lower=upper;
            }
        }
        return cliff.Geometry("Riven basalt");
    }
    static void Gorge(Breakables props,Transform parent,Material rock)
    {
        var dice=new Sequence(200499);
        var banks=new Mesh[8];
        for(int i=0;i<banks.Length;i++)banks[i]=Basalt(dice);
            void Fan(Vector3 at,float yaw,float scale,Mesh mesh)
            {
                var go=Render(parent,"Riven basalt",mesh,rock,14,true).gameObject;
                go.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
                go.transform.localScale=Vector3.one*scale;
                props.buildings.Register(go,Clamp(RoundToInt(3.28f*scale),4,12),material:SpellLoad.Material.Rock);
            }
        for(int u=-948;u< -726;u+=6)
        for(int v=-1004;v< -787;v+=6)
        {
            float x=u+dice.Range(-1.63f,1.63f),z=v+dice.Range(-1.63f,1.63f);
            float gap=BridgeGap(x,z,out float t);
            if(gap>77)continue;
            float dx=Marches.Height(x-2,z)-Marches.Height(x+2,z);
            float dz=Marches.Height(x,z-2)-Marches.Height(x,z+2);
            float slope=.25f*Sqrt(dx*dx+dz*dz);
            if(slope<.85f)continue;
            float fault=PerlinNoise(x*.061f+50,z*.057f);
            if(fault+dice.Unit*.32f<.67f)continue;
            var mesh=banks[dice.Pick(banks.Length)];
            float scale=dice.Range(.94f,2.29f)*Lerp(.87f,1.81f,Blend(.85f,4.82f,slope));
            float radius=scale*2.26f;
            if(Marches.RoadDistance(x,z)<radius+2.3f)continue;
            float h=Marches.Height(x,z);
            float underside=Lerp(125,100,t)-2.37f*Pow(Sin(t*PI),2)-3;
            if(gap<radius+4 && h+scale*mesh.bounds.max.y>=underside)continue;
            var yaw=Atan2(dx,dz)*Rad2Deg+dice.Range(-12,12);
            Fan(new(x,h-.28f*scale,z),yaw,scale,mesh);
        }
        // The same seams reappear above the cloister. Broad, broken fans
        // flank the opening towards the orchard without blocking the pass.
        for(int u=-871;u< -627;u+=8)
        for(int v=-1343;v< -1118;v+=8)
        {
            float x=u+dice.Range(-2,2),z=v+dice.Range(-2,2);
            if(x< -674 && z> -1297 || x> -793 && x< -736 && z< -1288)continue;
            float h=Marches.Height(x,z);
            if(h<127 || Marches.RoadDistance(x,z)<13)continue;
            float dx=Marches.Height(x-3,z)-Marches.Height(x+3,z);
            float dz=Marches.Height(x,z-3)-Marches.Height(x,z+3);
            float slope=Sqrt(dx*dx+dz*dz)/6;
            if(slope<.55f || PerlinNoise(x*.049f+56,z*.066f+71)+dice.Unit*.34f<.57f)continue;
            float scale=dice.Range(1.63f,3.77f)*Lerp(.71f,1.26f,Blend(.55f,2.3f,slope));
            float radius=scale*2.26f;
            if(Reserved(x,z,radius) || z-radius< -1352)continue;
            float yaw=Atan2(dx,dz)*Rad2Deg+dice.Range(-22,22);
            Fan(new(x,h-.71f*scale,z),yaw,scale,banks[dice.Pick(banks.Length)]);
        }
        // Short exposures of the same columns on the way up from the
        // hearth. Seat each of the five roots in the local slope and
        // keep every crest low enough to see the masonry on the skyline.
        for(int j=0;j<3;j++)
        for(int k=0;k<6;k++)
        {
            float x=-748+j*22.5f+dice.Range(-3.81f,3.82f)+k*.596f;
            float z=-1101+k*3.43f+dice.Range(-2.17f,2.16f);
            float scale=dice.Range(1.24f,2.42f);
            if(Marches.RoadDistance(x,z)<10+2.3f*scale)continue;
            var mesh=banks[dice.Pick(banks.Length)];
            float dx=Marches.Height(x-2,z)-Marches.Height(x+2,z);
            float dz=Marches.Height(x,z-2)-Marches.Height(x,z+2);
            float yaw=Atan2(dx,dz)*Rad2Deg+dice.Range(-26,26);
            var facing=Quaternion.Euler(0,yaw,0);
            float h=Marches.Height(x,z);
            float y=Min(h-.94f*scale,138.6f-scale*mesh.bounds.max.y);
            for(int col=0;col<5;col++)
            {
                bool front=col>2;
                var root=facing*new Vector3((front?col-3.5f:col-1)*.85f,0,front?.51f:-.19f)*scale;
                y=Min(y,Marches.Height(x+root.x,z+root.z)+1.62f*scale);
            }
            if(y+mesh.bounds.max.y*scale>h+.24f)Fan(new(x,y,z),yaw,scale,mesh);
        }
    }
}

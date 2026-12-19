using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    bool yardNight;
    // Keep the original centre, spawn and southern creature pens fixed.
    // New rows are added only for annexes populated by the current world.
    float YardNorth=>56+8*(exhibits?.ExtraBays??0);
    void YardLight(bool night)
    {
        yardNight=night;
        Shader.SetGlobalFloat("_ReviewDusk",night?1:0);
    }
    // The test floor has shallow replaceable courses. A broken tile exposes
    // the bed below, so the caster can still walk into a destroyed display.
    void BuildYard()
    {
        YardLight(false);
        var stonework=new Color(.237f,.234f,.227f);
        var brass=new Color(.75f,.425f,.15f);
        var iron=new Color(.052f,.07f,.09f);
        var floor=new Masonry();
        float length=YardNorth+56;
        var shift=Vector3.forward*((YardNorth-56)*.5f);
        floor.Block(new(0,-.37f,0),new(94,.46f,length+2),iron);
        var baseSlab=floor.Build("Assay bed",stone);
        baseSlab.transform.SetParent(yard.transform);
        baseSlab.transform.position=shift+Vector3.forward*YardZ;
        var bed=baseSlab.AddComponent<BoxCollider>();
        bed.size=new(94,.46f,length+2);bed.center=new(0,-.37f,0);
        GameObject Section(Masonry shape,string title,Vector3 at,int strength,float yaw=0)
        {
            var go=shape.Build(title,stone);
            go.transform.SetParent(yard.transform);
            go.transform.SetPositionAndRotation(at+Vector3.forward*YardZ,Quaternion.Euler(0,yaw,0));
            props.buildings.Register(go,strength);
            return go;
        }
        for(int i=-5;i<=5;i++)for(int j=-6;j<=6+exhibits.ExtraBays;j++)
        {
            const float w=92f/11;
            float h=j>6?8:112f/13;
            float z=j>6?56+(j-6.5f)*h:j*h;
            var tile=new Masonry();
            var colour=(i+j)%2==0?new Color(.37f,.39f,.438f):new Color(.31f,.32f,.36f);
            tile.Course(w,h,colour);
            foreach(int side in new[]{-1,1})
            {
                if(i==0)tile.Block(new(side*3,.003f,0),new(.054f,.005f,h),brass);
                if(j==0)tile.Block(new(0,.003f,side*3),new(w,.005f,.054f),brass);
                if(j>6 && (j-7)%3==0)tile.Block(new(0,.003f,-3.84f+side*.058f),new(w,.005f,.035f),brass);
                for(int k=0;k<4;k++)
                    tile.Block(new(side*(w*.5f-.08f),.003f,(k-1.5f)*h*.25f),new(.095f,.008f,.095f),brass,1,4,45);
            }
            if(i==0 && j==0)
            {
                for(int k=0;k<96;k++)
                {
                    float a=2*PI*k/96;
                    var d=new Vector3(Sin(a),0,Cos(a));
                    float r=k%12==0?2.76f:k%6==0?2.33f:1.8f;
                    tile.Block(d*2.49f+Vector3.up*.009f,new(.17f,.008f,.047f),brass,1,4,360*k/96f);
                    if(k%6!=0)continue;
                    var side=Vector3.Cross(d,Vector3.up);
                    tile.Polygon(new[]{d*.26f+Vector3.up*.008f,d+side*.235f+Vector3.up*.008f,
                                      d*r+Vector3.up*.008f,d-side*.235f+Vector3.up*.008f},Vector3.down,brass,-2);
                }
            }
            Section(tile,"Inlaid court paving",new(i*w,0,z),3);
        }
        // Open tracery around the perimeter forms a scale reference and a
        // dark backdrop against which small spells remain easy to read.
        for(int side=0;side<4;side++)
        {
            int bays=side%2==0?12:14+exhibits.ExtraBays;
            float width=side%2==0?92:length;
            float w=width/bays,edge=side%2==0?length*.5f:46;
            var rotation=Quaternion.Euler(0,90*side,0);
            for(int i=0;i<bays;i++)
            {
                var bay=new Masonry();
                float x=w*(i+.5f)-width*.5f;
                bay.Block(new(0,1,0),new(w,2.4f,1.23f),stonework,.91f);
                bay.Block(new(0,2.21f,0),new(w,.19f,1.4f),iron);
                bay.Block(new(0,2.33f,0),new(w,.08f,1.33f),brass);
                float tower=Abs(x)<w?10.3f:i%3==0?7.8f:6.6f;
                bay.Block(new(-w*.5f,3.59f,0),new(1.3f,7.2f,1.46f),stonework,.6f,8);
                bay.Block(new(-w*.5f,(tower+6.2f)*.5f,0),new(1.07f,tower-5.7f,1.07f),iron,.01f,8);
                for(int k=0;k<4;k++)
                    bay.Block(new(-w*.5f,k*1.68f+.65f,0),new(1.36f-.096f*k,.125f,1.58f-.14f*k),brass,1,8);
                bay.Block(new(-w*.5f,4,-.72f),new(.236f,1.3f,.14f),new(5.6f,2.8f,1.21f),.45f,6);
                foreach(int sign in new[]{-1,1})
                {
                    Vector3 Arc(float t)=>new(sign*(w*.5f-.32f)*(1-t*t),2.28f+t*3.22f,0);
                    for(int k=0;k<10;k++)
                    {
                        var a=Arc(k*.1f);var b=Arc((k+1)*.1f);
                        bay.Rib(a,b,.17f,.17f,stonework,7);
                        bay.Rib(a-Vector3.forward*.17f,b-Vector3.forward*.17f,.037f,.037f,brass,5);
                    }
                }
                for(int k=0;k<12;k++)
                {
                    float a=k*PI/6,b=(k+1)*PI/6;
                    Vector3 Sun(float t)=>new(Cos(t)*.72f,4.53f+.72f*Sin(t),0);
                    bay.Rib(Sun(a),Sun(b),.056f,.056f,iron);
                    if(k%2==0)bay.Rib(new Vector3(0,4.53f,0),Sun(a),.041f,.014f,brass);
                }
                Section(bay,"Assay court arcade",shift+rotation*new Vector3(x,0,edge),5,90*side);
            }
        }
    }
}

internal sealed partial class Masonry
{
    internal void Course(float width,float depth,Color tint)
    {
        Block(new(0,-.068f,0),new(width-.004f,.136f,depth-.004f),tint);
        // The first four vertices are the whole top face. Reuse them so
        // the paving and its support cannot fight for depth at a distance.
        for(int i=0;i<4;i++)data[i]=new(-4,0);
    }
}

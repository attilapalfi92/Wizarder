using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    bool yardNight;
    AssayDirectory yardDirectory;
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
        yardDirectory=new AssayDirectory(exhibits,props.hunt,YardNorth,YardZ);
        var floor=new Masonry();
        float length=YardNorth+56;
        var shift=Vector3.forward*((YardNorth-56)*.5f);
        // Dark rock is about .012 in linear light. Bring it to slate
        // grey without adding emission, so the sun and feet still shade it.
        floor.Block(new(0,-.37f,0),new(94,.46f,length+2),new(2.18f,2.537f,2.843f));
        floor.SlateBed();
        var baseSlab=floor.Build("Assay bed",stone);
        baseSlab.transform.SetParent(yard.transform);
        baseSlab.transform.position=shift+Vector3.forward*YardZ;
        var bed=baseSlab.AddComponent<BoxCollider>();
        bed.size=new(94,.46f,length+2);bed.center=new(0,-.37f,0);
        GameObject Section(Masonry shape,string title,Vector3 at,int strength,float yaw=0)
        {
            var go=shape.Build(title,yardDirectory.finish);
            go.transform.SetParent(yard.transform);
            go.transform.SetPositionAndRotation(at+Vector3.forward*YardZ,Quaternion.Euler(0,yaw,0));
            // UV1 keeps the inlay and its registration at their original
            // coordinates even after a cut moves the mesh origin.
            var mesh=go.GetComponent<MeshFilter>().sharedMesh;
            var vertices=mesh.vertices;
            var survey=new Vector2[vertices.Length];
            var rotation=go.transform.rotation;
            for(int i=0;i<vertices.Length;i++)
            {
                var p=at+rotation*vertices[i];
                survey[i]=new(p.x,p.z);
            }
            mesh.uv2=survey;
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
            var paver=Section(tile,"Inlaid court paving",new(i*w,0,z),3);
            yardDirectory.AddPaver(paver.transform);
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
                float x=w*(i+.5f)-width*.5f;
                var at=shift+rotation*new Vector3(x,0,edge);
                var bay=AssayArcade.Make(w,i,side%2==0,at.z>=0);
                Section(bay,"Assay court arcade",at,5,90*side);
            }
        }
    }
}

internal sealed partial class Masonry
{
    // The exposed subfloor shares the rock texture and lighting used
    // outside the court, with a lighter slate colour under the slabs.
    internal void SlateBed()
    {
        for(int i=0;i<data.Count;i++)data[i]=new(-5,0);
    }
    internal void Course(float width,float depth,Color tint)
    {
        Block(new(0,-.068f,0),new(width-.004f,.136f,depth-.004f),tint);
        for(int i=0;i<4;i++)data[i]=new(-4,0);
    }
}

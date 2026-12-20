using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Matter=SpellLoad.Material;

internal sealed partial class Masonry
{
    // Fracture rims have their own reusable scratch geometry. Uploading
    // the output mesh copies these channels, including the stamp on each face.
    internal void ClearFlakes()
    {
        const int bound=168*4*3;
        vertices.Clear();indices.Clear();colors.Clear();data.Clear();
        if(vertices.Capacity<bound)vertices.Capacity=indices.Capacity=colors.Capacity=data.Capacity=bound;
    }
    // Each little arris needs a flat normal. Four consecutive triangles
    // turn from the dressed face to the raw material exposed in the hole.
    internal void Flake(Vector3 a,Vector3 b,Vector3 c,Vector3 face,Color colour,float tag)
    {
        var normal=Vector3.Cross(b-a,c-a);
        if(normal.sqrMagnitude<1e-12f)return;
        if(Vector3.Dot(normal,face)<0)(b,c)=(c,b);
        int i=vertices.Count;
        vertices.Add(a);vertices.Add(b);vertices.Add(c);
        for(int k=0;k<3;k++)
        {
            indices.Add(i+k);
            colors.Add(colour);
            data.Add(new Vector2(tag,0));
        }
    }
}

internal sealed partial class Structures
{
    // Reuse vertex buffers for synchronous cuts. They never own the
    // original meshes and cannot retain a scene or exhibit after reset.
    readonly Breach fracture=new();
    // Ignore only the matched cut surfaces until the plug has passed
    // through its own broken rim. Otherwise one interlocking tooth can
    // jam the body or trigger a second breach from its own recoil.
    readonly List<(Collider wall,Collider plug,Vector3 start,Vector3 exit,float distance,float until)> clearing=new();
    void ClearSill(Collider wall,Collider plug,Vector3 exit,float thickness,float seconds=.39f)
    {
        Physics.IgnoreCollision(wall,plug);
        clearing.Add((wall,plug,plug.attachedRigidbody.worldCenterOfMass,exit,thickness+.086f,Time.fixedTime+seconds));
    }
    void UpdateClearance(bool reset=false)
    {
        for(int i=clearing.Count-1;i>=0;i--)
        {
            var (wall,plug,start,exit,distance,until)=clearing[i];
            if(wall && plug && wall.gameObject.activeInHierarchy && plug.gameObject.activeInHierarchy)
            {
                if(!reset && Time.fixedTime<until &&
                    Vector3.Dot(plug.attachedRigidbody.worldCenterOfMass-start,exit)<distance)continue;
                Physics.IgnoreCollision(wall,plug,false);
            }
            clearing.RemoveAt(i);
        }
    }
    sealed class Breach
    {
        readonly List<Vector3> points=new(8192);
        readonly List<Vector2> tags=new(4096);
        readonly List<int> indices=new(12288);
        readonly List<Color> colors=new(8192);
        readonly Masonry lips=new();
        internal Breach()=>lips.ClearFlakes();
        readonly Plane[] sides=new Plane[8];
        uint grain;
        float RandomUnit()
        {
            grain^=grain<<13;
            grain^=grain>>17;
            grain^=grain<<5;
            return (grain&65535)/65535f;
        }

        // Read the material at this particular break. Ignore emissive
        // trims and prefer nearby stone to the rest of the same building.
        internal Color Core(Mesh source,Vector3 contact,Section s)
        {
            using var sample=FieldAllocations.In(FieldAllocations.Area.CoreTint);
            source.GetVertices(points);
            source.GetColors(colors);
            bool deposit=s.obj.GetComponent<MeshRenderer>()?.sharedMaterial?.shader?.name=="Wizarder/Outcrop";
            Color c=Color.clear;
            float weight=0,nearest=0,category=1;
            for(int i=0;i<colors.Count;i++)
            {
                var tint=colors[i];
                if(!deposit && (tint.maxColorComponent>1.01f || tint.maxColorComponent<.03f))continue;
                float d=1/(.43f+(points[i]-contact).sqrMagnitude);
                c+=tint*(d*d);
                weight+=d*d;
                if(d>nearest){nearest=d;category=tint.a;}
            }
            if(weight>0)c/=weight;
            else c=new(.41f,.33f,.25f);
            // Deposit channels encode illumination, sandstone, moss and
            // snow. A newly exposed seam has no surface growth or snow.
            if(deposit)return new Color(c.r*1.05f,c.g,0,0);
            c=s.material switch {
                Matter.Wood=>Color.Lerp(c,new Color(.58f,.343f,.159f),.53f),
                Matter.Iron=>Color.Lerp(c,new Color(.335f,.302f,.241f),.48f),
                Matter.Glass=>Color.Lerp(c,new Color(.433f,.593f,.655f),.65f),
                _=>c*.946f+new Color(.043f,.036f,.033f)
            };
            // Timber, iron and glass use discrete alpha bands. Averaging
            // those bands would invent unrelated materials at a joint.
            c.a=category;
            return c;
        }

        // The blow defines a short cutting prism. Opposite planes go
        // first to keep the remaining mesh small on a very large span.
        internal void Trace(Vector3 at,Vector3 depth,float grow)
        {
            var seed=Vector3Int.RoundToInt(at*31);
            grain=unchecked((uint)(seed.x*15823^seed.y*532321^seed.z*29101))|1;
            var right=Vector3.Cross(Abs(depth.y)<.81f?Vector3.up:Vector3.right,depth).normalized;
            var rise=Vector3.Cross(depth,right);
            float phase=RandomUnit()*.71f;
            for(int i=0;i<8;i++)
            {
                int index=i/2+(i%2)*4;
                float a=phase+(index+RandomUnit()*.32f)*PI/4;
                var axis=right*Cos(a)+rise*Sin(a);
                sides[i]=new(axis,at+axis*(grow*(1.01f+.17f*RandomUnit())));
            }
        }

        internal Plane LocalPlane(int i,Transform t)
        {
            var face=sides[i];
            var n=t.localToWorldMatrix.transpose.MultiplyVector(face.normal).normalized;
            return new Plane(n,t.InverseTransformPoint(-face.distance*face.normal));
        }

        // Use only the outside edges of the actual detached plug. This
        // finds the back rim too, follows curves, and leaves open space in
        // windows and between the bars of a railing. No extra draw call.
        internal Mesh Chips(Mesh plug,Transform t,float grow,float stamp,Color core)
        {
            using var sample=FieldAllocations.In(FieldAllocations.Area.Chips);
            plug.GetVertices(points);
            plug.GetTriangles(indices,0);
            plug.GetUVs(0,tags);
            var local=t.worldToLocalMatrix;
            var world=t.localToWorldMatrix;
            lips.ClearFlakes();
            int budget=168;
            void Edge(Vector3 a,Vector3 b,Vector3 face)
            {
                float length=(a-b).magnitude;
                if(length<grow*.096f)return;
                for(int j=0;j<sides.Length;j++)
                {
                    var side=sides[j];
                    if(Abs(side.GetDistanceToPoint(a))>.0017f || Abs(side.GetDistanceToPoint(b))>.0017f)continue;
                    var inward=Vector3.ProjectOnPlane(-side.normal,face);
                    if(inward.sqrMagnitude<.28f)continue;
                    inward.Normalize();
                    int n=Clamp(CeilToInt(length/(.165f*grow)),2,18);
                    var start=local.MultiplyPoint3x4(a);
                    var point=start;
                    var baseLine=local.MultiplyPoint3x4(a-face*(.093f*grow));
                    var frontNormal=local.MultiplyVector(face);
                    var brokenNormal=local.MultiplyVector(inward);
                    float size=Min(grow,length*2.5f);
                    for(int k=1;k<=n && budget>0;k++)
                    {
                        float f=k==n?1:(k-.34f+.68f*RandomUnit())/n;
                        var root=Vector3.Lerp(a,b,f);
                        float width=k==n?0:size*(.015f+.125f*RandomUnit());
                        var crest=root+inward*width-face*(width*RandomUnit()*.69f);
                        var back=root-face*(grow*(.083f+.106f*RandomUnit()));
                        var next=local.MultiplyPoint3x4(root);
                        var tooth=local.MultiplyPoint3x4(crest);
                        var rear=local.MultiplyPoint3x4(back);
                        var raw=core*(.84f+.19f*RandomUnit());
                        raw.a=core.a;
                        if(core.a==0)raw.g=core.g;
                        lips.Flake(start,next,tooth,frontNormal,raw,stamp);
                        lips.Flake(start,tooth,point,frontNormal,raw,stamp);
                        raw*=.746f+.184f*RandomUnit();
                        raw.a=core.a;
                        if(core.a==0)raw.g=core.g;
                        lips.Flake(point,tooth,rear,brokenNormal,raw,stamp);
                        lips.Flake(point,rear,baseLine,brokenNormal,raw,stamp);
                        budget--;
                        point=tooth;start=next;baseLine=rear;
                    }
                    return;
                }
            }
            for(int i=0;i<indices.Count && budget>0;i+=3)
            {
                int u=indices[i];
                if(tags[u].x==stamp)continue;
                var a=world.MultiplyPoint3x4(points[u]);
                var b=world.MultiplyPoint3x4(points[indices[i+1]]);
                var c=world.MultiplyPoint3x4(points[indices[i+2]]);
                var normal=Vector3.Cross(b-a,c-a).normalized;
                if(normal.sqrMagnitude<.5f)continue;
                Edge(a,b,normal);
                Edge(b,c,normal);
                Edge(c,a,normal);
            }
            return budget==168?null:lips.Geometry("Broken stone rims");
        }
    }
}

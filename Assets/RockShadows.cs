using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;
using Seam=Structures.Seam;

internal sealed partial class Marches
{
    internal sealed partial class ValleyLight
    {
        // Beyond the last shadow cascade the foot of a pillar can look
        // detached, particularly against a steep sunlit face. Share the
        // existing canopy atlas and keep the shade close to the socket.
        sealed class Grounding
        {
            internal readonly Section source;
            internal readonly Seam seam;
            internal readonly Shade original;
            internal Shade visible;
            internal int damage;
            internal Grounding(Section source,Seam seam,Shade root)
            {this.source=source;this.seam=seam;visible=original=root;}
        }
        Structures rocks;
        int revision;
        readonly List<Grounding> bases=new();
        readonly List<Vector3> vertices=new();
        readonly List<int> faces=new();
        readonly List<Vector2> rim=new();
        internal int RockCount=>bases.Count;

        // Express each mesh in metres above or below its actual terrain
        // triangle. Large beds have one vertex buffer and many seams.
        void ReadStone(Section rock,Mesh mesh)
        {
            mesh.GetVertices(vertices);
            mesh.GetTriangles(faces,0);
            var matrix=rock.obj.transform.localToWorldMatrix;
            for(int i=0;i<vertices.Count;i++)
            {
                var p=matrix.MultiplyPoint3x4(vertices[i]);
                p.y-=Height(p.x,p.z);
                vertices[i]=p;
            }
        }
        void Trace(Vector3 a,Vector3 b)
        {
            float u=a.y/(a.y-b.y);
            rim.Add(new(a.x+(b.x-a.x)*u,a.z+(b.z-a.z)*u));
        }
        Shade Footprint(Seam seam=null)
        {
            rim.Clear();
            int first=seam?.first??0;
            int end=first+(seam?.length??faces.Count);
            for(int i=first;i<end;i+=3)
            {
                // Only the upward crossing. Its twin in the adjacent
                // triangle runs the other way and would count twice.
                var a=vertices[faces[i]];
                var b=vertices[faces[i+1]];
                var c=vertices[faces[i+2]];
                if(a.y<=0 && b.y>0)Trace(a,b);
                else if(b.y<=0 && c.y>0)Trace(b,c);
                else if(c.y<=0 && a.y>0)Trace(c,a);
            }
            if(rim.Count<3)return default;

            // Orient the compact stamp along the dominant axis of the
            // actual rim. A leaning cap or a buried footing must not
            // displace the result by an entire boulder diameter.
            Vector2 origin=rim[0],mean=Vector2.zero;
            float xx=0,xz=0,zz=0;
            foreach(var p in rim)
            {
                var q=p-origin;
                mean+=q;
                xx+=q.x*q.x;xz+=q.x*q.y;zz+=q.y*q.y;
            }
            float angle=.5f*Atan2(2*(xz-mean.x*mean.y/rim.Count),
                xx-zz-(mean.x*mean.x-mean.y*mean.y)/rim.Count);
            Vector2 along=new(Cos(angle),Sin(angle)),across=Vector2.Perpendicular(along);
            Vector2 low=Vector2.zero,high=Vector2.zero;
            foreach(var p in rim)
            {
                var q=p-origin;
                Vector2 v=new(Vector2.Dot(q,along),Vector2.Dot(q,across));
                low=Vector2.Min(low,v);high=Vector2.Max(high,v);
            }
            var mid=(high+low)*.5f;
            var extent=(high-low)*.5f;
            float shorter=Min(extent.x,extent.y);
            if(shorter<.238f || Max(extent.x,extent.y)>23)return default;
            float pad=.71f+Min(1.53f,.266f*shorter);
            float density=Lerp(.52f,1.127f,Blend(.28f,1.45f,shorter));
            return new(origin+along*mid.x+across*mid.y,along,extent.y+pad,extent.x+pad,density);
        }

        void GroundContacts(Structures sections)
        {
            var clock=System.Diagnostics.Stopwatch.StartNew();
            rocks=sections;
            revision=sections.Revision;
            foreach(var s in sections.Originals)
            {
                if(s.material is not (SpellLoad.Material.Rock or SpellLoad.Material.Ice))continue;
                if(s.rocks==null && s.obj.name is not ("Ribbon sandstone" or "Wind pillar" or
                    "Riven basalt" or "Western granite" or "Glacier serac" or "Storm granite" or
                    "Glassmere boulder" or "Ivory flute" or "Summit cairn" or "Crag" or "Shale"))continue;
                // Grouped seams store world-space vertices on a zero pivot.
                if(!s.original || !s.original.isReadable || s.rocks==null && s.obj.transform.position.z>North)continue;
                ReadStone(s,s.original);
                if(s.rocks==null)Register(s,null);
                else foreach(var rock in s.rocks)Register(s,rock);
            }
            vertices.Clear();faces.Clear();rim.Clear();
            if(vertices.Capacity>8192)vertices.Capacity=8192;
            if(faces.Capacity>16384)faces.Capacity=16384;
            Debug.Log($"Scenery shade on {bases.Count} stone and ice footings in {clock.ElapsedMilliseconds} ms");
            void Register(Section s,Seam stone)
            {
                var root=Footprint(stone);
                if(root.density<=0)return;
                bases.Add(new(s,stone,root));
                Stamp(root,1);
            }
        }

        // No per-frame mesh scans. A loose seam may have become an
        // independently cut, still standing rock. Continue tracking its
        // visible core until it falls or the original bank is restored.
        void RefreshContacts()
        {
            if(rocks.Revision==revision)return;
            revision=rocks.Revision;
            foreach(var item in bases)
            {
                var seam=item.seam;
                var section=seam is {loose:true}?seam.replacement:item.source;
                int state=section==null || section.Broken?-1:seam is {loose:false}?0:section.damage;
                if(state==item.damage)continue;
                if(item.visible.density>0)Stamp(item.visible,-1);
                item.damage=state;
                if(state>0)
                {
                    ReadStone(section,section.filter.sharedMesh);
                    item.visible=Footprint();
                }
                else item.visible=state==0?item.original:default;
                if(item.visible.density>0)Stamp(item.visible,1);
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class Structures
{
    // Project onto the triangle's face, then test its three edges when
    // the projected point is outside. Degenerate slivers keep their edges.
    static Vector3 FaceContact(Vector3 p,Vector3 a,Vector3 b,Vector3 c)
    {
        static Vector3 Edge(Vector3 p,Vector3 a,Vector3 v)
        {
            float length=v.sqrMagnitude;
            return length<.00000001f?a:a+v*Clamp01(Vector3.Dot(v,p-a)/length);
        }
        var ab=b-a;var ac=c-a;var ap=p-a;
        float x=Vector3.Dot(ab,ab),y=Vector3.Dot(ab,ac),z=Vector3.Dot(ac,ac);
        float determinant=x*z-y*y;
        if(determinant>.00000001f)
        {
            float u=Vector3.Dot(ap,ab),v=Vector3.Dot(ap,ac);
            float s=u*z-v*y,t=v*x-u*y;
            if(s>=0 && t>=0 && s+t<=determinant)return a+(s*ab+t*ac)/determinant;
        }
        var first=Edge(p,a,ab);
        var second=Edge(p,a,ac);
        var last=Edge(p,b,c-b);
        var nearer=(p-first).sqrMagnitude<(p-second).sqrMagnitude?first:second;
        return (p-nearer).sqrMagnitude<(p-last).sqrMagnitude?nearer:last;
    }

    // Packed deposits use the same one-metre units as their collision
    // meshes. The blast still needs a separate exposed point per rock.
    internal void RockContacts(Section bed,Vector3 point,float height,float radius,
        List<(Seam seam,Vector3 origin,Vector3 touch)> contacts)
    {
        contacts.Clear();
        var frame=bed.obj.transform;
        var toWorld=frame.localToWorldMatrix;
        bool local=toWorld.isIdentity;
        var end=point+Vector3.up*Max(0,height);
        static Vector3 Positive(Vector3 p)=>new(Abs(p.x),Abs(p.y),Abs(p.z));
        var u=Positive(toWorld.MultiplyVector(Vector3.right));
        var v=Positive(toWorld.MultiplyVector(Vector3.up));
        var w=Positive(toWorld.MultiplyVector(Vector3.forward));
        foreach(var rock in bed.rocks)
        {
            if(rock.loose)continue;
            var box=rock.bounds;
            if(!local)
            {
                var size=box.size;
                box=new Bounds(toWorld.MultiplyPoint3x4(box.center),size.x*u+size.y*v+size.z*w);
            }
            var wave=new Wavefront{start=point,end=end,squared=radius*radius+.000001f};
            if(box.SqrDistance(wave.Axis(box.center))>wave.squared)continue;
            ReadBed(bed,false);
            for(int j=rock.first,last=j+rock.length;j<last;j+=3)
            {
                var a=bedPoints[bedFaces[j]];
                var b=bedPoints[bedFaces[j+1]];
                var c=bedPoints[bedFaces[j+2]];
                if(local)wave.Visit(a,b,c);
                else wave.Visit(toWorld.MultiplyPoint3x4(a),toWorld.MultiplyPoint3x4(b),toWorld.MultiplyPoint3x4(c));
                if(wave.squared<.00000001f)break;
            }
            if(wave.found)contacts.Add((rock,wave.Axis(wave.point),wave.point));
        }
    }
}

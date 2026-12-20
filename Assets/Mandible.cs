using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// In the source portrait the skull closes at the chin and the neck is
// a second tube passing through it. Cut a single boundary in the underside
// of the skull, then loft the throat down from that boundary to the coat.
// The UV seam is duplicated, but both sides use identical skin weights,
// positions and normals. No per-frame mesh edits or depth bias.
internal sealed partial class Likeness
{
    const float JawX=.059f,JawZ=.062f,JawCentre=-.038f;
    static float AngleAt(Vector3 p)=>Atan2(-p.x/JawX,(p.z-JawCentre)/JawZ);
    static float RadiusAt(Vector3 p)
    {
        float x=p.x/JawX,z=(p.z-JawCentre)/JawZ;
        return Sqrt(x*x+z*z)-1;
    }
    static BoneWeight CollarWeight(float t)=>new(){
        boneIndex0=0,boneIndex1=1,weight0=1-t,weight1=t
    };
    static bool Stitch(Mesh mesh,Vector3[] original,Vector3[] face,Vector3[] normal,Vector2[] atlas)
    {
        int count=face.Length;
        var distance=new float[count];
        var map=new int[count];
        var p=new List<Vector3>(count+5000);
        var n=new List<Vector3>(count+5000);
        var uv=new List<Vector2>(count+5000);
        var local=new List<Vector3>(count+5000);
        var join=new List<Vector2>(count+5000);
        var weights=new List<BoneWeight>(count+5000);
        var cuts=new Dictionary<(int,int),int>(512);
        var rim=new List<(float angle,int index)>(512);
        int Add(Vector3 v,Vector3 axis,Vector2 tex,Vector3 pigment,float fade,float weight=0)
        {
            p.Add(v);n.Add(axis);uv.Add(tex);local.Add(pigment);
            join.Add(new Vector2(fade,0));
            weights.Add(CollarWeight(weight));
            return p.Count-1;
        }
        int Cut(int a,int b)
        {
            if(a>b)(a,b)=(b,a);
            if(cuts.TryGetValue((a,b),out int index))return index;
            float t=distance[a]/(distance[a]-distance[b]);
            var v=Vector3.Lerp(face[a],face[b],t);
            float angle=AngleAt(v);
            var axis=Vector3.Lerp(normal[a],normal[b],t).normalized;
            axis=Vector3.Slerp(axis,NeckNormal(angle,v.y),.54f).normalized;
            index=Add(v,axis,Vector2.Lerp(atlas[a],atlas[b],t),v,1);
            cuts.Add((a,b),index);
            rim.Add((angle,index));
            return index;
        }
        for(int i=0;i<count;i++)
        {
            if(atlas[i].y<.184f && atlas[i].x>.5f){map[i]=-2;continue;}
            var v=face[i];
            float d=distance[i]=v.y>.089f || atlas[i].y<.184f?1:RadiusAt(v);
            if(d<0){map[i]=-1;continue;}
            float fade=1-SmoothStep(0,1,d/.225f);
            var axis=normal[i];
            if(fade>0)axis=Vector3.Slerp(axis,NeckNormal(AngleAt(v),v.y),.54f*fade).normalized;
            map[i]=Add(v,axis,atlas[i],Vector3.Lerp(original[i],v,fade),fade);
        }
        var source=mesh.triangles;
        var tri=new List<int>(source.Length+30000);
        int[] polygon=new int[4];
        for(int i=0;i<source.Length;i+=3)
        {
            int a=map[source[i]],b=map[source[i+1]],c=map[source[i+2]];
            if(a==-2 || b==-2 || c==-2 || (a<0 && b<0 && c<0))continue;
            if(a>=0 && b>=0 && c>=0){tri.Add(a);tri.Add(b);tri.Add(c);continue;}
            int size=0;
            for(int j=0;j<3;j++)
            {
                int left=source[i+j],right=source[i+(j+1)%3];
                if(map[left]>=0)polygon[size++]=map[left];
                if((map[left]<0)!=(map[right]<0))polygon[size++]=Cut(left,right);
            }
            for(int j=2;j<size;j++){tri.Add(polygon[0]);tri.Add(polygon[j-1]);tri.Add(polygon[j]);}
        }
        if(rim.Count<72)return false;
        rim.Sort((a,b)=>a.angle.CompareTo(b.angle));
        // The head UV chart opens at the nape. Keep coincident endpoints
        // for that atlas and a single geometric endpoint on the collar.
        for(int i=rim.Count-1;i>0;i--)
            if((p[rim[i].index]-p[rim[i-1].index]).sqrMagnitude<1e-14f)rim.RemoveAt(i);
        if((p[rim[0].index]-p[rim[^1].index]).sqrMagnitude<1e-14f)rim.RemoveAt(rim.Count-1);
        const float tau=2*PI;
        float start=rim[0].angle;
        rim.Add((start+tau,rim[0].index));
        int last=rim.Count-1;
        for(int i=1;i<=last;i++)
            if(rim[i].angle-rim[i-1].angle>.182f)return false;
        // Match each edge in the irregular chin section to a regular
        // column below. This preserves dense detail at the jaw without
        // carrying hundreds of tiny slivers down the entire neck.
        int columns=count>30000?128:80;
        const int rows=40;
        Vector2 Tex(float u,float v)=>new((1040+988*u)/2048,.009f+.167f*v);
        var top=new int[last+1];
        for(int i=0;i<=last;i++)
        {
            var (angle,id)=rim[i];
            top[i]=Add(p[id],n[id],Tex((angle-start)/tau,1),p[id],1);
            // Pair the duplicates for the posed seam regression check.
            join[id]=new(1,top[i]+1);
            join[top[i]]=new(1,-(id+1));
        }
        var upper=new int[columns+1];
        var bottom=new int[columns+1];
        var path=new (float angle,Vector3 point,Vector3 axis)[columns+1];
        int sector=0;
        for(int j=0;j<=columns;j++)
        {
            float angle=start+j*tau/columns;
            while(sector<last-1 && rim[sector+1].angle<angle)sector++;
            float fraction=InverseLerp(rim[sector].angle,rim[sector+1].angle,angle);
            int a=top[sector],b=top[sector+1];
            path[j]=(angle,Vector3.Lerp(p[a],p[b],fraction),Vector3.Lerp(n[a],n[b],fraction).normalized);
        }
        path[columns]=path[0];
        for(int row=1;row<=rows;row++)
        {
            float v=row/(float)rows;
            for(int j=0;j<=columns;j++)
            {
                var (a,anchor,axis)=path[j];
                float y=Lerp(anchor.y,-.095f,v);
                float drop=anchor.y-y;
                float front=SmoothStep(0,1,InverseLerp(.57f,.96f,Cos(a)));
                float fillet=1-SmoothStep(0,1,drop/Lerp(.0145f,.023f,front));
                var pos=Neck(a,y);
                // Follow the normal of the chin for the first few mm.
                // The rounded return is most visible below the ear.
                var tangent=new Vector3(-Sin(a),0,Cos(a));
                float slope=Clamp(axis.y/Max(.51f,Vector3.Dot(tangent,axis)),-.85f,.26f);
                // Continue into the larynx with a short tangent. Extending
                // the underside of the beard too far cuts a notch in profile.
                float fall=Lerp(drop,.003f*(1-Exp(-drop/.003f)),front);
                var extension=anchor+tangent*(slope*fall)-Vector3.up*drop;
                pos=Vector3.Lerp(pos,extension,fillet);
                var norm=Vector3.Slerp(NeckNormal(a,y),axis,fillet).normalized;
                float weight=SmoothStep(0,1,InverseLerp(Min(anchor.y,.049f),-.049f,y));
                bottom[j]=Add(pos,norm,Tex(j/(float)columns,1-v),pos,fillet,weight);
            }
            int left=0,right=0;
            int cap=row==1?last:columns;
            int[] prior=row==1?top:upper;
            while(left<cap || right<columns)
            {
                float next=left>=cap?2:row==1?(rim[left+1].angle-start)/tau:(left+1f)/columns;
                tri.Add(bottom[right]);tri.Add(prior[left]);
                if(right==columns || next<(right+1f)/columns)tri.Add(prior[++left]);
                else tri.Add(bottom[++right]);
            }
            (upper,bottom)=(bottom,upper);
        }
        mesh.Clear(false);
        if(p.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetUVs(1,uv);
        mesh.SetUVs(2,local);mesh.SetUVs(3,join);mesh.SetTriangles(tri,0,false);
        mesh.boneWeights=weights.ToArray();
        return true;
    }
}

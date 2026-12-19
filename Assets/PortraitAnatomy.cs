using UnityEngine;
using static UnityEngine.Mathf;

// The local pack was lofted from near, oblique camera views. Keep its
// registration coordinates for pigment and eyelids. Recover volume at
// the temples and occiput behind that plane on both levels of detail.
internal static class PortraitAnatomy
{
    static float Ease(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
    static float Fall(float x)=>Exp(-x*x);

    // Work in millimetres, in the coordinate system of the head bone.
    // This map is continuous through the hair and beard. The ears have
    // their own chart, wrapped back into the temples at the helix root.
    static Vector3 Sculpt(Vector3 p,bool ear)
    {
        float side=Abs(p.x),y=p.y,z=p.z;
        float back=Ease(-11,-108,z);
        float brow=Ease(16,65,z);
        float vault=Ease(72,145,y);
        float scalp=Ease(142,226,y);
        float jaw=Ease(108,12,y);
        float temple=Ease(35,80,side);
        float x=p.x*(1+.018f*temple+.028f*vault*(1-brow)-.078f*jaw*temple);
        // The vault is widest above the ears. Fill the parietal curve,
        // round its lower return into the nape and soften the hard ledge
        // under the swept forelock. Leave the central part asymmetric.
        float cheek=Fall((y-106)/25)*temple;
        x+=Sign(p.x)*(.65f*cheek-.9f*Fall((y-53)/24)*temple*(1-brow));
        float crown=Ease(196,255,y);
        float tall=y-2.5f*crown-1.1f*cheek;
        tall+=jaw*(4.7f-3.7f*temple+3.4f*Ease(29,-1,z));
        float depth=z-back*(12*Fall((y-143)/62)+4.1f*scalp-6.6f*jaw);
        depth-=brow*(1.6f*Fall((y-158)/27)+4.1f*Fall((y-224)/20));
        depth+=brow*1.7f*Fall((y-186)/14);
        if(y>163)
        {
            // Ease the squared-off upper sections towards a cranial
            // ellipsoid. Allow more volume for the longer hair in front.
            float a=(x-2)/88,b=(tall-157)/102,c=(depth+19)/(115+19*brow);
            float k=Lerp(1,1/Sqrt(a*a+b*b+c*c),.87f*Ease(163,227,y));
            x=2+(x-2)*k;
            tall=157+(tall-157)*k;
            depth=-19+(depth+19)*k;
            float sweep=Ease(181,244,y)*Ease(-47,52,z);
            tall+=sweep*(2.2f*Cos(.066f*x+.02f*z)+1.8f*Sin(.111f*x-.05f*y));
            tall-=crown*(2.4f+4.2f*Fall((x-6)/25));
            depth-=brow*(7.3f*Fall((y-195)/31)+1.1f)*Ease(163,185,y);
        }
        // Restore the radix between the brow and the bridge. At the
        // alae, shorten the tip without flattening the nasolabial fold.
        if(z>19 && y>31 && y<167)
        {
            float nose=Fall((p.x-1)/14)*Ease(52,75,z);
            float tip=Fall((y-84)/17);
            depth-=nose*(2.3f*tip+3.95f*Fall((y-112)/36)+1.7f*Fall((y-89)/3.6f));
            tall-=nose*tip*2.8f;
            float eye=Fall((side-36)/15)*Fall((y-132)/7);
            depth+=1.37f*eye*Ease(22,51,z);
        }
        // Carry the jaw from the ear to the chin along an oblique return.
        // Taper both cheeks into the beard, keeping the lip volume.
        depth-=3.1f*jaw*brow*Ease(44,7,y);
        if(ear)
        {
            x-=Sign(p.x)*(1.1f+2.5f*Ease(-19,-63,z));
            tall=113+(y-113)*.894f;
            depth-=1.5f+1.5f*Ease(111,149,y);
        }
        return new Vector3(x,tall,depth);
    }

    internal static void Face(Vector3[] points,Vector3[] normals,Vector2[] atlas)
    {
        for(int i=0;i<points.Length;i++)
        {
            if(atlas[i].y<.184f && atlas[i].x>.5f)continue;
            bool ear=atlas[i].y<.184f;
            var p=points[i]*1000;
            var n=normals[i];
            var a=Vector3.Cross(n,Abs(n.y)<.9f?Vector3.up:Vector3.right).normalized*.15f;
            var b=Vector3.Cross(n,a);
            // Transform the tangent plane, including seam duplicates.
            // RecalculateNormals alone would put a split down the nape.
            var u=Sculpt(p+a,ear)-Sculpt(p-a,ear);
            var v=Sculpt(p+b,ear)-Sculpt(p-b,ear);
            var normal=Vector3.Cross(u,v);
            if(normal.sqrMagnitude>1e-8f)normals[i]=normal.normalized;
            points[i]=Sculpt(p,ear)*.001f;
        }
    }

    internal static Mesh Hair(Mesh source,bool near)
    {
        if(!source)return null;
        var copy=Object.Instantiate(source);
        var points=copy.vertices;
        // Hair ribbons store the direction along each strand in NORMAL.
        // Process each side independently as import may reorder them.
        var axes=copy.normals;
        for(int i=0;i<points.Length;i++)
        {
            var p=points[i]*1000;
            var a=axes[i]*.25f;
            axes[i]=(Sculpt(p+a,false)-Sculpt(p-a,false)).normalized;
            points[i]=Sculpt(p,false)*.001f;
        }
        copy.vertices=points;
        copy.normals=axes;
        Forelock.Comb(copy,near);
        copy.RecalculateBounds();
        return copy;
    }
}

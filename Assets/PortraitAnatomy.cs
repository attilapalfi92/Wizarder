using UnityEngine;
using System.Collections.Generic;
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
        x+=Sign(p.x)*(.5f*cheek-.9f*Fall((y-53)/24)*temple*(1-brow));
        // The span in front of the ears narrows above the cheekbone
        // and again beneath it. Keep the central projection registered.
        x-=Sign(p.x)*temple*Ease(-59,-5,z)*
            (1.82f*Fall((y-145)/25)+1.09f*Fall((y-78)/21));
        float crown=Ease(196,255,y);
        float tall=y-1.1f*crown-1.1f*cheek;
        tall+=jaw*(4.7f-3.7f*temple+3.4f*Ease(29,-1,z));
        float depth=z-back*(9.8f*Fall((y-143)/62)+3.7f*scalp-6.6f*jaw);
        depth-=brow*(1.6f*Fall((y-158)/27)+4.1f*Fall((y-224)/20));
        depth+=brow*1.7f*Fall((y-186)/14);
        if(y>163)
        {
            // Ease the squared-off upper sections towards a cranial
            // ellipsoid. Allow more volume for the longer hair in front.
            float a=(x-2)/88,b=(tall-157)/104,c=(depth+19)/(112+21*brow);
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
        if(z>19 && y>14 && y<167)
        {
            float nose=Fall((p.x-1)/15.5f)*Ease(52,79,z);
            float tip=Fall((y-84)/17);
            depth-=nose*(2.44f*tip+3.71f*Fall((y-112)/36)+.69f*Fall((y-89)/8.3f));
            // Round the keel under the tip where the oblique samples
            // turn into the nostril. Keep the wings and eye corners fixed.
            depth+=nose*(.43f*Fall((y-81)/6.6f)-1.28f*Fall((y-90)/5.2f));
            tall-=nose*tip*1.68f;
            // Carry the cheek under the orbit, with a shallow return
            // between the lower lid and the malar pad. Both lid arcs
            // end at the canthi, not on a straight horizontal line.
            float eye=(side-35.72f)/17.8f;
            float corner=Ease(1.12f,.61f,Abs(eye))*Ease(43,61,z);
            float dy=y-132.34f-1.1f*eye;
            float span=Max(0,1-eye*eye);
            float lid=Fall((dy-4.73f*span)/1.86f);
            float iris=Fall(eye*1.53f)*Fall(dy/5.39f);
            float orbit=1.72f*iris+corner*(.72f*lid+.41f*Fall((dy+3.81f*span)/2.04f));
            orbit-=.43f*corner*Fall((dy-7.78f*span)/2.24f);
            float pad=1.67f*Fall((side-46)/15.6f)*Fall((y-108)/15.8f)
                -.84f*Fall((side-32)/13.1f)*Fall((y-121)/4.43f);
            depth+=(orbit+pad)*Ease(33,53,z);
            // The moustache and chin cast soft shadows themselves. Ease
            // the pronounced groove under the lower lip in profile.
            depth+=Ease(14,27,y)*Ease(50,73,z)*Fall(side/20)*(2.03f*Fall((y-35)/6.55f)
                -.67f*Fall((y-46)/4.1f)-.81f*Fall((y-61)/6.7f));
        }
        // Carry the jaw from the ear to the chin along an oblique return.
        // Taper both cheeks into the beard, keeping the lip volume.
        depth-=3.31f*jaw*brow*Ease(44,7,y);
        // The original bottom loops run almost level from the throat
        // to the chin tip. Roll them up into the mandibular angle.
        float underside=Ease(33,-14,y)*Ease(-36,18,z)*Ease(77,24,z);
        tall+=underside*(5.33f+2.37f*temple);
        tall+=Ease(9,-13,y)*Ease(25,65,z)*(2.35f+1.77f*Ease(17,51,side));
        depth-=underside*1.22f;
        // Round the transition from short hair into the nape behind
        // the ears. Apply the same warp to the coloured and strand meshes.
        tall+=Ease(-42,-93,z)*Fall((y-82)/26)*(3.7f*temple-2.3f*Fall(x/29));
        if(ear)
        {
            x-=Sign(p.x)*(.96f+2.81f*Ease(-19,-63,z));
            tall=113+(y-113)*.894f;
            depth-=1.5f+1.5f*Ease(111,149,y);
        }
        return new Vector3(x,tall,depth);
    }

    // The scan stores the beard in circular sections. Longitudinal
    // ridges in their normals converge on a single point under the chin.
    // Smooth around each ring, including its duplicated seam, before
    // the jaw is fitted. Never sample the nearby lips or throat island.
    static void SmoothChin(Vector3[] points,Vector3[] normals,Vector2[] atlas)
    {
        var rings=new Dictionary<float,List<int>>();
        for(int i=0;i<points.Length;i++)
        {
            if(atlas[i].y<.184f || atlas[i].y>.43f)continue;
            if(!rings.TryGetValue(atlas[i].y,out var ring))
                rings.Add(atlas[i].y,ring=new List<int>());
            ring.Add(i);
        }
        foreach(var ring in rings.Values)
        {
            int n=ring.Count-1;
            if(n<20)continue;
            ring.Sort((a,b)=>atlas[a].x.CompareTo(atlas[b].x));
            if((points[ring[0]]-points[ring[n]]).sqrMagnitude>1e-9f)continue;
            var section=new Vector3[n];
            float sigma=n*.0165f;
            int radius=CeilToInt(sigma*3);
            var kernel=new float[radius+1];
            for(int i=0;i<=radius;i++)kernel[i]=Exp(-.5f*i*i/(sigma*sigma));
            bool pole=(points[ring[0]]-points[ring[n/2]]).sqrMagnitude<1e-10f;
            var average=Vector3.zero;
            for(int i=0;i<n;i++)
            {
                section[i]=normals[ring[i]];
                average+=section[i];
            }
            for(int i=0;i<=n;i++)
            {
                int index=ring[i];
                var p=points[index];
                float amount=Ease(.049f,.004f,p.y-.013f*Ease(.026f,.057f,Abs(p.x)));
                if(amount==0)continue;
                var mean=pole?average:Vector3.zero;
                if(!pole)
                    for(int j=-radius;j<=radius;j++)
                        mean+=kernel[Abs(j)]*section[(i+n+j)%n];
                normals[index]=Vector3.Lerp(normals[index],mean.normalized,amount).normalized;
            }
        }
    }

    internal static void Face(Vector3[] points,Vector3[] normals,Vector2[] atlas)
    {
        SmoothChin(points,normals,atlas);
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

    internal static Mesh Hair(Mesh source,Mesh scalp,bool near)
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
        Forelock.Comb(copy,scalp,near);
        copy.RecalculateBounds();
        return copy;
    }
}

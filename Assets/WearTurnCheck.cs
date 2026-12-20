using UnityEngine;
using static UnityEngine.Mathf;

// Compare the actual crack arms as a panel turns. The centre alone can
// remain attached while a world-space pattern spins over the surface.
public sealed partial class Courtyard
{
    void CheckRollingScar(GameObject source,System.Action<bool,string> check)
    {
        var cam=GetComponent<Camera>();
        var position=transform.position;
        var rotation=transform.rotation;
        float size=cam.orthographicSize;
        bool parallel=cam.orthographic;
        var ao=FindOcclusion();
        var sample=new GameObject("Moving stone sample");
        var face=sample.AddComponent<MeshRenderer>();
        sample.AddComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
        face.sharedMaterial=source.GetComponent<MeshRenderer>().sharedMaterial;
        var t=sample.transform;
        t.position=source.transform.position+Vector3.up*9;
        var spot=new Vector3(.31f,-.17f,-.405f);
        try
        {
            ao?.SetActive(false);
            cam.orthographic=true;
            cam.orthographicSize=.46f;
            // Subtract the clean face from each shot. This excludes
            // changing light on the turning panel and its mortar relief.
            float[] Image(Quaternion orientation,Vector3 scale)
            {
                t.rotation=orientation;
                t.localScale=scale;
                var aim=t.TransformPoint(spot);
                transform.SetPositionAndRotation(aim-t.forward*1.68f,orientation);
                var clean=ReadFrame();
                props.Score(sample,aim,new(Grimoire.Spring,SpellDamage.Spring),false);
                var chip=ReadFrame();
                if(!Painted(sample,out var mark,out _))return new float[clean.Length];
                props.RetireWear(sample);
                int h=RoundToInt(Sqrt(clean.Length*.625f)),w=clean.Length/h;
                float r=mark.w*h/(2*cam.orthographicSize);
                var pattern=new float[clean.Length];
                static float Brightness(Color32 p)=>p.r+2*p.g+p.b;
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    float u=x+.5f-w*.5f,v=y+.5f-h*.5f;
                    float d=u*u+v*v;
                    if(d<.16f*r*r || d>.66f*r*r)continue;
                    int index=y*w+(scale.x<0?w-1-x:x);
                    float light=Brightness(clean[index]);
                    pattern[y*w+x]=Max(0,(light-Brightness(chip[index]))/(light+16)-.047f);
                }
                return pattern;
            }
            var still=Image(Quaternion.identity,Vector3.one);
            void Compare(string name,Quaternion turn,Vector3 scale)
            {
                var moved=Image(turn,scale);
                double a=0,b=0,c=0;
                for(int i=0;i<still.Length;i++)
                {
                    a+=still[i]*still[i];
                    b+=moved[i]*moved[i];
                    c+=moved[i]*still[i];
                }
                double match=c/System.Math.Sqrt(System.Math.Max(.001,a*b));
                check(a>.65 && b>.65 && match>.82,
                    $"crack arms follow {name} with a match of {match:P1}, contrast {a:F1}/{b:F1}");
            }
            Compare("tilted miniature",Quaternion.Euler(21,-12,69),new(.32f,.41f,.37f));
            Compare("reflected panel",Quaternion.Euler(-13,15,38),new(-.54f,.38f,.83f));
        }
        finally
        {
            props.RetireWear(sample);
            sample.SetActive(false);
            Destroy(sample);
            cam.orthographic=parallel;
            cam.orthographicSize=size;
            transform.SetPositionAndRotation(position,rotation);
            ao?.SetActive(true);
        }
    }
}

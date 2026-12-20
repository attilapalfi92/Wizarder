using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Test the existing generated field. No special colliders or plants are
// added to make the spell checks easier.
internal sealed partial class Breakables
{
    internal sealed class Specimen
    {
        internal string name;
        internal Vector3 at;
        internal float height;
        internal System.Func<bool> gone;
        internal System.Func<long> indices;
    }
    internal int StalkContacts=>plantsCut;
    internal int StonesRemoved=>stonesLost;
    internal int GrassContacts=>grassCuts;
    internal float Scar(Vector3 p)=>scars?.Density(p)??0;

    internal Specimen[] CoverSamples()
    {
        string[] names={"Flowers","Gravel","Marigold","Forest","Shore","Rye"};
        var chosen=new Tuft[names.Length];
        var rank=new float[names.Length];
        foreach(var patch in growth.Values)
        foreach(var plant in patch)
        {
            var p=plant.at;
            bool core=Marches.InCourtlands(p.x,p.z);
            int kind=plant.owner is Scree?1:plant.owner is GameObject?2:
                core?plant.slot is 3 or 4 or 5 or 6 or 7 or 15?0:-1:
                p.x< -336?3:p.x>336?5:
                plant.slot is 8 or 9 or 10 && Glassmere.WaterDepth(p.x,p.z)>.05f?4:-1;
            if(kind<0)continue;
            float score=plant.half+.44f*plant.width+.002f*Min(patch.Count,96);
            if(score<=rank[kind])continue;
            if(Abs(Marches.Height(p.x,p.z+1)-Marches.Height(p.x,p.z))>.22f ||
                Physics.Raycast(p+Vector3.up*2.5f,Vector3.down,2.28f,Solids,Ignore))continue;
            if(kind==0 && Physics.SphereCast(p+Vector3.up*plant.half*1.39f+Vector3.right*1.7f,
                .19f,Vector3.left,out _,3.4f,Solids,Ignore))continue;
            chosen[kind]=plant;
            rank[kind]=score;
        }
        var result=new Specimen[names.Length];
        for(int i=0;i<result.Length;i++)
        {
            if(rank[i]<=0){Debug.LogError("Missing "+names[i]);continue;}
            var tuft=chosen[i];
            result[i]=new Specimen{
                name=names[i],at=tuft.at,height=tuft.half*2,
                gone=()=>tuft.owner switch {
                    Scree b=>b.removed[tuft.slot],
                    GameObject obj=>!obj.activeSelf,
                    _=>Scar(tuft.at)>.48f},
                indices=()=>tuft.owner is Scree bed?bed.mesh.GetIndexCount(0):0
            };
        }
        return result;
    }
}

public sealed partial class Courtyard
{
    // Read only the four texels the shader samples at the selected root.
    // Catch wrong UV orientation or stale uploads independently of CPU wear.
    static float DrawnScar(Vector3 p)
    {
        var image=Shader.GetGlobalTexture("_Scars");
        if(!image)return 0;
        float x=(p.x-Marches.West)*image.width/Marches.Span-.5f;
        float z=(p.z-Marches.South)*image.height/Marches.Span-.5f;
        int i=FloorToInt(x),j=FloorToInt(z);
        var read=AsyncGPUReadback.Request(image,0,i,2,j,2,0,1);
        read.WaitForCompletion();
        if(read.hasError)return -1;
        var bytes=read.GetData<byte>();
        return Lerp(Lerp(bytes[0],bytes[1],x-i),Lerp(bytes[2],bytes[3],x-i),z-j)/255;
    }

    internal IEnumerator CoverCheck()
    {
        yield return null;
        ResetCourt();
        bool ok=true;
        void Verify(bool pass,string name)
        {
            ok&=pass;
            Debug.Log($"Cover {pass} {name} grazes={props.StalkContacts} gravel={props.StonesRemoved} grass={props.GrassContacts}");
        }
        var roots=props.CoverSamples();
        props.reactions.Enabled=false;
        // An intact plank, rather than the lake bed underneath, takes
        // this shot. Its position is taken from the real pier collider.
        var pier=(Glassmere.Pier+Glassmere.PierEnd)*.5f;
        var lake=new Vector3(pier.x,Glassmere.Level,pier.y);
        Travel(pier.x,pier.y+4,180);
        bool found=false;
        for(int k=-2;k<=2 && !found;k++)
        {
            var at=lake+Vector3.right*(k*.36f);
            if(!Physics.Raycast(at+Vector3.up*3,Vector3.down,out var deck,4,1<<11,
                QueryTriggerInteraction.Ignore))continue;
            found=deck.point.y-Marches.Height(deck.point.x,deck.point.z)>.12f;
            if(!found)continue;
            var above=deck.point+Vector3.up*.11f;
            props.CutGrowth(above,above+Vector3.right*.14f,.32f,new(Grimoire.Spring,SpellDamage.Spring));
            bool leaked=props.GroundImpact(above,1.3f,new(Grimoire.Lance,SpellDamage.Lance));
            Verify(!leaked && props.Scar(above)==0,"pier deck shields water and plants underneath");
        }
        Verify(found,"located an actual raised pier plank");

        foreach(var item in roots)
        {
            if(item==null){ok=false;continue;}
            var p=item.at;
            Travel(p.x+3,p.z+4,180);
            for(int i=0;i<props.hunt.Count;i++)props.hunt.At(i).root.gameObject.SetActive(false);
            Physics.SyncTransforms();
            yield return null;
            float h=Clamp(item.height,.16f,1.4f);
            string label=$"{item.name} at {p:F2} height={item.height:F2}";
            Verify(!item.gone(),label+" initially present");
            if(item.name=="Shore")
            {
                var deep=Marches.Height(p.x,p.z)-.38f;
                var below=new Vector3(p.x,deep,p.z);
                props.CutGrowth(below,below+Vector3.right*.21f,.33f,new(Grimoire.Spring,SpellDamage.Spring));
                Verify(!item.gone() && props.Scar(p)==0,"a shot below the lake bed misses reeds above it");
            }
            void Frame(string suffix)
            {
                transform.position=p+new Vector3(-.51f,.77f+h*.49f,1.61f+h*.72f);
                transform.LookAt(p+Vector3.up*(h*.37f));
                Capture("Cover"+item.name+suffix,tick:false);
            }
            Frame("Before");
            bool graze=item.name=="Flowers";
            var ray=graze?new Ray(p+Vector3.up*(item.height*.695f)+Vector3.right*1.7f,Vector3.left):
                new Ray(p+Vector3.up*2.5f,Vector3.down);
            long indices=item.indices();
            if(item.name=="Gravel")
            {
                props.CutGrowth(ray.origin,p,.127f,new(Grimoire.Rime,17));
                Verify(!item.gone() && indices>0 && item.indices()==indices,"light touch leaves pebbles intact");
            }
            int before=props.StalkContacts;
            battle.Cast(Grimoire.Spring,ray,ray.origin,1);
            yield return new WaitForSeconds(.59f);
            Verify(item.gone(),label+" removed by Springbolt");
            Verify(props.Scar(p+Vector3.forward*3.5f)==0,label+" nearby patch unaffected");
            if(graze)Verify(props.StalkContacts>before && props.Scar(p)>.48f,
                "a horizontal shot crosses petals above the ground");
            if(item.name is not ("Gravel" or "Marigold"))
            {
                float gpu=DrawnScar(p);
                Verify(gpu>.48f && Abs(gpu-props.Scar(p))<.01f,$"{item.name} GPU coverage {gpu:F3} matches the roots");
            }
            if(item.name=="Gravel")Verify(item.indices()<indices && props.StonesRemoved>0,
                "whole stones removed from the common colour, depth and shadow geometry");
            Frame("After");
        }
        // A clear strip on the old grassland, with no impact surface
        // close enough to count as a direct hit.
        bool combed=false;
        for(int k=0;k<81 && !combed;k++)
        {
            var p=OnPath(new(-17+k%9,-73+k/9));
            if(Marches.RoadDistance(p.x,p.z)<3 || props.Scar(p)>.1f)continue;
            var ray=new Ray(p+Vector3.up*.375f+Vector3.right*1.82f,Vector3.left);
            if(Physics.SphereCast(ray,.19f,out _,3.64f))continue;
            Travel(p.x,p.z+4,180);
            int grass=props.GrassContacts;
            battle.Cast(Grimoire.Spring,ray,ray.origin,1);
            yield return new WaitForSeconds(.24f);
            combed=props.GrassContacts>grass && DrawnScar(p)>.48f &&
                Abs(p.y-Marches.Height(p.x,p.z))<.001f;
        }
        Verify(combed,"low shots trim ground grass without excavating");
        ResetCourt();
        yield return null;
        bool clear=props.StonesRemoved==0 && props.StalkContacts==0 && props.GrassContacts==0 &&
            props.DamagedPatches==0 && Shader.GetGlobalVector("_ScarDomain").w==0;
        foreach(var item in roots)clear&=item!=null && !item.gone();
        Verify(clear,"reset restores all registered patches and clears the mask");
        Debug.Log($"Cover check passed={ok}");
        Application.Quit(ok?0:1);
    }
}

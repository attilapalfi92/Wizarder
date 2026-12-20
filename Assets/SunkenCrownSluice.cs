using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Section=Structures.Section;

// The two lines carry the same load. One may fail without releasing
// the sluice. Shooting the regulator itself removes tension on both.
internal sealed class SunkenCrownSluice : MonoBehaviour
{
    readonly List<(Section fixture,int order,Renderer red,Renderer blue)> signals=new();
    readonly Section[,] line=new Section[2,3];
    Section wheel,door;
    Breakables world;
    Vector3 shut;
    float drop;
    int lit;
    float elapsed;

    internal void Connect(Breakables props,Section dial,Section panel)
    {
        world=props;
        wheel=dial;
        door=panel;
        shut=door.obj.transform.position;
        drop=10.96f*door.obj.transform.lossyScale.y;
        world.BeforeReset+=Rewind;
    }
    void OnDestroy()
    {
        if(world!=null)world.BeforeReset-=Rewind;
    }
    void Rewind()
    {
        // The catalogue is built between ClearDebris and Restore. Park
        // a previously lowered door before its model is measured there.
        elapsed=lit=0;
        door.obj.transform.position=shut;
        foreach(var (_,_,red,blue) in signals)
        {
            red.enabled=true;
            blue.enabled=false;
        }
    }
    internal void Link(int side,int segment,Section cable)
        =>line[side<0?0:1,segment]=cable;
    internal void Signal(Section fixture,int order,Renderer red,Renderer blue)
    {
        red.enabled=true;
        blue.enabled=false;
        signals.Add((fixture,order,red,blue));
    }
    // The field and miniature use independent sections, lights and
    // clocks. Only this construction step consults the original gear.
    internal static void Study(Dictionary<Section,Section> copies)
    {
        if(copies==null)return;
        SunkenCrownSluice source=null;
        foreach(var item in copies.Keys)
            if(item.obj.name=="Tidal hand")
            {
                source=item.obj.GetComponentInParent<SunkenCrownSluice>(true);
                break;
            }
        if(!source || !copies.TryGetValue(source.door,out var panel))return;
        foreach(var part in source.line)if(!copies.ContainsKey(part))return;
        foreach(var (fixture,_,_,_) in source.signals)
            if(!copies.TryGetValue(fixture,out var part) || part.obj.transform.childCount!=2)return;
        var model=panel.obj.transform.parent.gameObject.AddComponent<SunkenCrownSluice>();
        model.Connect(source.world,copies[source.wheel],panel);
        for(int i=0;i<2;i++)
        for(int j=0;j<3;j++)model.line[i,j]=copies[source.line[i,j]];
        foreach(var (fixture,order,_,_) in source.signals)
        {
            var part=copies[fixture];
            var t=part.obj.transform;
            model.Signal(part,order,t.GetChild(0).GetComponent<Renderer>(),t.GetChild(1).GetComponent<Renderer>());
        }
    }
    bool Severed(int side)=>line[side,0].Broken || line[side,1].Broken || line[side,2].Broken;

    void Update()
    {
        if(door==null)return;
        bool released=wheel.Broken || door.Broken || Severed(0) && Severed(1);
        if(released)
        {
            if(elapsed>=1.68f)return;
            if(elapsed==0 && Time.deltaTime>0 && !door.Broken)
                world.reactions?.audio?.Play(WorldAudio.Cue.ChoirBell,wheel.obj.transform.position,.81f,.71f);
            float before=elapsed;
            elapsed=Min(elapsed+Time.deltaTime,1.68f);
            if(before<1.32f && elapsed>=1.32f && !door.Broken)
                world.reactions?.audio?.Play(WorldAudio.Cue.StoneBlow,shut,.92f,.57f);
        }
        else
        {
            if(elapsed==0)return;
            elapsed=0;
        }
        int next=Min(4,FloorToInt(elapsed*7.5f));
        if(next!=lit)
        {
            lit=next;
            foreach(var (_,order,red,blue) in signals)
            {
                red.enabled=order>lit;
                blue.enabled=order<=lit;
            }
        }

        // Lower the solid panel into the old shaft, beyond the deepest
        // possible crater. Nothing projects through the upper walkway.
        float t=InverseLerp(.54f,1.68f,elapsed);
        if(!door.Broken)door.obj.transform.position=shut-Vector3.up*(drop*t*t);
    }
}

internal static partial class SunkenCrown
{
    sealed partial class Palace
    {
        Section sluice;
        static readonly Color RedGlass=new(5.77f,.329f,.056f);

        void Escapement(Section wheel,Section pivot)
        {
            var gear=parent.gameObject.AddComponent<SunkenCrownSluice>();
            gear.Connect(props,wheel,sluice);
            void Beacon(Section part,int order,Vector3[] points,float spread)
            {
                Renderer Lights(Color c)
                {
                    var lamp=new LanternGlass();
                    foreach(var p in points)lamp.Add(p,spread,c,LanternGlass.Kind.Halo);
                    var t=part.obj.transform;
                    lamp.Attach(light,t);
                    return t.GetChild(t.childCount-1).GetComponent<MeshRenderer>();
                }
                gear.Signal(part,order,Lights(RedGlass*.791f),Lights(Aqua*.509f));
            }

            foreach(int s in Sides)
            {
                Vector3 Link(float t)=>P(s*Lerp(4.613f,4.072f,t),Lerp(8.736f,5.729f,t)-6.22f*t*(1-t),Lerp(86,119.873f,t));
                var pillar=new Masonry();
                Pillar(pillar,Vector3.zero,4.246f,1.341f,true);
                Drum(pillar,U*4.821f,1.321f,1.373f,Blue,.812f);
                Drum(pillar,U*5.577f,1.469f,.285f,Bronze,.749f);
                Drum(pillar,U*5.992f,.85f,.661f,Jade,.247f);
                var eye=U*4.832f+F*.681f;
                Band(pillar,eye,.412f,.132f,.246f,Gold);
                Slab(pillar,Lime,F*.243f,eye+U*.365f,eye+R*.178f,eye-U*.365f,eye-R*.178f);
                var end=Place(pillar,"Sluice beacon",P(s*4.072f,0,119.873f),4);
                Beacon(end,4,new[]{eye+F*.26f},3.331f);

                for(int index=0;index<3;index++)
                {
                    var cable=new Masonry();
                    var mid=Link((index+.5f)/3);
                    var lamps=new Vector3[7];
                    for(int j=0;j<7;j++)
                    {
                        float f=index*7+j;
                        var a=Link(f/21)-mid;
                        var b=Link((f+1)/21)-mid;
                        var joint=(a+b)*.5f;
                        cable.Rib(a,b,.127f,.127f,Bronze,6);
                        cable.Block(joint,new(.374f,.411f,.312f),Gold,.847f,8);
                        cable.Block(joint-U*.308f,new(.172f,.295f,.174f),Lime,.257f,6);
                        lamps[j]=joint-U*.352f;
                    }
                    var stay=Place(cable,"Tide line",mid,2,under:index==2?end:pivot,material:SpellLoad.Material.Iron);
                    stay.kgPerMetre=4.5f;
                    gear.Link(s,index,stay);
                    Beacon(stay,index+1,lamps,1.139f);
                }
            }
        }
    }
}

using System.Collections;
using System.Diagnostics;
using UnityEngine;
using Debug=UnityEngine.Debug;
using static UnityEngine.Mathf;

internal sealed partial class Marches
{
    internal static float LastBankReach=>soilCut.reach;
}

// Compare the actual walking capsule on a pristine surface and the same
// surface after successive impacts. No combat actors, pavement or rubble
// should determine whether a bare crater has a way out.
public sealed partial class Courtyard
{
    IEnumerator CheckCraterEscapes(System.Action<bool,string> verify)
    {
        const int bearings=16;
        const float radius=3.71f; // Ground reach from a Meteor's 7.4 metre blast.
        var nearby=new Collider[128];
        var ground=new RaycastHit[16];
        float maxPower=Studies.PowerValue(Studies.PowerCosts.Length)*.01f;
        int probes=0,traps=0;
        double peak=0,total=0;
        var clock=new Stopwatch();
        void Prepare(Vector2 centre)
        {
            Travel(centre.x,centre.y,180);
            for(int i=0;i<props.hunt.Count;i++)props.hunt.At(i).root.gameObject.SetActive(false);
            Physics.SyncTransforms();
        }
        static bool Soil(Collider col)=>col.name is "Downland" or "Mountain ways";
        bool Open(Vector2 p,float spread)
        {
            var at=OnPath(p);
            if(Marches.WaterDepth(p.x,p.y)>.01f)return false;
            int count=Physics.OverlapBoxNonAlloc(at+Vector3.up*.72f,new(spread,2.2f,spread),
                nearby,Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)if(!Soil(nearby[i]))return false;
            return count>0 && count<nearby.Length;
        }
        Vector2 Patch(Vector2 seed,bool seam,out bool found)
        {
            Prepare(seed);
            float best=float.PositiveInfinity;
            var chosen=seed;
            for(int z=-72;z<=72;z+=4)
            for(int x=seam?0:-72;x<=(seam?0:72);x+=4)
            {
                var p=seed+new Vector2(x,z);
                float lo=Marches.Height(p.x,p.y),hi=lo;
                for(int j=-10;j<=10 && hi-lo<best;j+=2)
                for(int k=-10;k<=10;k+=2)
                {
                    float h=Marches.Height(p.x+k,p.y+j);
                    lo=Min(lo,h);hi=Max(hi,h);
                }
                if(hi-lo>=best || !Open(p,10))continue;
                best=hi-lo;chosen=p;
            }
            found=!float.IsInfinity(best);
            return chosen;
        }
        Vector3 Place(Vector3 p)
        {
            walker.enabled=false;
            walker.transform.position=p+Vector3.up*.28f;
            walker.enabled=true;
            Physics.SyncTransforms();
            walker.Move(Vector3.down*.64f);
            return walker.transform.position;
        }
        static Vector3 Planar(Vector3 v)=>new(v.x,0,v.z);
        int Climb(Vector3 start,float distance,out float best,out float error)
        {
            int exited=0;
            best=error=0;
            for(int i=0;i<bearings;i++)
            {
                float angle=2*PI*i/bearings;
                var dir=new Vector3(Cos(angle),0,Sin(angle));
                int stall=0;
                var here=Place(start);
                for(int k=0;k<110;k++)
                {
                    // Same capsule and stride as the full travel checks.
                    walker.Move(dir*.16f-Vector3.up*.164f);
                    var next=walker.transform.position;
                    var r=Planar(next-start).magnitude;
                    best=Max(r,best);
                    error=Max(error,Abs(next.y-Marches.Height(next.x,next.z)));
                    if(r>=distance)
                    {
                        if(Abs(next.y-Marches.Height(next.x,next.z))<.34f)exited++;
                        break;
                    }
                    stall=Vector3.Dot(next-here,dir)<.008f?stall+1:0;
                    if(stall>8)break;
                    here=next;
                }
            }
            return exited;
        }
        // Probe exact vertices, triangle interiors and points immediately
        // to either side of the join between the metre and two-metre grid.
        float Gap(Vector2 p,float distance,out float steepest)
        {
            float worst=0;
            steepest=0;
            for(int i=0;i<8;i++)
            for(float d=0;d<=distance;d+=.293f)
            {
                var v=OnPath(p+new Vector2(Cos(i*PI/4),Sin(i*PI/4))*d);
                int n=Physics.RaycastNonAlloc(v+Vector3.up*1.25f,Vector3.down,ground,2.5f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                float difference=float.PositiveInfinity;
                for(int j=0;j<n;j++)
                {
                    if(!Soil(ground[j].collider))continue;
                    difference=Min(difference,Abs(ground[j].point.y-v.y));
                    steepest=Max(steepest,Vector3.Angle(Vector3.up,ground[j].normal));
                }
                worst=Max(worst,difference);
            }
            return worst;
        }
        Debug.Log($"Craters capsule height={walker.height} radius={walker.radius} step={walker.stepOffset} "+
            $"skin={walker.skinWidth} slope limit={walker.slopeLimit}°");
        foreach(var (grid,seed) in new[]{(1,new Vector2(0,-164)),(2,new Vector2(480,-200)),(0,new Vector2(-336,-148))})
        {
            var origin=Patch(seed,grid==0,out bool found);
            verify(found,$"no unobstructed test site on grid {grid}");
            if(!found)continue;
            var cases=grid==0?new[]{(maxPower,0f)}:
                new[]{(1f,0f),((1+maxPower)*.5f,0f),(maxPower,0f),(maxPower,grid*.5f)};
            foreach(var (power,offset) in cases)
            {
                var p=origin+Vector2.one*offset;
                Prepare(p);
                var before=OnPath(p);
                var packet=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,power);
                float reach=Marches.ExcavationRadius(radius,packet.Against(SpellLoad.Material.Stone))+.94f;
                float lastDepth=0;
                for(int hits=0;hits<=4;hits++)
                {
                    var site=OnPath(p);
                    var initial=Place(site);
                    bool start=walker.isGrounded && Abs(initial.y-site.y)<.35f;
                    if(hits>0)
                    {
                        clock.Restart();
                        bool hit=props.GroundImpact(site,radius,packet);
                        clock.Stop();
                        double elapsed=clock.Elapsed.TotalMilliseconds;
                        peak=System.Math.Max(peak,elapsed);
                        total+=elapsed;
                        verify(hit,"repeated Meteor refused terrain contact");
                        // The target must be beyond the newly slumped bank,
                        // including the terrain tiles' interpolation fringe.
                        reach=Max(reach,Marches.LastBankReach+(grid==1?1.42f:2.85f));
                        Marches.ApplyCraters();
                        // Stay in place as the old floor disappears. Descend
                        // through the open air in short physical steps.
                        for(int k=0;k<67;k++)
                            if((walker.Move(Vector3.down*.104f)&CollisionFlags.Below)!=0)break;
                    }
                    var landed=walker.transform.position;
                    bool held=walker.isGrounded;
                    float delta=landed.y-Marches.Height(landed.x,landed.z);
                    float drift=Planar(landed-before).magnitude;
                    float depth=before.y-OnPath(p).y;
                    float gap=Gap(p,reach,out float steep);
                    if(grid==1 && power==1 && hits is 1 or 4)
                    {
                        transform.position=before+new Vector3(-3.21f,10.32f,12.85f);
                        transform.LookAt(before-Vector3.up*1.49f);
                        mage.Pose(landed,-17,0,10,true,0,0,transform);
                        Capture(hits==1?"CraterFirst":"CraterBank",tick:false);
                        if(hits==4)
                        {
                            transform.position=landed+new Vector3(-.89f,1.71f,-2.3f);
                            transform.LookAt(before+new Vector3(.91f,-1.51f,6.3f));
                            mage.Pose(landed,0,0,10,true,0,0,transform);
                            Capture("CraterShoulder",tick:false);
                        }
                    }
                    int paths=Climb(landed,reach,out float best,out float bodyGap);
                    probes++;
                    if(paths==0)traps++;
                    Debug.Log($"Crater grid={grid} offset={offset} point={p:F2} power={power:F2} hits={hits} "+
                        $"depth={depth:F2} start={start} landed={held} foot={delta:F3} drift={drift:F3} "+
                        $"mesh={gap:F5} slope={steep:F1}° exits={paths}/{bearings} farthest={best:F2}/{reach:F2} "+
                        $"peak foot gap={bodyGap:F3}");
                    verify(gap<.012f && depth>=lastDepth-.003f && depth<=4.82f,$"grid {grid} height discontinuity at {p}");
                    lastDepth=depth;
                    verify(start && held && Abs(delta)<.35f && drift<.36f,
                        $"grid {grid} starting pose or landing after {hits} hits at {p}");
                    if(hits==0)verify(paths>=bearings/2,$"grid {grid} initial routes at {p}");
                    else verify(paths>0,$"grid {grid} escape blocked at {p} after {hits} hits at {power:F2}");
                }
                verify(lastDepth>4.48f,$"grid {grid} lost deep excavation at {p}, depth {lastDepth:F2} m");
                if(grid==0)verify(Marches.SharedVerge(),"slumped bank on shared edge");
                ResetCourt();
                verify(Abs(before.y-OnPath(p).y)<.002f && Gap(p,reach,out _)<.012f,"crater reset on "+grid);
                yield return null;
            }
            if(grid==1)
            {
                Prepare(origin);
                CheckLooseBank(origin,radius,verify);
            }
        }
        Debug.Log($"Craters {traps}/{probes} profiles with no radial walking exit, earth impact excluding tile cook "+
            $"mean {total/Max(1,probes*4/5):F2} ms peak {peak:F2} ms");
    }

    // Both posts are outside the direct blast. One sits on a collapsing
    // shoulder, the other inside the broad-phase search on untouched land.
    void CheckLooseBank(Vector2 p,float radius,System.Action<bool,string> verify)
    {
        var world=props.buildings;
        var material=world.Find("West clock pier").obj.GetComponent<MeshRenderer>().sharedMaterial;
        Structures.Section Post(int metres)
        {
            var mesh=new Masonry();
            mesh.Block(Vector3.up*.76f,new(.31f,1.58f,.31f),Color.gray);
            var obj=mesh.Build("Bank probe "+metres,material);
            obj.transform.position=OnPath(p+Vector2.right*metres);
            return world.Register(obj,7);
        }
        var near=Post(7);
        var far=Post(11);
        var a=near.obj.transform.position;
        var b=far.obj.transform.position;
        Physics.SyncTransforms();
        float gap=0;
        for(int i=1;i<=4;i++)
        {
            props.GroundImpact(OnPath(p),radius,new(Grimoire.Meteor,SpellDamage.Meteor));
            Marches.ApplyCraters();
            gap=a.y-Marches.Height(a.x,a.z);
            if(i<=2)verify(!near.Broken && gap<.02f,"the first bank still carries the post");
            verify(!far.Broken && Abs(b.y-Marches.Height(b.x,b.z))<.001f,"untouched post inside bank survey");
        }
        verify(gap>.45f && near.Broken && props.Scar(a)>.53f,"only the newly exposed foundation falls");
        Debug.Log($"Crater outer footing depth={gap:F2} m lost={near.Broken} neighbour lost={far.Broken}");
        ResetCourt();
        verify(!near.Broken && !far.Broken && Abs(a.y-Marches.Height(a.x,a.z))<.002f &&
            props.Scar(a)<.02f,"outer footings and ground restored");
        near.obj.SetActive(false);
        far.obj.SetActive(false);
    }
}

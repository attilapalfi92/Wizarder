using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static BlueFault;

// This is a through route. Check both junctions, both elevations, shelter,
// an escape with the roof coming down and a return after restoration.
public sealed partial class Courtyard
{
    IEnumerator FaultCheck()
    {
        yield return null;
        bool ok=true;
        void Check(bool good,string note)
        {
            ok&=good;
            Debug.Log($"Fault {good} {note}");
        }
        var hunt=props.hunt;
        hunt.SetCampaign(true,35);
        int guards=0,ledge=0;
        for(int i=0;i<hunt.Count;i++)
        {
            var m=hunt.At(i);
            var p=m.home;
            if(p.x>-281 && p.x< -171 && p.z>Z-13 && p.z<Z+19)
            {
                Debug.Log($"Fault resident {i} {m.Title} lv {m.Level} at {p:F2}");
                if(p.y>BlueFault.Floor+4)ledge++;
                if(m.Level>=34 && m.Level<=36 && Abs(m.footing-p.y)<.268f)guards++;
            }
            m.root.gameObject.SetActive(false);
        }
        Check(guards>=4 && ledge!=0 && guards-ledge>=3,$"{guards} sentries incl. {ledge} on the high road");
        Physics.SyncTransforms();
        var vault=System.Array.ConvertAll(Low,OnPath);
        var shelf=System.Array.ConvertAll(High,OnPath);
        foreach(var fork in new[]{FarSouth.Roads[16][9],FarSouth.Roads[22][5]})
        {
            Marches.GroundView(fork);
            float y=Marches.Height(fork.x,fork.z);
            bool solid=Physics.Raycast(new(fork.x,y+1,fork.z),Vector3.down,out var hit,2) &&
                Abs(y-hit.point.y)<.04f && Abs(y-fork.y)<.32f;
            Check(solid && Min((fork-vault[0]).magnitude,(fork-vault[^1]).magnitude)<.4f,
                $"fork {fork} at {y:F2}");
        }
        float drift=0;
        foreach(var line in new[]{Low,High})
        for(int i=1;i<line.Length;i++)
        {
            int steps=CeilToInt((line[i]-line[i-1]).magnitude/.5f);
            for(int j=0;j<=steps;j++)
            {
                var p=Vector2.Lerp(line[i-1],line[i],(float)j/steps);
                drift=Max(drift,Marches.RoadDistance(p.x,p.y));
            }
        }
        Check(drift<1.42f,$"maximum offset from either snow track {drift:F2} m");
        void Look(string name,Vector3 position,Vector3 target)
        {
            Marches.GroundView(position);
            transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));
            Capture("Fault"+name,tick:false);
        }
        Vector3 Up(float h)=>Vector3.up*h;
        Vector3 Eye(float x,float z)=>OnPath(new(x,Z+z))+Up(1.777f);
        Check(WalkRoute("Blue Fault",vault) && WalkRoute("Blue Fault",vault,true),"lower passage in both directions");
        Check(WalkRoute("Blue Fault shelf",shelf) && WalkRoute("Blue Fault shelf",shelf,true),"high passage in both directions");
        var spine=FarSouth.Roads[22];
        var meeting=new[]{spine[4],spine[5],spine[6]};
        Check(WalkRoute("East fork",meeting) && WalkRoute("East fork",meeting,true),"both branches at the spine");
        Check(WalkRoute("Reliquary",new[]{vault[6],BlueFault.Approach}),"road to the seal");
        Look("Western",Eye(-313,-11),Here(-254,8,3));
        Look("Eastern",Eye(-133,-1),Here(-193,11,6));
        Look("North",new(-215,249,-1510),new(-205,159,-1688));
        Look("Entrance",Eye(-287,.2f),Here(-268,5,1));
        Look("Verge",Eye(-263,12.36f),Here(-243,9,8));
        Look("Vault",Eye(-271,-.55f),Here(-252,3.57f,-3));
        Look("Shaft",Eye(-244,-4.4f),Star+Up(6));
        Look("Sun",Eye(-239,-1.34f),Star+Up(3.07f));
        Look("Portal",Eye(-236,-4.7f),BlueFault.Prize+Up(2.69f));
        var buildings=props.buildings;
        var heavy=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,2);
        void Reset()
        {
            buildings.ClearDebris();
            buildings.Restore();
            Physics.SyncTransforms();
        }
        var slab=buildings.Find(Seal);
        var ray=new Ray(BlueFault.Approach+Up(1.55f),Vector3.back);
        if(slab!=null && Physics.Raycast(ray,out var face,6,1<<11) && face.collider==slab.collider)
        {
            props.Focus(face.collider,face.point,ray.direction,new(Grimoire.Spring,SpellDamage.Spring));
            Check(!slab.Broken && slab.damage==0 && slab.wear>0,"water scores the lens");
            Reset();
            // Look for remaining ice after each strike. A second bolt on
            // the same ray can fly clean through a hole too small to walk.
            bool Bolt(float power)
            {
                foreach(var mark in new Vector2[]{new(0,1.55f),new(1.08f,2.93f),new(-1.26f,.48f),
                    new(-1.07f,3.07f),new(1.31f,.52f),new(.58f,3.45f),new(-.68f,.33f)})
                {
                    var bolt=new Ray(BlueFault.Approach+Up(mark.y)+Vector3.right*mark.x,ray.direction);
                    if(!slab.collider.Raycast(bolt,out var spot,6))continue;
                    props.Focus(spot.collider,spot.point,bolt.direction,new(Grimoire.Lance,SpellDamage.Lance,power));
                    Physics.SyncTransforms();
                    return true;
                }
                return false;
            }
            bool Blocked()=>Physics.CapsuleCast(BlueFault.Approach+Up(walker.radius+.07f),
                BlueFault.Approach+Up(walker.height-walker.radius+.07f),walker.radius,
                ray.direction,out _,5.74f,1<<11,QueryTriggerInteraction.Ignore);
            Check(Blocked(),"an intact lens stops a full-height wizard");
            bool first=Bolt(1);
            bool passage=!Blocked();
            bool pinhole=!slab.collider.Raycast(ray,out _,6);
            Check(first && slab.damage==1 && pinhole,$"initial hole, full-height passage {passage}, damage {slab.damage}");
            yield return new WaitForSeconds(.56f);
            Physics.SyncTransforms();
            Look("Breach",Eye(-233,-6.48f),BlueFault.Approach+Up(2.13f));
            int hits=first?1:0;
            while(hits<4 && !slab.Broken && Bolt(1))hits++;
            Check(hits==3 && slab.Broken && !Blocked(),$"lens gives way after {hits} fire lances");
            Reset();
            Check(Bolt(2) && slab.damage==2 && Bolt(2) && slab.Broken && !Blocked(),"double power in two strikes");
            Reset();
        }
        else Check(false,"glacial lens missing from recess");
        var dial=buildings.Find(Plinth);
        var orbit=buildings.Find(Armillary);
        var star=buildings.Find(BlueFault.Sun,Star+Up(3.51f));
        if(dial!=null && orbit!=null && star!=null &&
            dial.collider.Raycast(new Ray(Star+Up(3),Vector3.down),out var rim,5))
        {
            props.Focus(dial.collider,rim.point,Vector3.down,heavy);
            Check(dial.Broken && orbit.Broken && star.Broken && !star.obj.activeInHierarchy,"armillary, spindle and attached light fall");
            Reset();
            Check(star.obj.activeInHierarchy && star.obj.transform.Find("Lamplight") && !orbit.Broken,"instrument returns");
        }
        else Check(false,"instrument is incomplete");
        var feet=Here(-215,0,-1);
        Marches.GroundView(feet);
        Look("Bridge",Eye(-202,0),feet+Up(8.5f));
        var roofRay=new Ray(feet+Up(1.72f),Vector3.up);
        bool Roof(out RaycastHit hit)=>Physics.Raycast(roofRay,out hit,31,1<<11);
        if(Roof(out var ceiling) && ceiling.collider.name==Keystone &&
            buildings.Resolve(ceiling.collider,out var key))
        {
            float shelter=Marches.SkyCover(feet);
            Check(shelter==1 && Marches.SkyCover(Eye(-215,14))==0,"sheltered trail and exposed shelf");
            props.Focus(ceiling.collider,ceiling.point,roofRay.direction,heavy);
            Physics.SyncTransforms();
            Check(key.Broken && !key.obj.activeSelf,"wedge breaks under a direct hit");
            buildings.ClearDebris();
            Physics.SyncTransforms();
            float gap=Marches.SkyCover(feet);
            Check(gap<=.25f && !Roof(out _),$"weather exposure {shelter:P0} cover to {gap:P0}");
            Reset();
            Check(Roof(out _) && Marches.SkyCover(feet)==shelter,"shelter returns after a reload");

            // Each side can independently lose its footing. Only the
            // endangered haunch and the common key should go with it.
            foreach(int sign in new[]{-1,1})
            {
                Structures.Section root=null,near=null,far=null;
                foreach(var s in buildings.Originals)
                {
                    if(s.obj.name!=Flank || Abs(s.obj.transform.position.x-feet.x)>.2f)continue;
                    var deck=s.above.Find(e=>e.above.Contains(key));
                    if(deck==null)continue;
                    if((s.obj.transform.position.z-Z)*sign>0){root=s;near=deck;}
                    else far=deck;
                }
                var hitRay=new Ray(feet+Up(2.45f),Vector3.forward*sign);
                if(root==null || near==null || far==null || !root.collider.Raycast(hitRay,out var foot,21))
                {Check(false,$"missing bearing {sign}");continue;}
                props.Focus(foot.collider,foot.point,hitRay.direction,heavy);
                Physics.SyncTransforms();
                Check(root.Broken && near.Broken && key.Broken && !far.Broken,
                    $"bearing {sign}, one half arch and its key lost");
                yield return new WaitForSeconds(1.28f);
                Physics.SyncTransforms();
                string suffix=sign<0?"South":"North";
                Look("Fall"+suffix,Eye(-202,0),feet+Up(8.5f));
                Check(WalkRoute("Still open "+suffix,shelf,sign<0),"escape on the high road with debris on site");
                buildings.ClearDebris();Physics.SyncTransforms();
                Check(WalkRoute("Reopen "+suffix,vault,sign>0),"lower path after clearing the debris");
                Reset();
            }
        }
        else Check(false,"wedge probe touched "+ceiling.collider?.name);
        Debug.Log($"Fault check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}

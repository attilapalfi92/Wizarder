using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    IEnumerator KiteCheck()
    {
        yield return null;
        StartJourney(TestSlot("kite"),false);
        bool ok=true;
        routeMetres=0;
        void Check(bool result,string note)
        {
            ok&=result;
            Debug.Log($"Kite {result} {note}");
        }
        var hunt=props.hunt;
        hunt.SetCampaign(true,31);
        Physics.SyncTransforms();
        int sentries=0;
        for(int i=0;i<hunt.Count;i++)
        {
            var guard=hunt.At(i);
            foreach(var watch in KiteStair.Watch)
            {
                var offset=guard.home-watch;
                offset.y=0;
                if(offset.sqrMagnitude>.25f)continue;
                float floor=Hunt.Surface(watch,watch.y);
                Check(guard.layered && Abs(floor-watch.y)<.1f && Abs(guard.footing-floor)<.1f,
                    $"{guard.Title} at {guard.home:F2} floor {floor:F2} footing {guard.footing:F2}");
                sentries++;
            }
            guard.root.gameObject.SetActive(false);
        }
        Check(sentries==2,$"{sentries} sentries on the two levels");
        Physics.SyncTransforms();

        var high=KiteRoad(true);
        var low=KiteRoad(false);
        void Both(string name,Vector3[] points)
        {
            float before=routeMetres;
            bool a=WalkRoute("Kite "+name,points);
            bool b=WalkRoute("Kite "+name,points,true);
            Check(a && b,$"{name} both ways, {(routeMetres-before)*.5f:F1} m each way");
        }
        var west=FarSouth.Roads[6];
        var east=FarSouth.Roads[3];
        Check(Vector3.Distance(west[2],high[0])<.37f &&
            Vector3.Distance(east[6],high[^1])<.37f,"both trails join the existing road network");
        Both("high gallery",high);
        Both("lakeside",low);
        Both("west fork",new[]{west[1],west[2],west[3]});
        Both("east fork",new[]{east[5],east[6],east[7]});
        Both("forecourt",new[]{low[7],KiteStair.Approach});
        // The two routes should be practical for a moving caster. Test
        // both shoulders, including the right angle at the top of the
        // staircase, without teleports or extra step tolerance.
        foreach(int side in new[]{-1,1})
        {
            var gallery=new Vector3[7];
            for(int j=0;j<gallery.Length;j++)
            {
                var p=high[j+3];
                if(j<=4)p.z+=side*.818f;
                if(j>=4)p.x+=side*.818f;
                if(j==0 || j==6)p.y=Marches.Height(p.x,p.z);
                gallery[j]=p;
            }
            Both($"gallery verge {side}",gallery);
            var lane=new Vector3[low.Length-4];
            for(int j=0;j<lane.Length;j++)
            {
                int k=j+2;
                var d=KiteStair.Low[k+1]-KiteStair.Low[k-1];
                lane[j]=OnPath(KiteStair.Low[k]+Vector2.Perpendicular(d.normalized)*(side*.786f));
            }
            Both($"terrace verge {side}",lane);
        }

        void Look(string title,Vector3 eye,Vector3 at)
        {
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(at-eye));
            Capture("Kite"+title,tick:false);
        }
        Vector3 Up(float h)=>Vector3.up*h;
        Look("Saddle",high[0]+Up(1.83f),new(-178,91,-1208));
        Look("West",high[2]+Up(1.83f),new(-178,89,-1208));
        Look("East",high[11]+Up(1.83f),new(-146,81,-1210));
        Look("Gate",high[3]+Up(1.81f),new(-198,85,-1208));
        Look("Crossing",new(-196,83.8f,-1208),new(-152,84.73f,-1208));
        Look("Gallery",new(-163,87,-1156),new(-178,84,-1208));
        Look("Over",new(-213,143,-1172),new(-174,78,-1204));
        Look("Bird",new(-189,99,-1178),new(-178,97,-1208));
        Look("Crown",new(-184.2f,98.6f,-1195.64f),new(-178,96.34f,-1206));
        Look("High",new(-169,83.7f,-1205.8f),new(12,44,-1058));
        Look("Stair",OnPath(new(-146,-1229.61f))+Up(1.79f),new(-146,79.87f,-1215));
        Look("Bastion",low[10]+Up(1.71f),new(-141,78.73f,-1207));
        Look("Along",low[8]+Up(1.8f),low[6]+Up(5));
        Look("Descending",low[4]+Up(1.823f),low[6]+Up(2.4f));
        Look("Trail",low[6]+Up(1.81f),new(-178,76,-1208));
        Look("Vault",new(-175,66.7f,-1182),new(-175,67.4f,-1190));

        var walls=props.buildings;
        // Measure the entire flight, including the landing joint. Also
        // probe the lowest corner of every shoe on the sloping hillside.
        int treads=0,shoes=0;
        float previous=82,highest=0,bite=float.PositiveInfinity;
        for(int j=0;j<44;j++)
        {
            var at=new Vector3(-146,83.44f,-1210-(j+.5f)*(4f/11));
            if(!Physics.Raycast(at,Vector3.down,out var surface,13,1<<11) || surface.collider.name!=KiteStair.Flight)
                continue;
            highest=Max(highest,previous-surface.point.y);
            previous=surface.point.y;treads++;
        }
        foreach(var s in walls.Originals)
        {
            if(s.obj.name!=KiteStair.Root || s.obj.transform.position.z>0)continue;
            var p=s.obj.transform.position;
            for(int u=-1;u<=1;u+=2)
            for(int v=-1;v<=1;v+=2)
            {
                float ground=Marches.Height(p.x+u*1.631f,p.z+v*4.324f);
                bite=Min(bite,ground-p.y-s.original.bounds.min.y);
                shoes++;
            }
        }
        Check(treads==44 && highest<walker.stepOffset,$"{treads} treads, tallest riser {highest:F3} m");
        Check(shoes==28 && bite>.157f,$"{shoes} pier corners, least embedment {bite:F2} m");
        void Reset()
        {
            walls.ClearDebris();
            walls.Restore();
            Physics.SyncTransforms();
        }
        var meteor=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor);
        var strong=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,2);
        var bracket=walls.Find(KiteStair.Bank);
        var below=low[10]+Up(1.71f);
        var facing=new Vector3(-139.88f,75.21f,-1207);
        Check(bracket!=null && Physics.Raycast(below,facing-below,out var stone,12) &&
            stone.collider==bracket.collider,"tail relief visible from the turn beneath the landing");
        var flare=new Ray(new Vector3(-135,85.607f,-1209.672f),Vector3.left);
        if(bracket!=null && Physics.Raycast(flare,out var globe,9,1<<11) &&
           globe.collider.name==KiteStair.Wind && walls.Resolve(globe.collider,out var light))
        {
            props.Focus(globe.collider,globe.point,flare.direction,meteor);
            Check(light.Broken && !light.obj.activeSelf && !bracket.Broken &&
                bracket.above.FindAll(s=>s.Broken).Count==1,"an isolated hit darkens only one wind lantern");
            Reset();
            Check(light.obj.activeSelf && light.obj.transform.Find("Lamplight") &&
                light.collider.Raycast(flare,out _,9),"lamp and its glass restored");
        }
        else Check(false,"wind lantern out of reach");
        bool PointsTo(Structures.Section sign,Vector3 axis)
        {
            if(sign==null)return false;
            Vector3 tip=default;
            foreach(var v in sign.original.vertices)
            {
                Vector3 d=sign.obj.transform.TransformVector(v);d.y=0;
                if(d.sqrMagnitude>tip.sqrMagnitude)tip=d;
            }
            var p=sign.obj.transform.position;
            float clearance=p.y+sign.original.bounds.min.y-Marches.Height(p.x+tip.x,p.z+tip.z);
            return tip.magnitude>1.712f && Vector3.Dot(tip.normalized,axis)>.994f && clearance>.18f;
        }
        foreach(int bend in KiteStair.Turns)
        {
            var p=KiteStair.Shoulder(bend);
            var cairn=walls.Find(KiteStair.Cairn,p);
            var lamp=walls.Find(KiteStair.Beacon,p);
            float gap=Marches.RoadDistance(p.x,p.z);
            var eye=low[bend]+Up(1.81f);
            var ray=new Ray(eye,p+Up(1.32f)-eye);
            bool live=cairn!=null && lamp!=null && cairn.above.Contains(lamp) &&
                Physics.Raycast(ray,out var flame,12,1<<11) && flame.collider==lamp.collider;
            Check(live && gap>3.12f,$"trail fire at {p:F2}, gap {gap:F2} m");
            if(!live || bend!=5)continue;
            Look("Beacon",eye,p+Up(1.18f));
            var aim=new Ray(eye,p+Up(.49f)-eye);
            if(!cairn.collider.Raycast(aim,out var rock,10)){Check(false,"obscured cairn");continue;}
            props.Focus(rock.collider,rock.point,aim.direction,meteor);
            Check(cairn.Broken && lamp.Broken && !lamp.obj.activeSelf,"a fractured cairn loses its trail fire");
            Reset();
            Check(lamp.collider.Raycast(ray,out _,12),"trail fire restored");
        }
        foreach(bool left in new[]{true,false})
        {
            int k=left?3:low.Length-3;
            var p=KiteStair.Socket(left);
            var post=walls.Find(KiteStair.Fork,p);
            var arm=walls.Find(KiteStair.Upper,p);
            var terrace=walls.Find(KiteStair.Lower,p);
            float gap=Vector3.Distance(p,low[k]);
            Check(gap>4 && gap<7 && post!=null && post.above.Count==2 &&
                PointsTo(arm,KiteStair.Bearing(left,true)) && PointsTo(terrace,KiteStair.Bearing(left,false)),
                $"{(left?"west":"east")} arrows at {p:F2}, {gap:F2} m from turn");
            var from=Vector3.MoveTowards(low[k],low[left?k-1:k+1],3.76f);
            from.y=Marches.Height(from.x,from.z)+1.75f;
            Look(left?"WestFork":"EastFork",from,p+Up(1.75f));
            var reach=p+Up(2.084f)+KiteStair.Bearing(left,true)*.64f;
            var ray=new Ray(from,reach-from);
            if(arm!=null && terrace!=null && Physics.Raycast(ray,out var arrow,14,1<<11) && arrow.collider==arm.collider)
            {
                props.Focus(arrow.collider,arrow.point,ray.direction,meteor);
                Check(arm.Broken && !terrace.Broken && !post.Broken,"lower pointer survives loss of the gallery pointer");
                Reset();
                Check(!arm.Broken && arm.collider.Raycast(ray,out _,14),"pointer restored");
            }
            else Check(false,$"blocked sight at inner fork {left}");
        }
        var door=walls.Find(KiteStair.Seal);
        var frame=walls.Find(KiteStair.Door);
        var cast=new Ray(KiteStair.Approach+Up(1.41f),Vector3.back);
        if(door!=null && frame!=null && Physics.Raycast(cast,out var hit,5,1<<11) && hit.collider==door.collider)
        {
            props.Focus(hit.collider,hit.point,cast.direction,new(Grimoire.Spring,SpellDamage.Spring));
            Check(!door.Broken && door.wear>0,"springbolt marks the closed shutter");
            props.Focus(hit.collider,hit.point,cast.direction,meteor);
            Check(door.Broken && !frame.Broken,"a direct meteor breaches the shutter without losing the portico");
            walls.ClearDebris();
            Physics.SyncTransforms();
            treasures.Tick(KiteStair.Approach,game);
            Look("Open",KiteStair.Approach+Up(1.7f),KiteStair.Prize+Up(1.09f));
            Both("vault",new[]{KiteStair.Approach,KiteStair.Prize+Vector3.forward*1.38f});
            Reset();
            Check(door.collider.Raycast(cast,out _,5),"shutter restored");
        }
        else Check(false,"missing shutter at the vault");

        var watchAt=KiteStair.Watch[0];
        var span=walls.Find(KiteStair.Deck,watchAt);
        var deckRay=new Ray(watchAt+Up(2),Vector3.down);
        if(span!=null && Physics.Raycast(deckRay,out var deck,3,1<<11) && span.collider==deck.collider)
        {
            walls.traceFamily=KiteStair.Root;
            props.Focus(deck.collider,deck.point,deckRay.direction,meteor);
            Physics.SyncTransforms();
            Check(span.Broken && span.above.Count==2 && span.above.TrueForAll(s=>s.Broken),
                "span and both attached rails fall");
            yield return new WaitForSeconds(9.65f);
            walls.traceFamily=null;
            Physics.SyncTransforms();
            float fallen=Hunt.Surface(watchAt,82);
            Check(fallen<81,$"sentry loses footing, nearest surface {fallen:F2} m");
            int piers=0,bays=0;
            foreach(var s in walls.Originals)
            {
                if(!s.obj.activeSelf || s.obj.transform.position.z>0)continue;
                if(s.obj.name==KiteStair.Root)piers++;
                if(s.obj.name==KiteStair.Deck)bays++;
            }
            Check(piers>=6 && bays>=4 && walls.Find(KiteStair.Avian) is {Broken:false},
                $"local collapse leaves {piers} piers and {bays} bays standing");
            Look("Fall",new(-163,87,-1156),new(-178,84,-1208));
            Both("lakeside under a broken gallery",low);
            Reset();
            Check(Abs(Hunt.Surface(watchAt,82)-82)<.06f,"restored gallery supports the sentry");
            Both("restored high gallery",high);
        }
        else Check(false,"gallery not supporting upper sentry");

        var perch=walls.Find(KiteStair.Coil);
        var head=walls.Find(KiteStair.Avian);
        var roostRay=new Ray(new(-178,83.7f,-1208),Vector3.up);
        if(perch!=null && head!=null && perch.collider.Raycast(roostRay,out var beam,14))
        {
            props.Focus(beam.collider,beam.point,roostRay.direction,strong);
            Check(perch.Broken && head.Broken && head.above.Count==4 &&
                head.above.TrueForAll(s=>s.Broken && !s.obj.activeInHierarchy &&
                    s.above.TrueForAll(t=>t.Broken && !t.obj.activeInHierarchy)),
                "bronze roost topples, dropping statue, eyes and four wing sections");
            Reset();
            Check(head.above.FindAll(s=>s.obj.name==KiteStair.Eye && s.obj.activeInHierarchy &&
                s.obj.transform.Find("Lamplight")).Count==2,"both eye lamps return with the crest");
        }
        else Check(false,"roost unreachable from gallery");

        Debug.Log($"Kite check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}

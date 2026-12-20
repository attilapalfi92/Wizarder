using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Courtyard
{
    // The fork east of the first pilgrim has to work on foot from both
    // the downs and Amber Vale. Preserve the western graves training route.
    IEnumerator RookCheck()
    {
        yield return null;
        StartJourney(TestSlot("rooks"),false);
        bool ok=true;
        void Check(bool pass,string message)
        {
            ok&=pass;
            Debug.Log($"Rook {pass} {message}");
        }
        bool Survey(Vector3 p)=>p.x>=11 && p.x<=125 && p.z>=-79 && p.z<=-8;
        var hunt=props.hunt;
        int early=0;
        for(int i=0;i<hunt.Count;i++)
        {
            var m=hunt.At(i);
            if(Survey(m.home))
            {
                Debug.Log($"Rook mob {i} {m.Title} lv {m.Level} {m.home:F1}");
                if(m.Level<=4)early++;
            }
            m.root.gameObject.SetActive(false);
        }
        Physics.SyncTransforms();
        Check(early>=5,"the vale is patrolled at levels one through four");
        Vector3 Eye(float x,float z,float lift=1.7f)=>new(x,Marches.Height(x,z)+lift,z);
        void Look(string view,Vector3 from,Vector3 to)
        {
            Marches.GroundView(from);
            transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
            Capture("Rook"+view,tick:false);
        }
        var hill=Eye(64,-25,4);
        Look("Fork",Eye(-1,-27),hill);
        Look("Pilgrim",Eye(23,-35),hill);
        Look("Foot",Eye(49,-43),hill);
        Look("Hart",Eye(77,-47),hill);
        Look("Vale",Eye(96,-68),hill);
        Look("Downs",Eye(101,-25),Eye(34,-30,3));
        Look("Above",Eye(66,-67,72),Eye(66,-44));
        Look("Ridge",Eye(64,-11),Eye(65,-75));
        var up=Vector3.up;
        Vector3 V(float x,float z,float above=1.72f)=>Rookery.P(x,z,Rookery.Base+above);
        var gate=Rookery.Gate;
        var boss=Rookery.Boss;
        Look("Post",Eye(31.1f,-29.6f),gate+7.78f*up);
        Look("Emblem",gate+new Vector3(-6,10,.65f),gate+11.17f*up);
        Look("Towers",Eye(17,-36),gate+7.6f*up);
        Look("Inside",Eye(44,-31),V(64,-31,3.52f));
        Look("Mail",V(53,-38.68f,6.478f),V(55.78f,-40.6f,6.156f));
        Look("Balcony",V(47,-38,6.96f),V(69,-38,7.52f));
        void Span(string name)=>Look(name,V(57.37f,-38,7.26f),V(66,-38,2.94f));
        void Stairs(string name)=>Look(name,Eye(52.44f,-31,1.721f),Eye(56,-31,.072f));
        void Letter(string name)=>Look(name,V(69,-20.5f),Rookery.Prize+up*1.47f);
        Span("Span");
        Stairs("Treads");
        Look("Vault",V(63,-31),V(62.81f,-20,2.23f));
        Look("Letters",V(65.3f,-22.55f),V(63.27f,-18.71f,1.14f));
        Letter("Seal");
        Look("Crypt",V(70.1f,-26.39f),V(81,-27,2.78f));
        Look("Return",V(84,-20),V(81,-24));
        Look("Fly",V(79,-38,7.12f),V(100,-30,3.56f));
        Look("Arena",V(89.3f,-30),boss+4.74f*up);
        Look("Glass",V(102.4f,-32),V(96.34f,-41,4.18f));
        Look("Court",V(108,-27.6f),V(83,-36,5.29f));
        Look("Overhead",V(110,-53,40),boss);
        Look("East",Eye(130.76f,-30.33f),boss+3.64f*up);
        Look("Forest",Eye(143,-46),V(102,-34,5.81f));
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-heightGrid")>=0)
        {
            void Site(GameObject item,Collider shape)
            {
                if(!Survey(item.transform.position))return;
                Debug.Log($"Rook site {item.name} {item.transform.position:F2} {shape?.bounds.size:F1}");
            }
            foreach(var item in props.buildings.Originals)Site(item.obj,item.collider);
            foreach(var item in props.Originals)Site(item.obj,item.shape);
            for(int z=-79;z<=-8;z++)
            {
                var line=new System.Text.StringBuilder($"Rook ground {z}");
                for(int x=11;x<=125;x++)line.Append(" ").Append(RoundToInt(100*Marches.Height(x,z)));
                Debug.Log(line.ToString());
            }
        }
        yield return null;
        foreach(int i in new[]{16,1,4})
        {
            var road=Marches.Trails[i];
            var steps=System.Array.ConvertAll(road,p=>Eye(p.x,p.y,0));
            Check(WalkRoute("Vale "+i,steps)&&WalkRoute("Vale "+i,steps,true),$"both ways on road {i}");
        }
        void Both(string label,Vector3[] way)
        {
            Check(WalkRoute(label,way),label+" outward");
            Check(WalkRoute(label,way,true),label+" return");
        }
        var roads=Marches.Trails;
        for(int i=17;i<=19;i++)
        {
            var path=System.Array.ConvertAll(roads[i],OnPath);
            Both("post road "+i,path);
            if(i!=18)Check(Vector3.Distance(path[^1],gate)<.04f,"west gate meets its paved approach");
            else Check(Vector3.Distance(path[0],Rookery.EastGate[^1])<.04f,"east ramp meets Firwood trail");
        }
        Check(Vector3.Distance(OnPath(roads[17][0]),Hearthfires.At(1))<.12f,"the Amber Vale fire");
        Check(Vector3.Distance(OnPath(roads[18][^1]),Hearthfires.At(3))<.12f,"the Firwood fire");
        Both("under the roost",Rookery.Routes[0]);
        Both("eastern ramp",Rookery.EastGate);
        int flat=0;
        for(int x=-10;x<=10;x++)
        for(int z=-10;z<=10;z++)
        {
            if(x*x+z*z>100)continue;
            var p=boss+new Vector3(x,0,z);
            if(Abs(Hunt.Support(p,p.y)-p.y)<.128f && !Physics.CheckCapsule(p+.52f*up,p+2.31f*up,.336f,1<<11))
                flat++;
            else Check(false,$"post court obstacle {p:F2}");
        }
        Check(flat==317,$"{flat} clear footing samples in the inner ten metres");
        foreach(var p in Rookery.Watch)
        {
            var floor=Hunt.Support(p,p.y);
            var overlap=Physics.OverlapCapsule(p+.62f*up,p+1.847f*up,.507f,1<<11);
            Check(Abs(floor-p.y)<.124f && overlap.Length==0,
                $"watchman at {p:F2}, floor {floor:F2}, {(overlap.Length>0?overlap[0].name:"clear")}");
        }
        // Walk the full shortcut and gallery, including the turns at
        // each end and the run down to the open court on the far side.
        var buildings=props.buildings;
        var lift=Rookery.Drawbridge;
        props.Focus(lift.Seal.collider,lift.Target,Vector3.right,new(Grimoire.Spring,SpellDamage.Spring));
        // The two halves of the wax seal also have to fall out of the
        // passage. Let the live mechanism and gravity run together.
        float latchLimit=Time.time+4f;
        do yield return null;while(lift.InMotion && Time.time<latchLimit);
        Physics.SyncTransforms();
        Check(lift.UpperOpen && lift.LowerOpen,"aviary and postern open together");
        Both("raised crossing to court",Rookery.Routes[2]);
        Both("shortcut under the span",Rookery.Routes[1]);
        var board=buildings.Find(Rookery.Latch);
        var perch=buildings.Find(Rookery.Catwalk);
        var loft=buildings.Find(Rookery.Cote);
        var bolt=buildings.Find(Rookery.RoofDoor);
        var feather=treasures.sites[21];
        var raised=Rookery.RoofRoute;
        var view=raised[0]+up*1.62f-Vector3.forward*.763f;
        void CoteView(string label)=>Look(label,view,Rookery.CatCentre+.45f*up);
        CoteView("Wicket");
        bool Strike(Vector3 at,Structures.Section target,float y)
        {
            var test=new Ray(at+up*y,Vector3.forward);
            int count=0;
            while(count<4 && target!=null && !target.Broken)
            {
                if(!Physics.Raycast(test,out var hit,5,1<<11) || hit.collider!=target.collider)
                {
                    Check(false,$"loft shot from {at} met {hit.collider?.name}");
                    return false;
                }
                props.Focus(hit.collider,hit.point,test.direction,new(Grimoire.Spring,SpellDamage.Spring));
                Physics.SyncTransforms();
                count++;
            }
            buildings.ClearDebris();
            Physics.SyncTransforms();
            return target!=null && target.Broken && count==2;
        }
        Check(Strike(raised[0],board,.687f) && !perch.Broken,"a pair of Springbolts clears the gilded rail");
        CoteView("OpenWalk");
        Both("carrier walk across the vault roof",raised);
        Look("Cote",V(70,-31,7.14f),Rookery.Quill+up*3.014f);
        Look("Roost",V(82,-27,6.867f),V(66,-23,7.675f));
        Look("Wings",V(66.23f,-22,11.791f),V(69,-21.3f,11.786f));
        Check(Strike(Rookery.RoofApproach,bolt,1.417f) && !loft.Broken && feather.point.y>Rookery.Deck-.015f,
            $"the shutter opens on the upper reward, {feather.point:F2}");
        var reachFeather=Rookery.Quill-1.396f*Vector3.forward;
        Both("into the pigeon loft",new[]{Rookery.RoofApproach,reachFeather});
        treasures.Tick(reachFeather,game);
        Check(treasures.Near==feather,"only the quill is within reach");
        Look("Quill",V(68.52f,-24.28f,6.73f),feather.point+1.133f*up);
        var heavy=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,4);
        var under=buildings.Find(Rookery.Rib,Rookery.P(69,-21.3f));
        for(int i=0;i<4 && !under.Broken;i++)
            props.Focus(under.collider,Rookery.Quill,-up,heavy);
        Physics.SyncTransforms();
        buildings.ClearDebris();
        Physics.SyncTransforms();
        var alley=Rookery.P(69,-22.2f);
        treasures.Tick(alley,game);
        Check(under.Broken && loft.Broken && feather.vessel.Broken &&
            feather.fragment.position.y<Rookery.Base+1.45f && treasures.Near==feather,
            $"roof falls and the unclaimed quill can be collected from below at {feather.fragment.position:F2}");
        Look("LoftFallen",V(70,-31,7.14f),Rookery.Quill+up*3.014f);
        Both("north aisle after losing the loft",Rookery.Routes[0]);
        ResetCourt();
        for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
        Physics.SyncTransforms();
        Check(!loft.Broken && !perch.Broken && !under.Broken && !bolt.Broken && !board.Broken,
            "the carriage walk, roof, pigeon loft and its shutter return");
        Check(!lift.UpperOpen && !lift.LowerOpen && !lift.Seal.Broken,"the routes close again on reset");
        // Each paved flight can be removed together with both rails. Check
        // the actual grade and remaining lips, without an invisible floor.
        foreach(int direction in new[]{-1,1})
        {
            bool west=direction>0;
            int x=west?54:122,z=west?-31:-30;
            var a=Eye(x,z,0);var b=Eye(x+direction*2,z,0);
            var tread=buildings.Find(Rookery.Tread,a);
            if(tread==null){Check(false,"absent flight "+a);continue;}
            var at=Vector3.Lerp(a,b,.5f);
            Check(Physics.Raycast(at+up*.61f,-up,out var face,1,1<<11) &&
                face.collider==tread.collider,"stone flight at "+at);
            props.Focus(tread.collider,at,-up,new(Grimoire.Meteor,SpellDamage.Meteor,4));
            buildings.ClearDebris();
            Physics.SyncTransforms();
            Check(tread.Broken && !Physics.Raycast(at+up*.61f,-up,1,1<<11) &&
                Physics.Raycast(at+up*.61f,-up,out var soil,1,1) && Abs(soil.point.y-at.y)<.009f,
                $"bare bank at {at:F1}, original rails {tread.above.Count}");
            if(west)
            {
                Both("broken descent",new[]{gate,Rookery.P(48,-31,Rookery.Deck),V(62,-31,0)});
                Stairs("Bank");
            }
            else Both("broken east stair",Rookery.EastGate);
        }
        buildings.Restore();
        Physics.SyncTransforms();
        var casing=buildings.Find(Rookery.Seal);
        var sealRay=new Ray(Rookery.Approach+up*1.34f,Vector3.right);
        bool Shut()=>casing!=null && Physics.Raycast(sealRay,out var hit,5,1<<11) && hit.collider==casing.collider;
        Check(Shut(),"sealed coffer blocks the western aisle");
        var prize=treasures.sites[20];
        Check(prize.point==Rookery.Prize && prize.approach==Rookery.Approach && !prize.Taken(game),
            "the last letter is waiting in the vault");
        if(Shut())
        {
            int count=0;
            for(;count<5 && Shut();count++)
            {
                Physics.Raycast(sealRay,out var hit,5,1<<11);
                props.Focus(hit.collider,hit.point,sealRay.direction,new(Grimoire.Spring,SpellDamage.Spring));
                Physics.SyncTransforms();
            }
            Check(!Shut() && casing.Broken,$"door breached after {count} Springbolts");
            buildings.ClearDebris();
            var reach=Rookery.Prize-Vector3.right*1.41f;
            Both("postern",new[]{Rookery.Approach,reach});
            treasures.Tick(reach,game);
            Check(treasures.Near==prize,"the packet is in reach");
            Letter("Unsealed");
            Look("Lost",V(72.6f,-20.59f),Rookery.Prize+up*.946f);
        }
        // Strike a support on the elevated deck from the side. The
        // north aisle and both natural grades must still connect outside.
        var foot=buildings.Find(Rookery.Foot,Rookery.P(67.49f,-35.394f));
        var deck=buildings.Find(Rookery.Flight,Rookery.Crossing);
        if(foot!=null && deck!=null)
        {
            var load=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,4);
            foreach(int n in new[]{0,1})
            {
                if(n==1)foot=buildings.Find(Rookery.Foot,Rookery.P(67.49f,-40.606f));
                if(foot==null)break;
                for(int j=0;j<4 && !foot.Broken;j++)
                    props.Focus(foot.collider,foot.obj.transform.position+up*.407f,Vector3.back,load);
            }
            Physics.SyncTransforms();
            Check(deck.Broken,"loss of the eastern pair brings down the gallery");
            buildings.ClearDebris();
            Physics.SyncTransforms();
            Both("after losing the aviary",Rookery.Routes[0]);
            Both("court exit after a collapse",Rookery.EastGate);
            Span("Broken");
            buildings.Restore();
            Physics.SyncTransforms();
            Check(Shut() && !deck.Broken,"the fittings and wax seal reset");
        }
        else Check(false,"missing gallery footing or bridge");
        Debug.Log($"Rook check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}

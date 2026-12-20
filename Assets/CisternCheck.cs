using System.Collections;
using UnityEngine;
using static Cistern;

public sealed partial class Courtyard
{
    IEnumerator CisternCheck()
    {
        yield return null;
        StartJourney(TestSlot("measures"),false);
        bool ok=true;
        var hunt=props.hunt;
        var buildings=props.buildings;
        void Ready()
        {
            Travel(712,-424,180);
            for(int i=0;i<hunt.Count;i++)hunt.At(i).root.gameObject.SetActive(false);
            Physics.SyncTransforms();
        }
        void Check(bool value,string label)
        {
            ok&=value;
            Debug.Log($"Cistern {value} {label}");
        }
        void Both(string label,Vector3[] path)
        {
            Check(WalkRoute("Cistern "+label,path),label+" out");
            Check(WalkRoute("Cistern "+label,path,true),label+" back");
        }
        void View(string title,Vector3 eye,Vector3 target)
        {
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            Capture("Cistern"+title,tick:false);
        }
        Check(EasternWatchCheck(),"Jade Wells and Last Canal road watches and lines of sight");
        Ready();
        var northRoad=Vector2.Lerp(Eastreach.Trails[5][5],Eastreach.Trails[5][6],.36f);
        var southRoad=Vector2.Lerp(Eastreach.Trails[9][3],Eastreach.Trails[9][4],.34f);
        View("Caravan",OnPath(northRoad)+Vector3.up*1.81f,Gate+Vector3.up*10.41f);
        View("Quarry",P(0,-2.51f,-20),P(32,14,-17));
        View("SaltRoad",OnPath(southRoad)+Vector3.up*1.81f,Rear+Vector3.up*10.41f);
        View("Approach",P(0,-2.8f,-24),P(0,10,3));
        View("Threshold",P(0,1.93f,-9),P(0,5.77f,2));
        View("Hall",P(2,1.84f,10),P(22,5,13));
        View("Basin",P(2,2.27f,35),P(25,4,32));
        View("Return",P(-2.6f,1.78f,25),P(-8.87f,5,42));
        View("Vault",P(1,1.81f,28),P(4,5.6f,45));
        View("Ramp",P(-18,2.1f,17),P(-18,12,45));
        View("Plaque",P(-16.58f,1.45f,17.28f),P(-15.54f,1.63f,20.57f));
        View("Gallery",P(-9,11.95f,44),P(20,12,43));
        View("Balance",P(13.72f,11.89f,38),P(22,10.24f,34));
        View("Court",P(47,1.97f,19),P(48,5,44));
        View("Treasury",P(4,1.84f,40),P(4,2.5f,47));
        View("High",P(14.3f,23.23f,47.64f),P(27,7,25));
        View("Descent",P(31.2f,22.84f,66),P(61,12,62));
        View("Rear",P(21,23,92),P(21,28,73));
        View("RearRoad",P(21,22.837f,75),P(21,25.7f,112));
        View("Overview",P(32,76,99),P(25,6,36));
        int banks=0,stones=0;
        float depth=float.PositiveInfinity,clearance=float.PositiveInfinity;
        foreach(var bed in buildings.Originals)
        {
            if(bed.original.name!="Cistern talus")continue;
            var vertices=bed.original.vertices;
            banks++;
            foreach(var stone in bed.rocks)
            {
                // Each deposited block has eleven points on its base.
                stones++;
                for(int j=0;j<11;j++)
                {
                    var p=vertices[stone.vertex+j];
                    depth=Mathf.Min(depth,Marches.Height(p.x,p.z)-p.y);
                    clearance=Mathf.Min(clearance,Marches.RoadDistance(p.x,p.z));
                }
            }
        }
        Check(banks==3 && stones>0 && depth>.12f && clearance>3,
            $"{stones} breakable stones in {banks} banks, minimum footing {depth:F2} m, clear of road {clearance:F2} m");
        for(int i=0;i<2;i++)
        {
            var first=Approaches[i][0];
            var fork=OnPath(i==0?Eastreach.Trails[5][6]:Eastreach.Trails[9][3]);
            Check(Vector3.Distance(first,fork)<.22f,$"approach {i} meets road at {fork:F2}");
            Both("approach "+i,Approaches[i]);
        }
        int unexpected=0;
        for(int i=hunt.FirstOuter;i<hunt.FirstPost;i++)
        {
            var home=hunt.At(i).home;
            bool inside=home.z<=Gate.z && home.z>=Rear.z && Cistern.Protect(home.x,home.z);
            if(!inside && (home-Gate).sqrMagnitude>144 && (home-Rear).sqrMagnitude>144)continue;
            Debug.Log($"Cistern road patrol {i} at {home:F2}");
            unexpected++;
        }
        Check(unexpected==0,"only the dungeon watch occupies the works and gate landings");
        for(int i=0;i<4;i++)Both("route "+i,Routes[i]);
        Both("balcony",new[]{Rear,P(21,Crown,66),P(14,Crown,66),P(14,Crown,50)});
        Both("lower court",new[]{P(14,0,52),P(14,0,50),P(14,Channel*.5f,44),P(14,Channel,34)});
        foreach(var p in Watch)
        {
            float floor=Hunt.Support(p,p.y);
            var guard=Physics.OverlapCapsule(p+.67f*Vector3.up,p+1.92f*Vector3.up,.53f,1<<11);
            Check(Mathf.Abs(floor-p.y)<.155f && guard.Length==0,$"watch at {p}, support {floor:F3}"+
                (guard.Length>0?" obstructed by "+guard[0].name:""));
        }
        int points=0;
        for(int i=-13;i<=13;i++)
        for(int j=-13;j<=13;j++)
        {
            if(i*i+j*j>169)continue;
            var p=Boss+new Vector3(i,0,j);
            if(Mathf.Abs(Hunt.Support(p,p.y)-p.y)<.15f &&
                !Physics.CheckCapsule(p+Vector3.up*.5f,p+Vector3.up*2.41f,.39f,1<<11))points++;
            else Check(false,"arena obstructed at "+p);
        }
        Check(points==529,$"dry level arena radius 13 m, {points} samples");
        var channel=P(16,Channel,34);
        var deck=P(16,Gallery,34);
        Check(WaterContact.Probe(channel,.47f,.12f,out var wet) && Mathf.Abs(wet.point.y-Cistern.Waterline)<.008f &&
            !WaterContact.Probe(deck,.021f,.19f,out _) && WorldAudio.Ground(deck)==WorldAudio.Cue.StepSlate &&
            WorldAudio.Ground(channel)==WorldAudio.Cue.Splash,"dry bridge over flooded channel");
        var latch=buildings.Find(Link);var bars=buildings.Find(Grille);
        var weight=buildings.Find(Counterweight);var span=buildings.Find(Cistern.Span);
        void CheckDeck(string label)
        {
            int boards=0;
            for(int i=0;i<26;i++)
            {
                var foot=P(16,Gallery,28+(i+.5f)*12/26);
                if(Physics.Raycast(foot+Vector3.up*.42f,Vector3.down,out var top,.72f,1<<11) &&
                    top.collider==span.collider && Mathf.Abs(foot.y-top.point.y)<.066f)boards++;
            }
            Check(boards==26 && !span.Broken && !latch.Broken,
                $"{label} / walk {boards} boards, span {span.damage} link {latch.damage} weight {weight.damage}");
        }
        bool Shoot(Structures.Section part,Vector3 from,Vector3 target,SpellLoad load)
        {
            var d=(target-from).normalized;
            if(!Physics.Raycast(from,d,out var h,(target-from).magnitude+1,1<<11) || part==null ||
                h.collider!=part.collider)
            {
                Debug.Log($"Cistern sight from {from} toward {target} found {h.collider}");
                return false;
            }
            return props.Focus(h.collider,h.point,d,load);
        }
        var force=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,2);
        var origin=P(11,.81f,34);
        IEnumerator ChannelPassage(string title,string label)
        {
            // The impact knocks chunks onto the channel bed. Recut the
            // actual obstructions in the footpath with targeted spells.
            int recuts=0;
            for(int i=0;i<4;i++)
            {
                foreach(var shard in Physics.OverlapBox(P(19,.1f,34),new(10,.99f,.68f)))
                {
                    if(!buildings.IsLoose(shard))continue;
                    var at=shard.ClosestPoint(origin);
                    if(props.Focus(shard,at,(at-origin).normalized,force))recuts++;
                }
                Physics.SyncTransforms();
                yield return new WaitForSeconds(.11f);
            }
            View(title,P(4,1.73f,33),P(24,3,33));
            Both($"channel after {label}, {recuts} recuts",Routes[4]);
        }
        if(latch==null || bars==null || weight==null || span==null)Check(false,"missing mechanism");
        else
        {
            View("Link",origin,LinkAt);
            var bolt=new SpellLoad(Grimoire.Spring,SpellDamage.Spring);
            Check(Shoot(bars,origin,GrilleAt,bolt) && bars.wear>0 && !bars.Broken &&
                !span.Broken && !latch.Broken,"one bolt scars the iron without opening the gate");
            Check(Shoot(latch,origin,LinkAt,bolt) &&
                latch.Broken && bars.Broken && weight.Broken && span.Broken,"a bolt sacrifices the upper span");
            yield return new WaitForSeconds(1.8f);
            Physics.SyncTransforms();
            View("Broken",P(4,1.73f,33),P(24,3,33));
            Both("dry bypass after collapse",Routes[0]);
            Both("switchback after collapse",Routes[2]);
            yield return ChannelPassage("Spill","collapse");
            ResetCourt();Ready();
            Check(!latch.Broken && !bars.Broken && !weight.Broken && !span.Broken &&
                span.collider.sharedMesh==span.original,"reset bearings and deck");
            CheckDeck("restored");
            Check(Shoot(bars,origin,GrilleAt,force) && bars.Broken && !span.Broken &&
                !latch.Broken && !weight.Broken,"a direct breach preserves both routes");
            yield return new WaitForSeconds(.57f);
            CheckDeck("after breach");
            yield return ChannelPassage("Open","direct breach");
            CheckDeck("after recuts");
            Both("surviving high road",Routes[3]);
        }
        ResetCourt();Ready();
        Debug.Log($"Cistern check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}

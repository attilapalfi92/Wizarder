using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static HighPass;

public sealed partial class Courtyard
{
    IEnumerator RefugeCheck()
    {
        yield return null;
        StartJourney(TestSlot("snowbell"),false);
        using var player=new FieldInput(this);
        bool ok=true;
        void Test(bool good,string detail)
        {
            ok&=good;
            Debug.Log($"Refuge {good} {detail}");
        }
        var buildings=props.buildings;
        var hunt=props.hunt;
        var at=Hearthfires.At(Camp);
        var bell=buildings.refugeBell;
        var oldRoad=FarSouth.Roads[22];
        var entry=OnPath(HighPass.TrailHead);
        Vector3 P(float x,float y,float z)=>HousePoint(x,y,z);
        Vector3 FloorAt(float x,float z)
        {
            var y=P(x,0,z);
            return OnPath(new(y.x,y.z));
        }
        Test(Marches.Hearths[Camp]==CampSite && Hearthfires.Name(Camp)==Haven && bell && bell.Intact &&
            (at-entry).magnitude<13 && Abs(entry.y-at.y)<.18f,"hearth and pass meet under the bell");
        if(!bell){Application.Quit(1);yield break;}
        int parts=0;
        foreach(var section in buildings.Originals)
            if((section.obj.transform.position-at).sqrMagnitude<18*18 &&
                System.Array.IndexOf(RefugeParts,section.obj.name)>=0)parts++;
        Test(parts==53,$"{parts} separate timber, bronze, ice and stone sections");
        float nearest=999;
        for(int i=0;i<hunt.Count;i++)
        {
            var foe=hunt.At(i);
            nearest=Min(nearest,Vector3.Distance(foe.home,at));
            foe.root.gameObject.SetActive(false);
        }
        Test(nearest>22.8f && nearest<74,$"nearest pack {nearest:F1} m from the hearth");
        Marches.GroundView(at);
        hearths.Tick(at,game);
        Physics.SyncTransforms();
        var entryWalk=new[]{oldRoad[6],entry,FloorAt(0,-6),at,FloorAt(0,5.8f),FloorAt(0,8)};
        var exitWalk=new[]{at,entry,oldRoad[7],oldRoad[8]};
        Test(WalkRoute("Snowbell upper",entryWalk) && WalkRoute("Snowbell upper",entryWalk,true),
            "from the glacier turn through the refuge and back");
        Test(WalkRoute("Snowbell lower",exitWalk) && WalkRoute("Snowbell lower",exitWalk,true),
            "to the next switchback and back");
        float cover=Marches.SkyCover(at);
        Test(cover==1 && Marches.SkyCover(entry)==0,$"hearth cover {cover:P0}, roadway open");
        void Look(string name,Vector3 eye,Vector3 target)
        {
            Marches.GroundView(eye);
            transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            hearths.Tick(at,game);
            Capture("Refuge"+name,tick:false);
        }
        var up=Vector3.up;
        Look("First",FloorAt(-39,-11.42f)+up*1.633f,P(0,4,0));
        Look("Approach",FloorAt(-9,-19)+up*1.72f,P(0,5.4f,0));
        Look("Below",FloorAt(34,-12)+up*1.72f,P(0,4.31f,0));
        Look("Hearth",P(1.7f,1.7f,-6.91f),P(-1.1f,1.55f,1.28f));
        Look("Before",P(-3,2.68f,-16.81f),P(0,4.31f,0));
        Look("Floor",P(1.6f,3.87f,-3.24f),P(.15f,.54f,.12f));
        Look("Bell",P(1.44f,9.04f,-5.54f),P(0,9.62f,0));
        Look("Pass",P(1.94f,1.78f,3.44f),P(-.53f,1.8f,-5));
        Travel(at.x,at.z+2,180);
        walker.Move(Vector3.down*.41f);
        FieldTick();
        yield return player.Tap(Key.E);
        yield return player.For(.32f);
        Test(game.Lit(Camp) && game.camp==Camp && game.level==1 && bell.Notes>0 && Abs(bell.Angle)>.03f,
            $"kindling rings the bell, tilt {bell.Angle*Rad2Deg:F1}°");
        Test(Quaternion.Angle(bell.shell.obj.transform.rotation,bell.tongue.obj.transform.rotation)>1 &&
            bell.shell.collider.enabled,"the tongue swings inside the hollow shell");
        if(!Application.isBatchMode)yield return FieldPicture("RefugeLit");
        Earn(Studies.CostBetween(1,2)+11-game.xp);
        yield return player.Tap(Key.X);
        yield return Settle(player);
        Test(Seated && game.level==2 && game.xp==11 && game.Valid() && files.Read(files.Slot)?.camp==Camp &&
            hearths.Near==Camp && bell.Notes>=2 && bell.enabled,
            $"lotus, one level and a saved camp, {bell.Notes} notes");
        if(Application.isBatchMode)Capture("RefugeLotus",tick:false);
        else yield return FieldPicture("RefugeLotus");
        yield return player.Tap(Key.X);
        yield return Settle(player);
        Test(!Paused && !Meditating && walker.isGrounded,"rise and regain control");
        // Physical strikes still sound the brass. The fired object has to
        // move with its collider, and damage to the tongue must silence it.
        void Restore()
        {
            buildings.ClearDebris();
            buildings.Restore();
            Physics.SyncTransforms();
        }
        Restore();
        bool Fire(Structures.Section piece,Vector3 start,Vector3 target,SpellLoad packet)
        {
            if(piece==null || !piece.obj.activeInHierarchy)return false;
            var ray=new Ray(start,(target-start).normalized);
            return piece.collider.Raycast(ray,out var hit,20) &&
                props.Focus(hit.collider,hit.point,ray.direction,packet);
        }
        var heavy=new SpellLoad(Grimoire.Meteor,SpellDamage.Meteor,2.3f);
        var splash=new SpellLoad(Grimoire.Spring,SpellDamage.Spring);
        var board=buildings.Find(Boards,P(0,0,-3.5f));
        var bench=buildings.Find(HighPass.Settle,P(3.66f,0,-1.91f));
        Test(board!=null && bench!=null && board.material==SpellLoad.Material.Wood &&
            Fire(board,P(-2.25f,2,-3.5f),P(-2.25f,0,-3.5f),heavy) && board.Broken &&
            !bench.Broken && bell.Intact,"a strip of inlaid flooring breaks away beneath the eaves");
        Restore();
        Test(board!=null && !board.Broken && board.collider.enabled,"restored larch flooring");
        int notes=bell.Notes;
        Test(Fire(bell.shell,P(0,9.21f,-4),P(0,9.21f,0),splash) && bell.Notes>notes &&
            !bell.shell.Broken,"a light hit rings the hanging bronze");
        yield return new WaitForSecondsRealtime(.29f);
        Physics.SyncTransforms();
        var mouth=bell.shell.obj.transform.TransformPoint(Vector3.up*.19f);
        Test(Abs(bell.Angle)>.024f && bell.shell.collider.Raycast(
            new Ray(mouth-Vector3.right*2,Vector3.right),out _,2.9f),
            $"swinging hitbox, angle {bell.Angle*Rad2Deg:F1}°");
        var ball=bell.tongue.obj.transform.TransformPoint(Vector3.down*.12f);
        Test(Fire(bell.tongue,ball-Vector3.right,ball,heavy) && bell.tongue.Broken && !bell.shell.Broken &&
            !bell.Toll(combat.audio,1,true),"severing the tongue silences the bell");
        Restore();
        var glass=buildings.Find(Glass,P(-4.34f,2.21f,-1.92f));
        var wall=buildings.Find(HighPass.Screen,P(-4.34f,0,-1.92f));
        bool window=Fire(glass,P(-1,2.21f,-1.92f),P(-5,2.21f,-1.92f),splash);
        Test(window && glass.Broken && wall!=null && !wall.Broken && bell.Intact,"only the amber glass falls");
        Look("Window",P(-1,2.12f,-.82f),P(-5,2.21f,-1.92f));
        Restore();
        var foot=buildings.Find(Boot,P(4.34f,0,0));
        var near=buildings.Find(Shingle,P(2.65f,5.341f,0));
        var other=buildings.Find(Shingle,P(-2.65f,5.341f,0));
        var tower=buildings.Find(Belfry);
        Test(Fire(foot,P(.43f,.17f,0),P(5,.17f,0),heavy) && foot.Broken &&
            near!=null && near.Broken && other!=null && !other.Broken && tower!=null && tower.Broken &&
            bell.shell.Broken && bell.tongue.Broken,"losing one centre post drops its roof and bell tower");
        yield return new WaitForSecondsRealtime(1.33f);
        Look("Fall",P(-3,2.68f,-16.81f),P(0,4.31f,0));
        buildings.ClearDebris();
        Physics.SyncTransforms();
        float sky=Marches.SkyCover(P(2.62f,0,0));
        Test(sky<=.375f && WalkRoute("Under the rafters",entryWalk) &&
            WalkRoute("Return to the light",new[]{FloorAt(0,8),at}) && game.Lit(Camp),
            $"clear sky and usable refuge after collapse, cover {sky:P0}");
        FieldTick();
        yield return player.Tap(Key.E);
        yield return Settle(player);
        Test(Seated && game.camp==Camp && game.level==2 && !bell.Intact && bell.shell.Broken &&
            near!=null && near.Broken,"the light still works, meditation preserves damage");
        yield return player.Tap(Key.X);
        yield return Settle(player);
        Restore();
        Test(bell.Intact && bell.Angle==0 && Marches.SkyCover(at)==1 &&
            WalkRoute("Back to the pass",entryWalk,true),"both openings, bell and shelter restored");
        Debug.Log($"Refuge check passed={ok}, walked {routeMetres:F0} m");
        Application.Quit(ok?0:1);
    }
}

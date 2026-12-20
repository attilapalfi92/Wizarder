using System.Collections;
using UnityEngine;
using static Grimoire;

public sealed partial class Courtyard
{
    IEnumerator ArtsCheck()
    {
        yield return null;
        bool ok=true;
        void Assert(bool valid,string message)
        {
            Debug.Log($"Arts {valid} {message}");
            ok&=valid;
        }
        var hunt=props.hunt;
        var target=hunt.At(3);
        var reactions=props.reactions;
        reactions.Enabled=true;
        void Stage(float range=12)
        {
            ResetCourt();
            Travel(0,-18,180);
            for(int j=0;j<hunt.Count;j++)hunt.At(j).root.gameObject.SetActive(false);
            target.root.SetPositionAndRotation(new Vector3(0,Marches.Height(0,-18-range),-18-range),Quaternion.identity);
            target.root.gameObject.SetActive(true);
            target.hp=9000;
            hunt.Animate(target,false);
            Physics.SyncTransforms();
            LookAtTarget(target.Center);
            bodyYaw=yaw;bodyPitch=pitch;
            PositionCamera();
        }
        IEnumerator Wait(float seconds,bool held=false)
        {
            float until=Time.time+seconds;
            do
            {
                CastInput(false,held,false);
                PositionCamera();
                yield return null;
            }while(Time.time<until);
        }
        void Press(int id)
        {
            Choose(id);CastInput(true,true,false);
            if(Automatic(id))CastInput(false,false,true);
        }
        void Shot(string name)=>Capture("Weave"+name,tick:false);
        var shellCapacity=battle.ShellBuffers;
        void InspectStar(bool burst)
        {
            Assert(battle.VerifyStar(burst,out var detail),detail);
            Assert(shellCapacity==battle.ShellBuffers,"Starfall buffers stayed at their initial capacity");
        }
        foreach(int id in new[]{Spring,Lance,Orbit,Razor,Brand,Rain,Thunder,Meteor})
        {
            Stage(id==Thunder?8:13);
            if(id==Meteor)FieldAllocations.Begin();
            int life=target.hp;
            if(!Automatic(id))
            {
                Press(id);CastInput(false,false,true);
                Assert(Ready && battle.Released==0,"early release "+Book[id].name);
            }
            Press(id);
            float duration=Book[id].seconds;
            yield return Wait(duration*.67f,!Automatic(id));
            Shot(id+"Gather");
            yield return Wait(duration*.43f+.071f,!Automatic(id));
            if(!Automatic(id))
            {
                Assert(Charging && Charge>=1,"held "+Book[id].name);
                CastInput(false,false,true);
            }
            yield return Wait(id switch {Meteor=>.74f,Rain=>.5f,Thunder=>.12f,Brand=>.14f,_=>.047f});
            Shot(id+"Flight");
            if(id==Meteor)InspectStar(false);
            Assert(Ready && battle.Released==1,Book[id].name+" fired exactly once");
            yield return Wait(id switch {Meteor=>.35f,Rain=>.49f,Orbit=>.26f,_=>.19f});
            Shot(id+"Impact");
            if(id==Meteor){InspectStar(true);FieldAllocations.Report();}
            yield return Wait(id==Rain?1.28f:.67f);
            Assert(target.hp<life,Book[id].name+" damage "+(life-target.hp));
            if(id==Spring || id==Lance)
                Assert(Vector3.Distance(target.Center,battle.Contact)<2,"reticle convergence");
        }
        Stage();
        Press(Spring);
        Choose(Lance);
        Assert(Selected==Spring && game.selected==Lance,"selection keeps active charge");
        Press(Lance);
        Press(Razor);
        yield return Wait(1.33f);
        Assert(Ready && battle.Released==3 && reactions.Events==2,"buffered three-school volley, reactions="+reactions.Events);
        Shot("Combo");
        Stage();
        Press(Spring);
        for(int i=0;i<5;i++)Press(Spring);
        yield return Wait(1.23f);
        Assert(battle.Released==2 && target.hp==9000-64,"bounded repeated click buffer");
        Press(Lance);Press(Razor);CancelHold();
        yield return Wait(.63f);
        Assert(Ready && battle.Released==2 && castQueue.Count==0,"evade cancels buffered clicks");
        Stage();
        craft.Set(150,160);
        Press(Spring);
        craft.Set(100,100);
        yield return Wait(.28f);
        Assert(battle.Released==1 && Ready,"speed locked at press");
        yield return Wait(.45f);
        Assert(target.hp==9000-48,"power locked through flight");
        Stage();
        var roof=GameObject.CreatePrimitive(PrimitiveType.Cube);
        roof.GetComponent<MeshRenderer>().sharedMaterial=stone;
        roof.transform.position=target.Center+Vector3.up*4;
        roof.transform.localScale=new Vector3(10,.51f,10);
        Physics.SyncTransforms();
        FieldAllocations.Begin();
        Press(Meteor);
        yield return Wait(1.24f,true);CastInput(false,false,true);
        yield return Wait(1.23f);
        Assert(battle.Contact.y>roof.transform.position.y && target.hp==9000,"roof intercepts meteor, hp="+target.hp);
        InspectStar(true);
        FieldAllocations.Report();
        Shot("Roof");roof.SetActive(false);Destroy(roof);
        for(int i=0;i<Reactions.Pairs.Length;i++)
        {
            Stage(8);
            var pair=Reactions.Pairs[i];
            int a=Studies.Paths[pair.a][0],b=Studies.Paths[pair.b][0];
            reactions.Touch(a,target.Center,1,target);
            target.root.position+=Vector3.right*1.22f;
            Physics.SyncTransforms();
            reactions.Touch(b,target.Center,1,target);
            yield return Wait(i==Reactions.Nova?.66f:.27f);
            Shot("Pair"+i);
            Assert(reactions.Events==1 && target.hp<9000,pair.title+" dealt "+(9000-target.hp));
            Assert(Reactions.Match(pair.b,pair.a)==i,"symmetric pairing "+i);
        }
        Stage();
        foreach(int id in new[]{Spring,Lance,Razor,Orbit})
        {
            Stage();
            var origin=target.Center+Vector3.forward*.13f;
            battle.Cast(id,new Ray(origin,Vector3.back),origin,1);
            yield return Wait(.28f);
            int amount=id switch {Spring=>32,Lance=>38,Razor=>27,_=>31};
            Assert(target.hp==9000-amount,$"point-blank {Book[id].name} once, damage={9000-target.hp}");
        }
        Stage();
        var behind=target.Center+Vector3.forward*.75f;
        battle.Cast(Razor,new Ray(behind,Vector3.forward),behind,1);
        yield return Wait(.25f);
        Assert(target.hp==9000,"a wind crescent never strikes behind the caster");
        Stage();
        int longest=0;
        reactions.OnReaction=(_,depth)=>longest=Mathf.Max(longest,depth);
        foreach(int id in new[]{Spring,Spring,Razor,Lance,Orbit})reactions.Touch(id,target.Center,1,target);
        Assert(reactions.Events==3 && longest==4,"four distinct schools, no self-pairing");
        yield return Wait(.27f);Shot("Four");
        Stage();
        reactions.Touch(Spring,target.Center,1,target);
        yield return Wait(Reactions.Lifetime+.09f);
        reactions.Touch(Lance,target.Center,1,target);
        Assert(reactions.Events==0 && target.hp==9000,"expired water leaves no reaction");
        Stage();
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.GetComponent<MeshRenderer>().sharedMaterial=stone;
        wall.transform.position=target.Center-Vector3.back;
        wall.transform.localScale=new Vector3(5,5,.23f);
        Physics.SyncTransforms();
        reactions.Touch(Spring,target.Center,1,target);
        reactions.Touch(Lance,target.Center-Vector3.back*2,1);
        Assert(reactions.Events==0 && target.hp==9000,"no reaction through solid cover");
        wall.SetActive(false);Destroy(wall);
        ResetCourt();
        Assert(reactions.Events==0 && battle.Active==0 && Shader.GetGlobalVector("_OrraCast").w==0,"reset retires all marks, lights and shots");
        Debug.Log($"Arts check passed={ok}");
        Application.Quit(ok?0:1);
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static UnityEngine.TextAnchor;
using static InkUI;

// A meditation has one commit point, when Aurel settles on the ground.
// The field clock stays stopped in the book and through the return to
// standing. Reversing the transition early grants nothing.
public sealed partial class Courtyard
{
    enum RestPose { Standing, SittingDown, Lotus, Rising }
    RestPose restPose;
    bool Meditating=>restPose!=RestPose.Standing;
    bool Seated=>restPose==RestPose.Lotus;
    int restCamp=-1,studyAfterRest=-1,beforeLevel;
    Camera restCamera;
    Vector3 approach;
    Quaternion startView;
    float originalLens,restAngle,restTime;
    const float SeatTime=2.3f;
    static readonly Rect restBook=new(803,443,327,52),rise=new(803,507,327,45);
    const int SeatMask=Physics.DefaultRaycastLayers & ~(1<<12);
    bool StableSeat=>combat.Dodge<=0 && Physics.Raycast(Player+Vector3.up*.26f,Vector3.down,
        out var ground,.57f,SeatMask,QueryTriggerInteraction.Ignore) && ground.normal.y>.79f &&
        (!ground.rigidbody || ground.rigidbody.isKinematic || ground.rigidbody.IsSleeping());

    void BeginMeditation(int camp=-1,int study=-1)
    {
        if(Meditating || game.practice || combat.Dead || restoring)return;
        if(!CanTravel || !StableSeat)
        {
            if(Paused)SetPanel(Overlay.Field);
            Tell(InBattle?"Leave combat to meditate":"Find steady ground to meditate");
            return;
        }
        if(hearths.Near>=0 && hearths.Near<Marches.Hearths.Length && game.Lit(hearths.Near))
            camp=hearths.Near;
        restCamp=camp;studyAfterRest=study;
        restTime=0;beforeLevel=game.level;
        restCamera=GetComponent<Camera>();
        approach=transform.position-Player;
        startView=transform.rotation;
        originalLens=restCamera.fieldOfView;
        restAngle=ChooseAngle();
        restPose=RestPose.SittingDown;
        returnHeld=0;
        ClearEffects();
        SetPanel(Overlay.Meditation);
        Time.timeScale=0;
        mage.Evade=mage.Flinch=0;
        mage.InspectLids(0);
        Chime(.65f);
        PoseAtRest(0);
    }

    float ChooseAngle()
    {
        // Prefer the front, but find a clear opening in narrow passages.
        float best=bodyYaw+22,score=-100;
        foreach(int turn in new[]{22,-22,49,-49,80,-80,128,-128,180})
        {
            var dir=Quaternion.Euler(-10,bodyYaw+turn,0)*Vector3.forward;
            float free=Physics.SphereCast(Player+Vector3.up*.6f,.17f,dir,out var wall,2.4f,
                SeatMask,QueryTriggerInteraction.Ignore)?wall.distance:2.4f;
            float next=free-Abs(turn)*.002f;
            if(next<=score)continue;
            best=bodyYaw+turn;score=next;
            if(free>=2.34f)break;
        }
        return best;
    }
    void PoseAtRest(float dt)
    {
        float t=SmoothStep(0,1,restTime);
        var focus=Vector3.up*Lerp(1.56f,.506f,t);
        float angle=LerpAngle(Atan2(approach.x,approach.z)*Rad2Deg,restAngle,t);
        var radial=Quaternion.Euler(0,angle,0)*Vector3.forward;
        float reach=Lerp(new Vector2(approach.x,approach.z).magnitude,2.29f,t);
        var offset=radial*reach+Vector3.up*(Lerp(approach.y,.98f,t)-focus.y);
        float span=offset.magnitude;
        var ray=offset.normalized;
        if(Physics.SphereCast(Player+focus,.158f,ray,out var wall,span,SeatMask,QueryTriggerInteraction.Ignore))
            span=Max(.15f,wall.distance-.056f);
        transform.position=Player+focus+ray*span;
        var pose=Quaternion.LookRotation(-ray);
        float desired=2*Atan(.923f/Max(.33f,span))*Rad2Deg;
        restCamera.fieldOfView=Lerp(originalLens,Clamp(desired,38,84),t);
        float slide=Atan(Tan(restCamera.fieldOfView*.5f*Deg2Rad)*Min(1.8f,restCamera.aspect)*.277f)*Rad2Deg;
        transform.rotation=Quaternion.Slerp(startView,pose*Quaternion.Euler(0,slide,0),Min(1,t*2));
        mage.Meditation=restTime;
        mage.Advance(Vector3.zero,bodyYaw,dt,true);
        mage.Pose(Player,bodyYaw,0,10,true,game.selected,0,transform);
        // Rotation continues while the field is stopped. Keep the flame
        // facing the resting camera throughout the descent and rise.
        if(hearths.Near>=0)hearths.Tick(Player,game);
    }

    void CompleteMeditation()
    {
        restPose=RestPose.Lotus;
        if(restCamp>=0 && game.Lit(restCamp))game.camp=restCamp;
        int levels=game.Meditate();
        var hunt=props.hunt;
        hunt.PlayerLevel=game.level;
        hunt.Reset();
        // Common monsters return. Keep permanent victories, unsealed
        // doors, pickups and destroyed scenery wherever the player sits.
        hunt.RestoreVictories(game);
        combat.Reset();
        combat.Bless();
        target=null;
        comboAt=xpAt=lastCombat=hitAt=noticeAt=levelAt=-50;
        hunt.Tick(Player,null,0);
        Physics.SyncTransforms();
        FindGoal();
        SaveNow();
        var bell=props.buildings.refugeBell;
        if(restCamp!=HighPass.Camp || !bell || !bell.Toll(combat.audio,1.18f,true))
            Chime(levels>0?1.51f:.89f);
        if(studyAfterRest>=0)SetPanel(Overlay.Studies);
    }

    void ReadMeditation(Keyboard keys,Vector2 point,bool press,bool confirm,bool back)
    {
        if(keys.xKey.wasPressedThisFrame || back || Seated && press && rise.Contains(point))
            restPose=RestPose.Rising;
        if(Seated && (confirm || keys.gKey.wasPressedThisFrame || press && restBook.Contains(point)))
        {
            SetPanel(Overlay.Studies);return;
        }
        float dt=Min(.09f,Time.unscaledDeltaTime);
        restTime=MoveTowards(restTime,restPose==RestPose.Rising?0:1,dt/SeatTime);
        PoseAtRest(dt);
        if(restTime==1 && restPose==RestPose.SittingDown)CompleteMeditation();
        if(restTime>0 || restPose!=RestPose.Rising)return;
        restPose=RestPose.Standing;
        studyAfterRest=-1;
        restCamera.fieldOfView=originalLens;
        mage.Meditation=0;
        if(game.level>beforeLevel)levelAt=Time.time;
        SetPanel(Overlay.Field);
    }

    void DrawMeditation()
    {
        if(!Seated)
        {
            string action=restPose==RestPose.Rising?"Returning to the road":"Meditation     /     Esc    Cancel";
            Image(new(370,639,460,49),ui.pen.band,A(Void,.89f));
            ui.Type(379,646,442,action,18,Paper,MiddleCenter,true,true);
            return;
        }
        ui.Sheet(new(772,150,389,435));
        const float x=797,w=339;
        ui.Type(x,174,w,"Meditation",33,Paper,MiddleCenter,true);
        ui.Rule(new(966,231),293,Copper);
        string level=game.level==beforeLevel?"Level "+game.level:$"Level   {beforeLevel}   →   {game.level}";
        ui.Type(x,248,w,level,25,Gold,MiddleCenter,true);
        string points=game.Free==1?"1 study point":game.Free+" study points";
        ui.Type(x,293,w,points+" available",17,Paper,MiddleCenter);
        Box(811,337,311,4,A(Copper,.36f));
        Box(811,337,311*(game.Mastered?1:Clamp01(game.xp/(float)game.ToNext)),4,Gold);
        string xp=game.Mastered?"All levels attained":$"{game.xp}   /   {game.ToNext} XP";
        ui.Type(x,349,w,xp,15,Muted,MiddleCenter);
        ui.Type(x,393,w,"Health restored   ·   Foes have returned",16,Glow,MiddleCenter);
        ui.Button(restBook,"G    Study the Grimoire",true,true,Gold,18);
        ui.Button(rise,"X    Stand up");
    }
}

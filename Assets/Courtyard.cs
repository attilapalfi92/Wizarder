using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public sealed class Courtyard : MonoBehaviour
{
    readonly List<Stone> pieces = new();
    readonly Breakables props=new();
    Paving paving;
    Material stone;
    CharacterController walker;
    Veil veil;
    float yaw, pitch;
    Cleave spell;
    Pyre pyre;
    bool fire;
    bool Charging=>pyre.Charging || spell.Charging;
    bool Ready=>pyre.Ready && spell.Ready;
    float Charge=>fire?pyre.Charge:spell.Charge;
    bool testing;
    GUIStyle label;

    void Start()
    {
        testing = System.Array.Exists(System.Environment.GetCommandLineArgs(), s => s == "-veilTest");
        var camera = GetComponent<Camera>();
        camera.GetUniversalAdditionalCameraData().requiresColorTexture=true;
        camera.fieldOfView=61;
        camera.nearClipPlane=.045f;
        camera.farClipPlane=480;
        var cull=new float[32];
        cull[8]=42; cull[9]=85; cull[10]=26;
        camera.layerCullDistances=cull;
        camera.clearFlags=CameraClearFlags.SolidColor;
        stone=new Material(Resources.Load<Shader>("Close"));
        void Surface(string slot,string id)
        {
            foreach(string map in new[]{"diff","nor_gl","arm"})
                Shader.SetGlobalTexture("_"+slot+"_"+map, Resources.Load<Texture2D>($"Stonework/{id}_{map}_2k"));
        }
        Surface("Road","cobblestone_pavement");
        Surface("Wall","medieval_blocks_02");
        Surface("Rock","dark_rock");
        var moon=FindFirstObjectByType<Light>();
        moon.transform.rotation=Quaternion.LookRotation(new Vector3(-.38f,-.77f,-1));
        moon.shadows=LightShadows.Soft;
        moon.shadowBias=.3f;
        moon.shadowNormalBias=.45f;
        new Masonry().Construct(stone,props);
        paving=new Paving(stone);
        var sky=GameObject.CreatePrimitive(PrimitiveType.Cube);
        sky.name="Moon and cloud";
        Destroy(sky.GetComponent<Collider>());
        sky.transform.SetParent(transform,false);
        sky.transform.localScale=Vector3.one*500;
        var skyMat=new Material(stone);
        skyMat.SetFloat("_Sky",1);
        skyMat.SetFloat("_Cull",1);
        sky.GetComponent<MeshRenderer>().sharedMaterial=skyMat;
        sky.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        walker=new GameObject("Walker").AddComponent<CharacterController>();
        walker.height=1.78f;
        walker.radius=.29f;
        walker.center=Vector3.up*.9f;
        walker.stepOffset=.22f;
        veil=new Veil(transform,props);
        pyre=new Pyre(transform,props,paving,pieces);
        spell=new Cleave(props,paving,pieces,veil,transform);
        ResetCourt();
        if(System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-veilBench"))
        {
            testing=true;
            StartCoroutine(Benchmark(camera));
        }
        else if(testing) StartCoroutine(Check());
        else Cursor.lockState=CursorLockMode.Locked;
    }

    void ResetCourt()
    {
        spell.Clear();
        pyre.Clear();
        props.Reset();
        paving.Reset();
        foreach(var part in pieces) part.Remove();
        pieces.Clear();
        pieces.Add(Stone.Create(stone));
        walker.enabled=false;
        walker.transform.position=new Vector3(0,.02f,-6.35f);
        walker.enabled=true;
        yaw=0; pitch=-3.6f;
        PositionCamera();
        Physics.SyncTransforms();
    }

    void PositionCamera()
    {
        transform.position=walker.transform.position+Vector3.up*1.6f;
        transform.rotation=Quaternion.Euler(pitch-spell.Kick-pyre.Kick,yaw,0);
    }

    void Update()
    {
        if(testing) return;
        var keys=Keyboard.current;
        var mouse=Mouse.current;
        if(keys==null || mouse==null) return;
        if(keys.escapeKey.wasPressedThisFrame)
        {
            if(Charging) {spell.Clear();pyre.Clear();}
            Cursor.lockState=CursorLockMode.None;
            if(!Application.isEditor) Application.Quit();
            return;
        }
        if(Cursor.lockState!=CursorLockMode.Locked)
        {
            if(mouse.leftButton.wasPressedThisFrame) Cursor.lockState=CursorLockMode.Locked;
            return;
        }
        if(keys.rKey.wasPressedThisFrame) ResetCourt();
        if(keys.f1Key.wasPressedThisFrame) UniversalRenderPipeline.asset.renderScale=.667f;
        if(keys.f2Key.wasPressedThisFrame) UniversalRenderPipeline.asset.renderScale=.8333f;
        if(keys.f3Key.wasPressedThisFrame) UniversalRenderPipeline.asset.renderScale=1;
        var delta=mouse.delta.ReadValue();
        yaw+=delta.x*.105f;
        pitch=Mathf.Clamp(pitch-delta.y*.105f,-76,78);
        var move=new Vector3((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0),0,
            (keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0));
        walker.SimpleMove(Quaternion.Euler(0,yaw,0)*move.normalized*(keys.leftShiftKey.isPressed?9f:3.9f));
        PositionCamera();
        if(Ready)
        {
            if(keys.digit1Key.wasPressedThisFrame) fire=false;
            if(keys.digit2Key.wasPressedThisFrame) fire=true;
            if(mouse.scroll.y.ReadValue()!=0) fire=!fire;
            if(mouse.leftButton.wasPressedThisFrame)
            {
                if(fire) pyre.Begin(); else spell.Begin();
            }
        }
        if(mouse.leftButton.wasReleasedThisFrame)
        {
            if(fire) pyre.Release(); else spell.Release();
        }
    }

    void LateUpdate() { spell.Tick(); pyre.Tick(); }
    void OnDisable() { spell?.Clear(); pyre?.Clear(); }
    void OnApplicationFocus(bool focused)
    {
        if(!focused && !testing && spell!=null && Charging) { spell.Clear(); pyre.Clear(); }
    }

    void OnGUI()
    {
        float s=Mathf.Max(.8f, Screen.height/900f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float w=Screen.width/s, h=Screen.height/s;
        GUI.color=Ready || Charging ? new Color(1,.94f,.83f) : new Color(.47f,.4f,.35f);
        void Line(float x,float y,float width,float height) =>
            GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
        Line(w/2-12,h/2-1,8,2); Line(w/2+4,h/2-1,8,2);
        Line(w/2-1,h/2-1,2,2);
        label??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter};
        GUI.color=new Color(.01f,.02f,.04f,.64f);
        Line(w/2-325,h-82,650,64);
        GUI.color=new Color(.94f,.82f,.62f);
        if(Charging) Line(w/2-Charge*120,h-52,Charge*240,2);
        if(transform.position.z>-8 && Time.time<15)
            GUI.Label(new Rect(0,h-113,w,28),"The Marches   /   Exit through the south gate behind you",label);
        label.fontSize=17;
        GUI.Label(new Rect(0,h-80,w,30),(fire?"Cinder Halo":"Reality Fracture")+(Charge>=1?"   /   Release to cast":""),label);
        label.fontSize=14;
        GUI.color=new Color(.89f,.88f,.81f);
        GUI.Label(new Rect(0,h-52,w,30),"1 / 2   Spell   |   LMB   Hold and release   |   WASD   Move   |   Shift   Run   |   R   Reset   |   Esc   Exit",label);
    }

    // Delay PNG compression until after impact to avoid skipping the passing wave.
    Texture2D delayedFrame;
    string delayedPath;
    void Capture(string name,bool delay=false)
    {
        spell.Tick(); pyre.Tick();
        var cam=GetComponent<Camera>();
        var rt=RenderTexture.GetTemporary(1920,1200,24);
        var old=RenderTexture.active;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var frame=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
        frame.Apply();
        var folder=System.IO.Path.GetFullPath(Application.dataPath+"/../../../Logs");
        System.IO.Directory.CreateDirectory(folder);
        string path=System.IO.Path.Combine(folder,name+".png");
        if(delay)
        {
            delayedFrame=frame;
            delayedPath=path;
        }
        else
        {
            System.IO.File.WriteAllBytes(path,frame.EncodeToPNG());
            Destroy(frame);
        }
        cam.targetTexture=null;
        RenderTexture.active=old;
        RenderTexture.ReleaseTemporary(rt);
    }

    // Batch players have no swap chain. Render explicitly and wait for the GPU
    // at the end of each sample to include outstanding work in the timing.
    IEnumerator Benchmark(Camera cam)
    {
        var rt=RenderTexture.GetTemporary(1920,1200,24);
        var sync=new Texture2D(1,1);
        cam.enabled=false;
        cam.targetTexture=rt;
        QualitySettings.vSyncCount=0;
        foreach(float scale in new[]{1f,.8333f,.667f})
        {
            UniversalRenderPipeline.asset.renderScale=scale;
            ResetCourt();
            for(int i=0;i<16;i++){ cam.Render(); yield return null; }
            var timer=System.Diagnostics.Stopwatch.StartNew();
            int frames=0;
            for(int cycle=0;cycle<3;cycle++)
            {
                if(cycle==1)
                {
                    ResetCourt();
                    walker.enabled=false;
                    walker.transform.position=new Vector3(3,Marches.Height(3,-44),-44);
                    walker.enabled=true;
                }
                if(cycle==2) {ResetCourt();pyre.Begin();}
                else spell.Begin();
                float start=Time.unscaledTime;
                while(cycle==2?Time.unscaledTime-start<2.5f:spell.Charging || spell.Age<.9f)
                {
                    if(spell.Charging && Time.unscaledTime-start>=.95f) spell.Release();
                    if(pyre.Charging && Time.unscaledTime-start>=.95f) pyre.Release();
                    yaw=cycle==2?0:(cycle==0?4:148)+6*Mathf.Sin(frames*Mathf.PI/25);
                    PositionCamera();
                    yield return null;
                    cam.Render();
                    frames++;
                }
            }
            RenderTexture.active=rt;
            sync.ReadPixels(new Rect(0,0,1,1),0,0);
            RenderTexture.active=null;
            timer.Stop();
            Debug.Log($"Courtyard benchmark: scale {scale:F3}, {frames / timer.Elapsed.TotalSeconds:F1} fps, {timer.Elapsed.TotalMilliseconds/frames:F2} ms/frame");
        }
        cam.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);
        Application.Quit();
    }

    IEnumerator Check()
    {
        yield return new WaitForSeconds(1);
        Capture("Before");
        yield return new WaitForSeconds(.3f);
        spell.Begin();
        spell.Release();
        bool gate=spell.Ready;
        spell.Begin();
        yield return new WaitForSecondsRealtime(.28f);
        spell.Release();
        gate &= spell.Ready;
        yield return new WaitForSecondsRealtime(.85f);
        gate &= pieces.Count==1;
        spell.Begin();
        yield return new WaitForSecondsRealtime(.72f);
        Capture("Charge");
        yield return new WaitForSecondsRealtime(.72f);
        gate &= spell.Charge==1 && pieces.Count==1;
        Capture("Held");
        spell.Release();
        gate &= pieces.Count==1 && !spell.Ready;
        while(spell.Age<.21f) yield return null;
        Capture("RealityFracture",true);
        while(pieces.Count==1 && spell.Age<1) yield return null;
        gate &= pieces.Count==2 && pieces[1].body.isKinematic;
        yield return new WaitForSecondsRealtime(.085f);
        Capture("Slice");
        System.IO.File.WriteAllBytes(delayedPath,delayedFrame.EncodeToPNG());
        Destroy(delayedFrame);
        yield return new WaitForSecondsRealtime(.5f);
        gate &= pieces.Count==2 && !pieces[1].body.isKinematic && Time.timeScale==1;
        yield return new WaitForSeconds(2);
        bool split=pieces.Count==2 && pieces[1].body.worldCenterOfMass.x>1;
        Capture("After");
        yield return new WaitForSeconds(.4f);
        transform.LookAt(pieces[pieces.Count-1].body.worldCenterOfMass);
        spell.Begin();
        yield return new WaitForSecondsRealtime(.7f);
        spell.Release();
        yield return new WaitForSeconds(.75f);
        bool recut=pieces.Count>=3;
        ResetCourt();
        bool restored=pieces.Count==1 && Physics.Raycast(transform.position,transform.forward,out var hit,9)
            && hit.rigidbody==pieces[0].body;
        bool objects=true;
        foreach(string name in new[]{"Gaslight","Sentinel","Plinth","Lion","Tree","Moss","Lantern","Barrel"})
        {
            ResetCourt();
            var target=props.Find(name);
            var sentinel=props.Find("Sentinel");
            var center=target.box.bounds.center;
            if(name=="Tree") center.y=1.22f;
            var start=center-Vector3.forward*5;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            int hits=props.Strike(start,Vector3.forward,Vector3.right,center.y,Vector3.right*3+Vector3.up*1.5f);
            timer.Stop();
            bool ok=hits>0 && !target.obj.activeSelf;
            if(name=="Gaslight") ok &= props.Gas[0].w==0;
            if(name=="Plinth") ok &= !sentinel.obj.activeSelf;
            objects &= ok;
            Debug.Log($"Courtyard check {name}: {ok}, {hits} hits in {timer.Elapsed.TotalMilliseconds:F1} ms");
            yield return new WaitForSeconds(.23f);
            if(name=="Sentinel" || name=="Gaslight" || name=="Tree") Capture("Broken"+name);
        }
        ResetCourt();
        int ground=paving.Break(new Vector3(0,0,-3),Vector3.forward);
        yield return new WaitForSeconds(.25f);
        transform.LookAt(new Vector3(0,0,-3));
        Capture("Ground");
        bool pavingOk=ground>0 && props.Gas[0].w>0;
        ResetCourt();
        spell.Begin();
        yield return new WaitForSecondsRealtime(.7f);
        spell.Release();
        yield return new WaitForSecondsRealtime(.12f);
        ResetCourt();
        yield return new WaitForSecondsRealtime(.88f);
        restored &= pieces.Count==1 && spell.Ready && Time.timeScale==1;
        bool corridor=Breakables.InPath(new Vector3(0,0,29),Vector3.zero,Vector3.forward,Vector3.right)
            && !Breakables.InPath(new Vector3(2.1f,0,8),Vector3.zero,Vector3.forward,Vector3.right);
        for(int i=0;i<110;i++) walker.Move(new Vector3(0,-.04f,-.13f));
        bool fields=walker.transform.position.z< -20 && walker.transform.position.y> -1;
        Debug.Log($"Marches exit {walker.transform.position} {fields}");
        yaw=180; pitch=2; PositionCamera(); Capture("Road");
        void View(string name,float x,float z,float angle,float tilt)
        {
            transform.SetPositionAndRotation(new Vector3(x,Marches.Height(x,z)+1.65f,z),Quaternion.Euler(tilt,angle,0));
            Capture(name);
        }
        View("Ash",3,-44,148,2);
        View("Hollow",-33,-49,180,4);
        View("Bark",43,-89,180,0);
        View("Arcades",43,-79-Mathf.Sin(43*.07f)*7,175,-4);
        View("Camp",1,-12,145,12);
        ResetCourt();
        pyre.Begin(); pyre.Release();
        bool fireOk=pyre.Ready && !pyre.Flying;
        pyre.Begin();
        yield return new WaitForSecondsRealtime(.7f);
        Capture("Kindle");
        yield return null;
        yield return null;
        pyre.Release();
        fireOk &= pyre.Flying && pieces.Count==1;
        yield return new WaitForSecondsRealtime(.14f);
        Capture("Disc",true);
        yield return new WaitForSecondsRealtime(.3f);
        Capture("Burst");
        System.IO.File.WriteAllBytes(delayedPath,delayedFrame.EncodeToPNG());
        Destroy(delayedFrame);
        fireOk &= !pyre.Flying && pieces.Count==2;
        ResetCourt();
        var coffer=props.Find("Coffer");
        transform.position=new Vector3(0,1.6f,-13);
        transform.LookAt(coffer.box.bounds.center);
        pyre.Begin();
        yield return new WaitForSecondsRealtime(.7f);
        pyre.Release();
        yield return new WaitForSecondsRealtime(.55f);
        Capture("CampFire");
        fireOk &= !coffer.obj.activeSelf;
        ResetCourt();
        fireOk &= coffer.obj.activeSelf && pyre.Ready;
        View("Daylight",3,-44,148,-4);
        pyre.Begin();
        yield return new WaitForSecondsRealtime(.74f);
        pyre.Release();
        yield return new WaitForSecondsRealtime(.42f);
        Capture("Flight");
        fireOk &= pyre.Flying;
        ResetCourt();
        fireOk &= !pyre.Flying && pyre.Ready;
        Debug.Log($"Veil test: pyre={fireOk}, fields={fields}, gate={gate}, split={split}, recut={recut}, reset={restored}, objects={objects}, paving={pavingOk}, corridor={corridor}");
        Application.Quit(fireOk && fields && gate && split && recut && restored && objects && pavingOk && corridor ? 0 : 1);
    }
}

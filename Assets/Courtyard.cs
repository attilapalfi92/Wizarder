using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public sealed class Courtyard : MonoBehaviour
{
    readonly List<Stone> pieces = new();
    Material stone;
    CharacterController walker;
    Veil veil;
    float yaw, pitch, ready, shake;
    bool testing;
    GUIStyle label;

    void Start()
    {
        testing = System.Array.Exists(System.Environment.GetCommandLineArgs(), s => s == "-veilTest");
        var camera = GetComponent<Camera>();
        camera.fieldOfView=61;
        camera.nearClipPlane=.045f;
        camera.farClipPlane=155;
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
        new Masonry().Construct(stone);
        var sky=GameObject.CreatePrimitive(PrimitiveType.Cube);
        sky.name="Moon and cloud";
        Destroy(sky.GetComponent<Collider>());
        sky.transform.localScale=Vector3.one*130;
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
        veil=new Veil(transform);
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
        veil.Clear();
        foreach(var part in pieces) part.Remove();
        pieces.Clear();
        pieces.Add(Stone.Create(stone));
        walker.enabled=false;
        walker.transform.position=new Vector3(0,.02f,-6.35f);
        walker.enabled=true;
        yaw=0; pitch=-3.6f; ready=shake=0;
        PositionCamera();
        Physics.SyncTransforms();
    }

    void PositionCamera()
    {
        transform.position=walker.transform.position+Vector3.up*1.6f;
        transform.rotation=Quaternion.Euler(pitch+shake*Mathf.Sin(Time.time*95),yaw,0);
    }

    void Update()
    {
        if(testing) return;
        var keys=Keyboard.current;
        var mouse=Mouse.current;
        if(keys==null || mouse==null) return;
        if(keys.escapeKey.wasPressedThisFrame)
        {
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
        walker.SimpleMove(Quaternion.Euler(0,yaw,0)*move.normalized*3.9f);
        shake=Mathf.MoveTowards(shake,0,Time.deltaTime*4);
        PositionCamera();
        if(mouse.leftButton.wasPressedThisFrame && Time.time>=ready) Cast();
    }

    void LateUpdate() => veil.Draw();

    void Cast()
    {
        ready=Time.time+.52f;
        var origin=transform.position;
        var aim=transform.forward;
        Vector3 point=origin+aim*5;
        if(Physics.Raycast(origin,aim,out var hit,17)) point=hit.point;
        var plane=new Plane(Vector3.up,point);
        var right=transform.right;
        var forward=Vector3.Cross(right,Vector3.up);
        bool connected=false;
        // A single horizontal cut can intersect several separated fragments.
        for(int i=pieces.Count-1;i>=0 && pieces.Count<32;i--)
        {
            var part=pieces[i];
            var offset=part.body.worldCenterOfMass-origin;
            float depth=Vector3.Dot(offset,forward);
            if(depth<0 || depth>17 || Mathf.Abs(Vector3.Dot(offset,right))>4.6f) continue;
            if(!part.Split(plane,right*3.5f+Vector3.up*2.15f+forward*1.1f,pieces)) continue;
            pieces.RemoveAt(i);
            connected=true;
        }
        shake=connected ? .55f : .15f;
        veil.Sweep(point,connected);
    }

    void OnGUI()
    {
        float s=Mathf.Max(.8f, Screen.height/900f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float w=Screen.width/s, h=Screen.height/s;
        GUI.color=Time.time>=ready ? new Color(.86f,.98f,1) : new Color(.43f,.63f,.76f);
        void Line(float x,float y,float width,float height) =>
            GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
        Line(w/2-12,h/2-1,8,2); Line(w/2+4,h/2-1,8,2);
        Line(w/2-1,h/2-1,2,2);
        label??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter};
        GUI.color=new Color(.01f,.02f,.04f,.64f);
        Line(w/2-257,h-82,514,64);
        GUI.color=new Color(.76f,.93f,1);
        label.fontSize=17;
        GUI.Label(new Rect(0,h-80,w,30),"V E I L C L E A V E",label);
        label.fontSize=14;
        GUI.color=new Color(.89f,.88f,.81f);
        GUI.Label(new Rect(0,h-52,w,30),"LMB   Slice       /       WASD   Move       /       R   Reset       /       Esc   Exit",label);
    }

    void Capture(string name)
    {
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
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,name+".png"),frame.EncodeToPNG());
        Destroy(frame);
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
            const int frames=100;
            for(int i=0;i<frames;i++)
            {
                if(i==25 || i==75) Cast();
                if(i==50) ResetCourt();
                yaw=8*Mathf.Sin(i*Mathf.PI/25);
                PositionCamera();
                yield return null;
                cam.Render();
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
        Cast();
        yield return new WaitForSeconds(.07f);
        Capture("Slice");
        yield return new WaitForSeconds(2);
        bool split=pieces.Count==2 && pieces[1].body.worldCenterOfMass.x>1;
        Capture("After");
        yield return new WaitForSeconds(.4f);
        transform.LookAt(pieces[pieces.Count-1].body.worldCenterOfMass);
        Cast();
        yield return new WaitForSeconds(.75f);
        bool recut=pieces.Count>=3;
        ResetCourt();
        bool restored=pieces.Count==1 && Physics.Raycast(transform.position,transform.forward,out var hit,9)
            && hit.rigidbody==pieces[0].body;
        Debug.Log($"Veil test: split={split}, recut={recut}, reset={restored}");
        Application.Quit(split && recut && restored ? 0 : 1);
    }
}


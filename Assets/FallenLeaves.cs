using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Fold each blade along its rib and let it turn in all three axes.
// One small mesh and a single world-space emitter serve the whole map.
internal sealed class FallenLeaves
{
    readonly ParticleSystem leaf;
    internal FallenLeaves()
    {
        var blades=new GameObject("Tumbling leaves");
        leaf=blades.AddComponent<ParticleSystem>();
        leaf.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=leaf.main;
        main.maxParticles=208;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.gravityModifier=.36f;
        main.startSize3D=main.startRotation3D=true;
        var emission=leaf.emission;emission.enabled=false;
        var shape=leaf.shape;shape.enabled=false;
        var spin=leaf.rotationOverLifetime;
        spin.enabled=spin.separateAxes=true;
        spin.x=new ParticleSystem.MinMaxCurve(-3.6f,5.7f);
        spin.y=new ParticleSystem.MinMaxCurve(2.1f,8.4f);
        spin.z=new ParticleSystem.MinMaxCurve(-4.1f,5.3f);
        var drag=leaf.limitVelocityOverLifetime;
        drag.enabled=true;
        drag.limit=3.49f;
        drag.dampen=.17f;
        var fade=leaf.colorOverLifetime;
        fade.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.45f,.74f),new GradientAlphaKey(0,1)});
        fade.color=gradient;
        var r=blades.GetComponent<ParticleSystemRenderer>();
        r.renderMode=ParticleSystemRenderMode.Mesh;
        r.alignment=ParticleSystemRenderSpace.World;
        r.mesh=Blade();
        r.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{
            ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Normal,
            ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});
        r.sharedMaterial=new Material(Resources.Load<Shader>("FallingLeaf"));
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;
        leaf.Play();
    }

    static Mesh Blade()
    {
        const int n=16;
        var v=new Vector3[(n+1)*3];
        var uv=new Vector2[v.Length];
        var index=new int[n*12];
        for(int j=0;j<=n;j++)
        {
            float u=(float)j/n;
            float arc=Max(0,Sin(PI*Clamp01((u-.075f)/.925f)));
            float w=.011f+Pow(arc,.774f)*(.49f-.11f*u)*(j%2==1?.913f:1);
            for(int side=-1;side<=1;side++)
            {
                int k=j*3+side+1;
                v[k]=new(u-.5f,side*w+.102f*arc,.077f*Sin(u*5.91f)+
                    Abs(side)*w*(.15f+side*(.23f*u-.083f)));
                uv[k]=new(u,side);
                if(j==n || side==1)continue;
                int p=j*12+(side+1)*6;
                index[p]=k;index[p+1]=k+3;index[p+2]=k+4;
                index[p+3]=k;index[p+4]=k+4;index[p+5]=k+1;
            }
        }
        var mesh=new Mesh{name="Ash blade",vertices=v,uv=uv,triangles=index};
        mesh.RecalculateNormals();
        return mesh;
    }
    internal void Emit(Vector3 p,Vector3 speed,float width,Color tint,float duration,float seed)
    {
        leaf.Emit(new ParticleSystem.EmitParams{
            position=p,velocity=speed,startLifetime=duration,startColor=tint,
            rotation3D=new Vector3(seed*67,seed*121,seed*47),
            startSize3D=new Vector3(width*(1.89f+.31f*Cos(seed)),width,2.2f*width)
        },1);
    }
    internal void Clear()=>leaf.Clear();
}

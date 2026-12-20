using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class SpellMesh
{
    internal Mesh CheckMesh=>mesh;
    internal (int vertices,int coordinates,int colours,int triangles) Buffers=>
        (points.Capacity,uv.Capacity,colors.Capacity,indices.Capacity/3);
}

// Run only during the live -artsCheck. Compare the submitted mesh with the
// original explicit per-quad equation on the first and repeated Starfall.
internal sealed partial class BattleSpells
{
    internal (int,int,int,int) ShellBuffers=>skin.Buffers;
    internal bool VerifyStar(bool debris,out string why)
    {
        var cast=shots.Find(s=>s.live && s.art==Grimoire.Meteor);
        why="Starfall at wrong phase";
        if(cast==null || cast.Ended!=debris)return false;
        const int stride=41,rows=25,perShell=(rows+1)*stride;
        int pieces=debris?13:1;
        var mesh=skin.CheckMesh;
        var vertices=mesh.vertices;
        var colors=mesh.colors;
        var indices=mesh.triangles;
        var uv=new List<Vector3>(vertices.Length);
        mesh.GetUVs(0,uv);
        why=$"Starfall shells {pieces}, {vertices.Length} vertices, {indices.Length/3} triangles";
        if(vertices.Length!=pieces*perShell || colors.Length!=vertices.Length ||
            uv.Count!=vertices.Length || indices.Length!=pieces*6000)return false;
        float error=0;
        int id=0,face=0;
        for(int part=0;part<pieces;part++)
        {
            Vector3 centre,axis;
            float spin,length,width,fade;
            if(debris)
            {
                int seed=part*16;
                float t=cast.After,q=Fraction(seed);
                var velocity=Circle(seed*2.4f)*(1.26f+q*9.77f)+Up*(3.37f+6.41f*Fraction(seed*19));
                axis=velocity.normalized;
                centre=cast.at+Up*.37f+(velocity*t-Up*(6.7f*t*t));
                fade=1-SmoothStep(0,1,t*.51f);
                length=(.07f+.12f*q)*fade;
                width=.129f*fade;
                spin=seed+t*4;
            }
            else
            {
                float t=cast.age/FallTime;
                axis=Quaternion.AngleAxis(t*113,Side(cast.dir))*cast.dir;
                centre=Vector3.Lerp(cast.start,cast.at,t*(.28f+.72f*t));
                length=1.72f;width=1.56f;spin=cast.age;fade=1;
            }
            var x=Side(axis);
            var y=Vector3.Cross(axis,x);
            for(int j=0;j<=rows;j++)
            for(int k=0;k<stride;k++,id++)
            {
                float u=k/40f,v=j/25f;
                float a=Tau*u+spin*1.46f;
                float r=width*Max(.001f,Sin(PI*v));
                float warp=.18f*Cos(3*u*Tau+7*v)+.11f*Sin(7*u*Tau+21*v)+.059f*Cos(11*u*Tau-37*v);
                var expected=centre+axis*(Cos(PI*v)*length)+(x*Cos(a)+y*Sin(a))*r*(1+warp);
                error=Max(error,(expected-vertices[id]).sqrMagnitude);
                if((uv[id]-new Vector3(u,v,3)).sqrMagnitude>1e-11f ||
                    colors[id]!=new Color(1,1,1,fade))return false;
                if(j==0 || k==0)continue;
                if(indices[face++]!=id-stride-1 || indices[face++]!=id-stride || indices[face++]!=id-1 ||
                    indices[face++]!=id-stride || indices[face++]!=id || indices[face++]!=id-1)return false;
            }
        }
        why+=$", largest deviation {1000*Sqrt(error):F4} mm, seams, colour and winding intact";
        return error<.0001f*.0001f && face==indices.Length;
    }
}

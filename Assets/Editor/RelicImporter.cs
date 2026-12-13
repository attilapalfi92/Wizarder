using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

// Static little-endian meshes, packed offline from glTF. Unity handles all
// vertex optimization at import time, without a runtime glTF dependency.
[ScriptedImporter(1,"wmesh")]
public sealed class RelicImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext ctx)
    {
        using var input = new BinaryReader(File.OpenRead(ctx.assetPath));
        int count=input.ReadInt32(), length=input.ReadInt32();
        if (count<=0 || length<=0 || length%3!=0 || input.BaseStream.Length!=8L+36L*count+4L*length)
            throw new InvalidDataException("Invalid wmesh dimensions");
        var positions=new Vector3[count];
        var normals=new Vector3[count];
        var uv=new Vector2[count];
        var tags=new Vector2[count];
        var colors=new Color[count];
        var triangles=new int[length];
        Vector3 ReadVector()=>new(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
        for(int i=0;i<count;i++)
        {
            positions[i]=ReadVector();
            normals[i]=ReadVector().normalized;
            uv[i]=new Vector2(input.ReadSingle(),input.ReadSingle());
            // Use the courtyard's stone, iron and glass shading for the kit.
            (float tag,Color tint) = (int)input.ReadSingle() switch
            {
                0 => (-6f,Color.white),
                1 => (-2f,new Color(.35f,.33f,.29f)),
                2 => (-3f,new Color(2.5f,.81f,.24f)),
                3 => (-5f,new Color(.46f,.29f,.09f)),
                4 => (-2f,new Color(.15f,.16f,.17f)),
                5 => (-5f,new Color(.1f,.1f,.09f)),
                6 => (-7f,new Color(2.6f,1.06f,.31f)),
                _ => throw new InvalidDataException("Unknown surface")
            };
            tags[i]=new(tag,0);
            colors[i]=tint;
        }
        for(int i=0;i<length;i++) triangles[i]=input.ReadInt32();
        var mesh=new Mesh {
            name=Path.GetFileNameWithoutExtension(ctx.assetPath),
            indexFormat=count>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
            vertices=positions,normals=normals,uv=tags,uv2=uv,colors=colors,triangles=triangles
        };
        mesh.Optimize();
        mesh.RecalculateBounds();
        ctx.AddObjectToAsset("Geometry",mesh);
        ctx.SetMainObject(mesh);
    }
}

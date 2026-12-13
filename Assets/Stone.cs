using System.Collections.Generic;
using UnityEngine;

// Each shard is a convex solid. Keep its original local coordinates so the
// engraved patterns remain aligned even when fallen shards are cut again.
internal sealed class Stone
{
    internal readonly GameObject obj;
    internal readonly Rigidbody body;
    readonly List<Face> faces;
    readonly Mesh mesh;
    readonly struct Face
    {
        internal readonly Vector3[] points;
        internal readonly float cutTime;
        internal Face(Vector3[] points, float cutTime)
        {
            this.points = points;
            this.cutTime = cutTime;
        }
    }

    internal static Stone Create(Material material)
    {
        var faces = new List<Face>();
        Vector3[] Ring(float y, float radius)
        {
            Vector3[] ring = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float a = (i + .5f) * Mathf.PI / 4;
                ring[i] = new Vector3(Mathf.Cos(a)*radius, y, Mathf.Sin(a)*radius*.59f);
            }
            return ring;
        }
        var bottom = Ring(0, 1.12f);
        var shoulder = Ring(2.96f, .98f);
        var crown = Ring(3.28f, .76f);
        var tip = Ring(3.65f, .24f);
        faces.Add(new Face(bottom, -1));
        faces.Add(new Face(tip, -1));
        void Join(Vector3[] a, Vector3[] b)
        {
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                faces.Add(new Face(new[] { a[i], a[j], b[j], b[i] }, -1));
            }
        }
        Join(bottom, shoulder);
        Join(shoulder, crown);
        Join(crown, tip);
        return new Stone(material, faces, Vector3.zero, Quaternion.identity, true);
    }

    Stone(Material material, List<Face> polygons, Vector3 position, Quaternion rotation, bool anchored)
    {
        faces = polygons;
        var geometry = new Masonry();
        Vector3 center = default;
        int count = 0;
        foreach (var f in faces)
            foreach (var p in f.points) { center += p; count++; }
        center /= count;
        foreach (var f in faces)
            geometry.Polygon(f.points, center, new Color(.36f,.32f,.29f), f.cutTime);

        obj = geometry.Build("Vigil stone", material);
        obj.transform.SetPositionAndRotation(position, rotation);
        mesh = obj.GetComponent<MeshFilter>().sharedMesh;
        var collider = obj.AddComponent<MeshCollider>();
        collider.convex = true;
        body = obj.AddComponent<Rigidbody>();
        body.isKinematic = anchored;
        body.mass = Mathf.Max(1, mesh.bounds.size.y * 10);
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
    }

    internal void Remove()
    {
        obj.SetActive(false);
        Object.Destroy(obj);
        Object.Destroy(mesh);
    }

    internal bool Split(Plane world, Vector3 impulse, List<Stone> output)
    {
        Transform t = obj.transform;
        var plane = new Plane(t.InverseTransformDirection(world.normal),
            t.InverseTransformPoint(-world.distance * world.normal));
        float lo = 0, hi = 0;
        foreach (var face in faces)
            foreach (var point in face.points)
            {
                float d = plane.GetDistanceToPoint(point);
                lo = Mathf.Min(lo,d);
                hi = Mathf.Max(hi,d);
            }
        if (lo > -.09f || hi < .09f) return false;

        var above = new List<Face>();
        var below = new List<Face>();
        var rim = new List<Vector3>();
        void AddRim(Vector3 p)
        {
            foreach (var q in rim) if ((p-q).sqrMagnitude < .000001f) return;
            rim.Add(p);
        }
        foreach (var face in faces)
        {
            var a = new List<Vector3>();
            var b = new List<Vector3>();
            var points = face.points;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = points[i], q = points[(i+1)%points.Length];
                float d = plane.GetDistanceToPoint(p), e = plane.GetDistanceToPoint(q);
                const float eps = .0001f;
                if (d >= -eps) a.Add(p);
                if (d <= eps) b.Add(p);
                if (Mathf.Abs(d) <= eps) AddRim(p);
                if ((d > eps && e < -eps) || (d < -eps && e > eps))
                {
                    Vector3 hit = Vector3.Lerp(p,q,d/(d-e));
                    a.Add(hit);
                    b.Add(hit);
                    AddRim(hit);
                }
            }
            if (a.Count >= 3) above.Add(new Face(a.ToArray(), face.cutTime));
            if (b.Count >= 3) below.Add(new Face(b.ToArray(), face.cutTime));
        }
        if (rim.Count < 3) return false;
        Vector3 mid = default;
        foreach (var p in rim) mid += p;
        mid /= rim.Count;
        var x = (rim[0]-mid).normalized;
        var y = Vector3.Cross(plane.normal,x);
        float Angle(Vector3 p) => Mathf.Atan2(Vector3.Dot(p-mid,y), Vector3.Dot(p-mid,x));
        rim.Sort((a,b) => Angle(a).CompareTo(Angle(b)));
        var cap = new Face(rim.ToArray(), Time.time);
        above.Add(cap);
        below.Add(cap);
        var mat = obj.GetComponent<MeshRenderer>().sharedMaterial;
        var upper = new Stone(mat, above, t.position, t.rotation, false);
        var lower = new Stone(mat, below, t.position, t.rotation, body.isKinematic);
        upper.body.linearVelocity = body.GetPointVelocity(upper.body.worldCenterOfMass) + impulse;
        upper.body.angularVelocity = body.angularVelocity + Vector3.Cross(Vector3.up,impulse) * 1.15f;
        if (!lower.body.isKinematic)
        {
            lower.body.linearVelocity = body.GetPointVelocity(lower.body.worldCenterOfMass) - impulse*.3f;
            lower.body.angularVelocity = body.angularVelocity;
        }
        output.Add(lower);
        output.Add(upper);
        Remove();
        return true;
    }
}

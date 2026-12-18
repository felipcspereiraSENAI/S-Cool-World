using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class ToonOutlineBuilder
{
    public static readonly List<GameObject> CreaseObjects = new List<GameObject>();
    private const int IgnoreRaycastLayer = 2;

    public static void SetGlobalDefaults()
    {
        Shader.SetGlobalFloat("_ToonThicknessScale", 1.0f);
        Shader.SetGlobalFloat("_ToonWobbleScale", 1.0f);
    }

    public static void SetCreasesVisible(bool visible)
    {
        for (int i = CreaseObjects.Count - 1; i >= 0; i--)
        {
            if (CreaseObjects[i] == null)
            {
                CreaseObjects.RemoveAt(i);
                continue;
            }
            CreaseObjects[i].SetActive(visible);
        }
    }

    public static void Attach(
        GameObject root,
        Material outlineMatTemplate,
        Material creaseMatTemplate,
        float worldThickness,
        bool includeInternalEdges,
        float edgeAngleThreshold = 22f,
        float edgeWobbleWorld = 0.028f)
    {
        if (root == null || outlineMatTemplate == null) return;

        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || mf.sharedMesh == null || mf.name == "ToonOutline" || mf.name == "ToonCreases")
                continue;

            float avgScale = GetAvgScale(mf.transform);
            float localThickness = worldThickness / avgScale;

            Mesh smoothMesh = BuildSmoothedMesh(mf.sharedMesh);
            Material outlineMat = new Material(outlineMatTemplate);
            outlineMat.SetFloat("_BaseThickness", localThickness);
            outlineMat.SetFloat("_FreqScale", avgScale);

            GameObject outlineGo = new GameObject("ToonOutline");
            outlineGo.layer = IgnoreRaycastLayer;
            outlineGo.transform.SetParent(mf.transform, false);
            outlineGo.AddComponent<MeshFilter>().sharedMesh = smoothMesh;

            var oMr = outlineGo.AddComponent<MeshRenderer>();
            oMr.sharedMaterial = outlineMat;
            oMr.shadowCastingMode = ShadowCastingMode.Off;
            oMr.receiveShadows = false;

            if (includeInternalEdges && creaseMatTemplate != null)
            {
                Mesh creaseMesh = BuildCreaseMesh(mf.sharedMesh, avgScale, edgeAngleThreshold, edgeWobbleWorld);
                if (creaseMesh != null)
                {
                    GameObject creaseGo = new GameObject("ToonCreases");
                    creaseGo.layer = IgnoreRaycastLayer;
                    creaseGo.transform.SetParent(mf.transform, false);
                    creaseGo.AddComponent<MeshFilter>().sharedMesh = creaseMesh;

                    var cMr = creaseGo.AddComponent<MeshRenderer>();
                    cMr.sharedMaterial = creaseMatTemplate;
                    cMr.shadowCastingMode = ShadowCastingMode.Off;
                    cMr.receiveShadows = false;

                    CreaseObjects.Add(creaseGo);
                }
            }
        }

        foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (smr.sharedMesh == null || smr.name == "ToonOutline") continue;

            float avgScale = GetAvgScale(smr.transform);
            float localThickness = worldThickness / avgScale;

            Mesh smoothMesh = BuildSmoothedMesh(smr.sharedMesh);
            Material outlineMat = new Material(outlineMatTemplate);
            outlineMat.SetFloat("_BaseThickness", localThickness);
            outlineMat.SetFloat("_FreqScale", avgScale);

            GameObject outlineGo = new GameObject("ToonOutline");
            outlineGo.layer = IgnoreRaycastLayer;
            outlineGo.transform.SetParent(smr.transform, false);

            var oSmr = outlineGo.AddComponent<SkinnedMeshRenderer>();
            oSmr.sharedMesh = smoothMesh;
            oSmr.bones = smr.bones;
            oSmr.rootBone = smr.rootBone;
            oSmr.sharedMaterial = outlineMat;
            oSmr.shadowCastingMode = ShadowCastingMode.Off;
            oSmr.receiveShadows = false;
            oSmr.updateWhenOffscreen = true;
        }
    }

    private static float GetAvgScale(Transform t)
    {
        Vector3 s = t.lossyScale;
        return Mathf.Max(0.0001f, (Mathf.Abs(s.x) + Mathf.Abs(s.y) + Mathf.Abs(s.z)) / 3f);
    }

    private static Vector3Int Quantize(Vector3 v, float quant = 1000f)
    {
        return new Vector3Int(
            Mathf.RoundToInt(v.x * quant),
            Mathf.RoundToInt(v.y * quant),
            Mathf.RoundToInt(v.z * quant)
        );
    }

    private static Mesh BuildSmoothedMesh(Mesh source)
    {
        Mesh cloned = UnityEngine.Object.Instantiate(source);
        Vector3[] verts = cloned.vertices;
        Vector3[] norms = cloned.normals;
        if (norms == null || norms.Length != verts.Length)
        {
            cloned.RecalculateNormals();
            norms = cloned.normals;
        }

        var accum = new Dictionary<Vector3Int, Vector3>(verts.Length);
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3Int key = Quantize(verts[i]);
            if (accum.TryGetValue(key, out Vector3 sum))
                accum[key] = sum + norms[i];
            else
                accum[key] = norms[i];
        }

        Vector3[] smooth = new Vector3[verts.Length];
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 sum = accum[Quantize(verts[i])];
            smooth[i] = sum.sqrMagnitude > 1e-8f ? sum.normalized : Vector3.up;
        }

        cloned.normals = smooth;
        return cloned;
    }

    private struct EdgeKey : IEquatable<EdgeKey>
    {
        public readonly Vector3Int A;
        public readonly Vector3Int B;

        public EdgeKey(Vector3Int p0, Vector3Int p1)
        {
            if (Compare(p0, p1) <= 0) { A = p0; B = p1; }
            else { A = p1; B = p0; }
        }

        private static int Compare(Vector3Int p0, Vector3Int p1)
        {
            if (p0.x != p1.x) return p0.x.CompareTo(p1.x);
            if (p0.y != p1.y) return p0.y.CompareTo(p1.y);
            return p0.z.CompareTo(p1.z);
        }

        public bool Equals(EdgeKey other) => A.Equals(other.A) && B.Equals(other.B);
        public override bool Equals(object obj) => obj is EdgeKey other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + A.GetHashCode();
                h = h * 31 + B.GetHashCode();
                return h;
            }
        }
    }

    private class EdgeData
    {
        public Vector3 P0;
        public Vector3 P1;
        public Vector3 N0;
        public Vector3 N1;
        public int Count;
    }

    private static Mesh BuildCreaseMesh(Mesh source, float avgScale, float angleThreshold, float wobbleWorld)
    {
        Vector3[] verts = source.vertices;
        int[] tris = source.triangles;
        if (verts.Length == 0 || tris.Length < 3) return null;

        var edges = new Dictionary<EdgeKey, EdgeData>(tris.Length);

        for (int i = 0; i < tris.Length; i += 3)
        {
            int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
            Vector3 p0 = verts[i0], p1 = verts[i1], p2 = verts[i2];
            Vector3 fn = Vector3.Cross(p1 - p0, p2 - p0);
            if (fn.sqrMagnitude < 1e-10f) continue;
            fn.Normalize();

            AddEdge(edges, p0, p1, fn);
            AddEdge(edges, p1, p2, fn);
            AddEdge(edges, p2, p0, fn);
        }

        float stepLocal = 0.45f / avgScale;
        float wobbleLocal = wobbleWorld / avgScale;
        int maxTotalSegments = 18000;
        int maxSubdivs = edges.Count > 2500 ? 2 : 8;

        var outPos = new List<Vector3>();
        var outOff = new List<Vector3>();
        var indices = new List<int>();
        int emitted = 0;

        foreach (var kv in edges)
        {
            if (emitted >= maxTotalSegments) break;
            EdgeData e = kv.Value;

            bool isCrease = e.Count == 1 || (e.Count >= 2 && Vector3.Angle(e.N0, e.N1) >= angleThreshold);
            if (!isCrease) continue;

            Vector3 dir = e.P1 - e.P0;
            float len = dir.magnitude;
            if (len < 1e-5f) continue;
            dir /= len;

            Vector3 refAxis = Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 perp1 = Vector3.Cross(dir, refAxis).normalized;
            Vector3 perp2 = Vector3.Cross(dir, perp1).normalized;

            int steps = Mathf.Clamp(Mathf.CeilToInt(len / stepLocal), 1, maxSubdivs);
            Vector3 prevPt = Vector3.zero;
            Vector3 prevOff = Vector3.zero;

            for (int s = 0; s <= steps; s++)
            {
                float t = (float)s / steps;
                Vector3 pt = Vector3.Lerp(e.P0, e.P1, t);
                float taper = Mathf.Sin(t * Mathf.PI);

                float wx = pt.x * avgScale;
                float wy = pt.y * avgScale;
                float wz = pt.z * avgScale;
                float wave1 = Mathf.Sin(wx * 2.8f + wy * 3.4f + wz * 2.3f);
                float wave2 = Mathf.Cos(wy * 5.2f - wx * 4.1f + wz * 3.9f);

                Vector3 off = perp1 * (wave1 * wobbleLocal * (0.25f + 0.75f * taper))
                            + perp2 * (wave2 * wobbleLocal * 0.55f * (0.25f + 0.75f * taper));

                if (s > 0)
                {
                    int idx = outPos.Count;
                    outPos.Add(prevPt);
                    outPos.Add(pt);
                    outOff.Add(prevOff);
                    outOff.Add(off);
                    indices.Add(idx);
                    indices.Add(idx + 1);
                    emitted++;
                }

                prevPt = pt;
                prevOff = off;
            }
        }

        if (outPos.Count == 0) return null;

        Mesh lineMesh = new Mesh();
        lineMesh.SetVertices(outPos);
        lineMesh.SetUVs(1, outOff);
        lineMesh.SetIndices(indices, MeshTopology.Lines, 0);
        lineMesh.RecalculateBounds();
        return lineMesh;
    }

    private static void AddEdge(Dictionary<EdgeKey, EdgeData> map, Vector3 p0, Vector3 p1, Vector3 faceNormal)
    {
        EdgeKey key = new EdgeKey(Quantize(p0), Quantize(p1));
        if (map.TryGetValue(key, out EdgeData data))
        {
            if (data.Count == 1) data.N1 = faceNormal;
            data.Count++;
        }
        else
        {
            map[key] = new EdgeData { P0 = p0, P1 = p1, N0 = faceNormal, Count = 1 };
        }
    }
}
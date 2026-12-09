using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 벚나무: 휘어진 줄기에서 가지를 재귀로 나눠 가늘어지는 튜브로 감싸고, 가지 끝마다 꽃 카드 여러 장으로 꽃송이를 만듦 (coreVolume을 켜면 어두운 속 덩어리 추가)
// 꽃 카드는 앞뒷면 정점을 따로 두고, 법선은 꽃송이 중심에서 바깥쪽으로 줘서 덩어리 전체가 부드럽게 밝아지게 함
// 서브메시 0: 나무껍질, 1: 꽃 카드(알파 클립), 2: 꽃송이 속
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_BlossomTreeMesh : MonoBehaviour
{
    [SerializeField] int seed = 7;
    [SerializeField] float trunkHeight = 1.7f;
    [SerializeField] float trunkRadius = 0.16f;
    [SerializeField, Range(1, 5)] int depth = 4;
    [SerializeField, Range(2, 5)] int branches = 3;
    [SerializeField] float branchLength = 1.15f;
    [SerializeField] float clusterRadius = 0.3f;
    [SerializeField, Range(4, 12)] int tubeSides = 7;
    [SerializeField, Range(4, 16)] int clusterDetail = 8;
    [SerializeField, Range(4, 40)] int cardsPerCluster = 13;
    [SerializeField] bool coreVolume;
    [SerializeField] float cardSize = 0.32f;

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> bark = new List<int>();
    readonly List<Vector3> customNormals = new List<Vector3>();
    readonly List<int> cards = new List<int>();
    readonly List<int> core = new List<int>();
    System.Random rng;
    bool dirty = true;

    void OnEnable() => BuildMesh();
    void OnValidate() => dirty = true;

    void Update()
    {
        if (dirty) BuildMesh();
    }

    float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    void BuildMesh()
    {
        dirty = false;
        vertices.Clear(); uvs.Clear(); customNormals.Clear(); bark.Clear(); cards.Clear(); core.Clear();
        rng = new System.Random(seed);

        int trunkSegments = 6;
        var points = new List<Vector3>();
        var radii = new List<float>();
        for (int i = 0; i <= trunkSegments; i++)
        {
            float t = (float)i / trunkSegments;
            points.Add(new Vector3(Mathf.Sin(t * 2.3f) * 0.14f, t * trunkHeight, Mathf.Sin(t * 1.6f + 0.5f) * 0.08f - 0.04f));
            float flare = 1f + 0.45f * Mathf.Pow(1f - t, 4f);
            radii.Add(trunkRadius * Mathf.Lerp(1f, 0.72f, t) * flare);
        }
        Tube(points, radii, bark);

        Vector3 top = points[trunkSegments];
        Vector3 trunkDir = (points[trunkSegments] - points[trunkSegments - 1]).normalized;
        Branch(top, trunkDir, branchLength, radii[trunkSegments], 1);

        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null || mesh.name != "BlossomTree") mesh = new Mesh { name = "BlossomTree" };
        mesh.Clear();
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 3;
        mesh.SetTriangles(bark, 0);
        mesh.SetTriangles(cards, 1);
        mesh.SetTriangles(core, 2);
        mesh.RecalculateNormals();
        Vector3[] normals = mesh.normals;
        for (int i = 0; i < normals.Length; i++)
        {
            if (customNormals[i] != Vector3.zero) normals[i] = customNormals[i];
            if (!(normals[i].sqrMagnitude > 0.5f)) normals[i] = Vector3.up;
        }
        mesh.normals = normals;
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void Branch(Vector3 start, Vector3 parentDir, float length, float radius, int level)
    {
        Vector3 a = Vector3.Cross(parentDir, Mathf.Abs(parentDir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        Vector3 b = Vector3.Cross(parentDir, a);
        int count = level == 1 ? branches + 1 : branches;
        float phase = Rand(0f, Mathf.PI * 2f);

        for (int i = 0; i < count; i++)
        {
            float around = phase + Mathf.PI * 2f * i / count + Rand(-0.35f, 0.35f);
            Vector3 axis = a * Mathf.Cos(around) + b * Mathf.Sin(around);
            float tilt = (level == 1 ? 58f : 30f) + Rand(-10f, 10f);
            Vector3 dir = Quaternion.AngleAxis(tilt, axis) * parentDir;
            dir = (dir + Vector3.up * (level == 1 ? 0.12f : 0.05f)).normalized;

            float len = length * Rand(0.8f, 1.15f);
            float endRadius = radius * 0.58f;
            var points = new List<Vector3>();
            var radii = new List<float>();
            int segments = 4;
            for (int s = 0; s <= segments; s++)
            {
                float t = (float)s / segments;
                Vector3 p = start + dir * (len * t);
                p.y -= 0.12f * len * t * t * level;
                p += axis * (Mathf.Sin(t * Mathf.PI) * 0.06f * len);
                points.Add(p);
                radii.Add(Mathf.Lerp(radius, endRadius, t));
            }
            Tube(points, radii, bark);

            Vector3 end = points[segments];
            Vector3 endDir = (points[segments] - points[segments - 1]).normalized;
            if (level < depth)
            {
                Branch(end, endDir, length * 0.68f, endRadius, level + 1);
                if (level >= depth - 1) Cluster(Vector3.Lerp(start, end, 0.75f) + Vector3.up * 0.06f, clusterRadius * 0.8f);
            }
            else
            {
                Cluster(end + endDir * 0.08f, clusterRadius * Rand(0.8f, 1.2f));
            }
        }
    }

    void Cluster(Vector3 center, float radius)
    {
        if (coreVolume) Puff(center, radius * 0.6f);
        for (int i = 0; i < cardsPerCluster; i++)
        {
            Vector3 offset = new Vector3(Rand(-1f, 1f), Rand(-1f, 1f), Rand(-1f, 1f));
            if (offset.sqrMagnitude > 1f) offset = offset.normalized;
            offset *= radius * 1.25f;
            offset.y *= 0.65f;
            Vector3 outward = (offset.normalized + Vector3.up * 0.35f).normalized;
            Vector3 facing = (outward + new Vector3(Rand(-0.6f, 0.6f), Rand(-0.6f, 0.6f), Rand(-0.6f, 0.6f))).normalized;
            Card(center + offset, facing, outward, cardSize * Rand(0.75f, 1.2f));
        }
    }

    void Puff(Vector3 center, float radius)
    {
        List<int> target = core;
        int lat = Mathf.Max(3, clusterDetail / 2 + 1), lon = clusterDetail;
        float noiseOffset = Rand(0f, 100f);
        int start = vertices.Count;
        for (int i = 0; i <= lat; i++)
        {
            float phi = Mathf.PI * i / lat;
            for (int j = 0; j <= lon; j++)
            {
                float theta = Mathf.PI * 2f * j / lon;
                Vector3 dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                float bump = 1f + 0.3f * (Mathf.PerlinNoise(noiseOffset + dir.x * 3.5f + dir.y * 1.7f, noiseOffset + dir.z * 3.5f - dir.y * 1.7f) - 0.5f) * 2f;
                Vector3 p = dir * radius * bump;
                p.y *= 0.58f;
                vertices.Add(center + p);
                uvs.Add(new Vector2((float)j / lon, 1f - (float)i / lat));
                customNormals.Add(Vector3.zero);
            }
        }
        for (int i = 0; i < lat; i++)
        {
            for (int j = 0; j < lon; j++)
            {
                int v0 = start + i * (lon + 1) + j, v1 = v0 + 1, v2 = v0 + lon + 1, v3 = v2 + 1;
                if (i > 0) { target.Add(v0); target.Add(v1); target.Add(v2); }
                if (i < lat - 1) { target.Add(v1); target.Add(v3); target.Add(v2); }
            }
        }
    }

    void Card(Vector3 center, Vector3 facing, Vector3 normal, float size)
    {
        Vector3 u = Vector3.Cross(facing, Mathf.Abs(facing.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        Vector3 v = Vector3.Cross(facing, u);
        float spin = Rand(0f, Mathf.PI * 2f);
        List<int> target = cards;
        Vector3 a = (u * Mathf.Cos(spin) + v * Mathf.Sin(spin)) * size * 0.5f;
        Vector3 b = (-u * Mathf.Sin(spin) + v * Mathf.Cos(spin)) * size * 0.5f;
        Vector3[] corners = { center - a - b, center - a + b, center + a + b, center + a - b };
        Vector2[] cornerUV = { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        for (int side = 0; side < 2; side++)
        {
            int start = vertices.Count;
            for (int k = 0; k < 4; k++)
            {
                vertices.Add(corners[k]);
                uvs.Add(cornerUV[k]);
                customNormals.Add(normal);
            }
            if (side == 0) { target.Add(start); target.Add(start + 1); target.Add(start + 2); target.Add(start); target.Add(start + 2); target.Add(start + 3); }
            else { target.Add(start); target.Add(start + 2); target.Add(start + 1); target.Add(start); target.Add(start + 3); target.Add(start + 2); }
        }
    }

    void Tube(List<Vector3> points, List<float> radii, List<int> target)
    {
        int start = vertices.Count;
        Vector3 tangent = (points[1] - points[0]).normalized;
        Vector3 normal = Vector3.Cross(tangent, Mathf.Abs(tangent.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        float v = 0f;
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 next = i < points.Count - 1 ? points[i + 1] : points[i];
            Vector3 prev = i > 0 ? points[i - 1] : points[i];
            Vector3 t = (next - prev).normalized;
            normal = Vector3.ProjectOnPlane(normal, t).normalized;
            Vector3 binormal = Vector3.Cross(t, normal);
            if (i > 0) v += Vector3.Distance(points[i], points[i - 1]) / (2f * Mathf.PI * radii[0]);
            for (int j = 0; j <= tubeSides; j++)
            {
                float angle = Mathf.PI * 2f * j / tubeSides;
                vertices.Add(points[i] + (normal * Mathf.Cos(angle) + binormal * Mathf.Sin(angle)) * radii[i]);
                uvs.Add(new Vector2((float)j / tubeSides, v));
                customNormals.Add(Vector3.zero);
            }
        }
        for (int i = 0; i < points.Count - 1; i++)
        {
            for (int j = 0; j < tubeSides; j++)
            {
                int v0 = start + i * (tubeSides + 1) + j, v1 = v0 + 1, v2 = v0 + tubeSides + 1, v3 = v2 + 1;
                target.Add(v0); target.Add(v1); target.Add(v2);
                target.Add(v1); target.Add(v3); target.Add(v2);
            }
        }
    }
}

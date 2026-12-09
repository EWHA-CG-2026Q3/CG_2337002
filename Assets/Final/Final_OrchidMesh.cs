using System.Collections.Generic;
using UnityEngine;

// 난초 화분: 회전체 화분 + 흙 원판 + 밑동에서 바깥으로 휘어 늘어지는 잎(폭이 줄어드는 띠) leaves장 + 꽃대 끝의 작은 꽃
// 잎 띠의 경로 = 밑동 + 방향 × 길이·t + 위쪽 × 높이·sin(πt·0.75) − 처짐 × t², 폭 = 잎 폭 × (1 − t)^0.6
// 잎과 꽃잎은 앞뒤 양면을 따로 만듦 (정점을 같이 쓰면 법선이 서로 지워져 0이 됨). 서브메시 0: 화분, 1: 잎·꽃대, 2: 흙, 3: 꽃
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_OrchidMesh : MonoBehaviour
{
    [SerializeField, Range(3, 24)] int leaves = 11;
    [SerializeField] float leafLength = 0.5f;
    [SerializeField] float leafWidth = 0.022f;
    [SerializeField] float leafHeight = 0.34f;
    [SerializeField] float droop = 0.22f;
    [SerializeField, Range(0, 5)] int flowerStalks = 2;
    [SerializeField] int seed = 5;

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int>[] subs = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
    bool dirty = true;

    static readonly Vector2[] PotProfile =
    {
        new Vector2(0f, 0f), new Vector2(0.085f, 0f), new Vector2(0.085f, 0f), new Vector2(0.09f, 0.012f), new Vector2(0.09f, 0.012f),
        new Vector2(0.115f, 0.06f), new Vector2(0.135f, 0.12f), new Vector2(0.142f, 0.16f), new Vector2(0.142f, 0.16f),
        new Vector2(0.15f, 0.165f), new Vector2(0.15f, 0.175f), new Vector2(0.15f, 0.175f), new Vector2(0.135f, 0.175f), new Vector2(0.135f, 0.175f),
        new Vector2(0.128f, 0.14f), new Vector2(0f, 0.14f),
    };

    void OnEnable() => BuildMesh();
    void OnValidate() => dirty = true;

    void Update()
    {
        if (dirty) BuildMesh();
    }

    void BuildMesh()
    {
        dirty = false;
        vertices.Clear(); uvs.Clear();
        foreach (var s in subs) s.Clear();

        Lathe(0, Vector3.zero, PotProfile, 28);
        Lathe(2, Vector3.zero, new[] { new Vector2(0f, 0.15f), new Vector2(0.13f, 0.15f) }, 28, true);

        Random.State saved = Random.state;
        Random.InitState(seed);
        Vector3 basePoint = new Vector3(0f, 0.15f, 0f);
        for (int k = 0; k < leaves; k++)
        {
            float angle = 360f * k / leaves + Random.Range(-15f, 15f);
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            float length = leafLength * Random.Range(0.7f, 1.1f);
            float height = leafHeight * Random.Range(0.75f, 1.15f);
            float sag = droop * Random.Range(0.6f, 1.3f);
            AddLeaf(basePoint + dir * 0.015f, dir, length, height, sag, Random.Range(-40f, 40f));
        }
        for (int k = 0; k < flowerStalks; k++)
        {
            float angle = Random.Range(0f, 360f);
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 tip = basePoint + dir * 0.12f + Vector3.up * Random.Range(0.32f, 0.42f);
            AddStalk(basePoint, tip);
            for (int f = 0; f < 3; f++)
                AddFlower(Vector3.Lerp(basePoint, tip, 0.7f + 0.15f * f) + dir * 0.03f * f, dir);
        }
        Random.state = saved;

        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null || mesh.name != "Orchid") mesh = new Mesh { name = "Orchid" };
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = subs.Length;
        for (int i = 0; i < subs.Length; i++) mesh.SetTriangles(subs[i], i);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void Lathe(int sub, Vector3 origin, Vector2[] profile, int segments, bool faceUp = false)
    {
        int start = vertices.Count, cols = segments + 1;
        for (int j = 0; j < profile.Length; j++)
            for (int i = 0; i < cols; i++)
            {
                float a = 2f * Mathf.PI * i / segments;
                vertices.Add(origin + new Vector3(profile[j].x * Mathf.Cos(a), profile[j].y, profile[j].x * Mathf.Sin(a)));
                uvs.Add(new Vector2((float)i / segments, profile[j].y * 6f));
            }
        for (int j = 0; j < profile.Length - 1; j++)
            for (int i = 0; i < segments; i++)
            {
                int a = start + j * cols + i, b = a + 1, d = a + cols, c = d + 1;
                if (faceUp) { subs[sub].Add(a); subs[sub].Add(c); subs[sub].Add(d); subs[sub].Add(a); subs[sub].Add(b); subs[sub].Add(c); }
                else { subs[sub].Add(a); subs[sub].Add(d); subs[sub].Add(c); subs[sub].Add(a); subs[sub].Add(c); subs[sub].Add(b); }
            }
    }

    void AddLeaf(Vector3 start, Vector3 dir, float length, float height, float sag, float twist)
    {
        const int steps = 14;
        Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
        int front = vertices.Count;
        for (int s = 0; s <= steps; s++)
        {
            float t = (float)s / steps;
            Vector3 p = start + dir * (length * t) + Vector3.up * (height * Mathf.Sin(Mathf.PI * t * 0.75f) - sag * t * t);
            float w = leafWidth * Mathf.Pow(1f - t, 0.6f) + 0.001f;
            Vector3 across = Quaternion.AngleAxis(twist * t, dir) * side * (w * 0.5f);
            vertices.Add(p - across); vertices.Add(p + across);
            uvs.Add(new Vector2(0f, t)); uvs.Add(new Vector2(1f, t));
        }
        int back = vertices.Count;
        for (int i = front; i < back; i++) { vertices.Add(vertices[i]); uvs.Add(uvs[i]); }
        for (int s = 0; s < steps; s++)
        {
            int a = front + s * 2, b = a + 1, c = a + 3, d = a + 2;
            subs[1].Add(a); subs[1].Add(d); subs[1].Add(c); subs[1].Add(a); subs[1].Add(c); subs[1].Add(b);
            a = back + s * 2; b = a + 1; c = a + 3; d = a + 2;
            subs[1].Add(a); subs[1].Add(c); subs[1].Add(d); subs[1].Add(a); subs[1].Add(b); subs[1].Add(c);
        }
    }

    void AddStalk(Vector3 from, Vector3 to)
    {
        const int sides = 5;
        Vector3 axis = (to - from).normalized;
        Vector3 n = Vector3.Cross(axis, Vector3.right).normalized, m = Vector3.Cross(axis, n);
        int start = vertices.Count;
        foreach (Vector3 c in new[] { from, to })
            for (int j = 0; j < sides; j++)
            {
                float phi = 2f * Mathf.PI * j / sides;
                vertices.Add(c + 0.003f * (Mathf.Cos(phi) * n + Mathf.Sin(phi) * m));
                uvs.Add(new Vector2((float)j / sides, c == from ? 0f : 1f));
            }
        for (int j = 0; j < sides; j++)
        {
            int a = start + j, b = start + sides + j, c = start + sides + (j + 1) % sides, d = start + (j + 1) % sides;
            subs[1].Add(a); subs[1].Add(c); subs[1].Add(b); subs[1].Add(a); subs[1].Add(d); subs[1].Add(c);
        }
    }

    void AddFlower(Vector3 center, Vector3 dir)
    {
        const int petals = 5;
        Vector3 up = Vector3.up, side = Vector3.Cross(up, dir).normalized;
        for (int k = 0; k < petals; k++)
        {
            float a0 = 2f * Mathf.PI * (k - 0.35f) / petals, a1 = 2f * Mathf.PI * (k + 0.35f) / petals, am = 2f * Mathf.PI * k / petals;
            Vector3 Edge(float a, float r) => center + (Mathf.Cos(a) * side + Mathf.Sin(a) * up) * r + dir * 0.006f;
            Vector3[] petal = { center, Edge(a0, 0.012f), Edge(am, 0.022f), Edge(a1, 0.012f) };
            for (int face = 0; face < 2; face++)
            {
                int i = vertices.Count;
                foreach (Vector3 v in petal) { vertices.Add(v); uvs.Add(new Vector2(v.x, v.y)); }
                if (face == 0) { subs[3].Add(i); subs[3].Add(i + 1); subs[3].Add(i + 2); subs[3].Add(i); subs[3].Add(i + 2); subs[3].Add(i + 3); }
                else { subs[3].Add(i); subs[3].Add(i + 2); subs[3].Add(i + 1); subs[3].Add(i); subs[3].Add(i + 3); subs[3].Add(i + 2); }
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

// 연잎: 가운데가 오목하고 가장자리가 물결치는 원판, 한쪽에 V자 홈
// 연꽃: 꽃잎(폭이 sin 모양으로 변하는 띠)을 바퀴마다 petals장씩 두 바퀴, 가운데 노란 연밥
// 정점 색으로 잎은 가운데→가장자리, 꽃잎은 흰 밑동→분홍 끝을 줌 (Final_TwoToneToon이 곱해 씀)
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_LotusMesh : MonoBehaviour
{
    enum Kind { Leaf, Flower }

    [SerializeField] Kind kind = Kind.Leaf;
    [SerializeField] float radius = 0.35f;
    [SerializeField, Range(8, 48)] int segments = 28;
    [SerializeField, Range(2, 10)] int rings = 5;
    [SerializeField, Range(4, 12)] int petals = 8;
    [SerializeField] int seed = 1;

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Color> colors = new List<Color>();
    readonly List<int> triangles = new List<int>();
    bool dirty = true;

    void OnEnable() => dirty = true;
    void OnValidate() => dirty = true;

    void Update()
    {
        if (dirty) BuildMesh();
    }

    void BuildMesh()
    {
        dirty = false;
        vertices.Clear(); colors.Clear(); triangles.Clear();
        if (kind == Kind.Leaf) BuildLeaf(); else BuildFlower();

        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null || mesh.name != "Lotus") mesh = new Mesh { name = "Lotus" };
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void BuildLeaf()
    {
        float notch = 0.35f;
        float phase = seed * 1.7f;
        int around = segments + 1;
        Color center = new Color(0.75f, 0.85f, 0.55f), edge = new Color(1f, 1f, 1f);

        vertices.Add(new Vector3(0f, -0.02f, 0f));
        colors.Add(center);
        for (int r = 1; r <= rings; r++)
        {
            float t = (float)r / rings;
            for (int i = 0; i < around; i++)
            {
                float a = notch * 0.5f + (2f * Mathf.PI - notch) * i / segments;
                float rr = radius * t;
                float y = 0.06f * radius * t * t + 0.05f * radius * Mathf.Sin(a * 5f + phase) * t * t * t;
                vertices.Add(new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr));
                colors.Add(Color.Lerp(center, edge, t));
            }
        }

        for (int i = 0; i < segments; i++)
            triangles.AddRange(new[] { 0, 1 + i + 1, 1 + i });
        for (int r = 0; r < rings - 1; r++)
            for (int i = 0; i < segments; i++)
            {
                int a = 1 + r * around + i, b = a + 1, c = b + around, d = a + around;
                triangles.AddRange(new[] { a, b, c, a, c, d });
            }
    }

    void BuildFlower()
    {
        Color baseColor = new Color(1f, 0.96f, 0.95f), tip = new Color(1f, 0.42f, 0.62f);
        int along = rings + 1;
        for (int ring = 0; ring < 2; ring++)
        {
            float tilt = ring == 0 ? 35f : 62f;
            float len = radius * (ring == 0 ? 1f : 0.8f);
            float offset = ring * Mathf.PI / petals;
            for (int p = 0; p < petals; p++)
            {
                float yaw = offset + 2f * Mathf.PI * p / petals;
                Quaternion rot = Quaternion.Euler(0f, -yaw * Mathf.Rad2Deg, 0f);
                int start = vertices.Count;
                for (int k = 0; k < along; k++)
                {
                    float t = (float)k / rings;
                    float w = len * 0.32f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.15f, 1f, t)) * (1f - 0.35f * t);
                    float angle = (tilt + 30f * t * t) * Mathf.Deg2Rad;
                    float dist = len * t;
                    Vector3 spine = new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist, 0f);
                    for (int s = -1; s <= 1; s++)
                    {
                        Vector3 v = spine + new Vector3(0f, -Mathf.Abs(s) * w * 0.25f, s * w);
                        vertices.Add(rot * v);
                        colors.Add(Color.Lerp(baseColor, tip, t * t));
                    }
                }
                for (int k = 0; k < rings; k++)
                    for (int s = 0; s < 2; s++)
                    {
                        int a = start + k * 3 + s, b = a + 1, c = b + 3, d = a + 3;
                        triangles.AddRange(new[] { a, c, b, a, d, c });
                    }
            }
        }

        // 연밥: 노란 원판
        int center = vertices.Count;
        Color seedColor = new Color(1f, 0.85f, 0.25f);
        vertices.Add(new Vector3(0f, radius * 0.18f, 0f));
        colors.Add(seedColor);
        for (int i = 0; i < 12; i++)
        {
            float a = 2f * Mathf.PI * i / 12;
            vertices.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * 0.16f + Vector3.up * radius * 0.14f);
            colors.Add(seedColor * 0.8f);
        }
        for (int i = 0; i < 12; i++)
            triangles.AddRange(new[] { center, center + 1 + (i + 1) % 12, center + 1 + i });
    }
}

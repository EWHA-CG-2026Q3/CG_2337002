using System.Collections.Generic;
using UnityEngine;

// 두레박: 위가 조금 벌어진 나무통을 널빤지(stave) 여러 장으로 둘러 만들고, 쇠테 두 줄과 반원 손잡이를 붙임
// 원점 = 통 바닥 가운데, Hook = 손잡이 꼭대기 (밧줄이 매이는 곳)
// 서브메시 0: 나무, 1: 쇠
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_BucketMesh : MonoBehaviour
{
    [SerializeField, Range(8, 24)] int staves = 14;
    [SerializeField] float bottomRadius = 0.11f;
    [SerializeField] float topRadius = 0.14f;
    [SerializeField] float height = 0.22f;
    [SerializeField] float wall = 0.014f;
    [SerializeField] float staveGap = 0.003f;
    [SerializeField] float[] bands = { 0.045f, 0.17f };
    [SerializeField] float bandWidth = 0.022f;
    [SerializeField] float handleHeight = 0.13f;
    [SerializeField] float handleRadius = 0.006f;
    [SerializeField] float uvScale = 4f;
    [SerializeField] int seed = 3;

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> wood = new List<int>();
    readonly List<int> iron = new List<int>();
    bool dirty = true;

    public Vector3 Hook => new Vector3(0f, height + handleHeight, 0f);

    void OnEnable() => dirty = true;
    void OnValidate() => dirty = true;

    void Update()
    {
        if (dirty) BuildMesh();
    }

    float RadiusAt(float y) => Mathf.Lerp(bottomRadius, topRadius, y / height);

    static Vector3 Ring(float angle, float radius, float y)
    {
        return new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
    }

    void BuildMesh()
    {
        dirty = false;
        vertices.Clear(); uvs.Clear(); wood.Clear(); iron.Clear();

        Random.State saved = Random.state;
        Random.InitState(seed);
        float step = 2f * Mathf.PI / staves;
        float half = staveGap / topRadius * 0.5f;
        for (int i = 0; i < staves; i++)
            AddStave(i * step + half, (i + 1) * step - half, height + Random.Range(-0.006f, 0.006f));
        Random.state = saved;

        AddDisc(0.02f, bottomRadius - wall, true);
        AddDisc(0f, bottomRadius, false);
        foreach (float y in bands) AddBand(y);
        AddHandle();

        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null || mesh.name != "Bucket") mesh = new Mesh { name = "Bucket" };
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(wood, 0);
        mesh.SetTriangles(iron, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void AddQuad(List<int> target, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvMin, Vector2 uvMax)
    {
        int i = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        uvs.Add(new Vector2(uvMin.x, uvMin.y));
        uvs.Add(new Vector2(uvMin.x, uvMax.y));
        uvs.Add(new Vector2(uvMax.x, uvMax.y));
        uvs.Add(new Vector2(uvMax.x, uvMin.y));
        target.Add(i); target.Add(i + 1); target.Add(i + 2);
        target.Add(i); target.Add(i + 2); target.Add(i + 3);
    }

    void AddStave(float a0, float a1, float top)
    {
        float rb = bottomRadius, rt = RadiusAt(top);
        Vector3 ob0 = Ring(a0, rb, 0f), ot0 = Ring(a0, rt, top);
        Vector3 ob1 = Ring(a1, rb, 0f), ot1 = Ring(a1, rt, top);
        Vector3 ib0 = Ring(a0, rb - wall, 0f), it0 = Ring(a0, rt - wall, top);
        Vector3 ib1 = Ring(a1, rb - wall, 0f), it1 = Ring(a1, rt - wall, top);

        float u0 = a0 * topRadius * uvScale, u1 = a1 * topRadius * uvScale;
        float v = top * uvScale, w = wall * uvScale;
        AddQuad(wood, ob0, ot0, ot1, ob1, new Vector2(u0, 0f), new Vector2(u1, v));
        AddQuad(wood, ib1, it1, it0, ib0, new Vector2(u1, 0f), new Vector2(u0, v));
        AddQuad(wood, ot0, it0, it1, ot1, new Vector2(u0, 0f), new Vector2(u1, w));
        AddQuad(wood, ib0, it0, ot0, ob0, new Vector2(0f, 0f), new Vector2(w, v));
        AddQuad(wood, ob1, ot1, it1, ib1, new Vector2(0f, 0f), new Vector2(w, v));
        AddQuad(wood, ob1, ib1, ib0, ob0, new Vector2(u1, 0f), new Vector2(u0, w));
    }

    void AddDisc(float y, float radius, bool faceUp)
    {
        int segments = staves * 2;
        int center = vertices.Count;
        vertices.Add(new Vector3(0f, y, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i <= segments; i++)
        {
            float a = 2f * Mathf.PI * i / segments;
            vertices.Add(Ring(a, radius, y));
            uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * radius * uvScale, 0.5f + Mathf.Sin(a) * radius * uvScale));
        }
        for (int i = 0; i < segments; i++)
        {
            int p = center + 1 + i;
            wood.Add(center);
            if (faceUp) { wood.Add(p + 1); wood.Add(p); }
            else { wood.Add(p); wood.Add(p + 1); }
        }
    }

    void AddBand(float y)
    {
        int segments = staves * 2;
        float y0 = y - bandWidth * 0.5f, y1 = y + bandWidth * 0.5f;
        float r0 = RadiusAt(y0) + 0.004f, r1 = RadiusAt(y1) + 0.004f;
        for (int i = 0; i < segments; i++)
        {
            float a0 = 2f * Mathf.PI * i / segments, a1 = 2f * Mathf.PI * (i + 1) / segments;
            Vector3 b0 = Ring(a0, r0, y0), t0 = Ring(a0, r1, y1), b1 = Ring(a1, r0, y0), t1 = Ring(a1, r1, y1);
            Vector3 tin0 = Ring(a0, r1 - 0.005f, y1), tin1 = Ring(a1, r1 - 0.005f, y1);
            Vector3 bin0 = Ring(a0, r0 - 0.005f, y0), bin1 = Ring(a1, r0 - 0.005f, y0);
            AddQuad(iron, b0, t0, t1, b1, Vector2.zero, Vector2.one);
            AddQuad(iron, t0, tin0, tin1, t1, Vector2.zero, Vector2.one);
            AddQuad(iron, b1, bin1, bin0, b0, Vector2.zero, Vector2.one);
        }
    }

    void AddHandle()
    {
        const int arcSegments = 16, sides = 6;
        float span = topRadius + 0.012f;
        float baseY = height - 0.035f;
        float rise = handleHeight + 0.035f;
        Vector3 binormal = Vector3.forward;
        int start = vertices.Count;

        for (int k = 0; k <= arcSegments; k++)
        {
            float t = Mathf.PI * k / arcSegments;
            Vector3 p = new Vector3(span * Mathf.Cos(t), baseY + rise * Mathf.Sin(t), 0f);
            Vector3 tangent = new Vector3(-span * Mathf.Sin(t), rise * Mathf.Cos(t), 0f).normalized;
            Vector3 normal = Vector3.Cross(tangent, binormal).normalized;
            for (int j = 0; j < sides; j++)
            {
                float phi = 2f * Mathf.PI * j / sides;
                vertices.Add(p + handleRadius * (Mathf.Cos(phi) * normal + Mathf.Sin(phi) * binormal));
                uvs.Add(new Vector2((float)j / sides, (float)k / arcSegments));
            }
        }

        for (int k = 0; k < arcSegments; k++)
        {
            for (int j = 0; j < sides; j++)
            {
                int a = start + k * sides + j;
                int b = start + (k + 1) * sides + j;
                int c = start + (k + 1) * sides + (j + 1) % sides;
                int d = start + k * sides + (j + 1) % sides;
                iron.Add(a); iron.Add(b); iron.Add(c);
                iron.Add(a); iron.Add(c); iron.Add(d);
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

// 석등: 단면이 sides각형인 층(아래 반지름 → 위 반지름, 높이)을 아래에서부터 쌓음
// 면마다 정점을 따로 두어 각지게 보이고, UV는 면의 실제 폭·높이(m)에 맞춰 텍스처 크기가 고르게 됨
// 화사석(불 넣는 칸)은 한 칸 걸러 창을 냄: 테두리 4개 + 안으로 들어간 창호지 면(submesh 1)
// 원점 = 석등 바닥 가운데
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_StoneLanternMesh : MonoBehaviour
{
    [SerializeField, Range(4, 16)] int sides = 8;
    [SerializeField, Range(1, 4)] int pillarSegments = 2;
    [SerializeField] float uvScale = 2f;
    [SerializeField] float windowFrame = 0.25f;
    [SerializeField] float windowDepth = 0.035f;

    // 층: (아래 반지름, 위 반지름, 높이), 0이면 화사석
    static readonly Vector3[] tiers =
    {
        new Vector3(0.40f, 0.36f, 0.10f),   // 지대석
        new Vector3(0.36f, 0.30f, 0.06f),
        new Vector3(0.22f, 0.26f, 0.08f),   // 하대석 (연꽃 받침)
        new Vector3(0.10f, 0.09f, 0.62f),   // 간주석 (기둥)
        new Vector3(0.16f, 0.30f, 0.09f),   // 상대석 (위로 벌어지는 받침)
        new Vector3(0.30f, 0.30f, 0.04f),
        new Vector3(0f, 0f, 0.30f),         // 화사석 (창)
        new Vector3(0.40f, 0.42f, 0.04f),   // 옥개석 (지붕돌) 처마
        new Vector3(0.42f, 0.12f, 0.17f),
        new Vector3(0.07f, 0.09f, 0.05f),   // 보주 (꼭대기)
        new Vector3(0.09f, 0.03f, 0.10f),
    };
    const float chamberRadius = 0.21f;

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> stone = new List<int>();
    readonly List<int> paper = new List<int>();

    public int Sides => sides;
    public float ChamberCenterY { get; private set; }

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
        vertices.Clear(); uvs.Clear(); stone.Clear(); paper.Clear();

        float y = 0f;
        float lastTop = 0f;
        for (int t = 0; t < tiers.Length; t++)
        {
            Vector3 tier = tiers[t];
            if (tier.x == 0f)
            {
                ChamberCenterY = y + tier.z * 0.5f;
                AddChamber(chamberRadius, y, y + tier.z);
                lastTop = chamberRadius;
            }
            else
            {
                int segs = t == 3 ? pillarSegments : 1;
                for (int s = 0; s < segs; s++)
                {
                    float r0 = Mathf.Lerp(tier.x, tier.y, (float)s / segs);
                    float r1 = Mathf.Lerp(tier.x, tier.y, (float)(s + 1) / segs);
                    float y0 = y + tier.z * s / segs, y1 = y + tier.z * (s + 1) / segs;
                    AddFrustum(r0, r1, y0, y1);
                }
                AddCap(tier.x, y, false);
                AddCap(tier.y, y + tier.z, true);
                lastTop = tier.y;
            }
            y += tier.z;
        }

        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null || mesh.name != "StoneLantern") mesh = new Mesh { name = "StoneLantern" };
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(stone, 0);
        mesh.SetTriangles(paper, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    Vector3 Corner(int i, float r, float y)
    {
        float a = 2f * Mathf.PI * i / sides + Mathf.PI / sides;
        return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
    }

    // 옆면 sides개: 아래 두 꼭짓점과 위 두 꼭짓점으로 사각형 하나씩
    void AddFrustum(float r0, float r1, float y0, float y1)
    {
        for (int i = 0; i < sides; i++)
            AddQuad(Corner(i, r0, y0), Corner(i + 1, r0, y0), Corner(i + 1, r1, y1), Corner(i, r1, y1), stone);
    }

    // 뚜껑: 가운데 점 + 이웃한 두 꼭짓점으로 삼각형 부채, UV는 위에서 본 xz
    void AddCap(float r, float y, bool up)
    {
        int c = vertices.Count;
        vertices.Add(new Vector3(0f, y, 0f));
        uvs.Add(Vector2.one * 0.5f);
        for (int i = 0; i < sides; i++)
        {
            Vector3 p = Corner(i, r, y);
            vertices.Add(p);
            uvs.Add(new Vector2(p.x, p.z) * uvScale + Vector2.one * 0.5f);
        }
        for (int i = 0; i < sides; i++)
        {
            int a = c + 1 + i, b = c + 1 + (i + 1) % sides;
            if (up) stone.AddRange(new[] { c, b, a });
            else stone.AddRange(new[] { c, a, b });
        }
    }

    // 화사석: 홀수 면은 창, 짝수 면은 막힌 돌
    void AddChamber(float r, float y0, float y1)
    {
        for (int i = 0; i < sides; i++)
        {
            Vector3 a = Corner(i, r, y0), b = Corner(i + 1, r, y0), c = Corner(i + 1, r, y1), d = Corner(i, r, y1);
            if (i % 2 == 0) { AddQuad(a, b, c, d, stone); continue; }

            float f = windowFrame;
            Vector3 ia = Bilerp(a, b, c, d, f, f), ib = Bilerp(a, b, c, d, 1 - f, f);
            Vector3 ic = Bilerp(a, b, c, d, 1 - f, 1 - f), id = Bilerp(a, b, c, d, f, 1 - f);
            AddQuad(a, b, ib, ia, stone);
            AddQuad(id, ic, c, d, stone);
            AddQuad(a, ia, id, d, stone);
            AddQuad(ib, b, c, ic, stone);

            Vector3 inward = -((a + b) * 0.5f - new Vector3(0f, a.y, 0f)).normalized * windowDepth;
            AddQuad(ia, ib, ib + inward, ia + inward, stone);
            AddQuad(ib, ic, ic + inward, ib + inward, stone);
            AddQuad(ic, id, id + inward, ic + inward, stone);
            AddQuad(id, ia, ia + inward, id + inward, stone);
            AddQuad(ia + inward, ib + inward, ic + inward, id + inward, paper);
        }
    }

    static Vector3 Bilerp(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u, float v)
    {
        return Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(d, c, u), v);
    }

    // 사각형 한 면: 정점 4개를 새로 만들고, UV는 면의 폭과 높이로 정함
    void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, List<int> tris)
    {
        int i = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        float w = Vector3.Distance(a, b) * uvScale, h = Vector3.Distance(a, d) * uvScale;
        float u0 = (a.x + a.z) * uvScale;
        uvs.Add(new Vector2(u0, a.y * uvScale));
        uvs.Add(new Vector2(u0 + w, a.y * uvScale));
        uvs.Add(new Vector2(u0 + w, a.y * uvScale + h));
        uvs.Add(new Vector2(u0, a.y * uvScale + h));
        tris.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
    }
}

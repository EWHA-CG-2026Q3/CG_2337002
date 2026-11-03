using System.Collections.Generic;
using UnityEngine;

// 돌우물: 원 둘레를 stonesPerCourse칸으로 나눠 돌 하나씩(부채꼴 덩어리) 놓고, 그 줄을 courses번 쌓음
// 줄마다 반 칸씩 엇갈리게 놓고, 돌마다 크기를 조금씩 흔들어 손으로 쌓은 느낌을 냄
// 맨 위 줄은 넓고 낮은 갓돌, 안쪽에는 물 원판(가운데 점 + 이웃한 두 점으로 삼각형 부채)
// submesh 0, 1 = 밝은 돌·어두운 돌, 2 = 물 / 원점 = 우물 바닥 가운데
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Mid_WellMesh : MonoBehaviour
{
    [SerializeField] int courses = 4;
    [SerializeField] int stonesPerCourse = 12;
    [SerializeField] float innerRadius = 0.5f;
    [SerializeField] float outerRadius = 0.72f;
    [SerializeField] float courseHeight = 0.16f;
    [SerializeField] float gap = 0.012f;
    [SerializeField] float jitter = 0.02f;
    [SerializeField] float waterDepth = 0.26f;

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int>[] triangles = { new List<int>(), new List<int>(), new List<int>() };

    void OnEnable()
    {
        BuildMesh();
    }

    void BuildMesh()
    {
        vertices.Clear(); uvs.Clear();
        foreach (List<int> t in triangles) t.Clear();

        Random.State saved = Random.state;
        Random.InitState(2337002);

        float step = 2f * Mathf.PI / stonesPerCourse;
        for (int row = 0; row <= courses; row++)
        {
            bool cap = row == courses;
            float y0 = row * courseHeight;
            float y1 = y0 + (cap ? courseHeight * 0.5f : courseHeight) - gap;
            float rIn = cap ? innerRadius - 0.02f : innerRadius;
            float rOut = cap ? outerRadius + 0.04f : outerRadius;
            float offset = row % 2 == 0 ? 0f : step * 0.5f;

            for (int i = 0; i < stonesPerCourse; i++)
            {
                float a0 = offset + step * i + gap / outerRadius;
                float a1 = offset + step * (i + 1) - gap / outerRadius;
                float grow = Random.Range(-jitter, jitter);
                float top = y1 + Random.Range(-jitter, jitter * 0.5f);
                int submesh = Random.value < 0.35f ? 1 : 0;
                AddStone(a0, a1, rIn, rOut + grow, y0, top, submesh);
            }
        }

        // 물: 갓돌 아래 waterDepth만큼 내려온 원판
        float waterY = courses * courseHeight - waterDepth;
        int center = vertices.Count;
        vertices.Add(new Vector3(0f, waterY, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));
        int segments = stonesPerCourse * 2;
        for (int i = 0; i < segments; i++)
        {
            float a = 2f * Mathf.PI / segments * i;
            vertices.Add(new Vector3(Mathf.Cos(a) * innerRadius, waterY, Mathf.Sin(a) * innerRadius));
            uvs.Add(new Vector2(0.5f + 0.5f * Mathf.Cos(a), 0.5f + 0.5f * Mathf.Sin(a)));
        }
        for (int i = 0; i < segments; i++)
            AddTriangle(center, center + 1 + (i + 1) % segments, center + 1 + i, Vector3.up, 2);

        Random.state = saved;

        Mesh mesh = new Mesh { name = "Well" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 3;
        for (int s = 0; s < 3; s++) mesh.SetTriangles(triangles[s], s);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // 각도 [a0, a1], 반지름 [rIn, rOut], 높이 [y0, y1]의 돌 하나 = 면 5개 (바닥은 보이지 않아 생략)
    void AddStone(float a0, float a1, float rIn, float rOut, float y0, float y1, int submesh)
    {
        Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
        Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
        Vector3 up0 = Vector3.up * y0, up1 = Vector3.up * y1;
        Vector3 mid = (d0 + d1).normalized;

        AddFace(d0 * rOut + up0, d0 * rOut + up1, d1 * rOut + up1, d1 * rOut + up0, mid, submesh);
        AddFace(d0 * rIn + up0, d0 * rIn + up1, d1 * rIn + up1, d1 * rIn + up0, -mid, submesh);
        AddFace(d0 * rIn + up1, d0 * rOut + up1, d1 * rOut + up1, d1 * rIn + up1, Vector3.up, submesh);
        AddFace(d0 * rIn + up0, d0 * rIn + up1, d0 * rOut + up1, d0 * rOut + up0, Vector3.Cross(Vector3.up, d0), submesh);
        AddFace(d1 * rIn + up0, d1 * rIn + up1, d1 * rOut + up1, d1 * rOut + up0, Vector3.Cross(d1, Vector3.up), submesh);
    }

    // 사각형 한 면, 정점을 따로 두어 면마다 각진 그늘이 생김
    void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, int submesh)
    {
        int i = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(1f, 0f));
        AddTriangle(i, i + 1, i + 2, outward, submesh);
        AddTriangle(i, i + 2, i + 3, outward, submesh);
    }

    // 시계 방향으로 감긴 쪽이 앞면: 법선이 outward와 반대면 순서를 뒤집음
    void AddTriangle(int a, int b, int c, Vector3 outward, int submesh)
    {
        Vector3 n = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
        if (Vector3.Dot(n, outward) < 0f) { int t = b; b = c; c = t; }
        triangles[submesh].Add(a); triangles[submesh].Add(b); triangles[submesh].Add(c);
    }
}

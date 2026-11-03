using System.Collections.Generic;
using UnityEngine;

// 병풍: 폭 width인 판을 panels개, 번갈아 +foldAngle / -foldAngle로 꺾어 이음
// 판마다 안쪽(그림, submesh 0)과 테두리(틀, submesh 1)를 사각형으로 만들고, 그림 UV는 판 전체에 이어짐
// 원점 = 병풍 바닥 가운데
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Mid_FoldingScreenMesh : MonoBehaviour
{
    [SerializeField] int panels = 6;
    [SerializeField] float width = 0.42f;
    [SerializeField] float height = 1.3f;
    [SerializeField] float border = 0.04f;
    [SerializeField] float foldAngle = 20f;

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> paperTriangles = new List<int>();
    readonly List<int> frameTriangles = new List<int>();

    void OnEnable()
    {
        BuildMesh();
    }

    void BuildMesh()
    {
        vertices.Clear(); uvs.Clear(); paperTriangles.Clear(); frameTriangles.Clear();

        // 판의 시작점: 꺾인 방향으로 width만큼씩 나아감
        Vector3[] starts = new Vector3[panels + 1];
        Vector3[] dirs = new Vector3[panels];
        for (int i = 0; i < panels; i++)
        {
            float a = (i % 2 == 0 ? foldAngle : -foldAngle) * Mathf.Deg2Rad;
            dirs[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            starts[i + 1] = starts[i] + dirs[i] * width;
        }
        Vector3 center = new Vector3(starts[panels].x * 0.5f, 0f, 0f);

        float b = border;
        for (int i = 0; i < panels; i++)
        {
            Vector3 p = starts[i] - center;
            Vector3 d = dirs[i];

            // 안쪽 그림: u는 판 i의 몫 [i/panels, (i+1)/panels]
            AddQuad(p, d, b, b, width - b, height - b, paperTriangles, i);

            // 테두리 4줄
            AddQuad(p, d, 0f, 0f, width, b, frameTriangles, -1);
            AddQuad(p, d, 0f, height - b, width, height, frameTriangles, -1);
            AddQuad(p, d, 0f, b, b, height - b, frameTriangles, -1);
            AddQuad(p, d, width - b, b, width, height - b, frameTriangles, -1);

            // 뒷면: 판 전체를 거꾸로 감아 틀 색으로
            AddQuad(p, d, 0f, 0f, width, height, frameTriangles, -1, true);
        }

        Mesh mesh = new Mesh { name = "FoldingScreen" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(paperTriangles, 0);
        mesh.SetTriangles(frameTriangles, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // 판 위의 (s, y) 직사각형 [s0, s1] × [y0, y1]를 사각형 하나(삼각형 2개)로
    void AddQuad(Vector3 p, Vector3 d, float s0, float y0, float s1, float y1, List<int> tris, int panel, bool back = false)
    {
        int a = vertices.Count;
        vertices.Add(p + d * s0 + Vector3.up * y0);
        vertices.Add(p + d * s0 + Vector3.up * y1);
        vertices.Add(p + d * s1 + Vector3.up * y1);
        vertices.Add(p + d * s1 + Vector3.up * y0);

        float inner = width - 2f * border;
        float u0 = panel < 0 ? 0f : (panel + (s0 - border) / inner) / panels;
        float u1 = panel < 0 ? 1f : (panel + (s1 - border) / inner) / panels;
        float v0 = (y0 - border) / (height - 2f * border);
        float v1 = (y1 - border) / (height - 2f * border);
        uvs.Add(new Vector2(u0, v0));
        uvs.Add(new Vector2(u0, v1));
        uvs.Add(new Vector2(u1, v1));
        uvs.Add(new Vector2(u1, v0));

        if (!back) tris.AddRange(new[] { a, a + 1, a + 2, a, a + 2, a + 3 });
        else tris.AddRange(new[] { a, a + 2, a + 1, a, a + 3, a + 2 });
    }
}

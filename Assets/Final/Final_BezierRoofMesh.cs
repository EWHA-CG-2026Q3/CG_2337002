using System.Collections.Generic;
using UnityEngine;

// 우물 지붕: 용마루를 사이에 둔 두 지붕면(맞배지붕)을 각각 4×4 제어점의 베지어 곡면으로 만듦
// 곡면 위의 점 = 행마다 u 방향 De Casteljau로 점 4개를 구한 뒤, 그 4점으로 v 방향 De Casteljau를 한 번 더
// 처마 양 끝 제어점을 들어 올리고 바깥으로 빼서 한옥 지붕처럼 끝이 휘어 오르게 함
// 위 곡면 + 두께만큼 내린 아래 곡면 + 네 가장자리 띠로 두께 있는 지붕을 만듦 / 원점 = 우물 가운데 바닥
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_BezierRoofMesh : MonoBehaviour
{
    [SerializeField, Range(2, 40)] int uSegments = 18;
    [SerializeField, Range(2, 20)] int vSegments = 8;
    [SerializeField] float length = 2.4f;
    [SerializeField] float depth = 0.95f;
    [SerializeField] float ridgeHeight = 2.25f;
    [SerializeField] float cornerLift = 0.16f;
    [SerializeField] float cornerFlare = 0.12f;
    [SerializeField] float ridgeLift = 0.05f;
    [SerializeField] float thickness = 0.05f;
    [SerializeField] float uvScale = 1.5f;

    // 용마루에서 처마까지 내려가는 높이: 위는 가파르고 처마 쪽은 완만한 오목한 물매
    static readonly float[] drop = { 0f, 0.30f, 0.46f, 0.50f };

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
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
        vertices.Clear(); uvs.Clear(); triangles.Clear();

        AddSlope(1f);
        AddSlope(-1f);

        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null || mesh.name != "BezierRoof") mesh = new Mesh { name = "BezierRoof" };
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // 한쪽 지붕면의 제어점 4×4 (side = +1 앞, -1 뒤)
    Vector3[,] ControlPoints(float side)
    {
        Vector3[,] p = new Vector3[4, 4];
        for (int i = 0; i < 4; i++)
        {
            bool end = i == 0 || i == 3;
            float sx = i == 0 ? -1f : 1f;
            for (int j = 0; j < 4; j++)
            {
                float v = j / 3f;
                float x = Mathf.Lerp(-length * 0.5f, length * 0.5f, i / 3f);
                float y = ridgeHeight - drop[j];
                float z = depth * v;
                if (end)
                {
                    x += sx * cornerFlare * v;
                    y += ridgeLift * (1f - v) + cornerLift * v * v;
                    z += cornerFlare * 0.6f * v * v;
                }
                else if (j == 3) y -= 0.02f;
                p[i, j] = new Vector3(x, y, z * side);
            }
        }
        return p;
    }

    static Vector3 DeCasteljau(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        Vector3 ab = Vector3.Lerp(a, b, t), bc = Vector3.Lerp(b, c, t), cd = Vector3.Lerp(c, d, t);
        Vector3 abc = Vector3.Lerp(ab, bc, t), bcd = Vector3.Lerp(bc, cd, t);
        return Vector3.Lerp(abc, bcd, t);
    }

    static Vector3 Surface(Vector3[,] p, float u, float v)
    {
        Vector3[] q = new Vector3[4];
        for (int j = 0; j < 4; j++)
            q[j] = DeCasteljau(p[0, j], p[1, j], p[2, j], p[3, j], u);
        return DeCasteljau(q[0], q[1], q[2], q[3], v);
    }

    void AddSlope(float side)
    {
        Vector3[,] p = ControlPoints(side);
        int uCount = uSegments + 1, vCount = vSegments + 1;
        Vector3[,] top = new Vector3[uCount, vCount];
        for (int i = 0; i < uCount; i++)
            for (int j = 0; j < vCount; j++)
                top[i, j] = Surface(p, (float)i / uSegments, (float)j / vSegments);

        Vector3 down = Vector3.down * thickness;
        Vector3 outward = new Vector3(0f, 0f, side);

        // 위·아래 곡면
        AddGrid(top, Vector3.zero, Vector3.up);
        AddGrid(top, down, Vector3.down);

        // 가장자리 띠: 용마루 쪽, 처마 쪽, 양 끝
        for (int i = 0; i < uSegments; i++)
        {
            AddStrip(top[i, 0], top[i + 1, 0], down, -outward);
            AddStrip(top[i, vSegments], top[i + 1, vSegments], down, outward);
        }
        for (int j = 0; j < vSegments; j++)
        {
            AddStrip(top[0, j], top[0, j + 1], down, Vector3.left);
            AddStrip(top[uSegments, j], top[uSegments, j + 1], down, Vector3.right);
        }
    }

    void AddGrid(Vector3[,] grid, Vector3 offset, Vector3 outward)
    {
        int uCount = grid.GetLength(0), vCount = grid.GetLength(1);
        int start = vertices.Count;
        for (int i = 0; i < uCount; i++)
            for (int j = 0; j < vCount; j++)
            {
                vertices.Add(grid[i, j] + offset);
                uvs.Add(new Vector2((float)i / (uCount - 1) * length, (float)j / (vCount - 1) * depth) * uvScale);
            }

        for (int i = 0; i < uCount - 1; i++)
            for (int j = 0; j < vCount - 1; j++)
            {
                int a = start + i * vCount + j, b = a + vCount, c = b + 1, d = a + 1;
                AddTriangle(a, b, c, outward);
                AddTriangle(a, c, d, outward);
            }
    }

    void AddStrip(Vector3 p0, Vector3 p1, Vector3 down, Vector3 outward)
    {
        int a = vertices.Count;
        vertices.Add(p0); vertices.Add(p1); vertices.Add(p1 + down); vertices.Add(p0 + down);
        float w = Vector3.Distance(p0, p1) * uvScale, h = thickness * uvScale;
        uvs.Add(new Vector2(0f, h)); uvs.Add(new Vector2(w, h)); uvs.Add(new Vector2(w, 0f)); uvs.Add(Vector2.zero);
        AddTriangle(a, a + 1, a + 2, outward);
        AddTriangle(a, a + 2, a + 3, outward);
    }

    // 앞면 법선이 outward 쪽을 보도록 감는 순서를 맞춤
    void AddTriangle(int a, int b, int c, Vector3 outward)
    {
        Vector3 n = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
        if (Vector3.Dot(n, outward) < 0f) { int t = b; b = c; c = t; }
        triangles.Add(a); triangles.Add(b); triangles.Add(c);
    }
}

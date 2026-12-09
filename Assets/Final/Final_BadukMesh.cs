using System.Collections.Generic;
using UnityEngine;

// 바둑판: 판(다리 높이가 0이면 다리 없이 상 위에 올리는 판) + 줄 lines개 격자와 화점 + 판 위의 바둑돌 + 뚜껑 덮인 바둑통 두 개(켜고 끔)
// 서브메시 0: 나무(판·통), 1: 먹선, 2: 흑돌, 3: 백돌
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_BadukMesh : MonoBehaviour
{
    [SerializeField] float boardWidth = 0.45f;
    [SerializeField] float boardDepth = 0.42f;
    [SerializeField] float boardThickness = 0.12f;
    [SerializeField] float legHeight = 0.1f;
    [SerializeField, Range(5, 19)] int lines = 19;
    [SerializeField, Range(0, 80)] int stones = 26;
    [SerializeField] bool bowls = true;
    [SerializeField] int seed = 7;

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int>[] subs = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
    bool dirty = true;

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

        float top = legHeight + boardThickness;
        AddBox(0, new Vector3(0f, legHeight + boardThickness * 0.5f, 0f), new Vector3(boardWidth, boardThickness, boardDepth));
        float lx = boardWidth * 0.5f - 0.05f, lz = boardDepth * 0.5f - 0.05f;
        if (legHeight > 0f)
            foreach (Vector2 c in new[] { new Vector2(-lx, -lz), new Vector2(lx, -lz), new Vector2(-lx, lz), new Vector2(lx, lz) })
                AddBox(0, new Vector3(c.x, legHeight * 0.5f, c.y), new Vector3(0.06f, legHeight, 0.06f));

        float margin = Mathf.Min(boardWidth, boardDepth) * 0.05f;
        float spanX = boardWidth - 2f * margin, spanZ = boardDepth - 2f * margin;
        float y = top + 0.0006f, line = 0.0016f;
        for (int i = 0; i < lines; i++)
        {
            float x = -spanX * 0.5f + spanX * i / (lines - 1);
            float z = -spanZ * 0.5f + spanZ * i / (lines - 1);
            AddFlat(1, new Vector3(x, y, 0f), new Vector2(line, spanZ + line));
            AddFlat(1, new Vector3(0f, y, z), new Vector2(spanX + line, line));
        }
        if (lines == 19)
            foreach (int a in new[] { 3, 9, 15 })
                foreach (int b in new[] { 3, 9, 15 })
                    AddFlat(1, Point(a, b, spanX, spanZ, y + 0.0002f), new Vector2(0.007f, 0.007f));

        float stoneRadius = Mathf.Min(spanX, spanZ) / (lines - 1) * 0.47f;
        Random.State saved = Random.state;
        Random.InitState(seed);
        HashSet<int> used = new HashSet<int>();
        for (int k = 0; k < stones && used.Count < lines * lines; k++)
        {
            int a, b;
            do { a = Random.Range(2, lines - 2); b = Random.Range(2, lines - 2); } while (!used.Add(a * lines + b));
            AddStone(k % 2 == 0 ? 2 : 3, Point(a, b, spanX, spanZ, top), stoneRadius);
        }
        Random.state = saved;

        if (bowls)
        {
            AddBowl(new Vector3(-boardWidth * 0.5f - 0.1f, 0f, boardDepth * 0.2f));
            AddBowl(new Vector3(boardWidth * 0.5f + 0.1f, 0f, -boardDepth * 0.2f));
        }

        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null || mesh.name != "Baduk") mesh = new Mesh { name = "Baduk" };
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

    Vector3 Point(int a, int b, float spanX, float spanZ, float y)
    {
        return new Vector3(-spanX * 0.5f + spanX * a / (lines - 1), y, -spanZ * 0.5f + spanZ * b / (lines - 1));
    }

    void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float uScale, float vScale)
    {
        int i = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(0f, vScale)); uvs.Add(new Vector2(uScale, vScale)); uvs.Add(new Vector2(uScale, 0f));
        subs[sub].Add(i); subs[sub].Add(i + 1); subs[sub].Add(i + 2);
        subs[sub].Add(i); subs[sub].Add(i + 2); subs[sub].Add(i + 3);
    }

    void AddBox(int sub, Vector3 c, Vector3 s)
    {
        Vector3 h = s * 0.5f;
        Vector3 p(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
        Quad(sub, p(-1, -1, -1), p(-1, 1, -1), p(1, 1, -1), p(1, -1, -1), s.x * 3f, s.y * 3f);
        Quad(sub, p(1, -1, 1), p(1, 1, 1), p(-1, 1, 1), p(-1, -1, 1), s.x * 3f, s.y * 3f);
        Quad(sub, p(-1, -1, 1), p(-1, 1, 1), p(-1, 1, -1), p(-1, -1, -1), s.z * 3f, s.y * 3f);
        Quad(sub, p(1, -1, -1), p(1, 1, -1), p(1, 1, 1), p(1, -1, 1), s.z * 3f, s.y * 3f);
        Quad(sub, p(-1, 1, -1), p(-1, 1, 1), p(1, 1, 1), p(1, 1, -1), s.x * 3f, s.z * 3f);
        Quad(sub, p(-1, -1, 1), p(-1, -1, -1), p(1, -1, -1), p(1, -1, 1), s.x * 3f, s.z * 3f);
    }

    void AddFlat(int sub, Vector3 c, Vector2 size)
    {
        float hx = size.x * 0.5f, hz = size.y * 0.5f;
        Quad(sub, c + new Vector3(-hx, 0f, -hz), c + new Vector3(-hx, 0f, hz), c + new Vector3(hx, 0f, hz), c + new Vector3(hx, 0f, -hz), 1f, 1f);
    }

    void Lathe(int sub, Vector3 origin, Vector2[] profile, int segments)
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
                subs[sub].Add(a); subs[sub].Add(d); subs[sub].Add(c);
                subs[sub].Add(a); subs[sub].Add(c); subs[sub].Add(b);
            }
    }

    void AddStone(int sub, Vector3 pos, float r)
    {
        float h = r * 0.45f;
        Lathe(sub, pos, new[]
        {
            new Vector2(0f, 0f), new Vector2(r * 0.6f, 0.0005f), new Vector2(r * 0.95f, h * 0.3f), new Vector2(r, h * 0.5f),
            new Vector2(r * 0.95f, h * 0.7f), new Vector2(r * 0.6f, h * 0.97f), new Vector2(0f, h),
        }, 12);
    }

    void AddBowl(Vector3 pos)
    {
        Lathe(0, pos, new[]
        {
            new Vector2(0f, 0f), new Vector2(0.05f, 0f), new Vector2(0.05f, 0f), new Vector2(0.066f, 0.03f), new Vector2(0.07f, 0.06f),
            new Vector2(0.066f, 0.085f), new Vector2(0.066f, 0.085f), new Vector2(0.072f, 0.088f), new Vector2(0.07f, 0.1f),
            new Vector2(0.05f, 0.118f), new Vector2(0.02f, 0.124f), new Vector2(0f, 0.125f),
        }, 24);
    }
}

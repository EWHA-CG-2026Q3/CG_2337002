using System.Collections.Generic;
using UnityEngine;

// 방석: 네모 격자의 윗면과 아랫면을 부풀려 가장자리 솔기에서 만나게 하고, 가운데를 눌러 매듭 자국을 냄
// 높이 = 두께 × √(1−x⁴)·√(1−z⁴) − 매듭 깊이 × exp(−r²/폭²), 모서리는 x²z²만큼 안으로 당겨 둥글게
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_CushionMesh : MonoBehaviour
{
    [SerializeField] float size = 0.46f;
    [SerializeField] float thickness = 0.035f;
    [SerializeField, Range(4, 40)] int gridCells = 20;
    [SerializeField, Range(0f, 0.3f)] float cornerRound = 0.12f;
    [SerializeField] float tuftDepth = 0.018f;
    [SerializeField] float tuftWidth = 0.12f;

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
        AddSide(1f);
        AddSide(-1f);

        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null || mesh.name != "Cushion") mesh = new Mesh { name = "Cushion" };
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void AddSide(float sign)
    {
        int start = vertices.Count;
        int n = gridCells;
        float half = size * 0.5f;
        for (int j = 0; j <= n; j++)
        {
            for (int i = 0; i <= n; i++)
            {
                float x = -1f + 2f * i / n, z = -1f + 2f * j / n;
                float pinch = 1f - cornerRound * x * x * z * z;
                float puff = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(x, 4))) * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(z, 4)));
                float r2 = (x * x + z * z) * half * half;
                float y = thickness * puff - tuftDepth * puff * Mathf.Exp(-r2 / (tuftWidth * tuftWidth));
                vertices.Add(new Vector3(x * pinch * half, thickness + sign * y, z * pinch * half));
                uvs.Add(new Vector2((float)i / n, (float)j / n));
            }
        }
        for (int j = 0; j < n; j++)
        {
            for (int i = 0; i < n; i++)
            {
                int v00 = start + j * (n + 1) + i, v10 = v00 + 1, v01 = v00 + n + 1, v11 = v01 + 1;
                if (sign > 0f)
                {
                    triangles.Add(v00); triangles.Add(v01); triangles.Add(v11);
                    triangles.Add(v00); triangles.Add(v11); triangles.Add(v10);
                }
                else
                {
                    triangles.Add(v00); triangles.Add(v11); triangles.Add(v01);
                    triangles.Add(v00); triangles.Add(v10); triangles.Add(v11);
                }
            }
        }
    }
}

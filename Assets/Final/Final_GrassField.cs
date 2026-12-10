using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 풀밭: 바닥 위에 풀잎을 무작위로 흩뿌린 메시, 풀잎 하나는 위로 갈수록 좁아지며 한쪽으로 휘는 2단 띠
// 연못·정자·우물 같은 자리(원, 상자)와 디딤돌 주변은 비움, 풀 키는 Perlin 노이즈로 군데군데 다르게 함
// 가장자리 edgeFade 폭에서는 풀이 점점 성기고 낮고 어두워지며, 경계선도 노이즈로 들쭉날쭉하게 해서 풀밭 끝이 직선으로 보이지 않게 함
// uv0.x = 가장자리 쪽으로 어두워지는 정도(1 = 안쪽), uv0.y = 풀잎 높이 비율(셰이더의 바람 세기), uv1 = (마른 풀 정도, 바람 위상)
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_GrassField : MonoBehaviour
{
    [SerializeField] int seed = 11;
    [SerializeField, Range(1000, 200000)] int bladeCount = 130000;
    [SerializeField] float areaSize = 19.6f;
    [SerializeField] float edgeFade = 0f;
    [SerializeField] float minHeight = 0.06f;
    [SerializeField] float maxHeight = 0.14f;
    [SerializeField] float bladeWidth = 0.032f;
    [SerializeField] float bend = 0.2f;
    [SerializeField] Transform stoneRoot;
    [SerializeField] float stoneClearance = 0.36f;
    [SerializeField] Vector3[] clearCircles = new Vector3[0];
    [SerializeField] Vector4[] clearBoxes = new Vector4[0];

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<Vector2> bladeData = new List<Vector2>();
    readonly List<int> triangles = new List<int>();
    readonly List<Vector3> stones = new List<Vector3>();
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
        vertices.Clear(); uvs.Clear(); bladeData.Clear(); triangles.Clear(); stones.Clear();
        if (stoneRoot != null)
            foreach (Transform stone in stoneRoot)
                stones.Add(new Vector3(stone.position.x, stone.position.z, stoneClearance * Mathf.Max(stone.lossyScale.x, stone.lossyScale.z) / 0.55f));

        System.Random rng = new System.Random(seed);
        float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        int placed = 0;
        for (int attempt = 0; attempt < bladeCount * 4 && placed < bladeCount; attempt++)
        {
            Vector3 local = new Vector3(Rand(-0.5f, 0.5f) * areaSize, 0f, Rand(-0.5f, 0.5f) * areaSize);
            Vector3 world = transform.TransformPoint(local);
            if (Blocked(world.x, world.z)) continue;
            float fade = EdgeFade(local, world);
            if (fade <= 0f || Rand(0f, 1f) > fade * fade) continue;

            float patch = Mathf.PerlinNoise(world.x * 0.22f + 17f, world.z * 0.22f + 5f);
            float height = Mathf.Lerp(minHeight, maxHeight, Rand(0f, 1f)) * (0.55f + 0.9f * patch) * Mathf.Lerp(0.3f, 1f, fade);
            float facing = Rand(0f, Mathf.PI * 2f);
            float dry = Mathf.Clamp01(Mathf.PerlinNoise(world.x * 0.4f, world.z * 0.4f) * 1.4f - 0.45f) * Rand(0.5f, 1f);
            Blade(local, height, facing, Rand(0.6f, 1.3f) * bend, Rand(0.75f, 1.2f) * bladeWidth, new Vector2(dry, Rand(0f, 1f)), fade);
            placed++;
        }

        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null || mesh.name != "GrassField") mesh = new Mesh { name = "GrassField" };
        mesh.Clear();
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetUVs(1, bladeData);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        Bounds bounds = mesh.bounds;
        bounds.Expand(new Vector3(0.6f, 0.2f, 0.6f));
        mesh.bounds = bounds;
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    float EdgeFade(Vector3 local, Vector3 world)
    {
        if (edgeFade <= 0f) return 1f;
        float t = (areaSize * 0.5f - Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.z))) / edgeFade;
        float wobble = Mathf.PerlinNoise(world.x * 0.18f + 3f, world.z * 0.18f + 9f) - 0.5f;
        return Mathf.Clamp01(t * 1.5f - 0.35f + wobble * 0.6f);
    }

    bool Blocked(float x, float z)
    {
        foreach (Vector3 c in clearCircles)
            if ((x - c.x) * (x - c.x) + (z - c.y) * (z - c.y) < c.z * c.z) return true;
        foreach (Vector4 b in clearBoxes)
            if (x > b.x && x < b.z && z > b.y && z < b.w) return true;
        foreach (Vector3 s in stones)
            if ((x - s.x) * (x - s.x) + (z - s.y) * (z - s.y) < s.z * s.z) return true;
        return false;
    }

    void Blade(Vector3 root, float height, float facing, float lean, float width, Vector2 data, float fade)
    {
        Vector3 side = new Vector3(Mathf.Cos(facing), 0f, Mathf.Sin(facing));
        Vector3 forward = new Vector3(-side.z, 0f, side.x);
        int start = vertices.Count;
        int levels = 2;
        for (int i = 0; i < levels; i++)
        {
            float t = (float)i / levels;
            Vector3 center = root + Vector3.up * (height * t) + forward * (lean * height * t * t);
            float half = width * 0.5f * (1f - t * 0.75f);
            vertices.Add(center - side * half); uvs.Add(new Vector2(fade, t)); bladeData.Add(data);
            vertices.Add(center + side * half); uvs.Add(new Vector2(fade, t)); bladeData.Add(data);
        }
        vertices.Add(root + Vector3.up * height + forward * (lean * height));
        uvs.Add(new Vector2(fade, 1f)); bladeData.Add(data);

        for (int i = 0; i < levels - 1; i++)
        {
            int a = start + i * 2, b = a + 1, c = a + 2, d = a + 3;
            triangles.Add(a); triangles.Add(c); triangles.Add(b);
            triangles.Add(b); triangles.Add(c); triangles.Add(d);
        }
        int last = start + (levels - 1) * 2;
        triangles.Add(last); triangles.Add(start + levels * 2); triangles.Add(last + 1);
    }
}

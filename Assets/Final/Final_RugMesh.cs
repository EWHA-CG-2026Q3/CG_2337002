using System.Collections.Generic;
using UnityEngine;

// 카펫: 두께 있는 판(윗면·옆면) + 짧은 두 변의 술(앞뒤 양면 띠) / 문양 텍스처는 픽셀마다 계산해 만듦
// 문양 = 조각보: 바탕을 해시값으로 반복해서 나눈 천 조각들 + 솔기, 일부 조각에 마름모 장식 + 바느질 점선 테두리 + 씨실·날실 결
// 서브메시 0: 카펫(만든 텍스처를 MaterialPropertyBlock으로 넣음), 1: 술
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_RugMesh : MonoBehaviour
{
    [SerializeField] float length = 2.9f;
    [SerializeField] float width = 2.3f;
    [SerializeField] float thickness = 0.012f;
    [SerializeField, Range(0, 120)] int fringeCount = 44;
    [SerializeField] float fringeLength = 0.07f;
    [SerializeField, Range(128, 1024)] int textureSize = 512;
    [SerializeField] Color fieldColor = new Color(0.6f, 0.49f, 0.37f);
    [SerializeField] Color bandColor = new Color(0.46f, 0.26f, 0.22f);
    [SerializeField] Color borderColor = new Color(0.26f, 0.28f, 0.34f);
    [SerializeField] Color lineColor = new Color(0.78f, 0.72f, 0.6f);
    [SerializeField] Color accentColor = new Color(0.47f, 0.52f, 0.42f);

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> rug = new List<int>();
    readonly List<int> fringe = new List<int>();
    Texture2D texture;
    Color[] palette;
    bool dirty = true;

    void OnEnable() => Build();
    void OnValidate() => dirty = true;

    void Update()
    {
        if (dirty) Build();
    }

    void Build()
    {
        dirty = false;
        BuildMesh();
        BuildTexture();
    }

    void BuildMesh()
    {
        vertices.Clear(); uvs.Clear(); rug.Clear(); fringe.Clear();
        float hx = length * 0.5f, hz = width * 0.5f, y = thickness;

        Quad(rug, new Vector3(-hx, y, -hz), new Vector3(-hx, y, hz), new Vector3(hx, y, hz), new Vector3(hx, y, -hz),
             new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
        Vector2 edge = new Vector2(0.002f, 0.5f);
        Quad(rug, new Vector3(-hx, 0f, -hz), new Vector3(-hx, y, -hz), new Vector3(hx, y, -hz), new Vector3(hx, 0f, -hz), edge, edge, edge, edge);
        Quad(rug, new Vector3(hx, 0f, hz), new Vector3(hx, y, hz), new Vector3(-hx, y, hz), new Vector3(-hx, 0f, hz), edge, edge, edge, edge);
        Quad(rug, new Vector3(-hx, 0f, hz), new Vector3(-hx, y, hz), new Vector3(-hx, y, -hz), new Vector3(-hx, 0f, -hz), edge, edge, edge, edge);
        Quad(rug, new Vector3(hx, 0f, -hz), new Vector3(hx, y, -hz), new Vector3(hx, y, hz), new Vector3(hx, 0f, hz), edge, edge, edge, edge);

        Random.State saved = Random.state;
        Random.InitState(11);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int k = 0; k < fringeCount; k++)
            {
                float z = Mathf.Lerp(-hz + 0.03f, hz - 0.03f, (k + 0.5f) / fringeCount);
                float len = fringeLength * Random.Range(0.8f, 1.15f);
                float sway = Random.Range(-0.012f, 0.012f);
                Vector3 a = new Vector3(side * hx, y * 0.5f, z);
                Vector3 b = a + new Vector3(side * len, -y * 0.4f, sway);
                Vector3 w = new Vector3(0f, 0f, 0.006f);
                Vector3 up = new Vector3(0f, 0.0015f, 0f);
                Vector2 u = new Vector2(0.5f, 0.5f);
                Quad(fringe, a - w + up, b - w * 0.6f + up, b + w * 0.6f + up, a + w + up, u, u, u, u);
                Quad(fringe, a + w + up, b + w * 0.6f + up, b - w * 0.6f + up, a - w + up, u, u, u, u);
                if (side < 0) { FlipLast(fringe); }
            }
        }
        Random.state = saved;

        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null || mesh.name != "Rug") mesh = new Mesh { name = "Rug" };
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(rug, 0);
        mesh.SetTriangles(fringe, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void FlipLast(List<int> target)
    {
        for (int q = target.Count - 12; q < target.Count; q += 3)
        {
            int tmp = target[q + 1]; target[q + 1] = target[q + 2]; target[q + 2] = tmp;
        }
    }

    void Quad(List<int> target, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        int i = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
        target.Add(i); target.Add(i + 1); target.Add(i + 2);
        target.Add(i); target.Add(i + 2); target.Add(i + 3);
    }

    void BuildTexture()
    {
        int w = textureSize, h = Mathf.Max(16, Mathf.RoundToInt(textureSize * width / length));
        if (texture == null || texture.width != w || texture.height != h)
        {
            texture = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "RugPattern", wrapMode = TextureWrapMode.Clamp };
        }
        palette = new[]
        {
            fieldColor, bandColor, accentColor,
            Color.Lerp(fieldColor, lineColor, 0.55f), Color.Lerp(borderColor, lineColor, 0.3f),
            Color.Lerp(bandColor, lineColor, 0.45f), Color.Lerp(accentColor, lineColor, 0.4f)
        };
        Color[] pixels = new Color[w * h];
        for (int py = 0; py < h; py++)
            for (int px = 0; px < w; px++)
                pixels[py * w + px] = Pattern((px + 0.5f) / w * length, (py + 0.5f) / h * width, px, py);
        texture.SetPixels(pixels);
        texture.Apply(true);

        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        meshRenderer.GetPropertyBlock(block, 0);
        block.SetTexture("_BaseMap", texture);
        meshRenderer.SetPropertyBlock(block, 0);
    }

    Color Pattern(float x, float z, int px, int py)
    {
        float d = Mathf.Min(Mathf.Min(x, length - x), Mathf.Min(z, width - z));
        Color c;
        if (d < 0.1f)
        {
            c = borderColor;
            float along = (Mathf.Abs(x - length * 0.5f) > length * 0.5f - d - 0.001f) ? z : x;
            if (Mathf.Abs(d - 0.05f) < 0.005f && Mathf.Repeat(along, 0.04f) < 0.024f) c = Color.Lerp(borderColor, lineColor, 0.6f);
        }
        else if (d < 0.12f) c = Color.Lerp(fieldColor, lineColor, 0.4f);
        else c = Patchwork(x, z);

        float weave = ((px + py) & 1) == 0 ? 1.02f : 0.97f;
        float grain = 0.95f + 0.05f * Mathf.PerlinNoise(px * 0.35f, py * 0.08f);
        return c * (weave * grain);
    }

    Color Patchwork(float x, float z)
    {
        float x0 = 0.12f, z0 = 0.12f, x1 = length - 0.12f, z1 = width - 0.12f;
        uint id = 1;
        for (int depth = 0; depth < 7; depth++)
        {
            float w = x1 - x0, h = z1 - z0;
            if (Mathf.Max(w, h) < 0.3f) break;
            float f = 0.3f + 0.4f * Hash(id);
            if (w >= h)
            {
                float s = x0 + w * f;
                if (x < s) { x1 = s; id = id * 2; } else { x0 = s; id = id * 2 + 1; }
            }
            else
            {
                float s = z0 + h * f;
                if (z < s) { z1 = s; id = id * 2; } else { z0 = s; id = id * 2 + 1; }
            }
        }

        float edge = Mathf.Min(Mathf.Min(x - x0, x1 - x), Mathf.Min(z - z0, z1 - z));
        if (edge < 0.006f) return Color.Lerp(lineColor, borderColor, 0.25f);

        Color c = palette[(int)(Hash(id * 7u + 3u) * palette.Length) % palette.Length];
        if (edge < 0.02f) c *= 0.93f;

        if (Hash(id * 13u + 5u) > 0.6f)
        {
            float r = Mathf.Min(x1 - x0, z1 - z0) * 0.28f;
            float m = (Mathf.Abs(x - (x0 + x1) * 0.5f) + Mathf.Abs(z - (z0 + z1) * 0.5f)) / r;
            if (m < 1f) c = Color.Lerp(c, lineColor, m < 0.45f ? 0.3f : 0.18f);
            if (Mathf.Abs(m - 1f) < 0.04f) c = Color.Lerp(c, borderColor, 0.25f);
        }
        return c;
    }

    static float Hash(uint n)
    {
        n = (n << 13) ^ n;
        n = n * (n * n * 15731u + 789221u) + 1376312589u;
        return (n & 0x7fffffffu) / 2147483647f;
    }
}

using UnityEngine;

// 병풍 그림(일월오봉도를 단순하게)을 직접 쓴 래스터라이저로 텍스처에 그림
// 삼각형마다 bounding box 안의 픽셀 중심을 barycentric으로 판정하고, 세 정점의 색을 같은 가중치로 섞음
// 뒤에 있는 것부터 그려 앞의 것이 덮음 (painter's algorithm)
[ExecuteAlways]
[RequireComponent(typeof(MeshRenderer))]
public class Mid_ScreenPainting : MonoBehaviour
{
    [SerializeField] int canvasWidth = 512;
    [SerializeField] int canvasHeight = 304;
    [SerializeField] FilterMode filterMode = FilterMode.Bilinear;

    Texture2D canvas;
    Color[] pixels;

    void OnEnable()
    {
        Paint();
    }

    void OnDisable()
    {
        if (canvas != null) DestroyImmediate(canvas);
    }

    void Paint()
    {
        pixels = new Color[canvasWidth * canvasHeight];
        float w = canvasWidth, h = canvasHeight;
        float horizon = h * 0.25f;

        // 하늘: 사각형 = 삼각형 2개, 위는 짙은 남색, 아래는 옅은 색
        Color skyTop = new Color(0.16f, 0.24f, 0.42f);
        Color skyLow = new Color(0.60f, 0.68f, 0.70f);
        FillQuad(new Vector2(0, horizon), new Vector2(w, h), skyLow, skyTop);

        // 해(오른쪽, 붉은색)와 달(왼쪽, 흰색)
        FillDisc(new Vector2(w * 0.80f, h * 0.76f), h * 0.085f, new Color(1f, 0.35f, 0.2f), new Color(0.8f, 0.12f, 0.08f));
        FillDisc(new Vector2(w * 0.20f, h * 0.76f), h * 0.08f, new Color(1f, 1f, 0.95f), new Color(0.82f, 0.84f, 0.8f));

        // 다섯 봉우리: 바깥 → 가운데 순서로, 꼭대기는 밝고 밑은 어두움
        Color peakTop = new Color(0.55f, 0.78f, 0.62f);
        Color peakLow = new Color(0.10f, 0.30f, 0.36f);
        float[,] peaks = {
            { 0.12f, 0.44f, 0.20f }, { 0.88f, 0.44f, 0.20f },
            { 0.31f, 0.56f, 0.19f }, { 0.69f, 0.56f, 0.19f },
            { 0.50f, 0.70f, 0.22f },
        };
        for (int i = 0; i < peaks.GetLength(0); i++)
        {
            float x = peaks[i, 0] * w, top = peaks[i, 1] * h, half = peaks[i, 2] * w;
            FillTriangle(new Vector2(x - half, horizon), new Vector2(x, top), new Vector2(x + half, horizon), peakLow, peakTop, peakLow);
        }

        // 양쪽 앞의 소나무
        DrawPine(w * 0.06f, horizon * 0.6f, h * 0.55f);
        DrawPine(w * 0.94f, horizon * 0.6f, h * 0.55f);

        // 물결: 물 사각형 위에 작은 삼각형을 반복문으로 두 줄
        Color sea = new Color(0.12f, 0.30f, 0.45f);
        Color foam = new Color(0.85f, 0.92f, 0.95f);
        FillQuad(Vector2.zero, new Vector2(w, horizon), sea * 0.7f, sea);
        float waveWidth = w / 16f;
        for (int row = 0; row < 2; row++)
        {
            float y = horizon * (0.25f + 0.4f * row);
            for (int i = -1; i <= 16; i++)
            {
                float x = i * waveWidth + row * waveWidth * 0.5f;
                FillTriangle(new Vector2(x, y), new Vector2(x + waveWidth * 0.5f, y + waveWidth * 0.45f), new Vector2(x + waveWidth, y), sea, foam, sea);
            }
        }

        if (canvas == null)
        {
            canvas = new Texture2D(canvasWidth, canvasHeight, TextureFormat.RGBA32, false);
            canvas.hideFlags = HideFlags.DontSave;
            canvas.name = "ScreenPainting";
            canvas.wrapMode = TextureWrapMode.Clamp;
        }
        canvas.filterMode = filterMode;
        canvas.SetPixels(pixels);
        canvas.Apply();

        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        meshRenderer.GetPropertyBlock(block, 0);
        block.SetTexture("_BaseMap", canvas);
        meshRenderer.SetPropertyBlock(block, 0);
    }

    void DrawPine(float x, float bottom, float top)
    {
        float trunk = canvasWidth * 0.012f;
        Color bark = new Color(0.45f, 0.18f, 0.10f);
        FillQuad(new Vector2(x - trunk, bottom), new Vector2(x + trunk, top), bark * 0.7f, bark);

        Color needleLow = new Color(0.08f, 0.26f, 0.16f);
        Color needleTop = new Color(0.22f, 0.48f, 0.28f);
        for (int i = 0; i < 3; i++)
        {
            float y = Mathf.Lerp(bottom, top, 0.45f + 0.2f * i);
            float half = canvasWidth * (0.06f - 0.012f * i);
            float height = (top - bottom) * 0.3f;
            FillTriangle(new Vector2(x - half, y), new Vector2(x, y + height), new Vector2(x + half, y), needleLow, needleTop, needleLow);
        }
    }

    // 원: 가운데 점 + 원 위의 이웃한 두 점으로 삼각형 부채
    void FillDisc(Vector2 center, float radius, Color inner, Color outer, int segments = 32)
    {
        for (int i = 0; i < segments; i++)
        {
            float a0 = 2f * Mathf.PI / segments * i;
            float a1 = 2f * Mathf.PI / segments * (i + 1);
            Vector2 p0 = center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius;
            Vector2 p1 = center + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius;
            FillTriangle(center, p0, p1, inner, outer, outer);
        }
    }

    // 축에 나란한 사각형을 삼각형 2개로, 아래 두 정점은 low, 위 두 정점은 high 색
    void FillQuad(Vector2 min, Vector2 max, Color low, Color high)
    {
        Vector2 a = min, b = new Vector2(min.x, max.y), c = max, d = new Vector2(max.x, min.y);
        FillTriangle(a, b, c, low, high, high);
        FillTriangle(a, c, d, low, high, low);
    }

    void FillTriangle(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
    {
        float denom = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
        if (Mathf.Abs(denom) < 1e-6f) return;

        int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
        int maxX = Mathf.Min(canvasWidth - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
        int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
        int maxY = Mathf.Min(canvasHeight - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float w1 = ((b.y - c.y) * (p.x - c.x) + (c.x - b.x) * (p.y - c.y)) / denom;
                float w2 = ((c.y - a.y) * (p.x - c.x) + (a.x - c.x) * (p.y - c.y)) / denom;
                float w3 = 1f - w1 - w2;
                if (w1 < 0f || w2 < 0f || w3 < 0f) continue;
                pixels[y * canvasWidth + x] = ca * w1 + cb * w2 + cc * w3;
            }
        }
    }
}

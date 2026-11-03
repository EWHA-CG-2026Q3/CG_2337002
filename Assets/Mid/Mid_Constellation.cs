using UnityEngine;

// 밤하늘의 북두칠성: GL.QUADS로 카메라를 향한 별, GL.LINES로 별을 잇는 선
// 별 좌표는 이 오브젝트의 로컬 XY 평면, GL.MultMatrix로 오브젝트의 위치·회전·크기를 적용
[ExecuteAlways]
public class Mid_Constellation : MonoBehaviour
{
    [SerializeField] Material glMaterial;
    [SerializeField] float starSize = 0.12f;
    [SerializeField] int extraStars = 40;
    [SerializeField] Color starColor = new Color(1f, 0.95f, 0.8f);
    [SerializeField] Color lineColor = new Color(0.35f, 0.45f, 0.7f);

    // 요광 · 개양 · 무곡 · 문곡 · 녹존 · 거문 · 탐랑 (자루 끝 → 국자 끝)
    static readonly Vector2[] dipper =
    {
        new Vector2(-3.0f, -0.5f), new Vector2(-2.0f, 0.0f), new Vector2(-1.15f, 0.1f),
        new Vector2(0.0f, 0.0f), new Vector2(0.15f, -1.0f), new Vector2(1.7f, -1.05f), new Vector2(1.6f, 0.15f),
    };
    static readonly int[] links = { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 3 };

    Vector2[] stars;

    void OnEnable()
    {
        Random.State saved = Random.state;
        Random.InitState(2337002);
        stars = new Vector2[dipper.Length + extraStars];
        dipper.CopyTo(stars, 0);
        for (int i = dipper.Length; i < stars.Length; i++)
            stars[i] = new Vector2(Random.Range(-9f, 9f), Random.Range(-3.5f, 4f));
        Random.state = saved;
    }

    void OnRenderObject()
    {
        Camera cam = Camera.current != null ? Camera.current : Camera.main;
        if (glMaterial == null || stars == null || cam == null) return;

        glMaterial.SetPass(0);
        GL.PushMatrix();
        GL.MultMatrix(transform.localToWorldMatrix);

        GL.Begin(GL.LINES);
        GL.Color(lineColor);
        for (int i = 0; i < links.Length; i += 2)
        {
            Vector2 a = stars[links[i]], b = stars[links[i + 1]];
            GL.Vertex3(a.x, a.y, 0f);
            GL.Vertex3(b.x, b.y, 0f);
        }
        GL.End();

        // 카메라의 오른쪽·위 방향을 로컬 좌표로 바꿔 별이 늘 카메라를 보게 함
        Vector3 right = transform.InverseTransformDirection(cam.transform.right);
        Vector3 up = transform.InverseTransformDirection(cam.transform.up);

        GL.Begin(GL.QUADS);
        for (int i = 0; i < stars.Length; i++)
        {
            bool main = i < dipper.Length;
            float twinkle = 0.7f + 0.3f * Mathf.Sin(Time.time * (1.5f + i % 5) + i * 2.1f);
            float size = starSize * (main ? 1f : 0.45f);
            GL.Color(starColor * twinkle * (main ? 1f : 0.6f));

            Vector3 c = new Vector3(stars[i].x, stars[i].y, 0f);
            Vector3 r = right * size, u = up * size;
            GL.Vertex(c - r - u);
            GL.Vertex(c - r + u);
            GL.Vertex(c + r + u);
            GL.Vertex(c + r - u);
        }
        GL.End();

        GL.PopMatrix();
    }
}

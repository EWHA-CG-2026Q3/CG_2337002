using UnityEngine;

// 별똥별: 몇 초마다 밤하늘(이 오브젝트의 로컬 XY 평면)을 가로지르는 빛줄기
// GL.TRIANGLES로 머리는 넓고 밝게, 꼬리는 뾰족하고 검게(가산 혼합이라 투명) 그려 꼬리가 점점 흐려짐
[ExecuteAlways]
public class Final_ShootingStars : MonoBehaviour
{
    [SerializeField] Material glMaterial;
    [SerializeField] Vector2 interval = new Vector2(2.5f, 6f);
    [SerializeField] float duration = 1.1f;
    [SerializeField] float speed = 9f;
    [SerializeField] float tailLength = 3f;
    [SerializeField] float width = 0.05f;
    [SerializeField] Color color = new Color(1f, 0.95f, 0.85f);
    [SerializeField] Rect area = new Rect(-9f, 0f, 18f, 5f);

    struct Streak { public Vector3 start, dir; public float born; }
    readonly Streak[] streaks = new Streak[3];
    float nextTime;
    System.Random random = new System.Random(2337002);

    float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);

    void OnEnable()
    {
        for (int i = 0; i < streaks.Length; i++) streaks[i].born = -100f;
        nextTime = Time.time + 1f;
    }

    void Update()
    {
        if (Time.time < nextTime) return;
        nextTime = Time.time + Range(interval.x, interval.y);
        for (int i = 0; i < streaks.Length; i++)
        {
            if (Time.time - streaks[i].born < duration) continue;
            float side = random.NextDouble() < 0.5 ? -1f : 1f;
            float a = Range(15f, 35f) * Mathf.Deg2Rad;
            streaks[i].start = new Vector3(Range(area.xMin, area.xMax), Range(area.yMin, area.yMax), 0f);
            streaks[i].dir = new Vector3(Mathf.Cos(a) * side, -Mathf.Sin(a), 0f);
            streaks[i].born = Time.time;
            break;
        }
    }

    void OnRenderObject()
    {
        Camera cam = Camera.current != null ? Camera.current : Camera.main;
        if (glMaterial == null || cam == null) return;

        glMaterial.SetPass(0);
        GL.PushMatrix();
        GL.MultMatrix(transform.localToWorldMatrix);
        Vector3 toCam = transform.InverseTransformDirection(-cam.transform.forward);

        GL.Begin(GL.TRIANGLES);
        foreach (Streak s in streaks)
        {
            float age = Time.time - s.born;
            if (age < 0f || age > duration) continue;
            float p = age / duration;
            float bright = Mathf.Sin(Mathf.PI * p);

            Vector3 head = s.start + s.dir * speed * age;
            Vector3 tail = head - s.dir * tailLength * Mathf.Min(1f, p * 2.5f);
            Vector3 side = Vector3.Cross(s.dir, toCam).normalized * width;

            GL.Color(color * bright * 2f);
            GL.Vertex(head + side);
            GL.Vertex(head - side);
            GL.Color(Color.black);
            GL.Vertex(tail);
        }
        GL.End();
        GL.PopMatrix();
    }
}

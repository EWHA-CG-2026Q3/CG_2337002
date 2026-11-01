using UnityEngine;

// 등롱: 옆선의 점들을 원 둘레로 돌려 정점을 만들고, 이웃한 두 고리를 사각형(삼각형 2개)으로 이음
// 원점 = 등롱 바닥 가운데, 끈 끝 = 천장 고리
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Mid_LanternMesh : MonoBehaviour
{
    [SerializeField] int segments = 16;
    [SerializeField] float stringLength = 0.88f;

    // 옆선의 점: (반지름, 높이, 빛 세기) — 바닥 틀 → 종이 → 위 틀 → 끈
    static readonly Vector3[] profile =
    {
        new Vector3(0f,     0f,    0f),
        new Vector3(0.10f,  0f,    0f),
        new Vector3(0.10f,  0.03f, 0f),
        new Vector3(0.10f,  0.03f, 1f),
        new Vector3(0.17f,  0.12f, 0.9f),
        new Vector3(0.19f,  0.25f, 0.8f),
        new Vector3(0.17f,  0.38f, 0.65f),
        new Vector3(0.10f,  0.47f, 0.5f),
        new Vector3(0.10f,  0.47f, 0f),
        new Vector3(0.10f,  0.50f, 0f),
        new Vector3(0.006f, 0.50f, 0f),
    };

    Vector3[] baseVertices;
    Mesh mesh;

    public Vector3[] BaseVertices => baseVertices;
    public Vector3 Hook => new Vector3(0f, profile[profile.Length - 1].y + stringLength, 0f);

    void OnEnable()
    {
        BuildMesh();
    }

    void BuildMesh()
    {
        int rings = profile.Length + 1;
        baseVertices = new Vector3[rings * segments];
        Color[] colors = new Color[rings * segments];

        for (int j = 0; j < rings; j++)
        {
            Vector3 p = j < profile.Length ? profile[j] : new Vector3(profile[j - 1].x, Hook.y, 0f);
            for (int i = 0; i < segments; i++)
            {
                float angle = 2f * Mathf.PI / segments * i;
                baseVertices[j * segments + i] = new Vector3(p.x * Mathf.Cos(angle), p.y, p.x * Mathf.Sin(angle));
                colors[j * segments + i] = new Color(p.z, p.z, p.z, 1f);
            }
        }

        int[] triangles = new int[(rings - 1) * segments * 6];
        int t = 0;
        for (int j = 0; j < rings - 1; j++)
        {
            for (int i = 0; i < segments; i++)
            {
                int a = j * segments + i;
                int b = j * segments + (i + 1) % segments;
                int c = b + segments;
                int d = a + segments;
                triangles[t++] = a; triangles[t++] = d; triangles[t++] = c;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
            }
        }

        mesh = new Mesh { name = "Lantern" };
        mesh.vertices = baseVertices;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    public void SetVertices(Vector3[] verts)
    {
        if (mesh == null) BuildMesh();
        mesh.vertices = verts;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}

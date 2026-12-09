using System.Collections.Generic;
using UnityEngine;

// 정자 소품: 옆선을 축 둘레로 돌린 회전체에 관(tube)을 붙여 만듦
// 주전자 = 몸통·뚜껑 회전체 + 곡선 부리 + 손잡이, 찻잔 = 두께 있는 회전체, 소반 = 전 달린 상판 + 휜 다리 4개, 매병 = 어깨가 넓은 병
// 원탁 = 둥근 모서리 상판과 운각(띠) 회전체 + 휜 다리 4개 + 다리를 잇는 고리
// 옆선에 같은 점을 두 번 넣으면 그 자리 모서리가 각지게 보임
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_TeawareMesh : MonoBehaviour
{
    enum Kind { Teapot, Cup, Soban, Maebyeong, Table }

    [SerializeField] Kind kind = Kind.Teapot;
    [SerializeField, Range(8, 48)] int segments = 28;
    [SerializeField, Range(4, 16)] int tubeSides = 8;

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> triangles = new List<int>();
    bool dirty = true;

    static readonly Vector2[] TeapotProfile =
    {
        new Vector2(0f, 0f), new Vector2(0.045f, 0f), new Vector2(0.045f, 0f), new Vector2(0.05f, 0.006f),
        new Vector2(0.072f, 0.028f), new Vector2(0.084f, 0.058f), new Vector2(0.08f, 0.088f),
        new Vector2(0.062f, 0.108f), new Vector2(0.042f, 0.118f), new Vector2(0.042f, 0.124f), new Vector2(0.042f, 0.124f),
        new Vector2(0.047f, 0.126f), new Vector2(0.044f, 0.136f), new Vector2(0.028f, 0.146f),
        new Vector2(0.012f, 0.15f), new Vector2(0.011f, 0.162f), new Vector2(0.016f, 0.168f), new Vector2(0f, 0.172f),
    };

    static readonly Vector2[] CupProfile =
    {
        new Vector2(0f, 0f), new Vector2(0.02f, 0f), new Vector2(0.02f, 0f), new Vector2(0.021f, 0.006f), new Vector2(0.021f, 0.006f),
        new Vector2(0.028f, 0.02f), new Vector2(0.033f, 0.038f), new Vector2(0.036f, 0.05f), new Vector2(0.036f, 0.05f),
        new Vector2(0.033f, 0.05f), new Vector2(0.033f, 0.05f), new Vector2(0.03f, 0.038f), new Vector2(0.024f, 0.02f),
        new Vector2(0.014f, 0.01f), new Vector2(0f, 0.009f),
    };

    static readonly Vector2[] SobanTopProfile =
    {
        new Vector2(0f, 0.24f), new Vector2(0.2f, 0.24f), new Vector2(0.2f, 0.24f), new Vector2(0.26f, 0.252f),
        new Vector2(0.28f, 0.262f), new Vector2(0.28f, 0.262f), new Vector2(0.285f, 0.275f), new Vector2(0.285f, 0.275f),
        new Vector2(0.272f, 0.278f), new Vector2(0.272f, 0.278f), new Vector2(0.268f, 0.27f), new Vector2(0.268f, 0.27f), new Vector2(0f, 0.27f),
    };

    static readonly Vector2[] MaebyeongProfile =
    {
        new Vector2(0f, 0f), new Vector2(0.075f, 0f), new Vector2(0.075f, 0f), new Vector2(0.08f, 0.01f),
        new Vector2(0.085f, 0.05f), new Vector2(0.095f, 0.12f), new Vector2(0.115f, 0.2f), new Vector2(0.13f, 0.25f),
        new Vector2(0.135f, 0.28f), new Vector2(0.12f, 0.31f), new Vector2(0.08f, 0.335f), new Vector2(0.045f, 0.345f),
        new Vector2(0.035f, 0.355f), new Vector2(0.035f, 0.355f), new Vector2(0.042f, 0.362f), new Vector2(0.042f, 0.375f), new Vector2(0.042f, 0.375f),
        new Vector2(0.03f, 0.375f), new Vector2(0.03f, 0.375f), new Vector2(0.027f, 0.355f), new Vector2(0f, 0.35f),
    };

    static readonly Vector2[] TableTopProfile =
    {
        new Vector2(0f, 0.655f), new Vector2(0.6f, 0.655f), new Vector2(0.6f, 0.655f), new Vector2(0.6f, 0.58f), new Vector2(0.6f, 0.58f),
        new Vector2(0.64f, 0.58f), new Vector2(0.64f, 0.58f), new Vector2(0.64f, 0.655f), new Vector2(0.64f, 0.655f),
        new Vector2(0.73f, 0.655f), new Vector2(0.745f, 0.664f), new Vector2(0.752f, 0.68f), new Vector2(0.748f, 0.695f),
        new Vector2(0.735f, 0.705f), new Vector2(0.72f, 0.705f), new Vector2(0f, 0.705f),
    };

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

        switch (kind)
        {
            case Kind.Teapot:
                Lathe(TeapotProfile);
                Tube(Bezier(new Vector3(0.07f, 0.035f, 0f), new Vector3(0.12f, 0.04f, 0f), new Vector3(0.13f, 0.08f, 0f), new Vector3(0.15f, 0.12f, 0f)),
                     0.013f, 0.006f, Vector3.forward);
                Tube(Bezier(new Vector3(-0.07f, 0.098f, 0f), new Vector3(-0.17f, 0.11f, 0f), new Vector3(-0.16f, 0.02f, 0f), new Vector3(-0.076f, 0.032f, 0f)),
                     0.007f, 0.007f, Vector3.forward);
                break;
            case Kind.Cup:
                Lathe(CupProfile);
                break;
            case Kind.Soban:
                Lathe(SobanTopProfile);
                for (int k = 0; k < 4; k++)
                {
                    float a = (45f + 90f * k) * Mathf.Deg2Rad;
                    Vector3 r = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 side = new Vector3(-r.z, 0f, r.x);
                    Tube(Bezier(r * 0.17f + Vector3.up * 0.245f, r * 0.25f + Vector3.up * 0.17f, r * 0.17f + Vector3.up * 0.06f, r * 0.23f),
                         0.016f, 0.012f, side);
                }
                break;
            case Kind.Maebyeong:
                Lathe(MaebyeongProfile);
                break;
            case Kind.Table:
                Lathe(TableTopProfile);
                for (int k = 0; k < 4; k++)
                {
                    float a = (45f + 90f * k) * Mathf.Deg2Rad;
                    Vector3 r = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 side = new Vector3(-r.z, 0f, r.x);
                    Tube(Bezier(r * 0.6f + Vector3.up * 0.62f, r * 0.72f + Vector3.up * 0.42f, r * 0.52f + Vector3.up * 0.16f, r * 0.64f),
                         0.034f, 0.026f, side);
                }
                List<Vector3> ring = new List<Vector3>();
                for (int k = 0; k <= 48; k++)
                {
                    float a = 2f * Mathf.PI * k / 48;
                    ring.Add(new Vector3(Mathf.Cos(a) * 0.58f, 0.14f, Mathf.Sin(a) * 0.58f));
                }
                Tube(ring, 0.016f, 0.016f, Vector3.up);
                break;
        }

        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null || mesh.name != "Teaware") mesh = new Mesh { name = "Teaware" };
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void Lathe(Vector2[] profile)
    {
        int start = vertices.Count;
        int cols = segments + 1;
        float length = 0f;
        for (int j = 0; j < profile.Length; j++)
        {
            if (j > 0) length += Vector2.Distance(profile[j], profile[j - 1]);
            for (int i = 0; i < cols; i++)
            {
                float angle = 2f * Mathf.PI * i / segments;
                vertices.Add(new Vector3(profile[j].x * Mathf.Cos(angle), profile[j].y, profile[j].x * Mathf.Sin(angle)));
                uvs.Add(new Vector2((float)i / segments, length * 4f));
            }
        }
        for (int j = 0; j < profile.Length - 1; j++)
        {
            for (int i = 0; i < segments; i++)
            {
                int a = start + j * cols + i;
                int b = a + 1;
                int d = a + cols;
                int c = d + 1;
                triangles.Add(a); triangles.Add(d); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
            }
        }
    }

    static List<Vector3> Bezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        List<Vector3> points = new List<Vector3>();
        for (int k = 0; k <= 12; k++)
        {
            float t = k / 12f, u = 1f - t;
            points.Add(u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3);
        }
        return points;
    }

    void Tube(List<Vector3> path, float radiusStart, float radiusEnd, Vector3 binormal)
    {
        int start = vertices.Count;
        for (int k = 0; k < path.Count; k++)
        {
            Vector3 tangent = (path[Mathf.Min(k + 1, path.Count - 1)] - path[Mathf.Max(k - 1, 0)]).normalized;
            Vector3 normal = Vector3.Cross(tangent, binormal).normalized;
            Vector3 side = Vector3.Cross(normal, tangent).normalized;
            float radius = Mathf.Lerp(radiusStart, radiusEnd, (float)k / (path.Count - 1));
            for (int j = 0; j < tubeSides; j++)
            {
                float phi = 2f * Mathf.PI * j / tubeSides;
                vertices.Add(path[k] + radius * (Mathf.Cos(phi) * normal + Mathf.Sin(phi) * side));
                uvs.Add(new Vector2((float)j / tubeSides, (float)k / (path.Count - 1)));
            }
        }
        for (int k = 0; k < path.Count - 1; k++)
        {
            for (int j = 0; j < tubeSides; j++)
            {
                int a = start + k * tubeSides + j;
                int b = start + (k + 1) * tubeSides + j;
                int c = start + (k + 1) * tubeSides + (j + 1) % tubeSides;
                int d = start + k * tubeSides + (j + 1) % tubeSides;
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(d);
            }
        }
    }
}

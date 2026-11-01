using UnityEngine;

// 천장 고리 h를 기준으로 흔들고, 등롱 자신은 세로축으로 돎
// M = T(h) · Rz · Rx · T(-h) · Ry
[ExecuteAlways]
[RequireComponent(typeof(Mid_LanternMesh))]
public class Mid_LanternSwing : MonoBehaviour
{
    [SerializeField] float swingAngle = 8f;
    [SerializeField] float swingSpeed = 1.2f;
    [SerializeField] float spinSpeed = 15f;
    [SerializeField] float phase = 0f;

    Mid_LanternMesh lantern;

    void OnEnable()
    {
        lantern = GetComponent<Mid_LanternMesh>();
    }

    void Update()
    {
        if (lantern == null || lantern.BaseVertices == null) return;

        float t = Time.time * swingSpeed + phase;
        Vector3 h = lantern.Hook;

        float[,] M = Translate(h);
        M = Multiply(M, RotateZ(swingAngle * Mathf.Sin(t)));
        M = Multiply(M, RotateX(swingAngle * 0.5f * Mathf.Sin(t * 0.7f)));
        M = Multiply(M, Translate(-h));
        M = Multiply(M, RotateY(spinSpeed * Time.time));

        Vector3[] baseVertices = lantern.BaseVertices;
        Vector3[] verts = new Vector3[baseVertices.Length];
        for (int i = 0; i < baseVertices.Length; i++)
            verts[i] = MultiplyPoint(M, baseVertices[i]);
        lantern.SetVertices(verts);
    }

    float[,] Translate(Vector3 v)
    {
        return new float[,] {
            { 1f, 0f, 0f, v.x },
            { 0f, 1f, 0f, v.y },
            { 0f, 0f, 1f, v.z },
            { 0f, 0f, 0f, 1f }
        };
    }

    float[,] RotateX(float degrees)
    {
        float c = Mathf.Cos(degrees * Mathf.Deg2Rad);
        float s = Mathf.Sin(degrees * Mathf.Deg2Rad);
        return new float[,] {
            { 1f, 0f, 0f, 0f },
            { 0f, c,  -s, 0f },
            { 0f, s,  c,  0f },
            { 0f, 0f, 0f, 1f }
        };
    }

    float[,] RotateY(float degrees)
    {
        float c = Mathf.Cos(degrees * Mathf.Deg2Rad);
        float s = Mathf.Sin(degrees * Mathf.Deg2Rad);
        return new float[,] {
            { c,  0f, s,  0f },
            { 0f, 1f, 0f, 0f },
            { -s, 0f, c,  0f },
            { 0f, 0f, 0f, 1f }
        };
    }

    float[,] RotateZ(float degrees)
    {
        float c = Mathf.Cos(degrees * Mathf.Deg2Rad);
        float s = Mathf.Sin(degrees * Mathf.Deg2Rad);
        return new float[,] {
            { c,  -s, 0f, 0f },
            { s,  c,  0f, 0f },
            { 0f, 0f, 1f, 0f },
            { 0f, 0f, 0f, 1f }
        };
    }

    float[,] Multiply(float[,] A, float[,] B)
    {
        float[,] C = new float[4, 4];
        for (int row = 0; row < 4; row++)
            for (int col = 0; col < 4; col++)
                for (int k = 0; k < 4; k++)
                    C[row, col] += A[row, k] * B[k, col];
        return C;
    }

    Vector3 MultiplyPoint(float[,] M, Vector3 v)
    {
        float[] input = { v.x, v.y, v.z, 1f };
        float[] result = new float[4];
        for (int row = 0; row < 4; row++)
            for (int col = 0; col < 4; col++)
                result[row] += M[row, col] * input[col];
        return new Vector3(result[0], result[1], result[2]);
    }
}

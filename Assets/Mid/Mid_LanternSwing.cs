using UnityEngine;

// 천장 고리 h를 기준으로 흔들고, 등롱 자신은 세로축으로 돎
// M = T(h) · Rz · Rx · T(-h) · Ry  (Matrix4x4의 각 성분을 직접 채워 곱함)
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

        Matrix4x4 M = Translate(h)
                    * RotateZ(swingAngle * Mathf.Sin(t))
                    * RotateX(swingAngle * 0.5f * Mathf.Sin(t * 0.7f))
                    * Translate(-h)
                    * RotateY(spinSpeed * Time.time);

        Vector3[] baseVertices = lantern.BaseVertices;
        Vector3[] verts = new Vector3[baseVertices.Length];
        for (int i = 0; i < baseVertices.Length; i++)
            verts[i] = M.MultiplyPoint3x4(baseVertices[i]);
        lantern.SetVertices(verts);
    }

    static Matrix4x4 Rows(Vector4 r0, Vector4 r1, Vector4 r2, Vector4 r3)
    {
        Matrix4x4 m = new Matrix4x4();
        m.SetRow(0, r0);
        m.SetRow(1, r1);
        m.SetRow(2, r2);
        m.SetRow(3, r3);
        return m;
    }

    static Matrix4x4 Translate(Vector3 v)
    {
        return Rows(new Vector4(1f, 0f, 0f, v.x),
                    new Vector4(0f, 1f, 0f, v.y),
                    new Vector4(0f, 0f, 1f, v.z),
                    new Vector4(0f, 0f, 0f, 1f));
    }

    static Matrix4x4 RotateX(float degrees)
    {
        float c = Mathf.Cos(degrees * Mathf.Deg2Rad);
        float s = Mathf.Sin(degrees * Mathf.Deg2Rad);
        return Rows(new Vector4(1f, 0f, 0f, 0f),
                    new Vector4(0f, c, -s, 0f),
                    new Vector4(0f, s, c, 0f),
                    new Vector4(0f, 0f, 0f, 1f));
    }

    static Matrix4x4 RotateY(float degrees)
    {
        float c = Mathf.Cos(degrees * Mathf.Deg2Rad);
        float s = Mathf.Sin(degrees * Mathf.Deg2Rad);
        return Rows(new Vector4(c, 0f, s, 0f),
                    new Vector4(0f, 1f, 0f, 0f),
                    new Vector4(-s, 0f, c, 0f),
                    new Vector4(0f, 0f, 0f, 1f));
    }

    static Matrix4x4 RotateZ(float degrees)
    {
        float c = Mathf.Cos(degrees * Mathf.Deg2Rad);
        float s = Mathf.Sin(degrees * Mathf.Deg2Rad);
        return Rows(new Vector4(c, -s, 0f, 0f),
                    new Vector4(s, c, 0f, 0f),
                    new Vector4(0f, 0f, 1f, 0f),
                    new Vector4(0f, 0f, 0f, 1f));
    }
}

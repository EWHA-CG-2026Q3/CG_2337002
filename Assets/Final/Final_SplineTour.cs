using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Splines;

// 시연용 카메라: C 키로 걷는 시점 ↔ Spline 투어 시점을 바꿈
// 위치 = 닫힌 Spline 위의 t 지점(t는 길이 비율), 시선 = t에 맞춰 바라볼 대상을 차례로 넘겨 가며 부드럽게 돌림
public class Final_SplineTour : MonoBehaviour
{
    [SerializeField] SplineContainer path;
    [SerializeField] Camera tourCamera;
    [SerializeField] Camera walkCamera;
    [SerializeField] Behaviour walker;
    [SerializeField] float duration = 75f;
    [SerializeField] Transform[] lookTargets;
    [SerializeField] float[] lookTimes;
    [SerializeField] float turnSpeed = 2.5f;
    [SerializeField] bool playOnStart;

    bool touring;
    float t;

    void Start()
    {
        SetTouring(playOnStart);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) SetTouring(!touring);
        if (!touring || path == null || tourCamera == null) return;

        t = Mathf.Repeat(t + Time.deltaTime / duration, 1f);
        tourCamera.transform.position = (Vector3)path.EvaluatePosition(t);

        Vector3 target = LookPoint(t);
        Quaternion want = Quaternion.LookRotation(target - tourCamera.transform.position, Vector3.up);
        tourCamera.transform.rotation = Quaternion.Slerp(tourCamera.transform.rotation, want, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
    }

    // lookTimes[i] ≤ t < lookTimes[i+1] 사이에서는 두 대상의 위치를 smoothstep으로 섞어 바라봄
    Vector3 LookPoint(float time)
    {
        int n = Mathf.Min(lookTargets.Length, lookTimes.Length);
        if (n == 0) return tourCamera.transform.position + tourCamera.transform.forward;
        for (int i = 0; i < n; i++)
        {
            float t0 = lookTimes[i];
            float t1 = i + 1 < n ? lookTimes[i + 1] : 1f + lookTimes[0];
            float tt = time < lookTimes[0] ? time + 1f : time;
            if (tt >= t0 && tt < t1)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((tt - t0) / (t1 - t0) * 2.5f - 1.5f));
                return Vector3.Lerp(lookTargets[i].position, lookTargets[(i + 1) % n].position, k);
            }
        }
        return lookTargets[0].position;
    }

    void SetTouring(bool on)
    {
        touring = on;
        if (tourCamera != null) tourCamera.enabled = on;
        if (walkCamera != null) walkCamera.enabled = !on;
        if (walker != null) walker.enabled = !on;
        if (on && tourCamera != null && path != null)
        {
            t = 0f;
            tourCamera.transform.position = (Vector3)path.EvaluatePosition(0f);
            tourCamera.transform.rotation = Quaternion.LookRotation(LookPoint(0f) - tourCamera.transform.position);
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Splines;

// 시연용 카메라: toggleKey로 걷는 시점 ↔ Spline 투어 시점을 바꿈, 투어가 여러 개면 마지막으로 켠 것만 카메라를 움직임
// 높은 곳에서 전체를 보고 내려온 뒤, 사람이 걷듯이 Spline을 따라 일정한 걸음 속도로 이동함
// 멈춤 지점(stops)에서는 속도를 줄여 서고 대상들을 차례로 바라봄, 걷는 중에는 앞길을 보다가 glances 구간에서 고개를 돌림
public class Final_SplineTour : MonoBehaviour
{
    [Serializable]
    struct Stop
    {
        public int knot;
        public float seconds;
        public Transform[] targets;
        public Behaviour[] labels;
    }

    [Serializable]
    struct Glance
    {
        public Transform target;
        public int fromKnot;
        public int toKnot;
        [Range(0f, 1f)] public float weight;
    }

    [SerializeField] Key toggleKey = Key.C;
    [SerializeField] SplineContainer path;
    [SerializeField] Camera tourCamera;
    [SerializeField] Camera walkCamera;
    [SerializeField] Behaviour walker;
    [SerializeField] int walkFromKnot = 2;
    [SerializeField] float flySpeed = 2.2f;
    [SerializeField] float walkSpeed = 1.1f;
    [SerializeField] float easeDistance = 0.9f;
    [SerializeField] float lookAhead = 2.5f;
    [SerializeField] float lookDown = 0.15f;
    [SerializeField] float glanceBlend = 1.5f;
    [SerializeField] float stepLength = 0.7f;
    [SerializeField] float bobHeight = 0.02f;
    [SerializeField] float turnSpeed = 2.2f;
    [SerializeField] float maxTurnSpeed = 0f;
    [SerializeField, Range(0f, 0.9f)] float stopHold = 0.2f;
    [SerializeField] Stop[] stops = new Stop[0];
    [SerializeField] Glance[] glances = new Glance[0];
    [SerializeField] bool playOnStart;

    static Final_SplineTour active;

    bool touring;
    float[] knotDistance;
    float length;
    float s;
    float speed;
    float walked;
    int nextStop;
    int shownStop = -2;
    bool waiting;
    float waitTime;
    float lastStopDistance;

    void Start()
    {
        SetTouring(playOnStart);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame) SetTouring(!touring);
        if (!touring || path == null || tourCamera == null) return;
        if (knotDistance == null) Prepare();

        Advance(Time.deltaTime);
        FocusLabels(FocusStop());

        // 걸음 흔들림: 한 걸음마다 위아래로 한 번, 두 걸음마다 좌우로 한 번
        Vector3 position = Position(s);
        float walkWeight = Smooth01(s - KnotDistance(walkFromKnot) + 1f);
        float stride = walked / stepLength * Mathf.PI;
        float bob = bobHeight * walkWeight * Mathf.Clamp01(speed / walkSpeed);
        Vector3 right = tourCamera.transform.right;
        right.y = 0f;
        tourCamera.transform.position = position
            + Vector3.up * (Mathf.Abs(Mathf.Sin(stride)) - 0.5f) * 2f * bob
            + right.normalized * Mathf.Sin(stride) * bob * 0.6f;

        Vector3 dir = LookDirection(position);
        if (dir.sqrMagnitude < 1e-6f) return;
        Quaternion want = Quaternion.LookRotation(dir, Vector3.up);
        Quaternion next = Quaternion.Slerp(tourCamera.transform.rotation, want, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
        if (maxTurnSpeed > 0f) next = Quaternion.RotateTowards(tourCamera.transform.rotation, next, maxTurnSpeed * Time.deltaTime);
        tourCamera.transform.rotation = next;
    }

    // 다음 멈춤 지점까지 남은 거리, 지난 멈춤 지점에서 떠난 거리로 속도를 줄이고 늘림
    void Advance(float dt)
    {
        if (waiting)
        {
            speed = 0f;
            waitTime += dt;
            if (waitTime >= stops[nextStop].seconds && nextStop < stops.Length - 1)
            {
                waiting = false;
                lastStopDistance = s;
                nextStop++;
            }
            return;
        }

        float stopAt = nextStop < stops.Length ? KnotDistance(stops[nextStop].knot) : length;
        float baseSpeed = Mathf.Lerp(flySpeed, walkSpeed, Smooth01((s - KnotDistance(walkFromKnot) + 2f) / 2f));
        float ease = easeDistance * baseSpeed / walkSpeed;
        float k = Smooth01(Mathf.Min(stopAt - s, s - lastStopDistance) / ease);
        speed = baseSpeed * Mathf.Lerp(0.15f, 1f, k);

        float ds = speed * dt;
        if (s + ds >= stopAt)
        {
            ds = stopAt - s;
            s = stopAt;
            if (nextStop < stops.Length)
            {
                waiting = true;
                waitTime = 0f;
            }
            else speed = 0f;
        }
        else s += ds;
        walked += ds;
    }

    // 걷는 중: 앞길 방향 + glance 대상 + 다가가는/떠나는 멈춤 지점의 대상을 가중치로 섞음
    Vector3 LookDirection(Vector3 position)
    {
        // 멈춤: 첫 대상을 잠깐 보다가 대상들 사이를 이어서 부드럽게 훑음
        if (waiting)
        {
            Transform[] targets = stops[nextStop].targets;
            if (targets == null || targets.Length == 0) return tourCamera.transform.forward;
            int n = targets.Length;
            float u = n > 1 ? Smooth01((waitTime / stops[nextStop].seconds - stopHold) / (1f - stopHold)) * (n - 1) : 0f;
            int i = Mathf.Min((int)u, Mathf.Max(0, n - 2));
            Transform a = targets[i], b = targets[Mathf.Min(i + 1, n - 1)];
            if (a == null || b == null) return tourCamera.transform.forward;
            return Vector3.Lerp(a.position, b.position, u - i) - position;
        }

        // 앞길은 수평 방향만 써서 계단을 오르내릴 때 고개가 끄덕이지 않게 함
        Vector3 ahead = Position(Mathf.Min(s + lookAhead, length)) - position;
        ahead.y = 0f;
        if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.ProjectOnPlane(tourCamera.transform.forward, Vector3.up);
        ahead = ahead.normalized;
        ahead.y = -lookDown;
        ahead = ahead.normalized;

        Vector3 sum = Vector3.zero;
        float total = 0f;
        foreach (Glance g in glances)
        {
            if (g.target == null) continue;
            float from = KnotDistance(g.fromKnot), to = KnotDistance(g.toKnot);
            float ramp = Mathf.Max(0.05f, Mathf.Min(glanceBlend, (to - from) / 3f));
            float w = g.weight * Smooth01((s - from) / ramp) * Smooth01((to - s) / ramp);
            if (w <= 0f) continue;
            sum += (g.target.position - position).normalized * w;
            total += w;
        }

        if (nextStop < stops.Length && HasTargets(stops[nextStop]))
        {
            float w = 1f - Smooth01((KnotDistance(stops[nextStop].knot) - s) / (glanceBlend * 1.5f));
            sum += (stops[nextStop].targets[0].position - position).normalized * w;
            total += w;
        }
        if (nextStop > 0 && HasTargets(stops[nextStop - 1]))
        {
            Transform[] last = stops[nextStop - 1].targets;
            float w = 1f - Smooth01((s - lastStopDistance) / glanceBlend);
            if (last[last.Length - 1] != null) sum += (last[last.Length - 1].position - position).normalized * w;
            total += w;
        }

        if (total > 1f) sum /= total;
        return ahead * Mathf.Max(0f, 1f - total) + sum;
    }

    // 멈춤 지점마다 labels가 있으면 그 지점의 이름표만 켬, 앞 구간의 절반까지는 지난 지점의 이름표를 유지함
    int FocusStop()
    {
        if (waiting || nextStop == 0 || nextStop >= stops.Length) return Mathf.Min(nextStop, stops.Length - 1);
        float half = (KnotDistance(stops[nextStop].knot) + lastStopDistance) * 0.5f;
        return s < half ? nextStop - 1 : nextStop;
    }

    void FocusLabels(int stop)
    {
        if (stops == null || stop == shownStop) return;
        shownStop = stop;
        foreach (Stop st in stops)
            if (st.labels != null)
                foreach (Behaviour b in st.labels)
                    if (b != null) b.enabled = stop < 0;
        if (stop >= 0 && stops[stop].labels != null)
            foreach (Behaviour b in stops[stop].labels)
                if (b != null) b.enabled = true;
    }

    void Release()
    {
        touring = false;
        FocusLabels(-1);
    }

    void OnDisable() => FocusLabels(-1);

    static bool HasTargets(Stop stop) => stop.targets != null && stop.targets.Length > 0 && stop.targets[0] != null;

    float KnotDistance(int knot) => knotDistance[Mathf.Clamp(knot, 0, knotDistance.Length - 1)];

    Vector3 Position(float distance)
    {
        return (Vector3)path.EvaluatePosition(length > 0f ? distance / length : 0f);
    }

    static float Smooth01(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    void Prepare()
    {
        stops ??= new Stop[0];
        glances ??= new Glance[0];
        Spline spline = path.Spline;
        knotDistance = new float[spline.Count];
        float d = 0f;
        for (int i = 0; i < spline.Count; i++)
        {
            knotDistance[i] = d;
            if (i < spline.Count - 1) d += spline.GetCurveLength(i);
        }
        length = d;
    }

    void SetTouring(bool on)
    {
        if (on && active != null && active != this) active.Release();
        if (on) active = this;
        else if (active == this) active = null;
        touring = on;
        if (!on) FocusLabels(-1);
        if (tourCamera != null) tourCamera.enabled = on;
        if (walkCamera != null) walkCamera.enabled = !on;
        if (walker != null) walker.enabled = !on;
        if (on && tourCamera != null && path != null)
        {
            Prepare();
            s = 0f;
            walked = 0f;
            speed = 0f;
            nextStop = 0;
            waiting = stops.Length > 0 && stops[0].knot == 0;
            lastStopDistance = waiting ? 0f : -easeDistance;
            waitTime = 0f;
            Vector3 start = Position(0f);
            tourCamera.transform.position = start;
            Vector3 dir = LookDirection(start);
            if (dir.sqrMagnitude > 1e-6f) tourCamera.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }
    }
}

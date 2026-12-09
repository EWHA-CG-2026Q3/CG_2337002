using UnityEngine;

// 3단계 Hierarchy: 부모(이 오브젝트) → 불티(자식) → 불씨(손자)
// 부모가 돌면 불티들이 화로 위를 맴돌고, 불티는 위아래로 떠다니며 스스로 돌아 그 자식인 불씨가 불티 둘레를 돎
public class Mid_SparkOrbit : MonoBehaviour
{
    [SerializeField] float orbitSpeed = 60f;
    [SerializeField] float bobHeight = 0.06f;
    [SerializeField] float bobSpeed = 2.5f;
    [SerializeField] float spinSpeed = 240f;

    Vector3[] startPositions;

    void Start()
    {
        startPositions = new Vector3[transform.childCount];
        for (int i = 0; i < startPositions.Length; i++)
            startPositions[i] = transform.GetChild(i).localPosition;
    }

    void Update()
    {
        transform.localRotation = Quaternion.Euler(0f, orbitSpeed * Time.time, 0f);

        for (int i = 0; i < startPositions.Length; i++)
        {
            Transform spark = transform.GetChild(i);
            float bob = Mathf.Sin(Time.time * bobSpeed + i * 1.3f) * bobHeight;
            spark.localPosition = startPositions[i] + new Vector3(0f, bob, 0f);
            spark.localRotation = Quaternion.Euler(0f, spinSpeed * Time.time + i * 60f, 0f);
        }
    }
}

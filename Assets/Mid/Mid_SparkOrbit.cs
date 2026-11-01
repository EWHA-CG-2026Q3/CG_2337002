using UnityEngine;

// 부모(이 오브젝트)가 돌면 자식 불티들이 함께 화로 위를 맴돌고, 자식은 저마다 위아래로 떠다님
public class Mid_SparkOrbit : MonoBehaviour
{
    [SerializeField] float orbitSpeed = 60f;
    [SerializeField] float bobHeight = 0.06f;
    [SerializeField] float bobSpeed = 2.5f;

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
            float bob = Mathf.Sin(Time.time * bobSpeed + i * 1.3f) * bobHeight;
            transform.GetChild(i).localPosition = startPositions[i] + new Vector3(0f, bob, 0f);
        }
    }
}

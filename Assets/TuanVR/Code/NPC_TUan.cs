using UnityEngine;

public class NPC_TUan : MonoBehaviour
{
    public float speed = 2f;
    public float distance = 5f;
    public float turnSpeed = 5f;

    private Vector3 startPosition;
    private bool goingForward = true;

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        // Di chuyển
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        // Khoảng cách đã đi
        float distanceTravelled = Vector3.Distance(startPosition, transform.position);

        // Đến điểm cuối
        if (distanceTravelled >= distance)
        {
            goingForward = !goingForward;

            // Quay đầu
            transform.Rotate(0, 180f, 0);

            // Đặt lại mốc
            startPosition = transform.position;
        }
    }
}
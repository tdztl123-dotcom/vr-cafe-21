using System;
using UnityEngine;

public class Clock : MonoBehaviour
{
    [Header("Kéo các kim vào đây")]
    [SerializeField] private Transform secondsHand;
    [SerializeField] private Transform minutesHand;
    [SerializeField] private Transform hoursHand;

    [Header("Bật nếu kim quay ngược chiều")]
    [SerializeField] private bool reverseDirection = false;

    private Quaternion secondsStartRotation;
    private Quaternion minutesStartRotation;
    private Quaternion hoursStartRotation;

    private void Awake()
    {
        if (secondsHand != null)
            secondsStartRotation = secondsHand.localRotation;

        if (minutesHand != null)
            minutesStartRotation = minutesHand.localRotation;

        if (hoursHand != null)
            hoursStartRotation = hoursHand.localRotation;
    }

    private void Update()
    {
        DateTime now = DateTime.Now;

        float seconds = now.Second + now.Millisecond / 1000f;
        float minutes = now.Minute + seconds / 60f;
        float hours = (now.Hour % 12) + minutes / 60f;

        float direction = reverseDirection ? -1f : 1f;

        RotateHand(secondsHand, secondsStartRotation, seconds * 6f * direction);
        RotateHand(minutesHand, minutesStartRotation, minutes * 6f * direction);
        RotateHand(hoursHand, hoursStartRotation, hours * 30f * direction);
    }

    private void RotateHand(Transform hand, Quaternion startRotation, float angle)
    {
        if (hand == null)
            return;

        // Trục X vuông góc với mặt đồng hồ.
        hand.localRotation =
            Quaternion.AngleAxis(angle, Vector3.right) * startRotation;
    }
}
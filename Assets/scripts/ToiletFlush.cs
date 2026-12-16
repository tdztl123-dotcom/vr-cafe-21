using UnityEngine;
using System.Collections;

public class ToiletFlush : MonoBehaviour
{
    public Transform water;
    public AudioSource flushAudio;

    public float dropDistance = 0.04f;
    public float duration = 3f;

    private bool flushing;

    [ContextMenu("Test Flush (Play Mode)")]
    public void Flush()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[ToiletFlush] Enter Play Mode before testing.", this);
            return;
        }
        if (water == null)
            Debug.LogWarning("[ToiletFlush] Water is not assigned.", this);
        if (water == null || flushing)
            return;

        StartCoroutine(FlushRoutine());
    }

    private IEnumerator FlushRoutine()
    {
        flushing = true;

        Vector3 originalPosition = water.localPosition;
        float totalTime = Mathf.Max(duration, 0.1f);

        if (flushAudio != null)
            flushAudio.Play();

        Debug.Log("[ToiletFlush] START " + name + " water=" + water.name + " y=" + originalPosition.y, this);
        float minimumY = originalPosition.y;
        float elapsed = 0f;

        while (elapsed < totalTime)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / totalTime);

            // Nước hạ xuống nhanh, sau đó đầy lại chậm.
            float depth = progress < 0.3f
                ? progress / 0.3f
                : (1f - progress) / 0.7f;

            water.localPosition =
                originalPosition + Vector3.down * dropDistance * depth;

            minimumY = Mathf.Min(minimumY, water.localPosition.y);
            yield return null;
        }

        water.localPosition = originalPosition;
        flushing = false;
        Debug.Log("[ToiletFlush] COMPLETE " + name + " minY=" + minimumY + " restoredY=" + water.localPosition.y, this);
    }
}


using UnityEngine;
using UnityEngine.Video;

public class battatTV : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public Renderer screenRenderer;

    private bool isOn = true;

    public void ToggleTV()
    {
        isOn = !isOn;

        if (isOn)
        {
            // Bật TV
            screenRenderer.enabled = true;
            videoPlayer.Play();

            Debug.Log("TV ON");
        }
        else
        {
            // Tắt TV
            videoPlayer.Pause();
            screenRenderer.enabled = false;

            Debug.Log("TV OFF");
        }
    }
}
using UnityEngine;
using UnityEngine.Video;

public class TVPower : MonoBehaviour
{
    [SerializeField] Renderer screen;
    [SerializeField] Material screenOff;
    [SerializeField] Material screenOn;
    [SerializeField] VideoPlayer videoPlayer;

    bool isOn;

    void Start()
    {
        SetPower(false);
    }

    public void TogglePower()
    {
        SetPower(!isOn);
    }

    void SetPower(bool turnOn)
    {
        isOn = turnOn;

        if (screen != null)
            screen.material = isOn ? screenOn : screenOff;

        if (videoPlayer != null)
        {
            if (isOn) videoPlayer.Play();
            else videoPlayer.Pause();
        }
    }
}
using UnityEngine;

public class RadioControll : MonoBehaviour
{
    [Header("Audio Settings")]
    public AudioSource radioAudio;

    [Range(0f, 1f)]
    public float volumeStep = 0.1f;

    private bool isOn = false;
    private float currentVolume = 0.5f;

    void Start()
    {
        radioAudio.volume = currentVolume;
        radioAudio.playOnAwake = false;
        radioAudio.Stop();
    }

    // Tang am luong
    public void VolumeUp()
    {
        currentVolume += volumeStep;
        currentVolume = Mathf.Clamp01(currentVolume);

        radioAudio.volume = currentVolume;

        Debug.Log("Volume: " + currentVolume);
    }

    // Giam am luong
    public void VolumeDown()
    {
        currentVolume -= volumeStep;
        currentVolume = Mathf.Clamp01(currentVolume);

        radioAudio.volume = currentVolume;

        Debug.Log("Volume: " + currentVolume);
    }

    // Bat / Tat radio
    public void ToggleRadio()
    {
        isOn = !isOn;

        if (isOn)
        {
            radioAudio.Play();
            Debug.Log("Radio ON");
        }
        else
        {
            radioAudio.Stop();
            Debug.Log("Radio OFF");
        }
    }
}
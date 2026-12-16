using UnityEngine;
using UnityEngine.Video;

public class TV : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public Renderer render;
    public Material tatTV;
    public Material BatTv;
    bool ison = false;
    void Start()
    {
        videoPlayer.Stop();
        render.material = tatTV;
    }

    // Update is called once per frame
    public void KiemSoatTV()
    {
        ison = !ison;
        if (ison)
        {
            render.material = BatTv;
            videoPlayer.Play();
        }
        else
        {
            videoPlayer.Stop();
            render.material = tatTV;
        }
    }
}

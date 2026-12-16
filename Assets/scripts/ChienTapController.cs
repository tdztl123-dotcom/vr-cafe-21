using UnityEngine;

public class ChienTapController : MonoBehaviour
{
    public Transform lever;
    public GameObject waterStream;
    public TextMesh statusLabel;
    public bool flowing;
    Quaternion closedRotation;
    Vector3 streamScale;
    void Awake(){if(lever)closedRotation=lever.localRotation;if(waterStream)streamScale=waterStream.transform.localScale;Apply();}
    void Update()
    {
        if(flowing && waterStream)
        {
            float pulse=1f+.06f*Mathf.Sin(Time.time*19f);
            waterStream.transform.localScale=new Vector3(streamScale.x*pulse,streamScale.y,streamScale.z*pulse);
        }
    }
    [ContextMenu("Test - Tap On Off (Play Mode)")]
    public void ToggleFlow(){flowing=!flowing;Apply();Debug.Log("[ChienTap] "+name+" water="+flowing,this);}
    void Apply()
    {
        if(waterStream)waterStream.SetActive(flowing);
        if(lever)lever.localRotation=closedRotation*(flowing ? Quaternion.Euler(-22f,0,0) : Quaternion.identity);
        if(statusLabel)statusLabel.text=flowing ? "NUOC: BAT" : "NUOC: TAT";
    }
}

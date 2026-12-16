using UnityEngine;

public class UIQUAT : MonoBehaviour
{
    public GameObject Uiquat;
        void Start()
    {
        Uiquat.SetActive(false);
    }

    // Update is called once per frame
    public void Batuiquat()
    {
        Uiquat.SetActive(true);
    }
    public void TatUiquat()
    {
        Uiquat.SetActive(false);
    }
}

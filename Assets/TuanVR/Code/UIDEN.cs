using UnityEngine;

public class UIDEN : MonoBehaviour
{   public GameObject Uiden;
    void Start()
    {
        Uiden.SetActive(false);
    }

    // Update is called once per frame
    public void Batui()
    {
        Uiden.SetActive(true);
    }
    public void Tatui()
    {
        Uiden.SetActive(false);
    }
}

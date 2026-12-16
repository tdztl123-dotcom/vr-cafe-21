using UnityEngine;

public class Batquat : MonoBehaviour
{
    public Animator batquat;
    bool ison = false;
    void Start()
    {
        
    }

    // Update is called once per frame
    public void Batquatt(){
        ison = !ison;
        batquat.enabled = ison;
    }
}

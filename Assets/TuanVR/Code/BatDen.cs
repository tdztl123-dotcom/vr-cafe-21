using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;

public class BatDen : MonoBehaviour
{
    public Light Den1;
    public Light Den2;
    public Light Den3;
    bool on = false;
    void Start()
    {
        
    }

    // Update is called once per frame
    public void batden()
    {
        on = !on;
        Den1.enabled = on;
        Den2.enabled = on;
        Den3.enabled = on;
    }
}

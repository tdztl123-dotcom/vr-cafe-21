using UnityEngine;

public class OpenWindow : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] private Animator windowAnimator;
    private bool IsOpen ;

    private void Start()
    {
        windowAnimator .SetBool("IsOpen", IsOpen);
    }

    public void ToggleWindow()
    {
        IsOpen = !IsOpen;
        windowAnimator.SetBool("IsOpen", IsOpen);
    }
}

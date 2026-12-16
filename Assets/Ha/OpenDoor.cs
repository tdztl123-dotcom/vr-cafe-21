using UnityEngine;

public class OpenDoor : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] private Animator doorAnimator;
    private bool IsOpen ;

    private void Start()
    {
        doorAnimator.SetBool("IsOpen", IsOpen);
    }

    public void ToggleDoor()
    {
        IsOpen = !IsOpen;
        doorAnimator.SetBool("IsOpen", IsOpen);
    }
}

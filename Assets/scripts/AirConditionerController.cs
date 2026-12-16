using UnityEngine;

public class AirConditionerController : MonoBehaviour
{
    [SerializeField] private Animator flapAnimator;
    [SerializeField] private GameObject statusLight;

    private bool isOn;

    private void Start()
    {
        isOn = false;
        flapAnimator.SetBool("IsOn", isOn);

        if (statusLight != null)
            statusLight.SetActive(isOn);
    }

    public void TogglePower()
    {
        isOn = !isOn;
        flapAnimator.SetBool("IsOn", isOn);

        if (statusLight != null)
            statusLight.SetActive(isOn);
    }
}
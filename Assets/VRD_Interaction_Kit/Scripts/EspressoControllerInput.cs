using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Trigger presses operate coffee buttons without requiring the user to grip/select them first.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(XRRayInteractor))]
[DefaultExecutionOrder(100)]
public sealed class EspressoControllerInput : MonoBehaviour
{
    XRRayInteractor ray;
    void Awake(){ray=GetComponent<XRRayInteractor>();}
    void LateUpdate(){
        if(!ray || !ray.isActiveAndEnabled || !ray.activateInput.ReadWasPerformedThisFrame())return;
        if(!ray.TryGetCurrent3DRaycastHit(out var hit))return;
        var control=hit.collider.GetComponentInParent<EspressoControl>();
        if(control && control.isActiveAndEnabled)control.UseFromXR(ray);
        else {var cup=hit.collider.GetComponentInParent<EspressoCup>();if(cup && cup.AtLimit)cup.Use();}
    }
}

using UnityEngine;

/// <summary>Drives imported walk and stop/twist clips on an Animator.</summary>
[DisallowMultipleComponent]
public sealed class VRWalkAnimationDriver : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] string walkState = "Walk";
    [SerializeField] string stopTwistState = "StopTwistR";
    [SerializeField, Min(0f)] float movementThreshold = 0.08f;
    [SerializeField, Min(0f)] float crossFadeSeconds = 0.12f;
    [Tooltip("Optional. If empty, planar Rigidbody velocity is used.")]
    [SerializeField] Rigidbody movementBody;
    [Tooltip("Optional. If empty, CharacterController velocity is used.")]
    [SerializeField] CharacterController characterController;

    int walkHash, stopHash;
    bool wasMoving;

    void Awake()
    {
        if (!animator) animator = GetComponentInChildren<Animator>();
        walkHash = Animator.StringToHash(walkState);
        stopHash = Animator.StringToHash(stopTwistState);
    }

    void Update()
    {
        if (!animator || !animator.runtimeAnimatorController) return;
        Vector3 velocity = movementBody ? movementBody.linearVelocity :
            characterController ? characterController.velocity : Vector3.zero;
        velocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
        bool moving = velocity.magnitude > movementThreshold;
        if (moving == wasMoving) return;
        wasMoving = moving;
        animator.CrossFade(moving ? walkHash : stopHash, crossFadeSeconds, 0);
    }
}

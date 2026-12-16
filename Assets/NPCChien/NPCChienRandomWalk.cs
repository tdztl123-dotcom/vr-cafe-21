using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Wanders over a private, world-space NavMesh without modifying the map.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(NavMeshAgent))]
public sealed class NPCChienRandomWalk : MonoBehaviour
{
    [Header("Navigation data — use the inspector's Bake button after changing the map")]
    public NavMeshData mapNavMesh;
    [HideInInspector] public int bakedAgentTypeID;
    public Transform[] walkableGroundRoots;
    [Min(0)] public float rootHeightOffset;
    [Header("Walking")]
    [Min(.1f)] public float speed = 1.0f;
    [Min(.05f)] public float radius = .25f;
    [Min(.2f)] public float height = 2.2f;
    [Min(.1f)] public float minimumTripDistance = 2f;
    public Vector2 pauseSeconds = new Vector2(1f, 3f);
    [Range(1, 64)] public int destinationAttempts = 32;
    [Header("Return patrol")]
    public bool returnToStartAfterEachTrip;
    [Min(.1f)] public float turnAnimationSeconds = .8f;
    [Header("This NPC's animation only")]
    public AnimationClip walkClip;
    public AnimationClip turnClip;
    public AnimationClip idleClip;

    NavMeshAgent agent;
    Animator animator;
    NavMeshDataInstance dataInstance;
    NavMeshPath candidatePath;
    NavMeshTriangulation triangles;
    double[] cumulativeAreas;
    double totalArea;
    float nextDecision;
    float nextProgressCheck;
    float nextGroundCheck;
    readonly RaycastHit[] groundHits = new RaycastHit[16];
    Vector3 progressPosition;
    Vector3 homePosition;
    bool returningHome;
    float turnAnimationUntil;
    bool travelling;
    AnimationClip currentAnimation;
    RuntimeAnimatorController originalController;
    AnimatorOverrideController walkingController;
    AnimationClip originalClip;
    bool originalRootMotion;
    bool animationPrepared;
    readonly List<KeyValuePair<AnimationClip, AnimationClip>> overrides = new();

    void OnEnable()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
        agent.enabled = false;
        if (!mapNavMesh)
        {
            Debug.LogError(name + ": Chưa có dữ liệu NavMesh. Chọn NPC và bấm Bake Map For This NPC.", this);
            enabled = false;
            return;
        }

        // Data was baked in world coordinates. Never attach its position to the moving NPC.
        dataInstance = NavMesh.AddNavMeshData(mapNavMesh, Vector3.zero, Quaternion.identity);
        agent.agentTypeID = bakedAgentTypeID;
        agent.speed = speed;
        agent.radius = radius;
        agent.height = height;
        agent.baseOffset = rootHeightOffset;
        agent.acceleration = 5f;
        agent.angularSpeed = 180f;
        agent.stoppingDistance = .18f;
        agent.autoBraking = true;
        agent.autoRepath = true;
        agent.autoTraverseOffMeshLink = false; // No automatic jumps across edges or gaps.
        agent.updatePosition = true;
        agent.updateRotation = true;

        var filter = QueryFilter();
        Vector3 feet = transform.position - Vector3.up * rootHeightOffset;
        if (!NavMesh.SamplePosition(feet, out var start, .6f, filter)
            || Vector2.Distance(new Vector2(feet.x, feet.z), new Vector2(start.position.x, start.position.z)) > .4f
            || Mathf.Abs(feet.y - start.position.y) > .4f)
        {
            Debug.LogError(name + ": NPC không ở gần vùng đất đi được. Đặt NPC trên mặt đất rồi Bake lại.", this);
            enabled = false;
            return;
        }

        transform.position = start.position + Vector3.up * rootHeightOffset;
        homePosition = start.position;
        returningHome = false;
        agent.enabled = true;
        if (!agent.isOnNavMesh)
        {
            Debug.LogError(name + ": Không thể đặt NPC lên NavMesh. NPC sẽ đứng yên.", this);
            enabled = false;
            return;
        }

        candidatePath = new NavMeshPath();
        BuildSamplingTable();
        PrepareAnimation();
        nextDecision = Time.time + .4f;
        progressPosition = transform.position;
        nextProgressCheck = Time.time + 3f;
    }

    NavMeshQueryFilter QueryFilter() => new NavMeshQueryFilter
    {
        agentTypeID = agent.agentTypeID,
        areaMask = agent.areaMask
    };

    void BuildSamplingTable()
    {
        triangles = NavMesh.CalculateTriangulation();
        int count = triangles.indices.Length / 3;
        cumulativeAreas = new double[count];
        totalArea = 0;
        for (int t = 0; t < count; t++)
        {
            Vector3 a = triangles.vertices[triangles.indices[t * 3]];
            Vector3 b = triangles.vertices[triangles.indices[t * 3 + 1]];
            Vector3 c = triangles.vertices[triangles.indices[t * 3 + 2]];
            // Sample by surface area, rather than choosing triangle numbers uniformly.
            totalArea += Vector3.Cross(b - a, c - a).magnitude * .5;
            cumulativeAreas[t] = totalArea;
        }
    }

    Vector3 SampleMapPoint()
    {
        double ticket = UnityEngine.Random.value * totalArea;
        int t = Array.BinarySearch(cumulativeAreas, ticket);
        if (t < 0) t = ~t;
        t = Mathf.Min(t, cumulativeAreas.Length - 1);
        Vector3 a = triangles.vertices[triangles.indices[t * 3]];
        Vector3 b = triangles.vertices[triangles.indices[t * 3 + 1]];
        Vector3 c = triangles.vertices[triangles.indices[t * 3 + 2]];
        float u = Mathf.Sqrt(UnityEngine.Random.value);
        float v = UnityEngine.Random.value;
        return (1f - u) * a + u * (1f - v) * b + u * v * c;
    }

    void Update()
    {
        if (!agent || !agent.enabled || !agent.isOnNavMesh)
        {
            SetWalkingAnimation(false);
            return;
        }

        if (travelling && Time.time >= nextGroundCheck)
        {
            nextGroundCheck = Time.time + .08f;
            Vector3 feet = transform.position - Vector3.up * rootHeightOffset;
            Vector3 direction = Vector3.ProjectOnPlane(agent.desiredVelocity, Vector3.up).normalized;
            Vector3 ahead = feet + direction * Mathf.Max(.18f, speed * .2f);
            if (!HasGroundFootprint(feet) || !HasGroundFootprint(ahead)) Pause();
        }

        if (travelling && !agent.pathPending)
        {
            if (agent.pathStatus != NavMeshPathStatus.PathComplete)
                Pause(); // Never follow an incomplete route.
            else if (agent.remainingDistance <= agent.stoppingDistance + .08f)
                Pause(true);
            else if (Time.time >= nextProgressCheck)
            {
                if ((transform.position - progressPosition).sqrMagnitude < .04f)
                    Pause(); // Blocked: stop, wait, then choose a different reachable destination.
                progressPosition = transform.position;
                nextProgressCheck = Time.time + 3f;
            }
        }

        if (!travelling && Time.time >= nextDecision)
            ChooseDestination();

        SetWalkingAnimation(travelling && agent.velocity.sqrMagnitude > .025f);
    }

    void ChooseDestination()
    {
        if (totalArea <= 0 || cumulativeAreas.Length == 0)
        {
            nextDecision = Time.time + 2f;
            return;
        }

        var filter = QueryFilter();
        for (int attempt = 0; attempt < destinationAttempts; attempt++)
        {
            NavMeshHit hit;
            if (returnToStartAfterEachTrip && returningHome)
            {
                if (!NavMesh.SamplePosition(homePosition, out hit, .25f, filter))
                {
                    nextDecision = Time.time + 1.5f;
                    return;
                }
            }
            else if (!NavMesh.SamplePosition(SampleMapPoint(), out hit, .20f, filter)) continue;
            if (!HasAllowedGround(hit.position)) continue;
            Vector3 delta = hit.position - agent.nextPosition;
            delta.y = 0;
            if (!(returnToStartAfterEachTrip && returningHome) &&
                delta.sqrMagnitude < minimumTripDistance * minimumTripDistance)
                continue;
            // The built mesh already includes the NPC radius; this extra margin avoids edge targets.
            if (NavMesh.FindClosestEdge(hit.position, out var edge, filter) && edge.distance < .06f)
                continue;
            if (!agent.CalculatePath(hit.position, candidatePath)
                || candidatePath.status != NavMeshPathStatus.PathComplete)
                continue;

            agent.isStopped = false;
            if (!agent.SetPath(candidatePath))
                continue;
            travelling = true;
            progressPosition = transform.position;
            nextProgressCheck = Time.time + 3f;
            return;
        }

        nextDecision = Time.time + 1.5f; // Fail closed; do not teleport or walk off the mesh.
    }


    bool HasAllowedGround(Vector3 feet)
    {
        if (walkableGroundRoots == null) return false;
        int count = Physics.RaycastNonAlloc(feet + Vector3.up * .35f, Vector3.down,
            groundHits, .8f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Transform hit = groundHits[i].collider.transform;
            foreach (var ground in walkableGroundRoots)
                if (ground && (hit == ground || hit.IsChildOf(ground)))
                    return true;
        }
        return false;
    }

    bool HasGroundFootprint(Vector3 feet)
    {
        float margin = radius * .7f;
        return HasAllowedGround(feet)
            && HasAllowedGround(feet + Vector3.right * margin)
            && HasAllowedGround(feet - Vector3.right * margin)
            && HasAllowedGround(feet + Vector3.forward * margin)
            && HasAllowedGround(feet - Vector3.forward * margin);
    }

    void Pause(bool reachedDestination = false)
    {
        travelling = false;
        agent.isStopped = true;
        agent.ResetPath();
        if (reachedDestination && returnToStartAfterEachTrip)
        {
            returningHome = !returningHome;
            turnAnimationUntil = Time.time + turnAnimationSeconds;
        }
        nextDecision = Time.time + UnityEngine.Random.Range(
            Mathf.Max(0, pauseSeconds.x), Mathf.Max(pauseSeconds.x, pauseSeconds.y));
    }

    void PrepareAnimation()
    {
        if (!animator) return;
        animationPrepared = true;
        originalRootMotion = animator.applyRootMotion;
        animator.applyRootMotion = false; // Only the NavMeshAgent moves the NPC.
        originalController = animator.runtimeAnimatorController;
        if (!originalController) return;
        var clips = originalController.animationClips;
        if (clips.Length == 0) return;
        originalClip = clips[0];
        walkingController = new AnimatorOverrideController(originalController);
        animator.runtimeAnimatorController = walkingController;
        currentAnimation = null;
    }

    void SetWalkingAnimation(bool moving)
    {
        if (!walkingController || !animator || !originalClip) return;
        AnimationClip desired = moving ? walkClip :
            Time.time < turnAnimationUntil && turnClip ? turnClip :
            idleClip ? idleClip : originalClip;

        if (desired && currentAnimation != desired)
        {
            currentAnimation = desired;
            int state = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
            overrides.Clear();
            overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(
                originalClip, desired));
            walkingController.ApplyOverrides(overrides);
            animator.Play(state, 0, 0f);
            return;
        }

        // Lặp bước chân nếu clip đi bộ chưa bật Loop Time.
        if (moving)
        {
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.normalizedTime >= 1f)
                animator.Play(
                    state.fullPathHash, 0, state.normalizedTime % 1f);
        }
    }

    void OnDisable()
    {
        travelling = false;
        if (agent)
        {
            if (agent.enabled && agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
        }
        if (dataInstance.valid) dataInstance.Remove();
        if (animator && animationPrepared)
        {
            if (animator.runtimeAnimatorController == walkingController)
                animator.runtimeAnimatorController = originalController;
            animator.applyRootMotion = originalRootMotion;
        }
        if (walkingController) Destroy(walkingController);
        walkingController = null;
        originalController = null;
        animationPrepared = false;
    }

    void OnValidate()
    {
        speed = Mathf.Max(.1f, speed);
        radius = Mathf.Max(.05f, radius);
        height = Mathf.Max(radius * 2, height);
        pauseSeconds.x = Mathf.Max(0, pauseSeconds.x);
        pauseSeconds.y = Mathf.Max(pauseSeconds.x, pauseSeconds.y);
    }
}

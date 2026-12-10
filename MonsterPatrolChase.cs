using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Monster AI driven by a NavMeshAgent. The agent handles pathfinding around
/// walls/furniture and stays glued to the baked NavMesh, which eliminates the
/// old floor-raycast teleport/glitch behaviour.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class MonsterPatrolChase : MonoBehaviour
{
    [Header("Target and detection")]
    [SerializeField] private Transform player;
    [SerializeField] private float sightDistance = 1400f;
    [SerializeField, Range(1f, 180f)] private float sightAngle = 180f;
    [SerializeField] private float loseTargetDistance = 2200f;
    [SerializeField] private float targetMemoryDuration = 3f;

    [SerializeField] private LayerMask lineOfSightMask = ~0;
    [Tooltip("Eye height for line-of-sight checks (world units, ~head height).")]
    [SerializeField] private float eyeHeight = 250f;
    [Tooltip("If the player is within this distance, the monster senses them even without clear line of sight (through props).")]
    [SerializeField] private float proximitySenseDistance = 250f;

    [Header("Patrol")]
    [Tooltip("Assign any number of waypoints. The monster loops from the last point back to the first.")]
    [SerializeField] private Transform[] patrolWaypoints;
    [SerializeField] private float patrolSpeed = 120f;
    [SerializeField] private float waypointReachDistance = 60f;
    [Tooltip("How long to pause and look around at each waypoint before moving on.")]
    [SerializeField] private float waypointPause = 1.2f;

    [Header("Chase")]
    [SerializeField] private float chaseSpeed = 260f;
    [SerializeField] private float attackDistance = 90f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float chaseRepathInterval = 0.3f;
    [SerializeField] private float chaseRepathDistance = 35f;


    [Header("Agent tuning")]
    [Tooltip("Angular speed of the NavMeshAgent (deg/sec).")]
    [SerializeField] private float angularSpeed = 360f;
    [SerializeField] private float acceleration = 800f;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private float animationCrossFade = 0.12f;
    [SerializeField, Min(0f)] private float screamDuration = 5f;
    [SerializeField] private AudioSource screamAudioSource;
    [SerializeField] private AudioClip screamSound;

    [Header("Footsteps")]
    [SerializeField] private AudioSource footstepAudioSource;
    [SerializeField] private AudioClip patrolFootstepSound;
    [SerializeField] private AudioClip chaseFootstepSound;

    private NavMeshAgent agent;
    private ChapterOneGameplayUI playerGameplayUI;
    private int waypointIndex;
    private float attackTimer;
    private float pauseTimer;
        private bool chasing;
    private float screamTimer;
    private float lastSeenTime;
    private Vector3 lastKnownPlayerPosition;
    private float chaseRepathTimer;
    private Vector3 lastChaseDestination;
    
    private Vector3 lastProgressPosition;
    private float progressCheckTimer;
    private float stuckDuration;
    private static readonly RaycastHit[] SightHits = new RaycastHit[32];
private bool hasChaseDestination;


    private static readonly int IdleHash = Animator.StringToHash("Idle_Watchful");
    private static readonly int WalkHash = Animator.StringToHash("Walk_Nervous");
    private static readonly int RunHash = Animator.StringToHash("Run_Frantic");
    private static readonly int AttackHash = Animator.StringToHash("Attack_Lunge");
    private static readonly int ScreamHash = Animator.StringToHash("Scream");

    private void Awake()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.Find("CharacterPlayer");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player != null)
            playerGameplayUI = player.GetComponent<ChapterOneGameplayUI>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);

        agent = GetComponent<NavMeshAgent>();
        ConfigureAgent();
        ConfigureFootstepAudio();

        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
    }

private void ConfigureAgent()
    {
        agent.agentTypeID = 0;
        agent.radius = 45f;
        agent.height = 280f;
        agent.baseOffset = 0f;
        agent.speed = patrolSpeed;
        agent.angularSpeed = angularSpeed;
        agent.acceleration = acceleration;
        agent.stoppingDistance = 0f;
        agent.autoBraking = true;
        agent.autoRepath = true;
        agent.updatePosition = true;
        agent.updateRotation = true;
        agent.updateUpAxis = true;

        CharacterController controller = GetComponent<CharacterController>();
        if (controller != null)
        {
            controller.height = 280f;
            controller.radius = 45f;
            controller.center = new Vector3(controller.center.x, controller.height * 0.5f, controller.center.z);
        }
    }

private void Start()
    {
        EnsureOnNavMesh();
        lastProgressPosition = transform.position;
        if (agent.isOnNavMesh)
        {
            SelectNearestReachableWaypoint();
            GoToCurrentWaypoint();
        }
    }

    /// <summary>
    /// Places the agent on the nearest point of the NavMesh. Prevents the
    /// "agent not close enough to NavMesh" failure and any resulting teleport glitch.
    /// </summary>
    private bool EnsureOnNavMesh()
    {
        if (agent == null)
            return false;
        if (agent.isOnNavMesh)
            return true;
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3000f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            return agent.isOnNavMesh;
        }
        return false;
    }

private void Update()
    {
        if (agent == null)
            return;

        if (!agent.isOnNavMesh)
        {
            if (!EnsureOnNavMesh())
                return;
            GoToCurrentWaypoint();
        }

        
        if (player == null)
        {
            GameObject playerObject = GameObject.Find("CharacterPlayer");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (playerGameplayUI == null && player != null)
            playerGameplayUI = player.GetComponent<ChapterOneGameplayUI>();

        if (playerGameplayUI != null && playerGameplayUI.IsDead)
        {
            agent.isStopped = true;
            return;
        }

        attackTimer -= Time.deltaTime;
        screamTimer -= Time.deltaTime;
        chaseRepathTimer -= Time.deltaTime;

        if (player == null)
        {
            if (chasing)
            {
                chasing = false;
                hasChaseDestination = false;
                agent.isStopped = false;
                agent.ResetPath();
                GoToCurrentWaypoint();
            }
            Patrol();
            return;
        }

        if (playerGameplayUI != null && playerGameplayUI.IsReaderMode)
        {
            screamTimer = 0f;
            if (chasing)
            {
                chasing = false;
                hasChaseDestination = false;
                agent.isStopped = false;
                agent.ResetPath();
                if (screamAudioSource != null)
                    screamAudioSource.Stop();
            }
            Patrol();
            return;
        }

        
bool canSeePlayer = CanSeePlayer();
        if (canSeePlayer)
        {
            lastSeenTime = Time.time;
            lastKnownPlayerPosition = GetPlayerTargetPosition();
            if (!chasing)
            {
                chasing = true;
                hasChaseDestination = false;
                screamTimer = Mathf.Max(0f, screamDuration);
                agent.isStopped = true;
                PlayAnimation(ScreamHash, "Scream");
                if (screamAudioSource != null && screamSound != null)
                    screamAudioSource.PlayOneShot(screamSound);
            }
        }
        else if (chasing && screamTimer <= 0f && (Vector3.Distance(transform.position, player.position) > loseTargetDistance || Time.time - lastSeenTime >= targetMemoryDuration))
        {
            chasing = false;
            hasChaseDestination = false;
            agent.isStopped = false;
            agent.ResetPath();
            GoToCurrentWaypoint();
        }

        if (screamTimer > 0f)
        {
            lastSeenTime = Time.time;
            agent.isStopped = true;
            PlayAnimation(ScreamHash, "Scream");
            return;
        }

        if (chasing)
            ChasePlayer(canSeePlayer);
        else
            Patrol();
    }

private void LateUpdate()
    {
        UpdateFootstepAudio();
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        RecoverIfStuck();
    }


private bool CanSeePlayer()
    {
        if (player == null || (playerGameplayUI != null && playerGameplayUI.IsReaderMode))
            return false;

        Vector3 toPlayer = player.position - transform.position;
        float distance = toPlayer.magnitude;
        if (distance > sightDistance || distance < 0.01f)
            return false;

        Vector3 flatDirection = toPlayer;
        flatDirection.y = 0f;
        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;
        bool withinProximity = distance <= proximitySenseDistance;
        if (!withinProximity && flatDirection.sqrMagnitude > 0.01f && Vector3.Angle(flatForward, flatDirection) > sightAngle * 0.5f)
            return false;

        Collider targetCollider = player.GetComponentInChildren<Collider>();
        Vector3 targetPoint = targetCollider != null ? targetCollider.bounds.center : player.position + Vector3.up * 80f;
        Collider ownCollider = GetComponent<Collider>();
        float actualEyeHeight = ownCollider != null
            ? Mathf.Max(eyeHeight, ownCollider.bounds.max.y - transform.position.y + 5f)
            : eyeHeight;
        Vector3 origin = transform.position + Vector3.up * actualEyeHeight;
        Vector3 direction = targetPoint - origin;
        float rayDistance = direction.magnitude;
        if (rayDistance < 0.01f)
            return true;

        int hitCount = Physics.RaycastNonAlloc(origin, direction.normalized, SightHits, rayDistance, lineOfSightMask, QueryTriggerInteraction.Ignore);
        float nearestDistance = float.MaxValue;
        Transform nearestTransform = null;
        for (int i = 0; i < hitCount; i++)
        {
            Transform hitTransform = SightHits[i].transform;
            if (hitTransform == null || hitTransform == transform || hitTransform.IsChildOf(transform))
                continue;
            if (SightHits[i].distance < nearestDistance)
            {
                nearestDistance = SightHits[i].distance;
                nearestTransform = hitTransform;
            }
        }

        return nearestTransform == null || nearestTransform == player || nearestTransform.IsChildOf(player);
    }

private void Patrol()
    {
        agent.isStopped = false;
        agent.speed = patrolSpeed;

        if (patrolWaypoints == null || patrolWaypoints.Length == 0)
        {
            PlayAnimation(IdleHash, "Idle_Watchful");
            return;
        }

        if (agent.pathPending)
        {
            PlayAnimation(agent.velocity.sqrMagnitude > 4f ? WalkHash : IdleHash,
                agent.velocity.sqrMagnitude > 4f ? "Walk_Nervous" : "Idle_Watchful");
            return;
        }

        if (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            pauseTimer -= Time.deltaTime;
            PlayAnimation(IdleHash, "Idle_Watchful");
            if (pauseTimer <= 0f)
            {
                AdvanceWaypoint();
                GoToCurrentWaypoint();
            }
            return;
        }

        if (!float.IsInfinity(agent.remainingDistance) && agent.remainingDistance <= Mathf.Max(waypointReachDistance, agent.stoppingDistance + 1f))
        {
            pauseTimer -= Time.deltaTime;
            PlayAnimation(IdleHash, "Idle_Watchful");
            if (pauseTimer <= 0f)
            {
                AdvanceWaypoint();
                GoToCurrentWaypoint();
            }
            return;
        }

        if (agent.velocity.sqrMagnitude > 4f)
            PlayAnimation(WalkHash, "Walk_Nervous");
        else
            PlayAnimation(IdleHash, "Idle_Watchful");
    }


private void ChasePlayer(bool targetVisible)
    {
        agent.isStopped = false;
        agent.speed = chaseSpeed;
        float distance = Vector3.Distance(transform.position, player.position);

        if (targetVisible && distance <= attackDistance)
        {
            agent.ResetPath();
            agent.isStopped = true;
            FaceTarget(player.position);
            if (attackTimer <= 0f)
            {
                PlayAnimation(AttackHash, "Attack_Lunge");
                attackTimer = attackCooldown;
                if (playerGameplayUI != null)
                    playerGameplayUI.Die();
            }
            else
                PlayAnimation(IdleHash, "Idle_Watchful");
            return;
        }

        Vector3 targetPosition = targetVisible ? GetPlayerTargetPosition() : lastKnownPlayerPosition;
        bool pathNeedsRetry = !agent.pathPending && (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete);
        bool targetMoved = !hasChaseDestination || Vector3.Distance(lastChaseDestination, targetPosition) >= chaseRepathDistance;
        if (chaseRepathTimer <= 0f && (targetMoved || pathNeedsRetry))
        {
            float sampleDistance = Mathf.Max(200f, agent.radius * 4f);
            Vector3 reachablePosition;
            if (TryFindReachableNavMeshPosition(targetPosition, sampleDistance, out reachablePosition))
            {
                if (agent.SetDestination(reachablePosition))
                {
                    lastChaseDestination = reachablePosition;
                    hasChaseDestination = true;
                }
                else
                    hasChaseDestination = false;
            }
            else
            {
                hasChaseDestination = false;
                if (!agent.pathPending)
                    agent.ResetPath();
            }
            chaseRepathTimer = chaseRepathInterval;
        }

        if (agent.velocity.sqrMagnitude > 4f)
            PlayAnimation(RunHash, "Run_Frantic");
        else
            PlayAnimation(IdleHash, "Idle_Watchful");
    }

    private void FaceTarget(Vector3 worldPos)
    {
        Vector3 dir = worldPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f)
            return;
        Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, angularSpeed * Time.deltaTime);
    }

private void GoToCurrentWaypoint()
    {
        pauseTimer = waypointPause;
        if (patrolWaypoints == null || patrolWaypoints.Length == 0 || agent == null || !agent.isOnNavMesh)
            return;

        for (int attempt = 0; attempt < patrolWaypoints.Length; attempt++)
        {
            Transform waypoint = patrolWaypoints[waypointIndex];
            Vector3 destination;
            if (waypoint != null && TryFindReachableNavMeshPosition(waypoint.position, Mathf.Max(waypointReachDistance, agent.radius * 2f), out destination))
            {
                if (agent.SetDestination(destination))
                    return;
            }
            AdvanceWaypoint();
        }

        agent.ResetPath();
    }

private void SelectNearestReachableWaypoint()
    {
        if (patrolWaypoints == null || patrolWaypoints.Length == 0 || agent == null || !agent.isOnNavMesh)
            return;

        int bestIndex = -1;
        float bestPathLength = float.MaxValue;
        for (int i = 0; i < patrolWaypoints.Length; i++)
        {
            Transform waypoint = patrolWaypoints[i];
            if (waypoint == null)
                continue;

            Vector3 destination;
            if (!TryFindReachableNavMeshPosition(waypoint.position, Mathf.Max(waypointReachDistance, agent.radius * 2f), out destination))
                continue;

            NavMeshPath path = new NavMeshPath();
            if (!NavMesh.CalculatePath(transform.position, destination, agent.areaMask, path) || path.status != NavMeshPathStatus.PathComplete)
                continue;

            float pathLength = 0f;
            for (int corner = 1; corner < path.corners.Length; corner++)
                pathLength += Vector3.Distance(path.corners[corner - 1], path.corners[corner]);
            if (pathLength < bestPathLength)
            {
                bestPathLength = pathLength;
                bestIndex = i;
            }
        }

        if (bestIndex >= 0)
            waypointIndex = bestIndex;
    }

private bool TryFindReachableNavMeshPosition(Vector3 targetPosition, float searchRadius, out Vector3 reachablePosition)
    {
        reachablePosition = Vector3.zero;
        if (agent == null || !agent.isOnNavMesh)
            return false;

        float sampleRadius = Mathf.Max(20f, Mathf.Min(60f, searchRadius));
        NavMeshHit directHit;
        if (NavMesh.SamplePosition(targetPosition, out directHit, sampleRadius, agent.areaMask))
        {
            NavMeshPath directPath = new NavMeshPath();
            if (NavMesh.CalculatePath(transform.position, directHit.position, agent.areaMask, directPath) && directPath.status == NavMeshPathStatus.PathComplete)
            {
                reachablePosition = directHit.position;
                return true;
            }
        }

        float step = Mathf.Max(agent.radius * 2f, 60f);
        int ringCount = Mathf.Clamp(Mathf.CeilToInt(searchRadius / step), 0, 4);
        float bestScore = float.MaxValue;
        bool found = false;

        for (int ring = 1; ring <= ringCount; ring++)
        {
            int directionCount = 8;
            float radius = ring * step;
            for (int direction = 0; direction < directionCount; direction++)
            {
                float angle = direction * (Mathf.PI * 2f / directionCount);
                Vector3 candidate = targetPosition + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                NavMeshHit hit;
                if (!NavMesh.SamplePosition(candidate, out hit, sampleRadius, agent.areaMask))
                    continue;

                NavMeshPath path = new NavMeshPath();
                if (!NavMesh.CalculatePath(transform.position, hit.position, agent.areaMask, path) || path.status != NavMeshPathStatus.PathComplete)
                    continue;

                float pathLength = 0f;
                for (int corner = 1; corner < path.corners.Length; corner++)
                    pathLength += Vector3.Distance(path.corners[corner - 1], path.corners[corner]);
                float score = pathLength + Vector3.Distance(hit.position, targetPosition) * 1.5f;
                if (score < bestScore)
                {
                    bestScore = score;
                    reachablePosition = hit.position;
                    found = true;
                }
            }
        }

        return found;
    }

    private void RecoverIfStuck()
    {
        if (agent.isStopped || agent.pathPending || !agent.hasPath || agent.desiredVelocity.sqrMagnitude < 4f ||
            (!chasing && agent.remainingDistance <= Mathf.Max(waypointReachDistance, agent.stoppingDistance + 1f)))
        {
            progressCheckTimer = 0f;
            stuckDuration = 0f;
            lastProgressPosition = transform.position;
            return;
        }

        progressCheckTimer += Time.deltaTime;
        if (progressCheckTimer < 1f)
            return;

        float movedDistance = Vector3.Distance(transform.position, lastProgressPosition);
        stuckDuration = movedDistance < Mathf.Max(8f, agent.speed * 0.05f) ? stuckDuration + progressCheckTimer : 0f;
        lastProgressPosition = transform.position;
        progressCheckTimer = 0f;
        if (stuckDuration < 2.5f)
            return;

        stuckDuration = 0f;
        agent.ResetPath();
        if (chasing)
        {
            hasChaseDestination = false;
            chaseRepathTimer = 0f;
        }
        else
        {
            AdvanceWaypoint();
            GoToCurrentWaypoint();
        }
    }


    private void AdvanceWaypoint()
    {
        if (patrolWaypoints == null || patrolWaypoints.Length == 0)
            return;
        waypointIndex = (waypointIndex + 1) % patrolWaypoints.Length;
    }

private void PlayAnimation(int stateHash, string stateName)
    {
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            return;

        if (!animator.HasState(0, stateHash))
            return;

        AnimatorStateInfo currentState = animator.GetCurrentAnimatorStateInfo(0);
        if (currentState.shortNameHash == stateHash)
        {
            if (currentState.loop || currentState.normalizedTime < 0.98f || animator.IsInTransition(0))
                return;
        }
        else if (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == stateHash)
            return;

        animator.CrossFadeInFixedTime(stateHash, animationCrossFade, 0, 0f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackDistance);

        if (patrolWaypoints == null || patrolWaypoints.Length == 0)
            return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < patrolWaypoints.Length; i++)
        {
            Transform current = patrolWaypoints[i];
            Transform next = patrolWaypoints[(i + 1) % patrolWaypoints.Length];
            if (current == null || next == null)
                continue;
            Gizmos.DrawSphere(current.position, 12f);
            Gizmos.DrawLine(current.position, next.position);
        }
    }


private Vector3 GetPlayerTargetPosition()
    {
        Vector3 targetPosition = player.position;
        Collider targetCollider = player.GetComponentInChildren<Collider>();
        if (targetCollider != null)
        {
            Vector3 boundsCenter = targetCollider.bounds.center;
            targetPosition.x = boundsCenter.x;
            targetPosition.z = boundsCenter.z;
        }
        return targetPosition;
    }


private void UpdateFootstepAudio()
    {
        if (footstepAudioSource == null)
            return;

        bool isMoving = agent != null && agent.enabled && agent.isOnNavMesh && !agent.isStopped &&
                        screamTimer <= 0f && agent.velocity.sqrMagnitude > 4f &&
                        (playerGameplayUI == null || !playerGameplayUI.IsDead);
        AudioClip desiredClip = chasing ? chaseFootstepSound : patrolFootstepSound;
        if (!isMoving || desiredClip == null)
        {
            if (footstepAudioSource.isPlaying)
                footstepAudioSource.Stop();
            return;
        }

        if (footstepAudioSource.clip != desiredClip)
        {
            footstepAudioSource.Stop();
            footstepAudioSource.clip = desiredClip;
            footstepAudioSource.loop = true;
        }

        if (!footstepAudioSource.isPlaying)
            footstepAudioSource.Play();
    }


private void ConfigureFootstepAudio()
    {
        if (footstepAudioSource == null)
        {
            AudioSource[] sources = GetComponents<AudioSource>();
            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i] != screamAudioSource)
                {
                    footstepAudioSource = sources[i];
                    break;
                }
            }
        }

        if (footstepAudioSource == null)
        {
            GameObject sourceObject = new GameObject("MonsterFootstepsAudio");
            sourceObject.transform.SetParent(transform, false);
            footstepAudioSource = sourceObject.AddComponent<AudioSource>();
        }

        footstepAudioSource.playOnAwake = false;
        footstepAudioSource.loop = true;
        footstepAudioSource.spatialBlend = 1f;
        footstepAudioSource.dopplerLevel = 0f;
        footstepAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        footstepAudioSource.minDistance = Mathf.Max(1f, agent.radius);
        footstepAudioSource.maxDistance = Mathf.Max(1000f, sightDistance * 2f);
    }
}

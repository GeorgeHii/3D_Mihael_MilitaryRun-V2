using System.Collections;
using InfimaGames.LowPolyShooterPack;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("References")]
    public Transform player;                 // FPS player
    public Transform truck;                  // Truck
    public Transform muzzle;                 // Muzzle position for raycast shooting
    public AudioSource gunAudio;             // Shooting sound
    public Animator animator;                // Animator with Locomotion + Shooting + Die
    private EnemyHealth health;              // Single source of truth for health

    [Header("Detection")]
    public float detectRadius = 120f;
    [Range(1, 180)] public float fov = 160f;
    public LayerMask obstructionMask;        // Objects that block line of sight

    [Header("Attack")]
    public float attackRange = 80f;
    public float fireRate = 2f;              // Shots per second inside a burst
    public float damagePerShot = 2f;

    [Header("Accuracy")]
    public float baseSpread = 1.2f;          // Base bullet spread in degrees
    public float spreadAtMaxRange = 4f;      // Extra spread at max range
    public float moveInaccuracy = 1.5f;      // Additional spread when moving
    public float aimJitterFreq = 2f;         // Aim shake frequency
    public float aimJitterAmp = 0.25f;       // Aim shake amplitude
    [Range(0f, 1f)] public float hitProbability = 0.8f;

    [Header("Burst Fire")]
    public int burstMin = 3;
    public int burstMax = 5;
    public float burstPause = 0.6f;

    [Header("Movement")]
    public float repathInterval = 0.2f;

    [Header("Bullet Tracer")]
    public bool useBulletTracer = true;

    [Tooltip("Optional material for the bullet tracer. If empty, the script creates a simple glowing material.")]
    public Material tracerMaterial;

    public Color tracerColor = new Color(1f, 0.72f, 0.18f, 0.9f);
    public float tracerDuration = 0.055f;
    public float tracerStartWidth = 0.045f;
    public float tracerEndWidth = 0.012f;
    public float tracerMaxLength = 120f;

    [Header("Debug AI")]
    public bool debugMode = true;
    public bool drawDebugGizmos = true;
    public bool printDebugLogs = false;
    public float debugLogInterval = 0.5f;

    [TextArea(2, 5)]
    public string currentDebugState;

    public Transform debugCurrentTarget;
    public float debugDistanceToTarget;
    public float debugAngleToTarget;
    public bool debugCanSeeTarget;
    public bool debugInAttackRange;
    public bool debugInCombat;
    public string debugBlockedBy;

    private NavMeshAgent agent;
    private float repathTimer;
    private float shootCooldown;
    private int burstLeft;
    private float extraSpread;
    private Transform currentTarget;
    private bool inCombat;
    private float debugLogTimer;

    private readonly int hashSpeed = Animator.StringToHash("Speed");
    private readonly int hashIsShooting = Animator.StringToHash("IsShooting");

    private Muzzle muzzleComp;
    private Material runtimeTracerMaterial;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<EnemyHealth>();

        if (!animator)
            animator = GetComponentInChildren<Animator>();

        if (!gunAudio)
            gunAudio = GetComponent<AudioSource>();

        muzzleComp = GetComponentInChildren<Muzzle>(true);

        CreateRuntimeTracerMaterialIfNeeded();
    }

    private void Update()
    {
        if (health != null && health.IsDead)
        {
            SetDebugState("DEAD", null, 0f, 0f, false, false, false, "");

            if (animator)
                animator.SetBool(hashIsShooting, false);

            if (agent)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }

            return;
        }

        currentTarget = ChooseTarget();
        debugCurrentTarget = currentTarget;

        if (currentTarget == null)
        {
            SetDebugState("NO TARGET - player/truck reference missing or inactive", null, 0f, 0f, false, false, false, "");

            if (agent)
                agent.isStopped = true;

            if (animator)
            {
                animator.SetFloat(hashSpeed, 0f, 0.15f, Time.deltaTime);
                animator.SetBool(hashIsShooting, false);
            }

            return;
        }

        float dist = Vector3.Distance(transform.position, currentTarget.position);
        float angle = GetAngleToTarget(currentTarget);

        bool canSee = CanSeeTargetDebug(currentTarget, out string reason, out string blockedBy);
        bool inAttackRange = dist <= attackRange;

        inCombat = canSee && inAttackRange;

        string state;

        if (dist > detectRadius)
            state = $"TARGET TOO FAR FOR DETECTION | Distance: {dist:0.0} / Detect: {detectRadius}";
        else if (angle > fov * 0.5f)
            state = $"OUTSIDE FOV | Angle: {angle:0.0} / Half FOV: {(fov * 0.5f):0.0}";
        else if (!canSee)
            state = $"CANNOT SEE TARGET | Reason: {reason} | Blocked By: {blockedBy}";
        else if (!inAttackRange)
            state = $"CAN SEE BUT TOO FAR TO ATTACK | Distance: {dist:0.0} / Attack: {attackRange}";
        else
            state = "IN COMBAT - SHOOTING";

        SetDebugState(state, currentTarget, dist, angle, canSee, inAttackRange, inCombat, blockedBy);

        UpdateDynamicSpread(dist);
        UpdateMovement();
        UpdateRotation();
        UpdateAnimation();

        if (inCombat)
            HandleFiring();
        else
            ResetBurstIfNeeded();
    }

    private Transform ChooseTarget()
    {
        bool playerActive = player && player.gameObject.activeInHierarchy;
        bool truckActive = truck && truck.gameObject.activeInHierarchy;

        if (!playerActive && truckActive)
            return truck;

        if (!truckActive && playerActive)
            return player;

        if (playerActive && truckActive)
        {
            float playerDistance = Vector3.Distance(transform.position, player.position);
            float truckDistance = Vector3.Distance(transform.position, truck.position);

            return playerDistance <= truckDistance ? player : truck;
        }

        return null;
    }

    private void UpdateDynamicSpread(float distance)
    {
        float dist01 = Mathf.Clamp01(distance / Mathf.Max(attackRange, 0.001f));
        float moveBonus = (agent ? agent.velocity.magnitude : 0f) * moveInaccuracy;
        float jitter = Mathf.Sin(Time.time * aimJitterFreq) * aimJitterAmp;

        extraSpread = baseSpread + spreadAtMaxRange * dist01 + moveBonus + Mathf.Abs(jitter);
    }

    private void UpdateMovement()
    {
        repathTimer -= Time.deltaTime;

        if (repathTimer > 0f)
            return;

        repathTimer = repathInterval;

        if (!agent)
            return;

        if (!inCombat)
        {
            agent.isStopped = false;
            agent.SetDestination(currentTarget.position);
        }
        else
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    private void UpdateRotation()
    {
        if (currentTarget == null)
            return;

        Vector3 look = currentTarget.position - transform.position;
        look.y = 0f;

        if (look.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 6f);
    }

    private void UpdateAnimation()
    {
        if (!animator)
            return;

        float speed = agent ? agent.velocity.magnitude : 0f;

        animator.SetFloat(hashSpeed, speed, 0.15f, Time.deltaTime);
        animator.SetBool(hashIsShooting, inCombat);
    }

    private float GetAngleToTarget(Transform target)
    {
        if (target == null)
            return 999f;

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude < 0.001f)
            return 0f;

        return Vector3.Angle(transform.forward, toTarget.normalized);
    }

    private bool CanSeeTargetDebug(Transform target, out string reason, out string blockedBy)
    {
        reason = "";
        blockedBy = "";

        if (target == null)
        {
            reason = "Target is null";
            return false;
        }

        Vector3 eye = transform.position + Vector3.up * 1.6f;
        Vector3 targetPoint = GetTargetAimPoint(target);

        Vector3 toTarget = targetPoint - eye;
        float dist = toTarget.magnitude;

        if (dist > detectRadius)
        {
            reason = "Distance bigger than detectRadius";
            return false;
        }

        Vector3 dir = toTarget.normalized;
        float angle = Vector3.Angle(transform.forward, dir);

        if (angle > fov * 0.5f)
        {
            reason = "Target outside FOV";
            return false;
        }

        if (obstructionMask.value != 0)
        {
            if (Physics.Raycast(eye, dir, out RaycastHit blockHit, dist, obstructionMask, QueryTriggerInteraction.Ignore))
            {
                blockedBy = $"{blockHit.collider.name} | Layer: {LayerMask.LayerToName(blockHit.collider.gameObject.layer)}";
                reason = "ObstructionMask raycast hit something";
                return false;
            }
        }

        if (Physics.Raycast(eye, dir, out RaycastHit hit, dist + 2f, ~0, QueryTriggerInteraction.Ignore))
        {
            blockedBy = $"{hit.collider.name} | Layer: {LayerMask.LayerToName(hit.collider.gameObject.layer)}";

            bool hitTarget =
                hit.transform == target ||
                hit.transform.IsChildOf(target) ||
                target.IsChildOf(hit.transform);

            if (hitTarget)
            {
                reason = "Target visible";
                return true;
            }

            reason = "Final visibility ray hit another object first";
            return false;
        }

        reason = "Final raycast hit nothing";
        return false;
    }

    private Vector3 GetTargetAimPoint(Transform target)
    {
        if (target == null)
            return Vector3.zero;

        Collider[] colliders = target.GetComponentsInChildren<Collider>();

        if (colliders != null && colliders.Length > 0)
        {
            bool foundValid = false;
            Bounds combinedBounds = new Bounds(target.position, Vector3.zero);

            foreach (Collider c in colliders)
            {
                if (c == null || c.isTrigger)
                    continue;

                if (!foundValid)
                {
                    combinedBounds = c.bounds;
                    foundValid = true;
                }
                else
                {
                    combinedBounds.Encapsulate(c.bounds);
                }
            }

            if (foundValid)
                return combinedBounds.center;
        }

        return target.position + Vector3.up * 1.2f;
    }

    private void HandleFiring()
    {
        if (burstLeft <= 0 && shootCooldown <= 0f)
        {
            burstLeft = Random.Range(burstMin, burstMax + 1);
            shootCooldown = 0f;
        }

        shootCooldown -= Time.deltaTime;

        if (shootCooldown > 0f)
            return;

        burstLeft--;
        shootCooldown = 1f / Mathf.Max(0.001f, fireRate);

        FireNow();

        if (burstLeft <= 0)
            shootCooldown = burstPause;
    }

    private void ResetBurstIfNeeded()
    {
        burstLeft = 0;
        shootCooldown = 0f;
    }

    public void AnimEvent_Fire()
    {
        if (health != null && !health.IsDead && inCombat)
            FireNow();
    }

    private void FireNow()
    {
        if (!muzzle)
        {
            SetDebugState("CANNOT FIRE - Muzzle is missing", currentTarget, debugDistanceToTarget, debugAngleToTarget, debugCanSeeTarget, debugInAttackRange, false, debugBlockedBy);
            return;
        }

        if (currentTarget == null)
        {
            SetDebugState("CANNOT FIRE - Current target is null", null, 0f, 0f, false, false, false, "");
            return;
        }

        Vector3 targetPoint = GetTargetAimPoint(currentTarget);
        Vector3 toTarget = targetPoint - muzzle.position;

        float spreadDeg = Mathf.Max(0f, extraSpread + Random.Range(-aimJitterAmp, aimJitterAmp));

        // Important fix:
        // Do NOT use .normalized here, because normalized makes every shot go to the maximum edge of the spread.
        Vector2 cone = Random.insideUnitCircle * spreadDeg;

        Quaternion spreadRot =
            Quaternion.AngleAxis(cone.x, Vector3.up) *
            Quaternion.AngleAxis(cone.y, Vector3.right);

        Vector3 dir = spreadRot * toTarget.normalized;

        if (Random.value > hitProbability)
        {
            float missMeters = Mathf.Lerp(0.4f, 1.8f, Mathf.Clamp01(toTarget.magnitude / Mathf.Max(attackRange, 0.001f)));
            Vector3 missOffset = Random.onUnitSphere * missMeters;
            missOffset.y *= 0.35f;

            dir = ((targetPoint + missOffset) - muzzle.position).normalized;
        }

        Vector3 tracerEndPoint = muzzle.position + dir * tracerMaxLength;

        if (Physics.Raycast(muzzle.position, dir, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
        {
            tracerEndPoint = hit.point;

            hit.collider.SendMessageUpwards("ApplyDamage", damagePerShot, SendMessageOptions.DontRequireReceiver);
            hit.collider.SendMessageUpwards("TakeDamage", damagePerShot, SendMessageOptions.DontRequireReceiver);

            if (debugMode && printDebugLogs)
            {
                Debug.Log($"[EnemyAI FIRE] {name} fired at {currentTarget.name}. Hit: {hit.collider.name}, Layer: {LayerMask.LayerToName(hit.collider.gameObject.layer)}");
            }
        }
        else
        {
            if (debugMode && printDebugLogs)
                Debug.Log($"[EnemyAI FIRE] {name} fired but hit nothing.");
        }

        if (useBulletTracer)
            SpawnBulletTracer(muzzle.position, tracerEndPoint);

        if (muzzleComp != null)
            muzzleComp.Effect();

        if (gunAudio)
            gunAudio.Play();
    }

    private void CreateRuntimeTracerMaterialIfNeeded()
    {
        if (tracerMaterial != null)
        {
            runtimeTracerMaterial = tracerMaterial;
            return;
        }

        Shader shader = Shader.Find("Sprites/Default");

        if (shader != null)
        {
            runtimeTracerMaterial = new Material(shader);
            runtimeTracerMaterial.name = "Runtime Enemy Bullet Tracer Material";
        }
    }

    private void SpawnBulletTracer(Vector3 start, Vector3 end)
    {
        GameObject tracerObject = new GameObject("Enemy_Bullet_Tracer");
        LineRenderer line = tracerObject.AddComponent<LineRenderer>();

        line.useWorldSpace = true;
        line.positionCount = 2;
        line.SetPosition(0, start);
        line.SetPosition(1, end);

        line.startWidth = tracerStartWidth;
        line.endWidth = tracerEndWidth;

        line.startColor = tracerColor;
        line.endColor = new Color(tracerColor.r, tracerColor.g, tracerColor.b, 0f);

        line.numCapVertices = 2;
        line.numCornerVertices = 2;
        line.textureMode = LineTextureMode.Stretch;
        line.alignment = LineAlignment.View;

        if (runtimeTracerMaterial != null)
            line.material = runtimeTracerMaterial;

        Destroy(tracerObject, tracerDuration);
    }

    private void SetDebugState(
        string state,
        Transform target,
        float distance,
        float angle,
        bool canSee,
        bool inRange,
        bool combat,
        string blockedBy)
    {
        if (!debugMode)
            return;

        currentDebugState = state;
        debugCurrentTarget = target;
        debugDistanceToTarget = distance;
        debugAngleToTarget = angle;
        debugCanSeeTarget = canSee;
        debugInAttackRange = inRange;
        debugInCombat = combat;
        debugBlockedBy = blockedBy;

        if (!printDebugLogs)
            return;

        debugLogTimer -= Time.deltaTime;

        if (debugLogTimer <= 0f)
        {
            debugLogTimer = debugLogInterval;

            Debug.Log(
                $"[EnemyAI DEBUG] {name} | State: {currentDebugState} | Target: {(target ? target.name : "None")} | Distance: {distance:0.0} | Angle: {angle:0.0} | CanSee: {canSee} | InRange: {inRange} | BlockedBy: {blockedBy}"
            );
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawDebugGizmos)
            return;

        Gizmos.color = new Color(1f, 0.6f, 0f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, detectRadius);

        Gizmos.color = new Color(1f, 0f, 0f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Transform target = Application.isPlaying ? currentTarget : truck;

        if (target != null)
        {
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            Vector3 targetPoint = target.position + Vector3.up * 1.2f;

            Gizmos.color = debugCanSeeTarget ? Color.green : Color.red;
            Gizmos.DrawLine(eye, targetPoint);

            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(targetPoint, 0.35f);
        }
    }
}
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
    public Animator animator;                // Animator with Locomotion + CrouchShootingRifleSingle + Die
    private EnemyHealth health;              // Single source of truth for health

    [Header("Detection")]
    public float detectRadius = 35f;
    [Range(1, 180)] public float fov = 120f;
    public LayerMask obstructionMask;        // Optional for line of sight blocking

    [Header("Attack")]
    public float attackRange = 28f;
    public float fireRate = 3f;              // Shots per second inside a burst
    public float damagePerShot = 8f;

    [Header("Accuracy")]
    public float baseSpread = 2f;            // Base bullet spread (degrees)
    public float spreadAtMaxRange = 6f;      // Extra spread at max range (degrees)
    public float moveInaccuracy = 2.5f;      // Additional spread when moving
    public float aimJitterFreq = 3f;         // Aim shake frequency
    public float aimJitterAmp = 0.5f;        // Aim shake amplitude
    [Range(0f, 1f)] public float hitProbability = 0.75f; // Chance to hit per shot

    [Header("Burst Fire")]
    public int burstMin = 3;                 // Minimum bullets in a burst
    public int burstMax = 6;                 // Maximum bullets in a burst
    public float burstPause = 0.35f;         // Pause between bursts

    [Header("Movement")]
    public float repathInterval = 0.2f;

    // --- Private variables ---
    NavMeshAgent agent;
    float repathTimer;
    float shootCooldown;
    int burstLeft = 0;
    float extraSpread;
    Transform currentTarget;
    bool inCombat;

    // Animator parameter hashes
    readonly int hashSpeed = Animator.StringToHash("Speed");
    readonly int hashIsShooting = Animator.StringToHash("IsShooting");

    private Muzzle muzzleComp;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<EnemyHealth>();
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (!gunAudio) gunAudio = GetComponent<AudioSource>();

        // Try to locate a Muzzle component in children (on the enemy weapon)
        muzzleComp = GetComponentInChildren<Muzzle>(true);

    }

    void Update()
    {
        // If dead, do nothing (EnemyHealth handles death/cleanup)
        if (health != null && health.IsDead)
        {
            animator.SetBool(hashIsShooting, false);
            if (agent) { agent.isStopped = true; agent.velocity = Vector3.zero; }
            return;
        }

        // Select target
        currentTarget = ChooseTarget();
        if (currentTarget == null)
        {
            if (agent) agent.isStopped = true;
            animator.SetFloat(hashSpeed, 0f, 0.15f, Time.deltaTime);
            animator.SetBool(hashIsShooting, false);
            return;
        }

        // Perception
        bool canSee = CanSeeTarget(currentTarget);
        float dist = Vector3.Distance(transform.position, currentTarget.position);

        // Combat state check
        inCombat = (canSee && dist <= attackRange);

        // Dynamic spread calculation
        float dist01 = Mathf.Clamp01(dist / Mathf.Max(attackRange, 0.001f));
        float moveBonus = (agent ? agent.velocity.magnitude : 0f) * moveInaccuracy;
        float jitter = Mathf.Sin(Time.time * aimJitterFreq) * aimJitterAmp;
        extraSpread = baseSpread + spreadAtMaxRange * dist01 + moveBonus + Mathf.Abs(jitter);

        // Movement and stopping
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            if (agent)
            {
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
        }

        // Smooth rotation towards target
        Vector3 look = (currentTarget.position - transform.position);
        look.y = 0f;
        if (look.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 6f);

        // Animator speed (BlendTree) with damping
        float sp = agent ? agent.velocity.magnitude : 0f;
        animator.SetFloat(hashSpeed, sp, 0.15f, Time.deltaTime);

        // Animator shooting bool
        animator.SetBool(hashIsShooting, inCombat);

        // Handle firing
        if (inCombat) HandleFiring();
        else ResetBurstIfNeeded();
    }

    Transform ChooseTarget()
    {
        bool p = player && player.gameObject.activeInHierarchy;
        bool t = truck && truck.gameObject.activeInHierarchy;
        if (!p && t) return truck;
        if (!t && p) return player;
        if (p && t)
        {
            float dp = Vector3.Distance(transform.position, player.position);
            float dt = Vector3.Distance(transform.position, truck.position);
            return dp <= dt ? player : truck;
        }
        return null;
    }

    bool CanSeeTarget(Transform t)
    {
        if (t == null) return false;

        Vector3 eye = transform.position + Vector3.up * 1.6f;
        Vector3 toT = (t.position - transform.position);
        float dist = toT.magnitude;
        if (dist > detectRadius) return false;

        Vector3 dir = toT.normalized;
        if (Vector3.Angle(transform.forward, dir) > fov * 0.5f) return false;

        if (obstructionMask.value != 0)
        {
            if (Physics.Raycast(eye, dir, out RaycastHit block, dist, obstructionMask, QueryTriggerInteraction.Ignore))
                return false;
        }

        if (Physics.Raycast(eye, dir, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
            return hit.transform == t || hit.transform.IsChildOf(t);

        return false;
    }

    void HandleFiring()
    {
        // Start new burst if needed
        if (burstLeft <= 0 && shootCooldown <= 0f)
        {
            burstLeft = Random.Range(burstMin, burstMax + 1);
            shootCooldown = 0f; // Immediately start
        }

        shootCooldown -= Time.deltaTime;
        if (shootCooldown > 0f) return;

        // One bullet from the burst
        burstLeft--;
        shootCooldown = 1f / Mathf.Max(0.001f, fireRate);

        // Fire immediately (or via Animation Event)
        FireNow();

        // Pause after burst ends
        if (burstLeft <= 0)
            shootCooldown = burstPause;
    }

    void ResetBurstIfNeeded()
    {
        burstLeft = 0;
        shootCooldown = 0f;
    }

    public void AnimEvent_Fire()
    {
        if (health != null && !health.IsDead && inCombat)
            FireNow();
    }

    void FireNow()
    {
        if (!muzzle || currentTarget == null) return;

        Vector3 toTarget = (currentTarget.position + Vector3.up * 1.2f) - muzzle.position;

        // Build spreaded direction
        float spreadDeg = extraSpread + Random.Range(-aimJitterAmp, aimJitterAmp);
        Vector2 cone = Random.insideUnitCircle.normalized * spreadDeg;
        Quaternion spreadRot =
            Quaternion.AngleAxis(cone.x, Vector3.up) *
            Quaternion.AngleAxis(cone.y, Vector3.right);

        Vector3 dir = spreadRot * toTarget.normalized;

        // Miss chance
        if (Random.value > hitProbability)
        {
            float missMeters = Mathf.Lerp(0.5f, 2.5f, Mathf.Clamp01(toTarget.magnitude / Mathf.Max(attackRange, 0.001f)));
            Vector3 missOffset = Random.onUnitSphere * missMeters;
            missOffset.y *= 0.3f;
            dir = ((currentTarget.position + missOffset) - muzzle.position).normalized;
        }

        // Raycast damage
        if (Physics.Raycast(muzzle.position, dir, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
        {
            hit.collider.SendMessageUpwards("ApplyDamage", damagePerShot, SendMessageOptions.DontRequireReceiver);
            hit.collider.SendMessageUpwards("TakeDamage", damagePerShot, SendMessageOptions.DontRequireReceiver);
        }

        // 🔥 Trigger muzzle flash + sparks + (optional) flash light
        if (muzzleComp != null) muzzleComp.Effect();

        if (gunAudio) gunAudio.Play();
    }
}

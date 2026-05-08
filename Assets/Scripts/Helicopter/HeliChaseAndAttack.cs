using UnityEngine;

//
// Helicopter AI: 3D chase + terrain clearance + forward avoidance + homing rockets.
// - Chooses closest active target between player & truck (optionally bias to player).
// - Flies with smooth planar steering + altitude control + obstacle avoidance.
// - Fires homing missiles at intervals when within range & LOS.
// - attackLocked flag: when true (set by HeliHealth during stall), heli keeps flying but DOES NOT attack.
//
[RequireComponent(typeof(Transform))]
public class HeliChaseAndAttack : MonoBehaviour
{
    [Header("Targets")]
    public Transform player;                     // Assign in Inspector
    public Transform truck;                      // Assign in Inspector
    [Tooltip("Prefer the player when distances are almost equal.")]
    public bool biasPlayer = true;

    [Header("Chase")]
    public float maxSpeed = 28f;                 // Max planar speed
    public float acceleration = 8f;              // Planar acceleration
    public float turnSpeed = 4f;                 // Yaw smoothing
    public float standoffDistance = 50f;         // Desired ring around the target
    public float tooCloseDistance = 20f;         // If closer than this, back off

    [Header("Orbit (side offset)")]
    [Tooltip("Angular speed of the horizontal orbit around the target (deg/s).")]
    public float orbitAngularSpeed = 25f;
    [Tooltip("Orbit radius added sideways around the standoff point.")]
    public float orbitRadius = 15f;
    [Range(0f, 1f)] public float faceTargetBias = 0.35f; // Blend facing toward target
    public bool orbitClockwise = true;

    [Header("Altitude")]
    public float heightOffset = 12f;             // Hover a bit above target
    public float minAltitude = 25f;              // World-space clamps
    public float maxAltitude = 140f;
    public float groundClearance = 18f;          // Minimum distance above ground
    public float maxClimbPerSec = 6f;            // Normal climb rate
    public float emergencyClimbPerSec = 12f;     // Used when below clearance
    public float altitudeSmoothing = 6f;         // Damping on altitude step
    public LayerMask groundMask = ~0;            // What counts as ground

    [Header("Obstacle Avoidance (forward)")]
    public float avoidProbeDistance = 25f;
    public float avoidProbeRadius = 4f;
    public float avoidStrength = 12f;
    public LayerMask avoidMask = ~0;

    [Header("Model Facing (fix nose backward)")]
    [Tooltip("Optional visual root to rotate (leave null to rotate whole object).")]
    public Transform visualRoot;
    [Tooltip("Extra pitch offset in degrees if the model's forward needs a tweak.")]
    public float modelForwardOffsetY = 0f;

    [Header("Visual Banking (optional)")]
    public bool bankVisual = true;
    public float bankMaxAngle = 15f;
    public float bankSmoothing = 6f;

    [Header("Engagement")]
    public float detectRadius = 180f;
    [Range(0, 180)] public float fov = 160f;
    public float attackRange = 85f;
    public LayerMask obstructionMask = 0;

    [Header("Rockets")]
    public Transform rocketMuzzle;               // Where missiles spawn
    public GameObject rocketPrefab;              // Homing missile prefab
    public float rocketCooldown = 2.8f;
    public AudioSource audioSource;
    public AudioClip rocketClip;

    // ---------------- Internal state ----------------

    // <<<< ADDED for stall integration >>>>
    [HideInInspector] public bool attackLocked = false;  // Set true by HeliHealth during stall

    Transform target;                        // Current chosen target
    Vector3 planarVel;                       // XZ velocity
    float rocketTimer;
    float orbitAngle;
    float bankCurrent;

    void Start()
    {
        if (!audioSource) audioSource = GetComponent<AudioSource>();
        orbitAngle = Random.Range(0f, 360f);
    }

    void Update()
    {
        // Pick closest active target (player/truck). If none, do nothing.
        target = ChooseTarget();
        if (target == null) return;

        rocketTimer -= Time.deltaTime;

        // --- Perception ---
        Vector3 toTarget = target.position - transform.position;
        float dist = toTarget.magnitude;
        bool withinDetect = dist <= detectRadius;

        // FOV + LOS
        bool hasLOS = true;
        Vector3 dirToTarget = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : transform.forward;
        if (Vector3.Angle(transform.forward, dirToTarget) > fov * 0.5f) hasLOS = false;
        if (obstructionMask.value != 0)
        {
            if (Physics.Raycast(transform.position + Vector3.up * 0.5f, dirToTarget, dist, obstructionMask, QueryTriggerInteraction.Ignore))
                hasLOS = false;
        }

        // --- Planar desired point (standoff + stable orbit) ---
        Vector3 flatToTarget = new Vector3(toTarget.x, 0f, toTarget.z);
        Vector3 towards = flatToTarget.sqrMagnitude > 0.0001f ? flatToTarget.normalized : Vector3.forward;

        orbitAngle += (orbitClockwise ? -orbitAngularSpeed : orbitAngularSpeed) * Time.deltaTime;
        Quaternion orbitRot = Quaternion.Euler(0f, orbitAngle, 0f);
        Vector3 orbitOffset = orbitRot * (Vector3.right * orbitRadius);

        Vector3 desiredPlanarPos;
        if (dist < tooCloseDistance)
            desiredPlanarPos = target.position - towards * (tooCloseDistance + 6f) + orbitOffset * 0.5f;
        else
            desiredPlanarPos = target.position - towards * standoffDistance + orbitOffset;

        // --- Forward obstacle avoidance ---
        Vector3 forwardPlanar = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
        if (avoidMask.value != 0 && forwardPlanar.sqrMagnitude > 0.1f)
        {
            if (Physics.SphereCast(transform.position, avoidProbeRadius, forwardPlanar, out RaycastHit hit, avoidProbeDistance, avoidMask, QueryTriggerInteraction.Ignore))
            {
                // Push sideways and slightly up to avoid cliffs/walls
                Vector3 side = Vector3.Cross(Vector3.up, forwardPlanar).normalized;
                Vector3 push = (side + Vector3.up * 0.6f).normalized * avoidStrength;
                desiredPlanarPos += push * 0.5f;
            }
        }

        // --- Planar steering ---
        Vector3 toDesiredPlanar = new Vector3(desiredPlanarPos.x - transform.position.x, 0f, desiredPlanarPos.z - transform.position.z);
        Vector3 planarDir = toDesiredPlanar.sqrMagnitude > 0.0001f ? toDesiredPlanar.normalized : Vector3.zero;
        float desiredSpeed = Mathf.Clamp(toDesiredPlanar.magnitude, 0f, maxSpeed);
        Vector3 desiredPlanarVel = planarDir * desiredSpeed;

        planarVel = Vector3.MoveTowards(planarVel, desiredPlanarVel, acceleration * Time.deltaTime);
        transform.position += planarVel * Time.deltaTime;

        // --- Altitude control with terrain clearance ---
        float groundY = SampleGroundHeight(transform.position);
        float minAllowedY = Mathf.Max(groundY + groundClearance, minAltitude);
        float targetY = Mathf.Clamp(target.position.y + heightOffset, minAllowedY, maxAltitude);

        float climbRate = (transform.position.y < minAllowedY) ? emergencyClimbPerSec : maxClimbPerSec;
        float stepY = Mathf.MoveTowards(transform.position.y, targetY, climbRate * Time.deltaTime);
        float smoothY = Mathf.Lerp(transform.position.y, stepY, altitudeSmoothing * Time.deltaTime);

        Vector3 p = transform.position; p.y = smoothY; transform.position = p;

        // --- Facing (yaw) + optional banking ---
        Vector3 faceDir = planarVel.sqrMagnitude > 0.01f ? planarVel.normalized : dirToTarget;
        faceDir = Vector3.Slerp(faceDir, dirToTarget, faceTargetBias);
        faceDir.y = 0f;

        if (faceDir.sqrMagnitude > 0.0001f)
        {
            Quaternion look = Quaternion.LookRotation(faceDir, Vector3.up);
            Quaternion final = look;

            // Optional extra yaw/pitch offset for models whose nose is backwards/upright mismatch
            if (modelForwardOffsetY != 0f)
                final = Quaternion.Euler(0f, modelForwardOffsetY, 0f) * final;

            // Apply rotation either to visual root or to the whole object
            if (visualRoot != null)
                visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, final, turnSpeed * Time.deltaTime);
            else
                transform.rotation = Quaternion.Slerp(transform.rotation, final, turnSpeed * Time.deltaTime);
        }

        if (bankVisual)
        {
            // Bank around forward axis based on lateral velocity
            Vector3 right = (visualRoot ? visualRoot.right : transform.right);
            float lateral = Vector3.Dot(planarVel, right);
            float targetBank = Mathf.Clamp(-lateral * 0.5f, -bankMaxAngle, bankMaxAngle);
            bankCurrent = Mathf.Lerp(bankCurrent, targetBank, bankSmoothing * Time.deltaTime);

            if (visualRoot != null)
                visualRoot.rotation = Quaternion.AngleAxis(bankCurrent, visualRoot.forward) * visualRoot.rotation;
            else
                transform.rotation = Quaternion.AngleAxis(bankCurrent, transform.forward) * transform.rotation;
        }

        // --- Fire homing missile (skipped when attackLocked) ---
        if (!attackLocked && withinDetect && hasLOS && dist <= attackRange)
            TryFireRocket();
    }

    Transform ChooseTarget()
    {
        bool pActive = player && player.gameObject.activeInHierarchy;
        bool tActive = truck && truck.gameObject.activeInHierarchy;

        if (!pActive && !tActive) return null;
        if (pActive && !tActive) return player;
        if (!pActive && tActive) return truck;

        float dp = Vector3.Distance(transform.position, player.position);
        float dt = Vector3.Distance(transform.position, truck.position);

        if (biasPlayer && Mathf.Abs(dp - dt) <= 5f) return player;
        return dp <= dt ? player : truck;
    }

    void TryFireRocket()
    {
        if (rocketTimer > 0f || rocketMuzzle == null || rocketPrefab == null)
            return;

        GameObject go = Instantiate(rocketPrefab, rocketMuzzle.position, rocketMuzzle.rotation);

        // If the missile prefab uses the provided homing script, wire it up.
        var hm = go.GetComponent<HomingMissile.homing_missile>();
        if (hm != null)
        {
            // Always pick the current closest target at fire time
            var t = ChooseTarget();
            hm.target = t ? t.gameObject : null;
            hm.shooter = this.gameObject;

            // If the prefab has a pointer object, push the target into it too
            if (hm.targetpointer != null)
            {
                var ptr = hm.targetpointer.GetComponent<HomingMissile.homing_missile_pointer>();
                if (ptr != null) ptr.target = hm.target;
            }

            // Arm/launch missile (function name from the original package)
            hm.usemissile();
        }

        if (audioSource && rocketClip) audioSource.PlayOneShot(rocketClip, 0.8f);
        rocketTimer = rocketCooldown;
    }

    float SampleGroundHeight(Vector3 at)
    {
        // Raycast down from high above to find terrain/ground
        const float probe = 500f;
        Vector3 start = at + Vector3.up * probe;
        if (Physics.Raycast(start, Vector3.down, out RaycastHit hit, probe * 2f, groundMask, QueryTriggerInteraction.Ignore))
            return hit.point.y;

        if (Terrain.activeTerrain != null)
            return Terrain.activeTerrain.SampleHeight(at) + Terrain.activeTerrain.transform.position.y;

        // If nothing is hit, return a very low value so clamping keeps us above minAltitude
        return -10000f;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.1f, 0.7f, 1f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = new Color(1f, 0.6f, 0f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, detectRadius);
    }
}

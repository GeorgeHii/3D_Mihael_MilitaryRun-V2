using System.Collections;
using UnityEngine;

public class BaseDecorativeGuard : MonoBehaviour
{
    [Header("Movement")]
    public Transform[] patrolPoints;
    public float walkSpeed = 1.5f;
    public float rotationSpeed = 6f;
    public float stoppingDistance = 0.15f;

    [Header("Fallback Patrol")]
    [Tooltip("If no patrol points are assigned, the guard will patrol left/right from the start position.")]
    public bool useFallbackLeftRightPoints = true;
    public float fallbackDistance = 3f;

    [Header("Idle")]
    public float minIdleTime = 1.5f;
    public float maxIdleTime = 4f;
    public bool lookAroundWhileIdle = true;
    public float lookAroundSpeed = 2f;

    [Header("Random Stops While Walking")]
    public bool allowRandomStopsWhileWalking = true;
    [Range(0f, 1f)] public float randomStopChance = 0.25f;
    public float randomStopCheckInterval = 2f;
    public float randomStopMinTime = 1f;
    public float randomStopMaxTime = 2.5f;

    [Header("Animator")]
    public Animator animator;

    [Tooltip("Use this if your Animator states are named IdleRifle and WalkRifle.")]
    public bool useDirectAnimationStateNames = true;

    public string idleStateName = "IdleRifle";
    public string walkStateName = "WalkRifle";

    [Tooltip("Use this only if your Animator has a Speed parameter inside Locomotion.")]
    public string speedParameterName = "Speed";

    public float animationFadeTime = 0.15f;

    private Vector3 startPosition;
    private Vector3 initialRight;
    private Vector3[] fallbackPoints;
    private int currentPointIndex;
    private Coroutine patrolRoutine;

    private void Awake()
    {
        startPosition = transform.position;
        initialRight = transform.right;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        fallbackPoints = new Vector3[]
        {
            startPosition - initialRight * fallbackDistance,
            startPosition + initialRight * fallbackDistance
        };

        if (animator != null)
            animator.applyRootMotion = false;
    }

    private void OnEnable()
    {
        patrolRoutine = StartCoroutine(PatrolLoop());
    }

    private void OnDisable()
    {
        if (patrolRoutine != null)
            StopCoroutine(patrolRoutine);
    }

    private IEnumerator PatrolLoop()
    {
        SetIdleAnimation();

        yield return new WaitForSeconds(Random.Range(0.5f, 2f));

        while (true)
        {
            Vector3 targetPoint = GetNextPatrolPoint();

            SetWalkAnimation();

            float nextRandomStopCheck = Time.time + randomStopCheckInterval;

            while (Vector3.Distance(GetFlatPosition(transform.position), GetFlatPosition(targetPoint)) > stoppingDistance)
            {
                MoveTowards(targetPoint);

                if (allowRandomStopsWhileWalking && Time.time >= nextRandomStopCheck)
                {
                    nextRandomStopCheck = Time.time + randomStopCheckInterval;

                    if (Random.value <= randomStopChance)
                    {
                        SetIdleAnimation();
                        yield return IdleWait(Random.Range(randomStopMinTime, randomStopMaxTime));
                        SetWalkAnimation();
                    }
                }

                yield return null;
            }

            SetIdleAnimation();

            float idleDuration = Random.Range(minIdleTime, maxIdleTime);
            yield return IdleWait(idleDuration);
        }
    }

    private Vector3 GetNextPatrolPoint()
    {
        Vector3 target;

        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            if (currentPointIndex >= patrolPoints.Length)
                currentPointIndex = 0;

            target = patrolPoints[currentPointIndex].position;
            currentPointIndex++;
            return target;
        }

        if (useFallbackLeftRightPoints)
        {
            target = fallbackPoints[currentPointIndex];
            currentPointIndex = (currentPointIndex + 1) % fallbackPoints.Length;
            return target;
        }

        return startPosition;
    }

    private void MoveTowards(Vector3 target)
    {
        Vector3 current = transform.position;
        Vector3 flatTarget = new Vector3(target.x, current.y, target.z);

        Vector3 direction = flatTarget - current;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
        }

        transform.position = Vector3.MoveTowards(current, flatTarget, walkSpeed * Time.deltaTime);
    }

    private IEnumerator IdleWait(float duration)
    {
        float timer = 0f;

        Quaternion lookTarget = transform.rotation;

        if (lookAroundWhileIdle)
        {
            float randomYaw = Random.Range(-80f, 80f);
            lookTarget = Quaternion.Euler(0f, transform.eulerAngles.y + randomYaw, 0f);
        }

        while (timer < duration)
        {
            timer += Time.deltaTime;

            if (lookAroundWhileIdle)
                transform.rotation = Quaternion.Slerp(transform.rotation, lookTarget, Time.deltaTime * lookAroundSpeed);

            yield return null;
        }
    }

    private Vector3 GetFlatPosition(Vector3 position)
    {
        return new Vector3(position.x, 0f, position.z);
    }

    private void SetIdleAnimation()
    {
        if (animator == null) return;

        if (useDirectAnimationStateNames)
        {
            animator.CrossFade(idleStateName, animationFadeTime);
        }
        else
        {
            animator.SetFloat(speedParameterName, 0f);
        }
    }

    private void SetWalkAnimation()
    {
        if (animator == null) return;

        if (useDirectAnimationStateNames)
        {
            animator.CrossFade(walkStateName, animationFadeTime);
        }
        else
        {
            animator.SetFloat(speedParameterName, 1f);
        }
    }
}
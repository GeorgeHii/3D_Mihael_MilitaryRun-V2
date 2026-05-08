using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class TruckController : MonoBehaviour
{
    [Header("Wheel Colliders (6 Wheels)")]
    public WheelCollider[] wheelColliders = new WheelCollider[6];

    [Header("Is Steering Wheel")]
    public bool[] isSteeringWheel = new bool[6];

    [Header("Is Drive Wheel")]
    public bool[] isDriveWheel = new bool[6];

    [Header("Truck Settings")]
    public float motorTorque = 3000f;
    public float maxSteerAngle = 30f;
    public float antiRollForce = 500f;
    public Vector3 centerOfMassOffset = new Vector3(0, -0.5f, 0);
    [SerializeField] private float steerSpeed = 5f;
    private float currentSteerAngle = 0f;

    [Header("Speed Limit")]
    public float maxForwardSpeed = 120f; // km/h
    public float maxReverseSpeed = 40f;  // km/h

    [Header("Braking Settings")]
    public float brakeTorque = 2000f;
    public float handbrakeTorque = 3000f;
    private bool isBraking;
    private bool handbrake;

    [Header("Automatic Gear Settings")]
    public int currentGear = 1; // 0 = reverse
    public int maxGear = 6;
    public float[] gearRatios = { 12f, 8f, 5f, 3f, 2f, 1f };
    public float reverseGearRatio = 3f;
    public float shiftUpSpeed = 25f;
    public float shiftDownSpeed = 15f;

    [Header("Engine Sound")]
    public AudioSource engineAudio;
    public float minPitch = 0.5f;
    public float maxPitch = 2f;

    [Header("Reverse Beep")]
    public AudioSource reverseBeepAudio;

    [Header("Brake Skid")]
    public AudioSource brakeSkidAudio;
    public float skidSpeedThreshold = 10f;

    private Rigidbody rb;
    private float moveInput;
    private float steerInput;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = centerOfMassOffset;

        if (engineAudio && !engineAudio.isPlaying)
            engineAudio.Play();
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        Vector2 input = context.ReadValue<Vector2>();
        moveInput = input.y;
        steerInput = input.x;
    }

    public void OnBrake(InputAction.CallbackContext context)
    {
        isBraking = context.ReadValueAsButton();
    }

    public void OnHandbrake(InputAction.CallbackContext context)
    {
        handbrake = context.ReadValueAsButton();
    }

    private void FixedUpdate()
    {
        UpdateGears();
        ApplyMotorAndSteering();
        ApplyBrakes();
        ApplyAntiRoll();
        UpdateEngineSound();
        UpdateReverseBeep();
        UpdateBrakeSkidSound();
    }

    void ApplyMotorAndSteering()
    {
        float speedKmh = rb.linearVelocity.magnitude * 3.6f;
        float currentMaxSteer = Mathf.Lerp(maxSteerAngle, maxSteerAngle * 0.3f, speedKmh / 50f);
        currentSteerAngle = Mathf.Lerp(currentSteerAngle, steerInput * currentMaxSteer, Time.fixedDeltaTime * steerSpeed);

        for (int i = 0; i < wheelColliders.Length; i++)
        {
            if (isDriveWheel[i])
            {
                float appliedTorque = 0f;

                if (currentGear == 0) // Reverse
                {
                    if (speedKmh < maxReverseSpeed)
                        appliedTorque = moveInput * motorTorque * reverseGearRatio;
                }
                else // Forward
                {
                    if (speedKmh < maxForwardSpeed)
                        appliedTorque = moveInput * motorTorque / gearRatios[currentGear - 1];
                }

                wheelColliders[i].motorTorque = appliedTorque;
            }

            if (isSteeringWheel[i])
                wheelColliders[i].steerAngle = currentSteerAngle;
        }
    }

    void ApplyBrakes()
    {
        for (int i = 0; i < wheelColliders.Length; i++)
        {
            float torque = 0f;

            if (isBraking && moveInput >= 0f)
                torque = brakeTorque;

            if (handbrake && !isSteeringWheel[i])
                torque = handbrakeTorque;

            wheelColliders[i].brakeTorque = torque;
        }
    }

    void ApplyAntiRoll()
    {
        int axles = wheelColliders.Length / 2;

        for (int axle = 0; axle < axles; axle++)
        {
            int left = axle * 2;
            int right = left + 1;

            WheelCollider wheelL = wheelColliders[left];
            WheelCollider wheelR = wheelColliders[right];

            WheelHit hit;
            float travelL = 1.0f;
            float travelR = 1.0f;

            if (wheelL.GetGroundHit(out hit))
                travelL = (-wheelL.transform.InverseTransformPoint(hit.point).y - wheelL.radius) / wheelL.suspensionDistance;
            if (wheelR.GetGroundHit(out hit))
                travelR = (-wheelR.transform.InverseTransformPoint(hit.point).y - wheelR.radius) / wheelR.suspensionDistance;

            float antiRoll = (travelL - travelR) * antiRollForce;

            if (wheelL.GetGroundHit(out hit))
                rb.AddForceAtPosition(wheelL.transform.up * -antiRoll, wheelL.transform.position);
            if (wheelR.GetGroundHit(out hit))
                rb.AddForceAtPosition(wheelR.transform.up * antiRoll, wheelR.transform.position);
        }
    }

    void UpdateGears()
    {
        float speedKmh = rb.linearVelocity.magnitude * 3.6f;

        // 🔹 Reverse logic: activate if speed is almost zero
        if (moveInput < -0.1f)
        {
            if (speedKmh < 1f)
                currentGear = 0;
            return;
        }

        // 🔹 Forward logic
        if (moveInput > 0.1f)
        {
            if (currentGear == 0)
                currentGear = 1;

            if (currentGear < maxGear && speedKmh > shiftUpSpeed * currentGear)
                currentGear++;
            else if (currentGear > 1 && speedKmh < shiftDownSpeed * (currentGear - 1))
                currentGear--;
        }
    }

    void UpdateEngineSound()
    {
        if (!engineAudio) return;

        float speedKmh = rb.linearVelocity.magnitude * 3.6f;

        if (currentGear == 0)
        {
            engineAudio.pitch = 0.8f;
            return;
        }

        float gearRatio = gearRatios[currentGear - 1];
        float rpm = (speedKmh * gearRatio) % 100f;

        float basePitch = Mathf.Lerp(minPitch, maxPitch, rpm / 100f);
        float gearDropOffset = 0.6f;
        float pitchWithDrop = Mathf.Clamp(basePitch - ((currentGear - 1) * gearDropOffset), minPitch, maxPitch);

        engineAudio.pitch = pitchWithDrop;
    }

    void UpdateReverseBeep()
    {
        if (!reverseBeepAudio) return;

        if (moveInput < -0.1f)
        {
            if (!reverseBeepAudio.isPlaying)
                reverseBeepAudio.Play();
        }
        else
        {
            if (reverseBeepAudio.isPlaying)
                reverseBeepAudio.Stop();
        }
    }

    void UpdateBrakeSkidSound()
    {
        if (!brakeSkidAudio) return;

        float speed = rb.linearVelocity.magnitude;

        if (isBraking && speed > skidSpeedThreshold)
        {
            if (!brakeSkidAudio.isPlaying)
                brakeSkidAudio.Play();
        }
        else
        {
            if (brakeSkidAudio.isPlaying)
                brakeSkidAudio.Stop();
        }
    }
}

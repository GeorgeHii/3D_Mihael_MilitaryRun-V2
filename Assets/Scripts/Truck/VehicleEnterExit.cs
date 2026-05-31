using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Ezereal;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class VehicleEnterExit : MonoBehaviour
{
    [Header("Player References")]
    public GameObject playerObject;
    public Camera playerCamera;

#if ENABLE_INPUT_SYSTEM
    public PlayerInput playerInput;
#endif

    [Header("Vehicle References")]
    public GameObject vehicleObject;
    public Camera vehicleCamera;

#if ENABLE_INPUT_SYSTEM
    public PlayerInput vehicleInput;
#endif

    [Tooltip("Put the player here when exiting the vehicle.")]
    public Transform exitPoint;

    [Header("Vehicle Control Scripts")]
    [Tooltip("Add your car controller script here if you want it disabled when player is outside.")]
    public Behaviour[] vehicleControlScripts;

    [Header("Interaction Settings")]
    public float interactDistance = 4f;
    public KeyCode interactKey = KeyCode.E;

    [Header("UI")]
    public GameObject interactHint;

    [Header("Overturned Vehicle Protection")]
    [Tooltip("If true, the player cannot exit when the vehicle is overturned.")]
    public bool preventExitWhenOverturned = true;

    [Tooltip("If true, the player cannot enter when the vehicle is already overturned.")]
    public bool preventEnterWhenOverturned = true;

    [Tooltip("Lower value = vehicle must be more flipped. Higher value = more sensitive.")]
    [Range(-1f, 1f)]
    public float overturnedDotThreshold = 0.35f;

    [Tooltip("Panel shown when the vehicle is overturned. Example: Mission Failed / Restart panel.")]
    public GameObject overturnedPanel;

    [Tooltip("If true, the game pauses when the overturned panel is shown.")]
    public bool pauseGameWhenOverturnedPanelShown = true;

    [Tooltip("If true, the cursor becomes visible so the player can click Restart.")]
    public bool unlockCursorWhenOverturnedPanelShown = true;

    [Tooltip("If greater than 0, the overturned panel will auto-hide after this duration. Use 0 for a Restart panel.")]
    public float autoHideOverturnedPanelAfter = 0f;

    [Header("Safe Exit")]
    [Tooltip("If true, the player exits with horizontal rotation only, even if the vehicle is slightly tilted.")]
    public bool forceHorizontalExitRotation = true;

    [Tooltip("If true, the exit position snaps to the ground.")]
    public bool snapExitPositionToGround = true;

    [Tooltip("Use only Ground/Terrain layers here if possible. Avoid using Everything if the ray hits the vehicle collider.")]
    public LayerMask groundMask = ~0;

    public float groundCheckHeight = 5f;
    public float exitGroundOffset = 0.1f;

    [Header("Audio")]
    public AudioSource doorAudioSource;
    public AudioClip enterDoorClip;
    public AudioClip exitDoorClip;

    [Header("Debug")]
    public bool debugLogs = true;

    private bool isInsideVehicle;
    public bool IsInsideVehicle => isInsideVehicle;

    public EzerealCarController carController;

    private Coroutine hideOverturnedPanelRoutine;

    private void Start()
    {
        ExitVehicleInstant();

        if (interactHint != null)
            interactHint.SetActive(false);

        if (overturnedPanel != null)
            overturnedPanel.SetActive(false);
    }

    private void Update()
    {
        if (playerObject == null || vehicleObject == null) return;

        bool nearVehicle = IsPlayerNearVehicle();

        if (interactHint != null)
            interactHint.SetActive(!isInsideVehicle && nearVehicle);

        if (PressedInteract())
        {
            if (!isInsideVehicle)
            {
                if (!nearVehicle) return;

                if (preventEnterWhenOverturned && IsVehicleOverturned())
                {
                    ShowOverturnedPanel();
                    return;
                }

                EnterVehicle();
            }
            else
            {
                if (preventExitWhenOverturned && IsVehicleOverturned())
                {
                    ShowOverturnedPanel();
                    return;
                }

                ExitVehicle();
            }
        }
    }

    private bool PressedInteract()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            return true;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(interactKey);
#else
        return false;
#endif
    }

    private bool IsPlayerNearVehicle()
    {
        if (playerObject == null || vehicleObject == null) return false;

        float distance = Vector3.Distance(
            playerObject.transform.position,
            vehicleObject.transform.position
        );

        return distance <= interactDistance;
    }

    private void EnterVehicle()
    {
        isInsideVehicle = true;

        if (carController != null)
            carController.ForceStartEngine();

        PlayDoorSound(enterDoorClip);

        if (interactHint != null)
            interactHint.SetActive(false);

        if (overturnedPanel != null)
            overturnedPanel.SetActive(false);

#if ENABLE_INPUT_SYSTEM
        if (playerInput != null)
            playerInput.enabled = false;
#endif

        if (playerCamera != null)
            playerCamera.gameObject.SetActive(false);

        if (playerObject != null)
            playerObject.SetActive(false);

        if (vehicleCamera != null)
            vehicleCamera.gameObject.SetActive(true);

#if ENABLE_INPUT_SYSTEM
        if (vehicleInput != null)
            vehicleInput.enabled = true;
#endif

        SetVehicleControlScripts(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ExitVehicle()
    {
        isInsideVehicle = false;

        PlayDoorSound(exitDoorClip);

#if ENABLE_INPUT_SYSTEM
        if (vehicleInput != null)
            vehicleInput.enabled = false;
#endif

        SetVehicleControlScripts(false);

        if (vehicleCamera != null)
            vehicleCamera.gameObject.SetActive(false);

        ApplySafeExitTransform();

        if (playerObject != null)
            playerObject.SetActive(true);

        if (playerCamera != null)
            playerCamera.gameObject.SetActive(true);

#if ENABLE_INPUT_SYSTEM
        if (playerInput != null)
            playerInput.enabled = true;
#endif

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ApplySafeExitTransform()
    {
        if (playerObject == null) return;

        Vector3 safePosition = GetSafeExitPosition();
        Quaternion safeRotation = GetSafeExitRotation();

        playerObject.transform.SetPositionAndRotation(safePosition, safeRotation);
    }

    private Vector3 GetSafeExitPosition()
    {
        Vector3 position;

        if (exitPoint != null)
            position = exitPoint.position;
        else if (vehicleObject != null)
            position = vehicleObject.transform.position + vehicleObject.transform.right * 3f + Vector3.up;
        else if (playerObject != null)
            position = playerObject.transform.position;
        else
            position = Vector3.zero;

        if (snapExitPositionToGround)
            position = SnapPositionToGround(position);

        return position;
    }

    private Vector3 SnapPositionToGround(Vector3 position)
    {
        Vector3 rayStart = position + Vector3.up * groundCheckHeight;
        float rayDistance = groundCheckHeight * 2f;

        RaycastHit[] hits = Physics.RaycastAll(
            rayStart,
            Vector3.down,
            rayDistance,
            groundMask,
            QueryTriggerInteraction.Ignore
        );

        if (hits == null || hits.Length == 0)
            return position;

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (vehicleObject != null && hit.transform.IsChildOf(vehicleObject.transform))
                continue;

            position.y = hit.point.y + exitGroundOffset;
            return position;
        }

        return position;
    }

    private Quaternion GetSafeExitRotation()
    {
        if (!forceHorizontalExitRotation && exitPoint != null)
            return exitPoint.rotation;

        Vector3 forward = Vector3.forward;

        if (exitPoint != null)
            forward = exitPoint.forward;
        else if (vehicleObject != null)
            forward = vehicleObject.transform.forward;

        forward.y = 0f;

        if (forward.sqrMagnitude < 0.001f && vehicleObject != null)
        {
            forward = vehicleObject.transform.forward;
            forward.y = 0f;
        }

        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.forward;

        return Quaternion.LookRotation(forward.normalized, Vector3.up);
    }

    private bool IsVehicleOverturned()
    {
        if (vehicleObject == null) return false;

        float uprightDot = Vector3.Dot(vehicleObject.transform.up, Vector3.up);

        if (debugLogs)
            Debug.Log($"[VehicleEnterExit] Vehicle upright dot: {uprightDot}");

        return uprightDot < overturnedDotThreshold;
    }

    private void ShowOverturnedPanel()
    {
        if (debugLogs)
            Debug.Log("[VehicleEnterExit] Vehicle is overturned. Exit/enter blocked. Restart the mission.");

        if (overturnedPanel != null)
        {
            overturnedPanel.SetActive(true);

            if (hideOverturnedPanelRoutine != null)
                StopCoroutine(hideOverturnedPanelRoutine);

            if (autoHideOverturnedPanelAfter > 0f)
                hideOverturnedPanelRoutine = StartCoroutine(HideOverturnedPanelAfterDelay(autoHideOverturnedPanelAfter));

            if (pauseGameWhenOverturnedPanelShown)
                Time.timeScale = 0f;

            if (unlockCursorWhenOverturnedPanelShown)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
    }

    private IEnumerator HideOverturnedPanelAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        CloseOverturnedPanel();
    }

    public void CloseOverturnedPanel()
    {
        if (overturnedPanel != null)
            overturnedPanel.SetActive(false);

        if (pauseGameWhenOverturnedPanelShown)
            Time.timeScale = 1f;

        if (unlockCursorWhenOverturnedPanelShown)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void ExitVehicleInstant()
    {
        isInsideVehicle = false;

        if (vehicleCamera != null)
            vehicleCamera.gameObject.SetActive(false);

#if ENABLE_INPUT_SYSTEM
        if (vehicleInput != null)
            vehicleInput.enabled = false;
#endif

        SetVehicleControlScripts(false);

        if (playerObject != null)
            playerObject.SetActive(true);

        if (playerCamera != null)
            playerCamera.gameObject.SetActive(true);

#if ENABLE_INPUT_SYSTEM
        if (playerInput != null)
            playerInput.enabled = true;
#endif

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void SetVehicleControlScripts(bool state)
    {
        if (vehicleControlScripts == null) return;

        foreach (Behaviour script in vehicleControlScripts)
        {
            if (script != null)
                script.enabled = state;
        }
    }

    private void PlayDoorSound(AudioClip clip)
    {
        if (doorAudioSource != null && clip != null)
            doorAudioSource.PlayOneShot(clip);
    }
}
using UnityEngine;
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

    [Header("Audio")]
    public AudioSource doorAudioSource;
    public AudioClip enterDoorClip;
    public AudioClip exitDoorClip;

    private bool isInsideVehicle;
    public bool IsInsideVehicle => isInsideVehicle;

    public EzerealCarController carController;

    private void Start()
    {
        ExitVehicleInstant();

        if (interactHint != null)
            interactHint.SetActive(false);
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
                if (nearVehicle)
                    EnterVehicle();
            }
            else
            {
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

        // Disable player control
#if ENABLE_INPUT_SYSTEM
        if (playerInput != null)
            playerInput.enabled = false;
#endif

        if (playerCamera != null)
            playerCamera.gameObject.SetActive(false);

        playerObject.SetActive(false);

        // Enable vehicle control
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

        // Disable vehicle control
#if ENABLE_INPUT_SYSTEM
        if (vehicleInput != null)
            vehicleInput.enabled = false;
#endif

        SetVehicleControlScripts(false);

        if (vehicleCamera != null)
            vehicleCamera.gameObject.SetActive(false);

        // Move player to exit point
        if (exitPoint != null)
        {
            playerObject.transform.SetPositionAndRotation(exitPoint.position, exitPoint.rotation);
        }

        // Enable player again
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
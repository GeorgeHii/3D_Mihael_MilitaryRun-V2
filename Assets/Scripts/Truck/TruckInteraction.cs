using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using InfimaGames.LowPolyShooterPack;

public class TruckInteraction : MonoBehaviour
{
    [Header("References")]
    public GameObject fpsPlayer;
    public GameObject truckObject;
    public Transform exitPoint;

    [Header("UI Hint")]
    [Tooltip("UI element shown near the truck to instruct: 'Press E to enter'")]
    public GameObject interactHint;                 // <- assign a Canvas child with Text/TMP
    [Tooltip("Distance under which the hint is shown.")]
    public float hintDistance = 4f;

    [Header("Behavior")]
    public bool blockEnterWhileReloading = true;
    public bool abortReloadOnEnter = false;
    public float interactDistance = 4f;

    private bool isInTruck = false;
    public bool IsInTruck => isInTruck;
    private PlayerInput playerInput;
    private PlayerInput truckInput;
    private Weapon playerWeapon;

    private void Start()
    {
        playerInput = fpsPlayer.GetComponent<PlayerInput>();
        truckInput = truckObject.GetComponent<PlayerInput>();
        playerWeapon = fpsPlayer.GetComponentInChildren<Weapon>(true);
        EnablePlayerControl();

        // Ensure hint starts hidden
        if (interactHint) interactHint.SetActive(false);
    }

    private void Update()
    {
        // Toggle the contextual hint each frame
        if (interactHint)
        {
            bool shouldShow = !isInTruck && IsPlayerNearTruck(hintDistance);
            if (interactHint.activeSelf != shouldShow)
                interactHint.SetActive(shouldShow);
        }
    }

    public void OnInteract(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        if (!isInTruck)
        {
            if (!IsPlayerNearTruck(interactDistance)) return;
            if (blockEnterWhileReloading && IsReloading()) return;
            if (abortReloadOnEnter) AbortReloadIfAny();
            EnterTruck();
        }
        else
        {
            ExitTruck();
        }
    }

    private bool IsPlayerNearTruck(float dist)
    {
        return Vector3.Distance(fpsPlayer.transform.position, truckObject.transform.position) < dist;
    }

    private void EnterTruck()
    {
        isInTruck = true;
        fpsPlayer.SetActive(false);
        truckInput.enabled = true;

        var truckCam = truckObject.GetComponentInChildren<Camera>(true);
        if (truckCam) truckCam.gameObject.SetActive(true);

        // Hide hint when we get in
        if (interactHint) interactHint.SetActive(false);
    }

    private void ExitTruck()
    {
        isInTruck = false;

        if (exitPoint != null)
            fpsPlayer.transform.SetPositionAndRotation(exitPoint.position, exitPoint.rotation);

        fpsPlayer.SetActive(true);
        StartCoroutine(EnablePlayerInputNextFrame());

        truckInput.enabled = false;
        var truckCam = truckObject.GetComponentInChildren<Camera>(true);
        if (truckCam) truckCam.gameObject.SetActive(false);
    }

    private void EnablePlayerControl()
    {
        fpsPlayer.SetActive(true);
        playerInput.enabled = true;

        truckInput.enabled = false;
        var truckCam = truckObject.GetComponentInChildren<Camera>(true);
        if (truckCam) truckCam.gameObject.SetActive(false);
    }

    private IEnumerator EnablePlayerInputNextFrame()
    {
        yield return null;
        if (playerInput != null) playerInput.enabled = true;
    }

    private bool IsReloading()
    {
        if (playerWeapon == null) return false;
        var anim = playerWeapon.GetAnimator();
        if (anim == null) return false;

        var st = anim.GetCurrentAnimatorStateInfo(0);
        return st.IsName("Reload") || st.IsName("Reload Empty");
    }

    private void AbortReloadIfAny()
    {
        if (playerWeapon == null) return;
        var anim = playerWeapon.GetAnimator();
        if (anim == null) return;

        var st = anim.GetCurrentAnimatorStateInfo(0);
        if (st.IsName("Reload") || st.IsName("Reload Empty"))
            anim.CrossFadeInFixedTime("Idle", 0.05f, 0, 0f);
    }
}

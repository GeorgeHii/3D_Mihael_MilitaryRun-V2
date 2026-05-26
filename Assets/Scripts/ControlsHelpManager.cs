using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ControlsHelpManager : MonoBehaviour
{
    [Header("Vehicle State")]
    public VehicleEnterExit vehicleEnterExit;

    [Header("Canvases")]
    public GameObject playerControlsCanvas;
    public GameObject truckControlsCanvas;

    [Header("Input")]
    public KeyCode toggleKey = KeyCode.Tab;

    private bool isOpen;
    private bool lastInsideVehicle;

    private void Start()
    {
        CloseAll();

        if (vehicleEnterExit != null)
            lastInsideVehicle = vehicleEnterExit.IsInsideVehicle;
    }

    private void Update()
    {
        bool insideVehicle = vehicleEnterExit != null && vehicleEnterExit.IsInsideVehicle;

        // If player entered/exited vehicle while controls panel is open, close it.
        if (insideVehicle != lastInsideVehicle)
        {
            CloseAll();
            lastInsideVehicle = insideVehicle;
        }

        if (PressedTab())
        {
            ToggleCorrectCanvas();
        }
    }

    private bool PressedTab()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            return true;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(toggleKey))
            return true;
#endif

        return false;
    }

    private void ToggleCorrectCanvas()
    {
        isOpen = !isOpen;

        if (!isOpen)
        {
            CloseAll();
            return;
        }

        bool insideVehicle = vehicleEnterExit != null && vehicleEnterExit.IsInsideVehicle;

        if (insideVehicle)
            ShowTruckControls();
        else
            ShowPlayerControls();
    }

    private void ShowPlayerControls()
    {
        if (playerControlsCanvas != null)
            playerControlsCanvas.SetActive(true);

        if (truckControlsCanvas != null)
            truckControlsCanvas.SetActive(false);
    }

    private void ShowTruckControls()
    {
        if (playerControlsCanvas != null)
            playerControlsCanvas.SetActive(false);

        if (truckControlsCanvas != null)
            truckControlsCanvas.SetActive(true);
    }

    public void CloseAll()
    {
        isOpen = false;

        if (playerControlsCanvas != null)
            playerControlsCanvas.SetActive(false);

        if (truckControlsCanvas != null)
            truckControlsCanvas.SetActive(false);
    }
}
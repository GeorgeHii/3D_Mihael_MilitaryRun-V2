using UnityEngine;

namespace Ezereal
{
    public class EzerealLightController : MonoBehaviour
    {
        [Header("Beam Lights")]
        [SerializeField] private LightBeam currentBeam = LightBeam.off;

        [SerializeField] private GameObject[] lowBeamHeadlights;
        [SerializeField] private GameObject[] highBeamHeadlights;
        [SerializeField] private GameObject[] lowBeamSpotlights;
        [SerializeField] private GameObject[] highBeamSpotlights;
        [SerializeField] private GameObject[] rearLights;

        [Header("Brake Lights")]
        [SerializeField] private GameObject[] brakeLights;

        [Header("Handbrake Light")]
        [SerializeField] private GameObject[] handbrakeLight;

        [Header("Reverse Lights")]
        [SerializeField] private GameObject[] reverseLights;

        [Header("Misc Lights")]
        [Tooltip("Any additional lights, such as interior lights.")]
        [SerializeField] private GameObject[] miscLights;

        private void Start()
        {
            AllLightsOff();
        }

        public void AllLightsOff()
        {
            AllBeamsOff();
            ReverseLightsOff();
            BrakeLightsOff();
            HandbrakeLightOff();
            MiscLightsOff();
        }

        private void OnLowBeamLight()
        {
            switch (currentBeam)
            {
                case LightBeam.off:
                    LowBeamOn();
                    break;

                case LightBeam.low:
                    AllBeamsOff();
                    break;

                case LightBeam.high:
                    AllBeamsOff();
                    break;
            }
        }

        private void OnHighBeamLight()
        {
            switch (currentBeam)
            {
                case LightBeam.off:
                    HighBeamOn();
                    break;

                case LightBeam.low:
                    HighBeamOn();
                    break;

                case LightBeam.high:
                    AllBeamsOff();
                    break;
            }
        }

        private void SetLight(GameObject[] lights, bool isActive)
        {
            if (lights == null) return;

            foreach (var lightObject in lights)
            {
                if (lightObject != null)
                    lightObject.SetActive(isActive);
            }
        }

        private void AllBeamsOff()
        {
            SetLight(lowBeamHeadlights, false);
            SetLight(lowBeamSpotlights, false);
            SetLight(rearLights, false);

            SetLight(highBeamHeadlights, false);
            SetLight(highBeamSpotlights, false);

            currentBeam = LightBeam.off;
        }

        private void LowBeamOn()
        {
            SetLight(lowBeamHeadlights, true);
            SetLight(lowBeamSpotlights, true);
            SetLight(rearLights, true);

            SetLight(highBeamHeadlights, false);
            SetLight(highBeamSpotlights, false);

            currentBeam = LightBeam.low;
        }

        private void HighBeamOn()
        {
            SetLight(lowBeamHeadlights, true);
            SetLight(lowBeamSpotlights, false);
            SetLight(rearLights, true);

            SetLight(highBeamHeadlights, true);
            SetLight(highBeamSpotlights, true);

            currentBeam = LightBeam.high;
        }

        public void BrakeLightsOff()
        {
            SetLight(brakeLights, false);
        }

        public void BrakeLightsOn()
        {
            SetLight(brakeLights, true);
        }

        public void HandbrakeLightOff()
        {
            SetLight(handbrakeLight, false);
        }

        public void HandbrakeLightOn()
        {
            SetLight(handbrakeLight, true);
        }

        public void ReverseLightsOff()
        {
            SetLight(reverseLights, false);
        }

        public void ReverseLightsOn()
        {
            SetLight(reverseLights, true);
        }

        public void MiscLightsOff()
        {
            SetLight(miscLights, false);
        }

        public void MiscLightsOn()
        {
            SetLight(miscLights, true);
        }
    }
}
using System.Collections;
using UnityEngine;

namespace Ezereal
{
    public class EzerealSoundController : MonoBehaviour
    {
        [Header("Main")]
        [SerializeField] private bool useSounds = true;
        [SerializeField] private EzerealCarController ezerealCarController;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource engineStartAudio;
        [SerializeField] private AudioSource engineLoopAudio;
        [SerializeField] private AudioSource drivingAudio;
        [SerializeField] private AudioSource reverseAudio;
        [SerializeField] private AudioSource brakeAudio;
        [SerializeField] private AudioSource engineStopAudio;

        [Header("Volumes")]
        [Range(0f, 1f)] public float engineLoopMaxVolume = 0.55f;
        [Range(0f, 1f)] public float drivingMaxVolume = 0.45f;
        [Range(0f, 1f)] public float reverseMaxVolume = 0.55f;
        [Range(0f, 1f)] public float brakeMaxVolume = 0.6f;

        [Header("Pitch")]
        public float engineMinPitch = 0.85f;
        public float engineMaxPitch = 1.6f;
        public float drivingMinPitch = 0.8f;
        public float drivingMaxPitch = 1.25f;

        [Header("Rules")]
        public float minSpeedForDrivingSound = 1f;
        public float minSpeedForBrakeSound = 5f;
        public float maxSpeedForVolume = 50f;
        public float fadeSpeed = 4f;
        public float engineLoopDelayAfterStart = 0.6f;

        private bool engineRunning;
        private Coroutine engineStartRoutine;

        private void Awake()
        {
            SetupAudioSource(engineStartAudio, false, false);
            SetupAudioSource(engineLoopAudio, true, false);
            SetupAudioSource(drivingAudio, true, false);
            SetupAudioSource(reverseAudio, true, false);
            SetupAudioSource(brakeAudio, true, false);
            SetupAudioSource(engineStopAudio, false, false);
        }

        private void Start()
        {
            StopAllLoopSounds(true);
        }

        private void Update()
        {
            if (!useSounds || ezerealCarController == null || ezerealCarController.vehicleRB == null)
                return;

            bool engineActive = engineRunning && ezerealCarController.isStarted;
            float speedKmh = GetSpeedKmh();

            if (!engineActive)
            {
                FadeLoop(engineLoopAudio, 0f, engineMinPitch, false);
                FadeLoop(drivingAudio, 0f, drivingMinPitch, false);
                FadeLoop(reverseAudio, 0f, 1f, false);
                FadeLoop(brakeAudio, 0f, 1f, false);
                return;
            }

            UpdateEngineLoop(speedKmh);
            UpdateDrivingSound(speedKmh);
            UpdateReverseSound();
            UpdateBrakeSound(speedKmh);
        }

        public void TurnOnEngineSound()
        {
            if (!useSounds) return;

            engineRunning = true;

            if (engineStartRoutine != null)
                StopCoroutine(engineStartRoutine);

            engineStartRoutine = StartCoroutine(EngineStartSequence());
        }

        public void TurnOffEngineSound()
        {
            if (!useSounds) return;

            engineRunning = false;

            if (engineStartRoutine != null)
            {
                StopCoroutine(engineStartRoutine);
                engineStartRoutine = null;
            }

            StopAllLoopSounds(false);

            if (engineStopAudio != null && engineStopAudio.clip != null)
                engineStopAudio.Play();
        }

        private IEnumerator EngineStartSequence()
        {
            if (engineLoopAudio != null)
            {
                engineLoopAudio.volume = 0f;
                if (!engineLoopAudio.isPlaying)
                    engineLoopAudio.Play();
            }

            if (engineStartAudio != null && engineStartAudio.clip != null)
                engineStartAudio.Play();

            yield return new WaitForSeconds(engineLoopDelayAfterStart);

            if (engineLoopAudio != null && !engineLoopAudio.isPlaying)
                engineLoopAudio.Play();

            engineStartRoutine = null;
        }

        private void UpdateEngineLoop(float speedKmh)
        {
            float speed01 = Mathf.Clamp01(speedKmh / maxSpeedForVolume);
            float targetVolume = Mathf.Lerp(0.25f, engineLoopMaxVolume, speed01);
            float targetPitch = Mathf.Lerp(engineMinPitch, engineMaxPitch, speed01);

            FadeLoop(engineLoopAudio, targetVolume, targetPitch, true);
        }

        private void UpdateDrivingSound(float speedKmh)
        {
            bool shouldPlay = speedKmh > minSpeedForDrivingSound && !ezerealCarController.InAir();

            float speed01 = Mathf.Clamp01(speedKmh / maxSpeedForVolume);
            float targetVolume = shouldPlay ? Mathf.Lerp(0.05f, drivingMaxVolume, speed01) : 0f;
            float targetPitch = Mathf.Lerp(drivingMinPitch, drivingMaxPitch, speed01);

            FadeLoop(drivingAudio, targetVolume, targetPitch, shouldPlay);
        }

        private void UpdateReverseSound()
        {
            bool shouldPlay =
                ezerealCarController.currentGear == AutomaticGears.Reverse &&
                !ezerealCarController.InAir();

            float targetVolume = shouldPlay ? reverseMaxVolume : 0f;

            FadeLoop(reverseAudio, targetVolume, 1f, shouldPlay);
        }

        private void UpdateBrakeSound(float speedKmh)
        {
            bool braking =
                ezerealCarController.BrakeInput > 0.1f ||
                ezerealCarController.HandbrakeInput > 0.1f;

            bool shouldPlay = braking && speedKmh > minSpeedForBrakeSound && !ezerealCarController.InAir();

            float targetVolume = shouldPlay ? brakeMaxVolume : 0f;

            FadeLoop(brakeAudio, targetVolume, 1f, shouldPlay);
        }

        private void FadeLoop(AudioSource source, float targetVolume, float targetPitch, bool shouldPlay)
        {
            if (source == null) return;

            if (shouldPlay && !source.isPlaying)
                source.Play();

            source.volume = Mathf.MoveTowards(source.volume, targetVolume, Time.deltaTime * fadeSpeed);
            source.pitch = Mathf.MoveTowards(source.pitch, targetPitch, Time.deltaTime * fadeSpeed);

            if (!shouldPlay && source.volume <= 0.01f && source.isPlaying)
                source.Stop();
        }

        private void StopAllLoopSounds(bool instant)
        {
            StopLoop(engineLoopAudio, instant);
            StopLoop(drivingAudio, instant);
            StopLoop(reverseAudio, instant);
            StopLoop(brakeAudio, instant);
        }

        private void StopLoop(AudioSource source, bool instant)
        {
            if (source == null) return;

            if (instant)
                source.volume = 0f;

            source.Stop();
        }

        private void SetupAudioSource(AudioSource source, bool loop, bool playOnAwake)
        {
            if (source == null) return;

            source.loop = loop;
            source.playOnAwake = playOnAwake;

            if (loop)
                source.volume = 0f;
        }

        private float GetSpeedKmh()
        {
#if UNITY_6000_0_OR_NEWER
            return ezerealCarController.vehicleRB.linearVelocity.magnitude * 3.6f;
#else
            return ezerealCarController.vehicleRB.velocity.magnitude * 3.6f;
#endif
        }
    }
}
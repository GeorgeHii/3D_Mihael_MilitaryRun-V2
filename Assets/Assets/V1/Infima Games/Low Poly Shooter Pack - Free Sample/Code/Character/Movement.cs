// Copyright 2021, Infima Games. All Rights Reserved.

using System.Linq;
using UnityEngine;

namespace InfimaGames.LowPolyShooterPack
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class Movement : MovementBehaviour
    {
        #region FIELDS SERIALIZED

        [Header("Audio Clips")]
        [Tooltip("The audio clip that is played while walking.")]
        [SerializeField] private AudioClip audioClipWalking;
        [Tooltip("The audio clip that is played while running.")]
        [SerializeField] private AudioClip audioClipRunning;
        [Tooltip("Jump sound effect.")]
        [SerializeField] private AudioClip audioClipJump;
        [Tooltip("Slide sound effect.")]
        [SerializeField] private AudioClip audioClipSlide;

        [Header("Speeds")]
        [SerializeField] private float speedWalking = 5.0f;
        [Tooltip("How fast the player moves while running."), SerializeField]
        private float speedRunning = 9.0f;
        [SerializeField] private float speedProne = 1.5f;

        [Header("Advanced Movement")]
        [SerializeField] private float crouchHeight = 1.0f;
        [SerializeField] private float proneHeight = 0.5f;
        [SerializeField] private float normalHeight = 2.0f;
        [SerializeField] private float crouchSpeed = 2.5f;
        [SerializeField] private float slideForce = 10f;
        [SerializeField] private float jumpForce = 6f;
        [SerializeField] private float slideHeight = 1.2f;
        [SerializeField] private Vector3 slideCameraTilt = new Vector3(0, 0, 15f);

        #endregion

        #region PROPERTIES

        private Vector3 Velocity
        {
            get => rigidBody.linearVelocity;
            set => rigidBody.linearVelocity = value;
        }

        #endregion

        #region FIELDS

        private Rigidbody rigidBody;
        private CapsuleCollider capsule;
        private AudioSource audioSource;
        private AudioSource effectsAudioSource;
        private bool grounded;

        private CharacterBehaviour playerCharacter;
        private WeaponBehaviour equippedWeapon;

        private readonly RaycastHit[] groundHits = new RaycastHit[8];

        private bool isCrouching = false;
        private bool isSliding = false;
        private bool isJumping = false;
        private bool isProning = false;

        private float originalHeight;

        private bool jumpPressed = false;
        private bool slidePressed = false;

        private float slideStopThreshold = 0.2f;

        #endregion

        #region UNITY FUNCTIONS

        protected override void Awake()
        {
            playerCharacter = ServiceLocator.Current.Get<IGameModeService>().GetPlayerCharacter();
        }

        protected override void Start()
        {
            rigidBody = GetComponent<Rigidbody>();
            rigidBody.constraints = RigidbodyConstraints.FreezeRotation;
            capsule = GetComponent<CapsuleCollider>();
            originalHeight = capsule.height;

            audioSource = GetComponent<AudioSource>();
            audioSource.clip = audioClipWalking;
            audioSource.loop = true;

            effectsAudioSource = gameObject.AddComponent<AudioSource>();
            effectsAudioSource.playOnAwake = false;
            effectsAudioSource.bypassReverbZones = true;
        }

        private void OnCollisionStay()
        {
            Bounds bounds = capsule.bounds;
            Vector3 extents = bounds.extents;
            float radius = extents.x - 0.01f;

            Physics.SphereCastNonAlloc(bounds.center, radius, Vector3.down,
                groundHits, extents.y - radius * 0.5f, ~0, QueryTriggerInteraction.Ignore);

            if (!groundHits.Any(hit => hit.collider != null && hit.collider != capsule))
                return;

            for (var i = 0; i < groundHits.Length; i++)
                groundHits[i] = new RaycastHit();

            grounded = true;
            if (isJumping)
                isJumping = false;
        }

        protected override void FixedUpdate()
        {
            MoveCharacter();
            grounded = false;
        }

        protected override void Update()
        {
            equippedWeapon = playerCharacter.GetInventory().GetEquipped();
            PlayFootstepSounds();

            if (Input.GetKeyDown(KeyCode.Space) && grounded && !isSliding && !isProning)
                jumpPressed = true;

            if (Input.GetKeyDown(KeyCode.LeftAlt) && grounded && !isSliding && !isProning)
                slidePressed = true;

            HandleCrouch();
            HandleProne();
            HandleImmediateAudio();

        }

        #endregion

        #region METHODS

        private void HandleImmediateAudio()
        {
            if (jumpPressed)
            {
                effectsAudioSource.PlayOneShot(audioClipJump, 1.0f);
                rigidBody.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
                isJumping = true;
                jumpPressed = false;
            }

            if (slidePressed)
            {
                effectsAudioSource.PlayOneShot(audioClipSlide, 1.0f);
                isSliding = true;
                capsule.height = slideHeight;
                rigidBody.AddForce(transform.forward * slideForce, ForceMode.Impulse);
                Invoke(nameof(StopSlide), 0.75f);
                slidePressed = false;
            }
        }

        private void MoveCharacter()
        {
            Vector2 frameInput = playerCharacter.GetInputMovement();
            var movement = new Vector3(frameInput.x, 0.0f, frameInput.y);

            if (isSliding && rigidBody.linearVelocity.magnitude > slideStopThreshold)
                return;
            else if (isSliding && rigidBody.linearVelocity.magnitude <= slideStopThreshold)
                StopSlide();

            if (isProning)
                movement *= speedProne;
            else if (isCrouching)
                movement *= crouchSpeed;
            else if (!isProning && playerCharacter.IsRunning())
                movement *= speedRunning;
            else
                movement *= speedWalking;

            movement = transform.TransformDirection(movement);

            Velocity = new Vector3(movement.x, Velocity.y, movement.z);
        }

        private void PlayFootstepSounds()
        {
            if (!grounded || rigidBody.linearVelocity.sqrMagnitude <= 0.1f || isSliding || isJumping)
            {
                if (audioSource.isPlaying)
                    audioSource.Pause();
                return;
            }

            audioSource.clip = playerCharacter.IsRunning() ? audioClipRunning : audioClipWalking;

            if (!audioSource.isPlaying)
            {
                audioSource.Play();
                audioSource.pitch = isCrouching ? 0.6f : 1.0f;
            }
        }

        private void HandleCrouch()
        {
            if (Input.GetKeyDown(KeyCode.LeftControl) && grounded && !isSliding && !isProning)
            {
                isCrouching = !isCrouching;
                capsule.height = isCrouching ? crouchHeight : normalHeight;
            }
        }

        private void HandleProne()
        {
            if (Input.GetKeyDown(KeyCode.Z) && grounded && !isSliding)
            {
                isProning = !isProning;
                capsule.height = isProning ? proneHeight : normalHeight;
                isCrouching = false;

                // Cancel running and jumping while proning
                if (isProning)
                {
                    isJumping = false;
                }
            }
        }

        private void StopSlide()
        {
            isSliding = false;
            capsule.height = isCrouching ? crouchHeight : isProning ? proneHeight : normalHeight;
        }
        public bool IsProning()
        {
            return isProning;
        }
        public bool IsCrouching()
        {
            return isCrouching;
        }

        #endregion
    }
}

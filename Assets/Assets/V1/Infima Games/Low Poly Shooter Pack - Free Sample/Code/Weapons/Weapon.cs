// Copyright 2021, Infima Games. All Rights Reserved.

using UnityEngine;

namespace InfimaGames.LowPolyShooterPack
{
    /// <summary>
    /// Weapon. This class handles most of the things that weapons need,
    /// plus hitscan damage applied when firing.
    /// </summary>
    public class Weapon : WeaponBehaviour
    {
        #region FIELDS SERIALIZED

        [Header("Firing")]
        [Tooltip("Is this weapon automatic? If yes, then holding down the firing button will continuously fire.")]
        [SerializeField] private bool automatic;

        [Tooltip("How fast the projectiles are.")]
        [SerializeField] private float projectileImpulse = 400.0f;

        [Tooltip("Amount of shots this weapon can shoot in a minute. It determines how fast the weapon shoots.")]
        [SerializeField] private int roundsPerMinutes = 200;

        [Tooltip("Mask of things recognized when aiming/firing.")]
        [SerializeField] private LayerMask mask = ~0;

        [Tooltip("Maximum distance at which this weapon can fire accurately. Shots beyond this distance will not use linetracing for accuracy.")]
        [SerializeField] private float maximumDistance = 500.0f;

        [Header("Damage (Hitscan)")]
        [Tooltip("Damage applied to hit targets when firing.")]
        [SerializeField] private float damagePerShot = 15.0f;

        [Header("Animation")]
        [Tooltip("Transform that represents the weapon's ejection port, meaning the part of the weapon that casings shoot from.")]
        [SerializeField] private Transform socketEjection;

        [Header("Resources")]
        [Tooltip("Casing Prefab.")]
        [SerializeField] private GameObject prefabCasing;

        [Tooltip("Projectile Prefab. This is the prefab spawned when the weapon shoots (visual only).")]
        [SerializeField] private GameObject prefabProjectile;

        [Tooltip("The AnimatorController a player character needs to use while wielding this weapon.")]
        [SerializeField] public RuntimeAnimatorController controller;

        [Tooltip("Weapon Body Texture.")]
        [SerializeField] private Sprite spriteBody;

        [Header("Audio Clips Holster")]
        [Tooltip("Holster Audio Clip.")]
        [SerializeField] private AudioClip audioClipHolster;

        [Tooltip("Unholster Audio Clip.")]
        [SerializeField] private AudioClip audioClipUnholster;

        [Header("Audio Clips Reloads")]
        [Tooltip("Reload Audio Clip.")]
        [SerializeField] private AudioClip audioClipReload;

        [Tooltip("Reload Empty Audio Clip.")]
        [SerializeField] private AudioClip audioClipReloadEmpty;

        [Header("Audio Clips Other")]
        [Tooltip("AudioClip played when this weapon is fired without any ammunition.")]
        [SerializeField] private AudioClip audioClipFireEmpty;

        #endregion

        #region FIELDS

        // Weapon Animator.
        private Animator animator;
        // Attachment Manager.
        private WeaponAttachmentManagerBehaviour attachmentManager;

        // Amount of ammunition left.
        private int ammunitionCurrent;

        #region Attachment Behaviours
        // Equipped Magazine Reference.
        private MagazineBehaviour magazineBehaviour;
        // Equipped Muzzle Reference.
        private MuzzleBehaviour muzzleBehaviour;
        #endregion

        // The GameModeService used in this game!
        private IGameModeService gameModeService;
        // The main player character behaviour component.
        private CharacterBehaviour characterBehaviour;
        // The player character's camera (used for raycasts).
        private Transform playerCamera;

        #endregion

        #region UNITY

        protected override void Awake()
        {
            // Get Animator.
            animator = GetComponent<Animator>();
            // Get Attachment Manager.
            attachmentManager = GetComponent<WeaponAttachmentManagerBehaviour>();

            // Cache services & player.
            gameModeService = ServiceLocator.Current.Get<IGameModeService>();
            characterBehaviour = gameModeService.GetPlayerCharacter();
            // Cache the world camera. We use this in line traces.
            playerCamera = characterBehaviour.GetCameraWorld().transform;
        }

        protected override void Start()
        {
            // Cache attachment references.
            magazineBehaviour = attachmentManager.GetEquippedMagazine();
            muzzleBehaviour = attachmentManager.GetEquippedMuzzle();

            // Max out ammo.
            ammunitionCurrent = magazineBehaviour.GetAmmunitionTotal();
        }

        #endregion

        #region GETTERS

        public override Animator GetAnimator() => animator;
        public override Sprite GetSpriteBody() => spriteBody;

        public override AudioClip GetAudioClipHolster() => audioClipHolster;
        public override AudioClip GetAudioClipUnholster() => audioClipUnholster;

        public override AudioClip GetAudioClipReload() => audioClipReload;
        public override AudioClip GetAudioClipReloadEmpty() => audioClipReloadEmpty;

        public override AudioClip GetAudioClipFireEmpty() => audioClipFireEmpty;
        public override AudioClip GetAudioClipFire() => muzzleBehaviour.GetAudioClipFire();

        public override int GetAmmunitionCurrent() => ammunitionCurrent;
        public override int GetAmmunitionTotal() => magazineBehaviour.GetAmmunitionTotal();

        public override bool IsAutomatic() => automatic;
        public override float GetRateOfFire() => roundsPerMinutes;

        public override bool IsFull() => ammunitionCurrent == magazineBehaviour.GetAmmunitionTotal();
        public override bool HasAmmunition() => ammunitionCurrent > 0;

        public override RuntimeAnimatorController GetAnimatorController() => controller;
        public override WeaponAttachmentManagerBehaviour GetAttachmentManager() => attachmentManager;

        #endregion

        #region METHODS

        public override void Reload()
        {
            // Play reload animation.
            animator.Play(HasAmmunition() ? "Reload" : "Reload Empty", 0, 0.0f);
        }

        public override void Fire(float spreadMultiplier = 1.0f)
        {
            // Require muzzle & camera.
            if (muzzleBehaviour == null || playerCamera == null)
                return;

            // If no ammo, play dry fire and exit.
            if (!HasAmmunition())
            {
                if (audioClipFireEmpty != null)
                {
                    // The package usually plays audio via muzzle/effects; keep default behavior.
                    // If you want a guaranteed sound: add an AudioSource here and PlayOneShot.
                }
                return;
            }

            // Get muzzle socket.
            Transform muzzleSocket = muzzleBehaviour.GetSocket();

            // Play firing animation.
            animator.Play("Fire", 0, 0.0f);

            // Consume ammo.
            ammunitionCurrent = Mathf.Clamp(ammunitionCurrent - 1, 0, magazineBehaviour.GetAmmunitionTotal());

            // Play muzzle effects (flash/sound).
            muzzleBehaviour.Effect();

            // Compute initial rotation from camera forward.
            Quaternion rotation = Quaternion.LookRotation(playerCamera.forward * 1000.0f - muzzleSocket.position);

            // Raycast from camera for aim assist AND to apply damage.
            if (Physics.Raycast(new Ray(playerCamera.position, playerCamera.forward),
                                out RaycastHit hit, maximumDistance, mask))
            {
                // Align the visual projectile toward the hit point.
                rotation = Quaternion.LookRotation(hit.point - muzzleSocket.position);

                // Apply damage to the hit object (EnemyAI implements ApplyDamage).
                hit.collider.SendMessageUpwards("ApplyDamage", damagePerShot, SendMessageOptions.DontRequireReceiver);
                hit.collider.SendMessageUpwards("TakeDamage", damagePerShot, SendMessageOptions.DontRequireReceiver);

                // TODO (optional): spawn impact VFX/decals at hit.point using hit.normal.
            }

            // Spawn the visual projectile (cosmetic bullet).
            if (prefabProjectile != null)
            {
                GameObject projectile = Instantiate(prefabProjectile, muzzleSocket.position, rotation);

                // The sample package uses a Rigidbody extension property "linearVelocity".
                // Keep the original behavior for visuals.
                Rigidbody rb = projectile.GetComponent<Rigidbody>();
                if (rb != null)
                    rb.linearVelocity = projectile.transform.forward * projectileImpulse;
            }
        }

        public override void FillAmmunition(int amount)
        {
            // Update the value by a certain amount.
            ammunitionCurrent = amount != 0
                ? Mathf.Clamp(ammunitionCurrent + amount, 0, GetAmmunitionTotal())
                : magazineBehaviour.GetAmmunitionTotal();
        }

        public override void EjectCasing()
        {
            // Spawn casing prefab at spawn point.
            if (prefabCasing != null && socketEjection != null)
                Instantiate(prefabCasing, socketEjection.position, socketEjection.rotation);
        }

        #endregion
    }
}

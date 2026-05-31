// Copyright 2021, Infima Games. All Rights Reserved.

using UnityEngine;

namespace InfimaGames.LowPolyShooterPack
{
    /// <summary>
    /// Weapon. This class handles most of the things that weapons need,
    /// plus reliable hitscan damage applied when firing.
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

        [Tooltip("Mask of things recognized when aiming/firing. Make sure Enemy layer is included.")]
        [SerializeField] private LayerMask mask = ~0;

        [Tooltip("Maximum distance at which this weapon can fire accurately.")]
        [SerializeField] private float maximumDistance = 500.0f;

        [Header("Damage (Hitscan)")]
        [Tooltip("Damage applied to hit targets when firing.")]
        [SerializeField] private float damagePerShot = 15.0f;

        [Header("Debug")]
        [Tooltip("Enable this temporarily to see what object the bullet is hitting.")]
        [SerializeField] private bool debugHitInfo = false;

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

        private Animator animator;
        private WeaponAttachmentManagerBehaviour attachmentManager;

        private int ammunitionCurrent;

        private MagazineBehaviour magazineBehaviour;
        private MuzzleBehaviour muzzleBehaviour;

        private IGameModeService gameModeService;
        private CharacterBehaviour characterBehaviour;
        private Transform playerCamera;

        #endregion

        #region UNITY

        protected override void Awake()
        {
            animator = GetComponent<Animator>();
            attachmentManager = GetComponent<WeaponAttachmentManagerBehaviour>();

            gameModeService = ServiceLocator.Current.Get<IGameModeService>();
            characterBehaviour = gameModeService.GetPlayerCharacter();

            if (characterBehaviour != null && characterBehaviour.GetCameraWorld() != null)
                playerCamera = characterBehaviour.GetCameraWorld().transform;
        }

        protected override void Start()
        {
            magazineBehaviour = attachmentManager.GetEquippedMagazine();
            muzzleBehaviour = attachmentManager.GetEquippedMuzzle();

            if (magazineBehaviour != null)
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
        public override AudioClip GetAudioClipFire() => muzzleBehaviour != null ? muzzleBehaviour.GetAudioClipFire() : null;

        public override int GetAmmunitionCurrent() => ammunitionCurrent;
        public override int GetAmmunitionTotal() => magazineBehaviour != null ? magazineBehaviour.GetAmmunitionTotal() : 0;

        public override bool IsAutomatic() => automatic;
        public override float GetRateOfFire() => roundsPerMinutes;

        public override bool IsFull() => magazineBehaviour != null && ammunitionCurrent == magazineBehaviour.GetAmmunitionTotal();
        public override bool HasAmmunition() => ammunitionCurrent > 0;

        public override RuntimeAnimatorController GetAnimatorController() => controller;
        public override WeaponAttachmentManagerBehaviour GetAttachmentManager() => attachmentManager;

        #endregion

        #region METHODS

        public override void Reload()
        {
            if (animator != null)
                animator.Play(HasAmmunition() ? "Reload" : "Reload Empty", 0, 0.0f);
        }

        public override void Fire(float spreadMultiplier = 1.0f)
        {
            if (muzzleBehaviour == null || playerCamera == null || magazineBehaviour == null)
                return;

            if (!HasAmmunition())
                return;

            Transform muzzleSocket = muzzleBehaviour.GetSocket();
            if (muzzleSocket == null)
                return;

            if (animator != null)
                animator.Play("Fire", 0, 0.0f);

            ammunitionCurrent = Mathf.Clamp(ammunitionCurrent - 1, 0, magazineBehaviour.GetAmmunitionTotal());

            muzzleBehaviour.Effect();

            Quaternion rotation = Quaternion.LookRotation(playerCamera.forward * 1000.0f - muzzleSocket.position);

            Ray ray = new Ray(playerCamera.position, playerCamera.forward);

            if (Physics.Raycast(ray, out RaycastHit hit, maximumDistance, mask, QueryTriggerInteraction.Collide))
            {
                rotation = Quaternion.LookRotation(hit.point - muzzleSocket.position);

                if (debugHitInfo)
                {
                    Debug.Log(
                        $"[Weapon] Hit: {hit.collider.name} | Root: {hit.collider.transform.root.name} | Layer: {LayerMask.LayerToName(hit.collider.gameObject.layer)}"
                    );

                    Debug.DrawRay(ray.origin, ray.direction * hit.distance, Color.red, 1.5f);
                }

                ApplyDamageToHit(hit.collider);
            }
            else
            {
                if (debugHitInfo)
                    Debug.DrawRay(ray.origin, ray.direction * maximumDistance, Color.yellow, 1.5f);
            }

            if (prefabProjectile != null)
            {
                GameObject projectile = Instantiate(prefabProjectile, muzzleSocket.position, rotation);

                Rigidbody rb = projectile.GetComponent<Rigidbody>();
                if (rb != null)
                    rb.linearVelocity = projectile.transform.forward * projectileImpulse;
            }
        }

        private void ApplyDamageToHit(Collider hitCollider)
        {
            if (hitCollider == null)
                return;

            global::EnemyHealth enemyHealth = FindEnemyHealthFromHit(hitCollider);

            if (enemyHealth != null)
            {
                enemyHealth.ApplyDamage(damagePerShot);

                if (debugHitInfo)
                    Debug.Log($"[Weapon] Damage applied to EnemyHealth on: {enemyHealth.name} | Damage: {damagePerShot}");

                return;
            }

            // Fallback for other damageable objects like mines, barrels, etc.
            hitCollider.SendMessageUpwards("ApplyDamage", damagePerShot, SendMessageOptions.DontRequireReceiver);

            if (debugHitInfo)
                Debug.LogWarning($"[Weapon] No EnemyHealth found from hit collider: {hitCollider.name}");
        }

        private global::EnemyHealth FindEnemyHealthFromHit(Collider hitCollider)
        {
            if (hitCollider == null)
                return null;

            // Most common case: collider is child of the enemy root.
            global::EnemyHealth health = hitCollider.GetComponentInParent<global::EnemyHealth>();
            if (health != null)
                return health;

            // Less common case: EnemyHealth is below this object.
            health = hitCollider.GetComponentInChildren<global::EnemyHealth>();
            if (health != null)
                return health;

            // If the collider has an attached Rigidbody, check its hierarchy too.
            if (hitCollider.attachedRigidbody != null)
            {
                Transform rbTransform = hitCollider.attachedRigidbody.transform;

                health = rbTransform.GetComponentInParent<global::EnemyHealth>();
                if (health != null)
                    return health;

                health = rbTransform.GetComponentInChildren<global::EnemyHealth>();
                if (health != null)
                    return health;
            }

            return null;
        }

        public override void FillAmmunition(int amount)
        {
            if (magazineBehaviour == null)
                return;

            ammunitionCurrent = amount != 0
                ? Mathf.Clamp(ammunitionCurrent + amount, 0, GetAmmunitionTotal())
                : magazineBehaviour.GetAmmunitionTotal();
        }

        public override void EjectCasing()
        {
            if (prefabCasing != null && socketEjection != null)
                Instantiate(prefabCasing, socketEjection.position, socketEjection.rotation);
        }

        #endregion
    }
}
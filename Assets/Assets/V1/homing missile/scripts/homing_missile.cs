using System.Collections.Generic;
using UnityEngine;

namespace HomingMissile
{
    public class homing_missile : MonoBehaviour
    {
        [Header("Kinetics")]
        public int speed = 60;
        public int downspeed = 30;
        public float turnSpeed = 0.035f;

        [Header("Damage")]
        public int damage = 15;
        public float splashRadius = 4.0f;

        [Header("Timing (frames, not seconds)")]
        public int timebeforeactivition = 20;
        public int timebeforebursting = 40;
        public int timebeforedestruction = 450;

        [Header("Refs")]
        public GameObject target;
        public GameObject shooter;
        public Rigidbody projectilerb;
        public GameObject targetpointer;

        [Header("FX (optional)")]
        public AudioSource launch_sound;
        public AudioSource thrust_sound;
        public GameObject smoke_obj;
        public GameObject smoke_position;
        public GameObject destroy_effect;

        private ParticleSystem smoke;

        private bool isactive = false;
        private bool fully_active = false;
        private bool detonated = false;
        private int timealive = 0;

        private GameObject directVictimRoot;

        private void Start()
        {
            if (!projectilerb)
                projectilerb = GetComponent<Rigidbody>();
        }

        public void usemissile()
        {
            if (detonated) return;

            if (launch_sound)
                launch_sound.Play();

            isactive = true;
            fully_active = false;
            timealive = 0;

            SetupTransformFromShooter();
        }

        private void SetupTransformFromShooter()
        {
            if (shooter != null)
            {
                transform.position = shooter.transform.position;
                transform.rotation = shooter.transform.rotation;
                transform.Rotate(0f, 90f, 0f, Space.Self);
            }
        }

        private void FixedUpdate()
        {
            if (!isactive || detonated) return;

            if (target == null || !target.activeInHierarchy)
            {
                Detonate(null);
                return;
            }

            if (timealive == timebeforeactivition)
            {
                fully_active = true;

                if (thrust_sound)
                    thrust_sound.Play();
            }

            timealive++;

            if (timealive < timebeforebursting)
            {
                SetVelocity(-transform.up * downspeed);
                return;
            }

            if (timealive == timebeforebursting && smoke_obj != null && smoke_position != null)
            {
                GameObject smokeInstance = Instantiate(
                    smoke_obj,
                    smoke_position.transform.position,
                    smoke_position.transform.rotation
                );

                smoke = smokeInstance.GetComponent<ParticleSystem>();

                if (smoke != null)
                {
                    smoke.transform.SetParent(transform);
                    smoke.Play();
                }
            }

            if (timealive >= timebeforedestruction)
            {
                Detonate(null);
                return;
            }

            if (targetpointer != null)
                transform.rotation = Quaternion.Slerp(transform.rotation, targetpointer.transform.rotation, turnSpeed);

            SetVelocity(transform.forward * speed);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isactive || detonated) return;
            if (ShouldIgnoreCollider(other)) return;

            GameObject victimRoot = TryApplyDirectDamage(other);
            Detonate(victimRoot);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!isactive || detonated) return;

            Collider other = collision.collider;
            if (ShouldIgnoreCollider(other)) return;

            GameObject victimRoot = TryApplyDirectDamage(other);
            Detonate(victimRoot);
        }

        private bool ShouldIgnoreCollider(Collider other)
        {
            if (other == null) return true;

            // Ignore shooter / helicopter itself
            if (shooter != null)
            {
                if (other.transform == shooter.transform || other.transform.IsChildOf(shooter.transform))
                    return true;

                if (other.attachedRigidbody != null)
                {
                    Transform rbTransform = other.attachedRigidbody.transform;

                    if (rbTransform == shooter.transform || rbTransform.IsChildOf(shooter.transform))
                        return true;
                }
            }

            // Before activation, ignore non-important early contacts if needed
            if (!fully_active && shooter != null)
            {
                if (other.transform.IsChildOf(shooter.transform))
                    return true;
            }

            return false;
        }

        private GameObject TryApplyDirectDamage(Collider other)
        {
            // Truck
            TruckHealth truck = other.GetComponentInParent<TruckHealth>();
            if (truck != null)
            {
                truck.ApplyDamage(damage);
                return truck.gameObject;
            }

            // Player
            PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
            if (player != null)
            {
                player.ApplyDamage(damage);
                return player.gameObject;
            }

            // Enemy soldier
            EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
            if (enemy != null)
            {
                enemy.ApplyDamage(damage);
                return enemy.gameObject;
            }

            return null;
        }

        private void Detonate(GameObject directVictim)
        {
            if (detonated) return;

            detonated = true;
            isactive = false;
            fully_active = false;
            directVictimRoot = directVictim;

            ApplySplashDamageOncePerObject();

            if (thrust_sound != null)
                thrust_sound.Stop();

            // Spawn and force-play explosion effect.
            if (destroy_effect != null)
            {
                GameObject explosion = Instantiate(
                    destroy_effect,
                    transform.position,
                    Quaternion.identity
                );

                explosion.transform.SetParent(null);
                explosion.SetActive(true);

                ParticleSystem[] particleSystems =
                    explosion.GetComponentsInChildren<ParticleSystem>(true);

                float destroyAfter = 3f;

                foreach (ParticleSystem ps in particleSystems)
                {
                    if (ps == null) continue;

                    ps.gameObject.SetActive(true);
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.Play(true);

                    ParticleSystem.MainModule main = ps.main;
                    float particleDuration = main.duration + main.startLifetime.constantMax;

                    if (particleDuration > destroyAfter)
                        destroyAfter = particleDuration;
                }

                Destroy(explosion, destroyAfter + 0.5f);

            }

            if (smoke != null)
            {
                smoke.transform.SetParent(null);
                smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(smoke.gameObject, 3f);
            }

            SetVelocity(Vector3.zero);

            Destroy(gameObject);
        }

        private void ApplySplashDamageOncePerObject()
        {
            if (splashRadius <= 0.01f) return;

            Collider[] hits = Physics.OverlapSphere(
                transform.position,
                splashRadius,
                ~0,
                QueryTriggerInteraction.Ignore
            );

            HashSet<int> damagedObjects = new HashSet<int>();

            foreach (Collider hit in hits)
            {
                if (hit == null) continue;
                if (ShouldIgnoreCollider(hit)) continue;

                // Truck splash damage once only
                TruckHealth truck = hit.GetComponentInParent<TruckHealth>();
                if (truck != null)
                {
                    if (directVictimRoot == truck.gameObject)
                        continue;

                    int id = truck.GetInstanceID();
                    if (damagedObjects.Add(id))
                        truck.ApplyDamage(damage);

                    continue;
                }

                // Player splash damage once only
                PlayerHealth player = hit.GetComponentInParent<PlayerHealth>();
                if (player != null)
                {
                    if (directVictimRoot == player.gameObject)
                        continue;

                    int id = player.GetInstanceID();
                    if (damagedObjects.Add(id))
                        player.ApplyDamage(damage);

                    continue;
                }

                // Enemy splash damage once only
                EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
                if (enemy != null)
                {
                    if (directVictimRoot == enemy.gameObject)
                        continue;

                    int id = enemy.GetInstanceID();
                    if (damagedObjects.Add(id))
                        enemy.ApplyDamage(damage);

                    continue;
                }
            }
        }

        private void SetVelocity(Vector3 velocity)
        {
            if (!projectilerb) return;

#if UNITY_6000_0_OR_NEWER
            projectilerb.linearVelocity = velocity;
#else
            projectilerb.velocity = velocity;
#endif
        }
    }
}
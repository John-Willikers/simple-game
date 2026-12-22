using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace SimpleGame
{
    /// <summary>Once picked up, fires on left click and blasts fruit around the room. Oranges explode.</summary>
    [RequireComponent(typeof(FirstPersonController))]
    public class PlayerGun : MonoBehaviour
    {
        const float Range = 50f;
        const float SecondsBetweenShots = 0.12f;
        const float ShotSpeed = 18f;
        const float ShotLift = 4f;
        const float BlastRadius = 0.7f;
        const float BlastSpeed = 5f;
        const float ExplosionRadius = 1.8f;
        const float ExplosionSpeed = 8f;
        const float FlashSeconds = 0.05f;
        const float RecoilDistance = 0.12f;
        const float RecoilDegrees = 18f;
        const float RecoilRecovery = 10f;

        [SerializeField] Transform view;
        [Tooltip("The gun in the player's hand, hidden until it is picked up.")]
        [SerializeField] GameObject model;
        [SerializeField] GameObject muzzleFlash;
        [SerializeField] AudioSource speaker;

        FirstPersonController controller;
        AudioClip shotSound;
        AudioClip explosionSound;
        Vector3 restPosition;
        bool acceptedInput;
        float nextShotAt;
        float flashEndsAt;
        float recoil;

        /// <summary>Raised after a shot destroyed a fruit for good.</summary>
        public event Action FruitDestroyed;

        public bool HasGun { get; private set; }

        void Awake()
        {
            controller = GetComponent<FirstPersonController>();
            restPosition = model.transform.localPosition;
            shotSound = CreateBangSound("Gunshot", 1f / 3f, 70f, 30f, 14f);
            explosionSound = CreateBangSound("Explosion", 1f, 45f, 9f, 5f);
        }

        void OnDestroy()
        {
            Destroy(shotSound);
            Destroy(explosionSound);
        }

        public void Take()
        {
            HasGun = true;
            model.SetActive(true);
        }

        void Update()
        {
            // The click that locks the cursor again should not fire, so input must have been on last frame too.
            var ready = acceptedInput && controller.AcceptsInput;
            acceptedInput = controller.AcceptsInput;

            if (HasGun && ready && Time.time >= nextShotAt && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                Fire();
            Animate();
        }

        void Fire()
        {
            nextShotAt = Time.time + SecondsBetweenShots;
            flashEndsAt = Time.time + FlashSeconds;
            recoil = 1f;
            speaker.pitch = Random.Range(0.9f, 1.1f);
            speaker.PlayOneShot(shotSound);

            // Triggers are ignored, because a table's covers the fruit on it.
            if (!Physics.Raycast(view.position, view.forward, out var hit, Range, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                return;
            var target = LooseFruitFrom(hit.collider);
            if (target == null)
                return;

            var center = hit.collider.bounds.center;
            var explodes = target.Type == FruitType.Orange;
            KnockAround(center, hit.collider, target, explodes ? ExplosionRadius : BlastRadius, explodes ? ExplosionSpeed : BlastSpeed);
            if (explodes)
                Explode(target, center);
            else
                target.Knock(LaunchDirection() * ShotSpeed + Vector3.up * ShotLift);
        }

        /// <summary>Knocks away all fruit around the one that was hit.</summary>
        static void KnockAround(Vector3 center, Collider hit, FruitItem target, float radius, float speed)
        {
            foreach (var nearby in Physics.OverlapSphere(center, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (nearby == hit)
                    continue;
                var fruit = LooseFruitFrom(nearby);
                if (fruit != null && fruit != target)
                    fruit.Knock(((nearby.bounds.center - center).normalized + Vector3.up) * speed);
            }
        }

        void Explode(FruitItem fruit, Vector3 center)
        {
            FruitExplosion.Spawn(center, fruit.GetComponentInChildren<Renderer>(), muzzleFlash);
            speaker.PlayOneShot(explosionSound);
            Destroy(fruit.gameObject);
            FruitDestroyed?.Invoke();
        }

        /// <summary>
        /// Where the player aims, but never downward: fruit shot from above should fly away, not into the floor.
        /// </summary>
        Vector3 LaunchDirection()
        {
            if (view.forward.y >= 0f)
                return view.forward;
            return Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
        }

        /// <summary>The fruit a collider belongs to, taken off its table if it was placed. Null for anything else.</summary>
        static FruitItem LooseFruitFrom(Collider collider)
        {
            var fruit = collider.GetComponentInParent<FruitItem>();
            if (fruit != null)
                return fruit;
            var table = collider.GetComponentInParent<FruitTable>();
            return table != null ? table.TakeOff(collider.gameObject) : null;
        }

        void Animate()
        {
            muzzleFlash.SetActive(Time.time < flashEndsAt);
            recoil = Mathf.MoveTowards(recoil, 0f, RecoilRecovery * Time.deltaTime);
            model.transform.localPosition = restPosition + Vector3.back * (recoil * RecoilDistance);
            model.transform.localRotation = Quaternion.Euler(-recoil * RecoilDegrees, 0f, 0f);
        }

        /// <summary>A short burst of fading noise over a low thump.</summary>
        static AudioClip CreateBangSound(string name, float seconds, float thumpPitch, float noiseFade, float thumpFade)
        {
            const int rate = 44100;
            var samples = new float[(int)(rate * seconds)];
            var random = new System.Random(1);
            for (var i = 0; i < samples.Length; i++)
            {
                var time = i / (float)rate;
                var noise = ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-time * noiseFade);
                var thump = Mathf.Sin(2f * Mathf.PI * thumpPitch * time) * Mathf.Exp(-time * thumpFade);
                samples[i] = (noise + thump) * 0.4f;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}

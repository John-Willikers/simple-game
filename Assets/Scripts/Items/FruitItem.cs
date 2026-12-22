using UnityEngine;

namespace SimpleGame
{
    /// <summary>A loose fruit that the player can pick up. It stays put until something knocks it.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FruitItem : MonoBehaviour
    {
        const float MaxSpin = 30f;
        const float BumpTransfer = 0.6f;

        [SerializeField] FruitType type;

        Rigidbody body;

        public FruitType Type => type;

        /// <summary>Whether physics moves this fruit. False while it still sits in its pile.</summary>
        public bool IsLoose => !body.isKinematic;

        void Awake() => body = GetComponent<Rigidbody>();

        /// <summary>Sends the fruit flying and tumbling.</summary>
        public void Knock(Vector3 velocity)
        {
            body.isKinematic = false;
            // Fast fruit would otherwise pass through walls between two physics steps.
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.maxAngularVelocity = MaxSpin;
            body.linearVelocity += velocity;
            body.angularVelocity = Random.onUnitSphere * Mathf.Min(velocity.magnitude * 2f, MaxSpin);
        }

        void OnCollisionEnter(Collision collision)
        {
            // Only flying fruit can hit a fruit that is still in its pile.
            if (IsLoose || collision.rigidbody == null)
                return;
            var away = (body.worldCenterOfMass - collision.rigidbody.worldCenterOfMass).normalized;
            Knock(away * (collision.relativeVelocity.magnitude * BumpTransfer));
        }
    }
}

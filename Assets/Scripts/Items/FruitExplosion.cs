using UnityEngine;

namespace SimpleGame
{
    /// <summary>A short burst of light and flying bits of fruit that removes itself when it is over.</summary>
    public class FruitExplosion : MonoBehaviour
    {
        const float Seconds = 0.9f;
        const float FireballSeconds = 0.25f;
        const float FireballSize = 1.6f;
        const float LightRange = 8f;
        const float LightIntensity = 12f;
        const int BitCount = 16;
        const float BitScale = 0.35f;
        const float BitSpeed = 6f;
        const float BitSpin = 720f;

        struct Bit
        {
            public Transform Transform;
            public Vector3 Velocity;
            public Vector3 SpinAxis;
            public Vector3 Scale;
        }

        readonly Bit[] bits = new Bit[BitCount];
        GameObject fireball;
        Light glow;
        float age;

        /// <summary>
        /// Shows an explosion made of small copies of the fruit's model. The flash is an object with a Light, copied
        /// for the fireball.
        /// </summary>
        public static void Spawn(Vector3 center, Renderer fruitModel, GameObject flash)
        {
            var explosion = new GameObject("Fruit Explosion").AddComponent<FruitExplosion>();
            explosion.transform.position = center;
            explosion.AddFireball(flash);
            explosion.AddBits(fruitModel);
        }

        void AddFireball(GameObject flash)
        {
            fireball = Instantiate(flash, transform.position, Quaternion.identity, transform);
            fireball.transform.localScale = Vector3.zero;
            glow = fireball.GetComponent<Light>();
            glow.range = LightRange;
            fireball.SetActive(true);
        }

        void AddBits(Renderer model)
        {
            for (var i = 0; i < bits.Length; i++)
            {
                var direction = Random.onUnitSphere;
                direction.y = Mathf.Abs(direction.y);
                var bit = Instantiate(model.gameObject, transform.position, Random.rotation, transform).transform;
                bits[i] = new Bit
                {
                    Transform = bit,
                    Velocity = direction * (BitSpeed * Random.Range(0.5f, 1f)),
                    SpinAxis = Random.onUnitSphere,
                    Scale = model.transform.lossyScale * (BitScale * Random.Range(0.6f, 1f))
                };
                bit.localScale = bits[i].Scale;
            }
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= Seconds)
            {
                Destroy(gameObject);
                return;
            }

            var burn = Mathf.Clamp01(age / FireballSeconds);
            fireball.SetActive(burn < 1f);
            fireball.transform.localScale = Vector3.one * (FireballSize * Mathf.Sin(burn * Mathf.PI));
            glow.intensity = LightIntensity * (1f - burn);

            var size = 1f - Mathf.Pow(age / Seconds, 3f);
            for (var i = 0; i < bits.Length; i++)
            {
                bits[i].Velocity += Physics.gravity * Time.deltaTime;
                var position = bits[i].Transform.position + bits[i].Velocity * Time.deltaTime;
                if (position.y < 0f)
                {
                    // The bits have no colliders, so this keeps them on the floor.
                    position.y = 0f;
                    bits[i].Velocity = Vector3.zero;
                }
                bits[i].Transform.position = position;
                bits[i].Transform.Rotate(bits[i].SpinAxis, BitSpin * Time.deltaTime, Space.World);
                bits[i].Transform.localScale = bits[i].Scale * size;
            }
        }
    }
}

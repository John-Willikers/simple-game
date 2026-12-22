using UnityEngine;

namespace SimpleGame
{
    /// <summary>A fruit on the ground that the player can pick up.</summary>
    public class FruitItem : MonoBehaviour
    {
        [SerializeField] FruitType type;

        public FruitType Type => type;
    }
}

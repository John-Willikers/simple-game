using UnityEngine;

namespace SimpleGame
{
    /// <summary>Shows the selected fruit in front of the camera.</summary>
    public class HeldFruitView : MonoBehaviour
    {
        [Tooltip("One model per FruitType, in enum order.")]
        [SerializeField] GameObject[] models;

        public FruitType? Shown { get; private set; }

        public void Show(FruitType? type)
        {
            Shown = type;
            for (var i = 0; i < models.Length; i++)
                models[i].SetActive(type == (FruitType)i);
        }
    }
}

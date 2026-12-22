using System;
using UnityEngine;

namespace SimpleGame
{
    /// <summary>A table that takes one kind of fruit and shows it stacked on top.</summary>
    public class FruitTable : MonoBehaviour
    {
        [SerializeField] FruitType accepts;
        [Tooltip("The stack positions in filling order. Each holds the fruit's model, hidden until a fruit is placed there.")]
        [SerializeField] GameObject[] stack;

        /// <summary>Raised after a fruit was placed here.</summary>
        public event Action Placed;

        public FruitType Accepts => accepts;
        public int PlacedCount { get; private set; }

        /// <summary>Puts a fruit on the next stack position. Returns false if it belongs on another table.</summary>
        public bool TryPlace(FruitType type)
        {
            if (type != accepts || PlacedCount >= stack.Length)
                return false;
            stack[PlacedCount].SetActive(true);
            PlacedCount++;
            Placed?.Invoke();
            return true;
        }
    }
}

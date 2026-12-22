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
        [Tooltip("Spawned when a placed fruit is knocked off.")]
        [SerializeField] FruitItem loosePrefab;

        /// <summary>Raised after a fruit was placed here.</summary>
        public event Action Placed;

        /// <summary>Raised after a placed fruit was knocked off.</summary>
        public event Action TakenOff;

        public FruitType Accepts => accepts;
        public int PlacedCount { get; private set; }

        /// <summary>Puts a fruit on the next stack position. Returns false if it belongs on another table.</summary>
        public bool TryPlace(FruitType type)
        {
            if (type != accepts || PlacedCount >= stack.Length)
                return false;
            Array.Find(stack, slot => !slot.activeSelf).SetActive(true);
            PlacedCount++;
            Placed?.Invoke();
            return true;
        }

        /// <summary>Swaps the placed fruit in a stack position for a loose one. Returns null if there is none.</summary>
        public FruitItem TakeOff(GameObject slot)
        {
            if (Array.IndexOf(stack, slot) < 0 || !slot.activeSelf)
                return null;
            slot.SetActive(false);
            PlacedCount--;
            var fruit = Instantiate(loosePrefab, slot.transform.position, slot.transform.rotation);
            TakenOff?.Invoke();
            return fruit;
        }
    }
}

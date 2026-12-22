using System;

namespace SimpleGame
{
    /// <summary>
    /// Counts the fruit in the player's hands. The selected type is always one the player holds, or null when empty.
    /// </summary>
    public class PlayerInventory
    {
        public const int Capacity = 10;

        static readonly int TypeCount = Enum.GetValues(typeof(FruitType)).Length;

        readonly int[] counts = new int[TypeCount];

        /// <summary>Raised after a count or the selection changed.</summary>
        public event Action Changed;

        public int Total { get; private set; }
        public bool IsFull => Total >= Capacity;
        public FruitType? Selected { get; private set; }

        public int Count(FruitType type) => counts[(int)type];

        public bool TryAdd(FruitType type)
        {
            if (IsFull)
                return false;
            counts[(int)type]++;
            Total++;
            Selected ??= type;
            Changed?.Invoke();
            return true;
        }

        public bool TryRemove(FruitType type)
        {
            if (Count(type) == 0)
                return false;
            counts[(int)type]--;
            Total--;
            if (Selected == type && Count(type) == 0)
                Selected = Total == 0 ? null : NextHeld(type, 1);
            Changed?.Invoke();
            return true;
        }

        public bool Select(FruitType type)
        {
            if (Count(type) == 0)
                return false;
            Selected = type;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Selects the next held type (step 1) or the previous one (step -1).</summary>
        public void SelectNext(int step)
        {
            if (Selected is FruitType current)
                Select(NextHeld(current, step));
        }

        // Only call this while something is held.
        FruitType NextHeld(FruitType from, int step)
        {
            var index = (int)from;
            do
                index = (index + step + TypeCount) % TypeCount;
            while (counts[index] == 0);
            return (FruitType)index;
        }
    }
}

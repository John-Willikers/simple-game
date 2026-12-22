using UnityEngine;
using UnityEngine.UI;

namespace SimpleGame
{
    /// <summary>The on-screen prompt, messages, inventory and progress.</summary>
    public class GameHud : MonoBehaviour
    {
        const float MessageSeconds = 2f;

        static readonly Color SlotColor = new Color(0f, 0f, 0f, 0.55f);
        static readonly Color SelectedSlotColor = new Color(0.95f, 0.6f, 0.1f, 0.9f);

        [SerializeField] Text prompt;
        [SerializeField] Text message;
        [SerializeField] Text carried;
        [SerializeField] Text progress;
        [Tooltip("One panel per FruitType, in enum order, each with a Text child.")]
        [SerializeField] Image[] slots;

        float messageEndsAt;

        public string Prompt => prompt.text;
        public string Message => message.text;
        public string Carried => carried.text;
        public string Progress => progress.text;

        public string SlotText(FruitType type) => slots[(int)type].GetComponentInChildren<Text>().text;

        public void SetPrompt(string text) => prompt.text = text;

        /// <summary>Shows a message for a short while, replacing any earlier one.</summary>
        public void ShowMessage(string text)
        {
            message.text = text;
            messageEndsAt = Time.time + MessageSeconds;
        }

        public void ShowProgress(int placed, int total) => progress.text = $"{placed}/{total}";

        public void ShowInventory(PlayerInventory inventory)
        {
            carried.text = $"{inventory.Total}/{PlayerInventory.Capacity}";
            for (var i = 0; i < slots.Length; i++)
            {
                var type = (FruitType)i;
                slots[i].color = inventory.Selected == type ? SelectedSlotColor : SlotColor;
                slots[i].GetComponentInChildren<Text>().text = $"{i + 1}  {type}  x{inventory.Count(type)}";
            }
        }

        void Update()
        {
            if (message.text != "" && Time.time >= messageEndsAt)
                message.text = "";
        }
    }
}

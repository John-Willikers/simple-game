using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SimpleGame
{
    /// <summary>Lets the player pick up the fruit they look at and choose which held fruit to use.</summary>
    [RequireComponent(typeof(FirstPersonController))]
    public class PlayerInteractor : MonoBehaviour
    {
        const float Reach = 3f;

        [SerializeField] Transform view;
        [SerializeField] HeldFruitView heldFruit;
        [SerializeField] GameHud hud;

        FirstPersonController controller;

        public PlayerInventory Inventory { get; } = new PlayerInventory();

        void Awake()
        {
            controller = GetComponent<FirstPersonController>();
            Inventory.Changed += ShowInventory;
        }

        void Start() => ShowInventory();

        void Update()
        {
            if (!controller.AcceptsInput)
            {
                hud.SetPrompt("");
                return;
            }

            ChooseFruit();
            var fruit = FindTarget();
            if (fruit != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                PickUp(fruit);
                fruit = null;
            }
            hud.SetPrompt(fruit != null ? $"[E] Pick up {fruit.Type}" : "");
        }

        FruitItem FindTarget()
        {
            // Fruit colliders are triggers, so the player can walk through a pile without getting stuck.
            return Physics.Raycast(view.position, view.forward, out var hit, Reach, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide)
                ? hit.collider.GetComponentInParent<FruitItem>()
                : null;
        }

        void PickUp(FruitItem fruit)
        {
            if (Inventory.TryAdd(fruit.Type))
                Destroy(fruit.gameObject);
            else
                hud.ShowMessage("Your hands are full!");
        }

        void ChooseFruit()
        {
            var keys = Keyboard.current;
            if (keys != null)
            {
                SelectOnPress(keys.digit1Key, FruitType.Apple);
                SelectOnPress(keys.digit2Key, FruitType.Banana);
                SelectOnPress(keys.digit3Key, FruitType.Orange);
                SelectOnPress(keys.digit4Key, FruitType.Grapes);
                SelectOnPress(keys.digit5Key, FruitType.Strawberry);
            }

            var scroll = Mouse.current?.scroll.ReadValue().y ?? 0f;
            if (scroll != 0f)
                Inventory.SelectNext(scroll < 0f ? 1 : -1);
        }

        void SelectOnPress(KeyControl key, FruitType type)
        {
            if (key.wasPressedThisFrame)
                Inventory.Select(type);
        }

        void ShowInventory()
        {
            hud.ShowInventory(Inventory);
            heldFruit.Show(Inventory.Selected);
        }
    }
}

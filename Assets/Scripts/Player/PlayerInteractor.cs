using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SimpleGame
{
    /// <summary>Lets the player pick up fruit and the gun, choose which held fruit to use, and place it on tables.</summary>
    [RequireComponent(typeof(FirstPersonController), typeof(PlayerGun))]
    public class PlayerInteractor : MonoBehaviour
    {
        const float Reach = 3f;

        [SerializeField] Transform view;
        [SerializeField] HeldFruitView heldFruit;
        [SerializeField] GameHud hud;

        FirstPersonController controller;
        PlayerGun gun;

        public PlayerInventory Inventory { get; } = new PlayerInventory();

        void Awake()
        {
            controller = GetComponent<FirstPersonController>();
            gun = GetComponent<PlayerGun>();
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
            var target = FindTarget();
            var fruit = target != null ? target.GetComponentInParent<FruitItem>() : null;
            var table = target != null ? target.GetComponentInParent<FruitTable>() : null;
            var gunItem = target != null ? target.GetComponentInParent<GunItem>() : null;
            hud.SetPrompt(gunItem != null ? "[E] Pick up Gun" : DescribeAction(fruit, table));

            if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
                return;
            if (fruit != null)
                PickUp(fruit);
            else if (gunItem != null)
                TakeGun(gunItem);
            else if (table != null)
                PlaceOn(table);
        }

        Collider FindTarget()
        {
            // Loose fruit can land on or under a table, inside the trigger that makes the table easy to aim at.
            if (Physics.Raycast(view.position, view.forward, out var hit, Reach, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<FruitItem>() != null)
                return hit.collider;
            Physics.Raycast(view.position, view.forward, out hit, Reach, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);
            return hit.collider;
        }

        string DescribeAction(FruitItem fruit, FruitTable table)
        {
            if (fruit != null)
                return $"[E] Pick up {fruit.Type}";
            if (table != null && Inventory.Selected is FruitType selected)
                return $"[E] Place {selected}";
            return "";
        }

        void PickUp(FruitItem fruit)
        {
            if (Inventory.TryAdd(fruit.Type))
                Destroy(fruit.gameObject);
            else
                hud.ShowMessage("Your hands are full!");
        }

        void TakeGun(GunItem item)
        {
            gun.Take();
            Destroy(item.gameObject);
            hud.ShowMessage("Left click to shoot!");
        }

        void PlaceOn(FruitTable table)
        {
            if (!(Inventory.Selected is FruitType selected))
                hud.ShowMessage("You're not holding anything.");
            else if (table.TryPlace(selected))
                Inventory.TryRemove(selected);
            else
                hud.ShowMessage("No, that doesn't go there!");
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

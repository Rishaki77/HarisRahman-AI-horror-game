using UnityEngine;

/// <summary>World pickup that grants and equips a player weapon.</summary>
public sealed class WeaponPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private PlayerWeaponController.WeaponMode weapon = PlayerWeaponController.WeaponMode.Pistol;
    [SerializeField] private string displayName = "Pistol";

    public string Name => displayName;

    public void Interact(PlayerCharacter character)
    {
        if (character == null) return;
        var controller = character.GetComponentInChildren<PlayerWeaponController>(true);
        if (controller == null) controller = FindFirstObjectByType<PlayerWeaponController>();
        if (controller == null || !controller.AcquireWeapon(weapon)) return;
        Destroy(gameObject);
    }
}

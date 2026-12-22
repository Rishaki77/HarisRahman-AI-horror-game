using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class DullahanSwordHitbox : MonoBehaviour
{
    [SerializeField, Min(1f)] private float damage = 25f;
    private DullahanCombatAI owner;
    private Collider hitbox;
    private Coroutine activeWindow;
    private bool hasHitThisSwing;
    public float Damage => damage;

    private void Awake()
    {
        hitbox = GetComponent<Collider>();
        hitbox.isTrigger = true;
        hitbox.enabled = false;
    }

    public void Initialize(DullahanCombatAI combatOwner) => owner = combatOwner;

    public void SetActiveFor(float duration)
    {
        if (activeWindow != null) StopCoroutine(activeWindow);
        activeWindow = StartCoroutine(ActiveWindow(duration));
    }

    public void BeginWindow()
    {
        hasHitThisSwing = false;
        if (hitbox != null) hitbox.enabled = true;
    }

    public void EndWindow()
    {
        if (hitbox != null) hitbox.enabled = false;
    }

    public void Cancel()
    {
        if (activeWindow != null) StopCoroutine(activeWindow);
        activeWindow = null;
        if (hitbox != null) hitbox.enabled = false;
    }

    private IEnumerator ActiveWindow(float duration)
    {
        hasHitThisSwing = false;
        hitbox.enabled = true;
        yield return new WaitForSeconds(duration);
        hitbox.enabled = false;
        activeWindow = null;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!hitbox.enabled || hasHitThisSwing || owner == null) return;
        var player = other.GetComponentInParent<PlayerCharacter>();
        if (player == null) return;
        hasHitThisSwing = true;
        owner.HitPlayer(player, damage);
    }
}

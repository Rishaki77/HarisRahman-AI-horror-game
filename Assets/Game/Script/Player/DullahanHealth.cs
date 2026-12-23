using UnityEngine;
using UnityEngine.Events;

public sealed class DullahanHealth : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxHealth = 150f;
    [SerializeField] private Animator animator;
    public UnityEvent OnDeath;
    private float currentHealth;
    private bool dead;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsDead => dead;

    private void Awake()
    {
        currentHealth = maxHealth;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (GetComponent<DullahanRagdoll>() == null) gameObject.AddComponent<DullahanRagdoll>();
    }

    public void TakeDamage(float amount)
    {
        if (dead || amount <= 0f) return;
        var combat = GetComponent<DullahanCombatAI>();
        if (combat != null && combat.TryBlockPlayerAttack()) return;
        var poise = GetComponent<DullahanPoise>();
        if (poise != null) poise.ApplyImpact(amount);
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        if (currentHealth > 0f) return;
        dead = true;
        var agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null && agent.isOnNavMesh) { agent.isStopped = true; agent.enabled = false; }
        var graph = GetComponent<Unity.Behavior.BehaviorGraphAgent>();
        if (graph != null) graph.enabled = false;
        var lookAt = GetComponentInChildren<DullahanLookAtIK>();
        if (lookAt != null) lookAt.enabled = false;
        var ragdoll = GetComponent<DullahanRagdoll>();
        if (ragdoll != null) ragdoll.EnableRagdoll();
        else if (animator != null && animator.runtimeAnimatorController != null) animator.SetTrigger("Dead");
        OnDeath?.Invoke();
    }
}

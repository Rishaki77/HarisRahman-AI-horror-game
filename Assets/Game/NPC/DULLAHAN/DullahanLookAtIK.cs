using UnityEngine;

[RequireComponent(typeof(Animator))]
public sealed class DullahanLookAtIK : MonoBehaviour
{
    [SerializeField] private DullahanCombatAI combat;
    [SerializeField, Range(0f, 1f)] private float bodyWeight = 0.28f;
    [SerializeField, Range(0f, 1f)] private float headWeight = 0.9f;
    [SerializeField, Range(0f, 1f)] private float eyesWeight = 0.35f;
    [SerializeField, Range(0f, 1f)] private float clampWeight = 0.45f;
    [SerializeField, Min(0f)] private float aimHeight = 1.55f;

    private Animator animator;
    private PlayerCharacter target;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (combat == null) combat = GetComponent<DullahanCombatAI>();
        if (combat != null) target = combat.Target;
        if (target == null) target = FindFirstObjectByType<PlayerCharacter>();
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (target == null && combat != null) target = combat.Target;
        if (target == null) target = FindFirstObjectByType<PlayerCharacter>();
        if (animator == null || target == null || target.IsDead)
        {
            if (animator != null) animator.SetLookAtWeight(0f);
            return;
        }

        Vector3 gazePoint = target.transform.position + Vector3.up * aimHeight;
        animator.SetLookAtWeight(1f, bodyWeight, headWeight, eyesWeight, clampWeight);
        animator.SetLookAtPosition(gazePoint);
    }
}

using UnityEngine;

public sealed class DullahanPoise : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxPoise = 100f;
    [SerializeField, Min(0f)] private float recoveryDelay = 2.5f;
    [SerializeField, Min(0f)] private float recoveryPerSecond = 25f;
    [SerializeField, Range(0.01f, 1f)] private float recoveryToActRatio = 0.35f;
    [SerializeField, Min(0.1f)] private float staggerDuration = 1.4f;

    private float currentPoise;
    private float recoverAfter;
    private bool broken;
    private DullahanCombatAI combat;
    public float Current => currentPoise;
    public float Max => maxPoise;
    public bool IsBroken => broken;

    private void Awake()
    {
        currentPoise = maxPoise;
        combat = GetComponent<DullahanCombatAI>();
    }

    private void Update()
    {
        if (!broken || Time.time < recoverAfter) return;
        currentPoise = Mathf.Min(maxPoise, currentPoise + recoveryPerSecond * Time.deltaTime);
        if (currentPoise >= maxPoise * recoveryToActRatio) broken = false;
    }

    public void ApplyImpact(float amount)
    {
        if (broken || amount <= 0f) return;
        currentPoise = Mathf.Max(0f, currentPoise - amount);
        if (currentPoise > 0f) return;
        broken = true;
        recoverAfter = Time.time + recoveryDelay;
        if (combat != null) combat.StaggerFor(staggerDuration);
    }
}

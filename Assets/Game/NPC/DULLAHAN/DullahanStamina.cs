using UnityEngine;

public sealed class DullahanStamina : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxStamina = 100f;
    [SerializeField, Min(0f)] private float blockCost = 35f;
    [SerializeField, Min(0f)] private float recoveryPerSecond = 24f;
    [SerializeField, Range(0.01f, 1f)] private float recoveryToActRatio = 0.3f;

    private float currentStamina;
    private bool exhausted;
    public float Current => currentStamina;
    public float Max => maxStamina;
    public bool IsExhausted => exhausted;

    private void Awake() => currentStamina = maxStamina;

    private void Update()
    {
        if (currentStamina >= maxStamina) return;
        currentStamina = Mathf.Min(maxStamina, currentStamina + recoveryPerSecond * Time.deltaTime);
        if (exhausted && currentStamina >= maxStamina * recoveryToActRatio) exhausted = false;
    }

    public bool TrySpendBlockCost()
    {
        if (exhausted || currentStamina < blockCost) return false;
        currentStamina = Mathf.Max(0f, currentStamina - blockCost);
        if (currentStamina <= 0f) exhausted = true;
        return true;
    }
}

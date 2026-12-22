using UnityEngine;
using UnityEngine.Events;

public class PlayerCharacter : MonoBehaviour
{
    public UnityEvent OnDeath;
    public UnityEvent<float> OnDamaged;

    [SerializeField]
    private PlayerCharacterMovement _movement;
    [SerializeField]
    private PlayerCharacterStamina _stamina;
    [SerializeField]
    private InventoryManager _inventory;
    [SerializeField]
    private InteractDetector _interactDetector;
    [SerializeField]
    private CameraManager _camera;
    [SerializeField]
    private InputManager _input;
    [SerializeField, Min(1f)] private float _maxHealth = 100f;
    private float _currentHealth;
    // Property untuk mengakses variable _input
    public InputManager Input => _input;
    [SerializeField]
    private Flashlight _flashlight;
    // Property untuk mengakses variable _camera
    public CameraManager Camera => _camera;
    public InteractDetector InteractDetector => _interactDetector;
    public PlayerCharacterMovement Movement => _movement;
    public PlayerCharacterStamina Stamina => _stamina;
    public InventoryManager Inventory => _inventory;
    public Flashlight Flashlight => _flashlight;

    private void Awake()
    {
        _currentHealth = _maxHealth;
        // Ketika game dijalankan,
        // cursor mouse akan disembunyikan
        Cursor.visible = false;
        // cursor mouse akan dikunci di tengah layar
        Cursor.lockState = CursorLockMode.Locked;
    }

    public bool IsHiding { get; private set; }
    public bool IsDead { get; private set; }
    public float CurrentHealth => _currentHealth;
    public float MaxHealth => _maxHealth;

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f || (_movement != null && _movement.IsEvading)) return;
        var weapon = FindFirstObjectByType<PlayerWeaponController>();
        if (weapon != null && weapon.TryBlockHit(out bool parried))
        {
            _stamina?.SpendStamina(10f);
            if (parried) return;
            amount *= 1f - weapon.BlockDamageReduction;
        }
        ApplyDamage(amount);
    }

    public bool TakeBlockBreakerDamage(float amount)
    {
        if (IsDead || amount <= 0f) return false;
        var weapon = FindFirstObjectByType<PlayerWeaponController>();
        if (weapon == null || !weapon.BreakBlock(1.25f)) return false;
        _stamina?.SpendStamina(40f);
        ApplyDamage(amount);
        return true;
    }

    private void ApplyDamage(float amount)
    {
        _currentHealth = Mathf.Max(0f, _currentHealth - amount);
        OnDamaged?.Invoke(amount);
        if (_currentHealth <= 0f) Die();
    }

    public void SetIsHiding(bool isHiding)
    {
        IsHiding = isHiding;
    }

    public void Die()
    {
        if (IsDead) return;
        IsDead = true;
        OnDeath?.Invoke();
    }
}

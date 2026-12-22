using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class PlayerHealthHUD : MonoBehaviour
{
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text healthLabel;
    [SerializeField] private Image damageFlash;
    [SerializeField] private GameObject bossPanel;
    [SerializeField] private Image bossHealthFill;
    [SerializeField] private TMP_Text bossHealthLabel;
    [SerializeField, Min(0.05f)] private float flashDuration = 0.22f;
    private PlayerCharacter player;
    private DullahanHealth boss;
    private float flashTimer;

    private void Awake()
    {
        if (bossPanel != null) bossPanel.SetActive(false);
    }

    private void Start()
    {
        player = FindFirstObjectByType<PlayerCharacter>();
        if (player != null) player.OnDamaged.AddListener(ShowDamage);
        BindBoss();
        RefreshHealth();
    }

    private void OnDestroy()
    {
        if (player != null) player.OnDamaged.RemoveListener(ShowDamage);
    }

    private void Update()
    {
        RefreshHealth();
        if (damageFlash == null) return;
        flashTimer = Mathf.Max(0f, flashTimer - Time.unscaledDeltaTime);
        Color color = damageFlash.color;
        color.a = flashDuration <= 0f ? 0f : 0.32f * (flashTimer / flashDuration);
        damageFlash.color = color;
    }

    private void RefreshHealth()
    {
        if (player == null) player = FindFirstObjectByType<PlayerCharacter>();
        if (player == null) return;
        float ratio = player.MaxHealth <= 0f ? 0f : player.CurrentHealth / player.MaxHealth;
        if (healthFill != null) healthFill.fillAmount = ratio;
        if (healthLabel != null) healthLabel.text = "VITALS  " + Mathf.CeilToInt(player.CurrentHealth) + " / " + Mathf.CeilToInt(player.MaxHealth);
        if (boss == null) BindBoss();
        if (boss != null)
        {
            float bossRatio = boss.MaxHealth <= 0f ? 0f : boss.CurrentHealth / boss.MaxHealth;
            if (bossHealthFill != null) bossHealthFill.fillAmount = bossRatio;
            if (bossHealthLabel != null) bossHealthLabel.text = "THE DULLAHAN  " + Mathf.CeilToInt(boss.CurrentHealth) + " / " + Mathf.CeilToInt(boss.MaxHealth);
        }
    }

    private void ShowDamage(float amount)
    {
        flashTimer = flashDuration;
        RefreshHealth();
    }

    private void BindBoss()
    {
        var foundBoss = FindFirstObjectByType<DullahanHealth>();
        if (foundBoss == boss) return;
        boss = foundBoss;
    }

}

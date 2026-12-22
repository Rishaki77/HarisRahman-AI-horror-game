using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public sealed class PlayerWeaponController : MonoBehaviour
{
    public enum WeaponMode { None, Pistol, Melee }
    [SerializeField] private Camera aimCamera;
    [SerializeField, Min(1f)] private float pistolDamage = 35f;
    [SerializeField, Min(1f)] private float meleeDamage = 60f;
    [SerializeField, Min(1f)] private float pistolRange = 60f;
    [SerializeField, Min(0.05f)] private float pistolCooldown = 0.25f;
    [SerializeField, Min(0.05f)] private float meleeCooldown = 0.7f;
    [SerializeField, Min(0.1f)] private float meleeRange = 2f;
    [SerializeField, Range(0f, 1f)] private float blockDamageReduction = 0.75f;
    [SerializeField, Min(0.05f)] private float parryWindow = 0.24f;
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField] private Animator viewModelAnimator;
    [SerializeField] private Animator meleeAnimator;
    [SerializeField] private GameObject pistolView;
    [SerializeField] private GameObject meleeView;
    [SerializeField, Min(0.001f)] private float bulletTrailWidth = 0.018f;
    [SerializeField, Min(0.01f)] private float bulletTrailDuration = 0.075f;
    [SerializeField] private Color bulletTrailColor = new Color(1f, 0.78f, 0.28f, 1f);
    private WeaponMode currentWeapon;
    private float nextFireTime;
    private Coroutine motionRoutine;
    private Vector3 pistolRestPosition;
    private Quaternion meleeRestRotation;
    private bool blocking;
    private bool ownsPistol;
    private bool ownsMelee;
    private bool useSecondMeleeSwing;
    private static Material bulletTrailMaterial;
    private float blockStartedAt;
    private float blockBrokenUntil;
    public bool IsBlocking => blocking;

    private void Awake()
    {
        currentWeapon = WeaponMode.None;
        if (aimCamera == null) aimCamera = GetComponentInChildren<Camera>();
        if (aimCamera == null) aimCamera = Camera.main;
        if (meleeAnimator == null && meleeView != null) meleeAnimator = meleeView.GetComponentInChildren<Animator>(true);
        if (pistolView != null) pistolRestPosition = pistolView.transform.localPosition;
        if (meleeView != null) meleeRestRotation = meleeView.transform.localRotation;
        RefreshView();
    }

    private void Update()
    {
        UpdateAttackStaminaRecovery();
        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame && ownsPistol) { currentWeapon = WeaponMode.Pistol; RefreshView(); }
            if (Keyboard.current.digit2Key.wasPressedThisFrame && ownsMelee) { currentWeapon = WeaponMode.Melee; RefreshView(); }
        }
        bool shouldBlock = currentWeapon == WeaponMode.Melee && Time.time >= blockBrokenUntil && Mouse.current != null && Mouse.current.rightButton.isPressed;
        if (shouldBlock && !blocking) blockStartedAt = Time.time;
        blocking = shouldBlock;
        if (meleeAnimator != null)
            meleeAnimator.SetBool("Blocking", blocking && currentWeapon == WeaponMode.Melee);
        else if (meleeView != null && blocking)
        {
            meleeView.transform.localPosition = pistolRestPosition + new Vector3(-0.08f, 0.04f, 0.02f);
            meleeView.transform.localRotation = Quaternion.Euler(-12f, 0f, -48f);
        }
        else if (meleeView != null && !blocking)
        {
            meleeView.transform.localRotation = meleeRestRotation;
        }
        if (currentWeapon == WeaponMode.None || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame || Time.time < nextFireTime) return;
        if (blocking) return;
        if (currentWeapon == WeaponMode.Pistol) FirePistol(); else SwingMelee();
    }

    public bool TryBlockHit(out bool parried)
    {
        parried = false;
        if (currentWeapon == WeaponMode.Melee && Mouse.current != null && Mouse.current.rightButton.isPressed && !blocking)
        {
            blocking = true;
            blockStartedAt = Time.time;
        }
        if (!blocking || currentWeapon != WeaponMode.Melee) return false;
        parried = Time.time - blockStartedAt <= parryWindow;
        if (parried)
        {
            var enemies = FindObjectsByType<DullahanCombatAI>(FindObjectsSortMode.None);
            foreach (var enemy in enemies)
                if (Vector3.Distance(transform.position, enemy.transform.position) <= 4f)
                    enemy.OpenFor(2.5f);
        }
        return true;
    }

    public bool BreakBlock(float duration)
    {
        if (!blocking || currentWeapon != WeaponMode.Melee || Time.time - blockStartedAt <= parryWindow) return false;
        blocking = false;
        blockBrokenUntil = Time.time + duration;
        StartCoroutine(ViewShake());
        return true;
    }

    private IEnumerator ViewShake()
    {
        if (aimCamera == null) yield break;
        Transform view = aimCamera.transform;
        Quaternion original = view.localRotation;
        float time = 0f;
        while (time < 0.28f)
        {
            time += Time.deltaTime;
            float strength = (1f - time / 0.28f) * 3.2f;
            view.localRotation = original * Quaternion.Euler(Random.Range(-strength, strength), Random.Range(-strength, strength), Random.Range(-strength, strength));
            yield return null;
        }
        view.localRotation = original;
    }

    public float BlockDamageReduction => blockDamageReduction;

    public bool AcquireWeapon(WeaponMode weapon)
    {
        if (weapon == WeaponMode.None) return false;
        if (weapon == WeaponMode.Pistol) ownsPistol = true;
        else if (weapon == WeaponMode.Melee) ownsMelee = true;
        else return false;

        currentWeapon = weapon;
        blocking = false;
        RefreshView();
        return true;
    }

    public bool OwnsWeapon(WeaponMode weapon) =>
        weapon == WeaponMode.Pistol ? ownsPistol : weapon == WeaponMode.Melee && ownsMelee;

    private void RefreshView()
    {
        if (pistolView != null) pistolView.SetActive(ownsPistol && currentWeapon == WeaponMode.Pistol);
        if (meleeView != null) meleeView.SetActive(ownsMelee && currentWeapon == WeaponMode.Melee);
    }

    private void FirePistol()
    {
        nextFireTime = Time.time + pistolCooldown;
        AnimateWeapon(true);
        if (viewModelAnimator != null) viewModelAnimator.SetTrigger("Fire");
        if (aimCamera == null) return;

        Ray ray = new Ray(aimCamera.transform.position, aimCamera.transform.forward);
        bool hitTarget = Physics.Raycast(ray, out RaycastHit hit, pistolRange, hitMask, QueryTriggerInteraction.Ignore);
        Vector3 endPoint = hitTarget ? hit.point : ray.GetPoint(pistolRange);
        Vector3 startPoint = pistolView != null
            ? pistolView.transform.TransformPoint(new Vector3(0f, 0.02f, 0.2f))
            : ray.GetPoint(0.25f);
        StartCoroutine(ShowBulletTrail(startPoint, endPoint));

        if (!hitTarget) return;
        var health = hit.collider.GetComponentInParent<DullahanHealth>();
        if (health != null) health.TakeDamage(pistolDamage);
    }

    private IEnumerator ShowBulletTrail(Vector3 startPoint, Vector3 endPoint)
    {
        if (bulletTrailMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) yield break;
            bulletTrailMaterial = new Material(shader) { name = "Runtime Pistol Trail" };
        }

        var trailObject = new GameObject("Pistol Bullet Trail");
        var line = trailObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.SetPosition(0, startPoint);
        line.SetPosition(1, endPoint);
        line.startWidth = bulletTrailWidth;
        line.endWidth = bulletTrailWidth * 0.45f;
        line.numCapVertices = 2;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.material = bulletTrailMaterial;
        line.startColor = bulletTrailColor;
        line.endColor = new Color(bulletTrailColor.r, bulletTrailColor.g, bulletTrailColor.b, 0.45f);

        float elapsed = 0f;
        while (elapsed < bulletTrailDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = 1f - Mathf.Clamp01(elapsed / bulletTrailDuration);
            line.startColor = new Color(bulletTrailColor.r, bulletTrailColor.g, bulletTrailColor.b, alpha);
            line.endColor = new Color(bulletTrailColor.r, bulletTrailColor.g, bulletTrailColor.b, alpha * 0.45f);
            yield return null;
        }

        Destroy(trailObject);
    }

    private void SwingMelee()
    {
        nextFireTime = Time.time + meleeCooldown;
        var player = FindFirstObjectByType<PlayerCharacter>();
        if (player != null && player.Stamina != null)
        {
            player.Stamina.SpendStamina(20f);
            player.Stamina.SetAttackRecoveryPaused(meleeAnimator != null);
        }
        if (meleeAnimator != null)
        {
            meleeAnimator.SetTrigger(useSecondMeleeSwing ? "SecondSwing" : "Swing");
            useSecondMeleeSwing = !useSecondMeleeSwing;
        }
        else AnimateWeapon(false);
        if (viewModelAnimator != null) viewModelAnimator.SetTrigger("Swing");
        if (aimCamera == null) return;
        Vector3 origin = aimCamera.transform.position + aimCamera.transform.forward * meleeRange * 0.55f;
        foreach (var collider in Physics.OverlapSphere(origin, meleeRange * 0.55f, hitMask, QueryTriggerInteraction.Ignore))
        {
            var health = collider.GetComponentInParent<DullahanHealth>();
            if (health != null) { health.TakeDamage(meleeDamage); break; }
        }
    }

    private void UpdateAttackStaminaRecovery()
    {
        var player = FindFirstObjectByType<PlayerCharacter>();
        if (player == null || player.Stamina == null) return;
        bool attackAnimationActive = false;
        if (currentWeapon == WeaponMode.Melee && meleeAnimator != null && meleeAnimator.isActiveAndEnabled)
        {
            AnimatorStateInfo current = meleeAnimator.GetCurrentAnimatorStateInfo(0);
            attackAnimationActive = current.IsName("Swing") || current.IsName("SecondSlash");
            if (meleeAnimator.IsInTransition(0))
            {
                AnimatorStateInfo next = meleeAnimator.GetNextAnimatorStateInfo(0);
                attackAnimationActive |= next.IsName("Swing") || next.IsName("SecondSlash");
            }
        }
        player.Stamina.SetAttackRecoveryPaused(attackAnimationActive);
    }

    private void AnimateWeapon(bool pistol)
    {
        if (motionRoutine != null) StopCoroutine(motionRoutine);
        motionRoutine = StartCoroutine(WeaponMotion(pistol));
    }

    private IEnumerator WeaponMotion(bool pistol)
    {
        Transform view = pistol ? (pistolView != null ? pistolView.transform : null) : (meleeView != null ? meleeView.transform : null);
        if (view == null) yield break;
        Vector3 startPos = view.localPosition;
        Quaternion startRot = view.localRotation;
        Vector3 targetPos = pistol ? pistolRestPosition + new Vector3(0f, -0.035f, -0.07f) : startPos;
        Quaternion targetRot = pistol ? meleeRestRotation : meleeRestRotation * Quaternion.Euler(-58f, 0f, 24f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 9f;
            view.localPosition = Vector3.Lerp(startPos, pistol ? targetPos : startPos, t);
            view.localRotation = Quaternion.Slerp(startRot, targetRot, t);
            yield return null;
        }
        yield return new WaitForSeconds(0.06f);
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 8f;
            view.localPosition = Vector3.Lerp(view.localPosition, pistol ? pistolRestPosition : startPos, t);
            view.localRotation = Quaternion.Slerp(view.localRotation, pistol ? Quaternion.identity : meleeRestRotation, t);
            yield return null;
        }
    }
}

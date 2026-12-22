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
    [SerializeField] private GameObject pistolView;
    [SerializeField] private GameObject meleeView;
    private WeaponMode currentWeapon;
    private float nextFireTime;
    private Coroutine motionRoutine;
    private Vector3 pistolRestPosition;
    private Quaternion meleeRestRotation;
    private bool blocking;
    private bool ownsPistol;
    private bool ownsMelee;
    private float blockStartedAt;
    private float blockBrokenUntil;
    public bool IsBlocking => blocking;

    private void Awake()
    {
        currentWeapon = WeaponMode.None;
        if (aimCamera == null) aimCamera = GetComponentInChildren<Camera>();
        if (aimCamera == null) aimCamera = Camera.main;
        if (pistolView != null) pistolRestPosition = pistolView.transform.localPosition;
        if (meleeView != null) meleeRestRotation = meleeView.transform.localRotation;
        RefreshView();
    }

    private void Update()
    {
        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame && ownsPistol) { currentWeapon = WeaponMode.Pistol; RefreshView(); }
            if (Keyboard.current.digit2Key.wasPressedThisFrame && ownsMelee) { currentWeapon = WeaponMode.Melee; RefreshView(); }
        }
        bool shouldBlock = currentWeapon == WeaponMode.Melee && Time.time >= blockBrokenUntil && Mouse.current != null && Mouse.current.rightButton.isPressed;
        if (shouldBlock && !blocking) blockStartedAt = Time.time;
        blocking = shouldBlock;
        if (meleeView != null && blocking)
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
        if (aimCamera == null || !Physics.Raycast(aimCamera.transform.position, aimCamera.transform.forward, out RaycastHit hit, pistolRange, hitMask)) return;
        var health = hit.collider.GetComponentInParent<DullahanHealth>();
        if (health != null) health.TakeDamage(pistolDamage);
    }

    private void SwingMelee()
    {
        nextFireTime = Time.time + meleeCooldown;
        AnimateWeapon(false);
        if (viewModelAnimator != null) viewModelAnimator.SetTrigger("Swing");
        if (aimCamera == null) return;
        Vector3 origin = aimCamera.transform.position + aimCamera.transform.forward * meleeRange * 0.55f;
        foreach (var collider in Physics.OverlapSphere(origin, meleeRange * 0.55f, hitMask, QueryTriggerInteraction.Ignore))
        {
            var health = collider.GetComponentInParent<DullahanHealth>();
            if (health != null) { health.TakeDamage(meleeDamage); break; }
        }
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

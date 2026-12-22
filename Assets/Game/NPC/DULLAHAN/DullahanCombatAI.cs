using UnityEngine;
using UnityEngine.AI;
using System.Collections;

/// <summary>NavMesh chase and timed sword attack for the Dullahan.</summary>
[RequireComponent(typeof(NavMeshAgent))]
[DefaultExecutionOrder(100)]
public sealed class DullahanCombatAI : MonoBehaviour
{
    [SerializeField] private PlayerCharacter target;
    [SerializeField, Min(0.1f)] private float attackRange = 1.25f;
    [SerializeField, Min(0.1f)] private float attackCooldown = 0.6f;
    [SerializeField, Min(2.5f)] private float strafeRadius = 1.4f;
    [SerializeField, Min(3f)] private float chaseDistance = 6f;
    [SerializeField, Min(0.1f)] private float strafeStepDuration = 1.2f;
    [SerializeField, Min(0f)] private float pauseMin = 0.1f;
    [SerializeField, Min(0f)] private float pauseMax = 0.5f;
    [SerializeField] private Animator animator;
    [SerializeField] private string[] attackTriggers = { "Attack1", "Attack2", "Attack3", "Attack4" };
    [SerializeField] private float[] attackClipDurations = { 2.34f, 1.3f, 1.74f, 1f };
    [SerializeField] private DullahanSwordHitbox swordHitbox;
    [SerializeField] private DullahanStamina stamina;
    [SerializeField, Range(0f, 1f)] private float blockChance = 0.35f;

    private NavMeshAgent agent;
    private float nextAttackTime;
    private bool isAttacking;
    private float nextStrafeStep;
    private float pausedUntil;
    private float strafeAngle;
    private Vector3 orbitDestination;
    private bool hasOrbitDestination;
    public PlayerCharacter Target => target;
    private float openedUntil;
    private Coroutine attackRoutine;
    private bool blockBrokenThisAttack;

    private void Start() => BindTarget();

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.updateRotation = false;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (swordHitbox == null) swordHitbox = GetComponentInChildren<DullahanSwordHitbox>();
        if (stamina == null) stamina = GetComponent<DullahanStamina>();
        if (swordHitbox != null) swordHitbox.Initialize(this);
        if (target == null) target = FindFirstObjectByType<PlayerCharacter>();
        BindTarget();
    }

    private void BindTarget()
    {
        if (target == null) target = FindFirstObjectByType<PlayerCharacter>();
        if (target != null)
        {
            var controller = GetComponent<GhostAIController>();
            if (controller != null)
            {
                controller.SetAllowDespawn(false);
                controller.SetTarget(target);
                if (controller.SightPerception != null) controller.SightPerception.SetTarget(target.transform);
                if (controller.BehaviorGraphAgent != null)
                {
                    controller.BehaviorGraphAgent.SetVariableValue("Self", gameObject);
                    controller.BehaviorGraphAgent.SetVariableValue("Target", target.transform);
                    controller.BehaviorGraphAgent.SetVariableValue("AIController", controller);
                }
            }
        }
    }

    private void Update()
    {
        if (animator != null && agent != null)
        {
            animator.SetFloat("SpeedMagnitude", agent.velocity.magnitude);
            animator.SetBool("IsStrafing", false);
        }

        if (Time.time < openedUntil)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            return;
        }

        if (target == null || target.IsDead || !agent.isOnNavMesh) return;
        if (stamina != null && stamina.IsExhausted)
        {
            agent.isStopped = true;
            if (animator != null) { animator.SetFloat("SpeedMagnitude", 0f); animator.SetBool("IsStrafing", false); }
            if (swordHitbox != null) swordHitbox.Cancel();
            return;
        }

        Vector3 targetPosition = target.transform.position;
        FaceTarget(targetPosition);
        UpdateLocomotionBlend();
        float distance = Vector3.Distance(transform.position, targetPosition);
        if (distance > attackRange)
        {
            agent.isStopped = false;
            if (Time.time < pausedUntil)
            {
                agent.isStopped = true;
            }
            else if (distance > chaseDistance)
            {
                agent.SetDestination(targetPosition);
            }
            else
            {
                if (Time.time >= nextStrafeStep)
                {
                    strafeAngle += Random.Range(70f, 125f) * (Random.value < 0.5f ? -1f : 1f);
                    Vector3 orbitPoint = targetPosition + Quaternion.Euler(0f, strafeAngle, 0f) * Vector3.forward * strafeRadius;
                    if (NavMesh.SamplePosition(orbitPoint, out NavMeshHit navHit, 2f, agent.areaMask))
                    {
                        orbitDestination = navHit.position;
                        hasOrbitDestination = true;
                    }
                    nextStrafeStep = Time.time + strafeStepDuration;
                    if (Random.value < 0.35f) pausedUntil = nextStrafeStep + Random.Range(pauseMin, pauseMax);
                }
                if (hasOrbitDestination) agent.SetDestination(orbitDestination);
                if (animator != null && hasOrbitDestination) animator.SetBool("IsStrafing", true);
            }
            return;
        }

        agent.isStopped = true;
        if (Time.time < nextAttackTime || isAttacking) return;
        nextAttackTime = Time.time + attackCooldown;
        attackRoutine = StartCoroutine(Attack());
    }

    private void FaceTarget(Vector3 targetPosition)
    {
        Vector3 look = targetPosition - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), agent.angularSpeed * Time.deltaTime);
    }

    private void UpdateLocomotionBlend()
    {
        if (animator == null || agent == null) return;
        Vector3 localVelocity = transform.InverseTransformDirection(agent.velocity);
        float divisor = Mathf.Max(0.1f, agent.speed);
        animator.SetFloat("MoveX", Mathf.Clamp(localVelocity.x / divisor, -1f, 1f), 0.12f, Time.deltaTime);
        animator.SetFloat("MoveY", Mathf.Clamp(localVelocity.z / divisor, -1f, 1f), 0.12f, Time.deltaTime);
    }

    public void SetTarget(PlayerCharacter player) => target = player;

    private IEnumerator Attack()
    {
        isAttacking = true;
        blockBrokenThisAttack = false;
        int index = Random.Range(0, attackTriggers.Length);
        if (animator != null && attackTriggers != null && attackTriggers.Length > 0)
            animator.SetTrigger(attackTriggers[index]);
        float clipDuration = attackClipDurations != null && index < attackClipDurations.Length
            ? attackClipDurations[index]
            : 1.5f;
        yield return new WaitForSeconds(clipDuration);
        isAttacking = false;
        attackRoutine = null;
    }

    // Called by DamageStart / DamageEnd animation events on each attack clip.
    public void DamageStart()
    {
        if (swordHitbox != null) swordHitbox.BeginWindow();
    }

    public void DamageEnd()
    {
        if (swordHitbox != null) swordHitbox.EndWindow();
    }

    // Called by BlockBreaker animation events on the heavy attack clips.
    public void BlockBreaker()
    {
        if (target == null || blockBrokenThisAttack) return;
        var weapon = FindFirstObjectByType<PlayerWeaponController>();
        if (weapon == null || !weapon.IsBlocking) return;
        Vector3 toPlayer = target.transform.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.magnitude > 3.2f || Vector3.Dot(transform.forward, toPlayer.normalized) < 0.15f) return;
        blockBrokenThisAttack = target.TakeBlockBreakerDamage(swordHitbox != null ? swordHitbox.Damage : 25f);
    }

    // Paired animation event marking the end of the block-break impact window.
    public void BlockBreakerEnd()
    {
        // The guard-break and its recovery timer are resolved by BlockBreaker.
    }

    public void HitPlayer(PlayerCharacter player, float amount)
    {
        if (player != null && player == target && !blockBrokenThisAttack) player.TakeDamage(amount);
    }

    public bool TryBlockPlayerAttack()
    {
        if (stamina == null || stamina.IsExhausted || Random.value > blockChance || !stamina.TrySpendBlockCost()) return false;
        if (stamina.IsExhausted)
        {
            isAttacking = false;
            if (attackRoutine != null) StopCoroutine(attackRoutine);
            attackRoutine = null;
            if (swordHitbox != null) swordHitbox.Cancel();
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        }
        return true;
    }

    public void StaggerFor(float duration) => OpenFor(duration);

    public void OpenFor(float duration)
    {
        openedUntil = Mathf.Max(openedUntil, Time.time + duration);
        isAttacking = false;
        if (attackRoutine != null) StopCoroutine(attackRoutine);
        attackRoutine = null;
        if (swordHitbox != null) swordHitbox.Cancel();
        if (animator != null) animator.SetTrigger("Hit");
    }
}

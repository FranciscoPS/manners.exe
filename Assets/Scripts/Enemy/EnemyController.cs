using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyController : MonoBehaviour, IUpdateable, IFixedUpdateable
{
    private const float TintStep = 1f / 255f;

    [Header("Visuals")]
    [SerializeField] private Transform visual1;
    [SerializeField] private Transform visual2;

    [Header("Rotation Speeds")]
    [Tooltip("Velocidad de rotación para el primer visual")]
    [SerializeField] private float rotationSpeed1 = 10f;
    [Tooltip("Velocidad de rotación para el segundo visual")]
    [SerializeField] private float rotationSpeed2 = 10f;

    [Header("Apply To Visuals")]
    [Tooltip("Si está activado, se aplicará la rotación al primer visual si está asignado")]
    [SerializeField] private bool applyToVisual1 = true;
    [Tooltip("Si está activado, se aplicará la rotación al segundo visual si está asignado")]
    [SerializeField] private bool applyToVisual2 = false;

    private float moveSpeed = 3f;
    private float contactDamage = 10f;

    private Transform player;
    private NavMeshAgent agent;
    private bool useNavMesh = true;
    private Rigidbody rb;

    private bool isKnockedBack = false;
    private float knockbackTimer = 0f;
    private Vector3 knockbackVelocity = Vector3.zero;

    private Vector3 separation = Vector3.zero;

    private float slowMultiplier = 1f;
    private float slowEndTime = -1f;
    private float controlResistance = 0f;

    private SlowTint slowTint;
    private float slowTintEndTime = -1f;
    private float slowTintStrength;
    private float slowTintPresence;
    private Color slowTintColor = Color.clear;
    private DamageTween[] tintFlashParts;
    private RendererTint tintPlainParts;

    [Header("Movement")]
    [Tooltip("Distancia a la que el enemigo se detiene alrededor del jugador. Evita que todos converjan en el mismo punto.")]
    [SerializeField] private float attackRadius = 1.5f;
    [Tooltip("Cada cuánto (seg) se recalcula el destino del NavMeshAgent. Bajarlo hace que persigan al jugador con más precisión pero cuesta más CPU con muchos enemigos activos.")]
    [SerializeField] private float pathUpdateInterval = 0.2f;
    [Tooltip("Empujón mínimo, en metros, que se llega a aplicar. Por debajo (por ejemplo con la resistencia del overtime) se ignora: apagar el NavMeshAgent y volver dinámico el Rigidbody por un empujón imperceptible amontona cuerpos físicos y dispara el costo de la física.")]
    [Min(0f)] [SerializeField] private float minimumKnockbackDistance = 0.3f;

    private const float StuckCheckInterval = 5f;
    private const float StuckMoveThreshold = 0.8f;
    private const float DetourDistance     = 15f;

    private bool    isDetouring       = false;
    private float   stuckTimer        = 0f;
    private Vector3 lastCheckPosition;

    private float pathUpdateTimer = 0f;

    public float ContactDamage => Mathf.Max(contactDamage, FinalRushScaling.MinContactDamage);

    public float ControlResistance => Mathf.Max(controlResistance, FinalRushScaling.ControlResistance);

    private float MoveSpeed => Mathf.Max(moveSpeed, FinalRushScaling.MinSpeed);

    public bool IsActive => gameObject.activeInHierarchy && enabled;

    public bool WantsSeparation => IsActive && !isKnockedBack;

    public bool IsSlowed => Time.time < slowEndTime && slowMultiplier < 1f;
    public bool IsFrozen => Time.time < slowEndTime && slowMultiplier <= 0.001f;

    public void SetSeparation(Vector3 value) => separation = value;

    public void ApplySlow(float multiplier, float duration, SlowTint tint = null)
    {
        float resistance = ControlResistance;
        if (resistance >= 1f) return;
        float resisted = Mathf.Lerp(Mathf.Clamp01(multiplier), 1f, resistance);
        float resistedDuration = duration * (1f - resistance);

        if (tint != null)
        {
            slowTint = tint;
            slowTintEndTime = Mathf.Max(slowTintEndTime, Time.time + resistedDuration);
        }

        bool strongerSlowStillActive = Time.time < slowEndTime && slowMultiplier < resisted;

        if (strongerSlowStillActive) return;

        slowMultiplier = resisted;
        slowEndTime = Time.time + resistedDuration;
    }

    private float CurrentSpeedMultiplier()
    {
        return Time.time < slowEndTime ? slowMultiplier : 1f;
    }

    private void UpdateSlowTint(float deltaTime)
    {
        bool tinted = Time.time < slowTintEndTime;
        if (tinted) slowTintStrength = 1f - CurrentSpeedMultiplier();

        slowTintPresence = slowTint.StepPresence(slowTintPresence, tinted, deltaTime);
        ShowSlowTint(slowTint.Evaluate(slowTintStrength, slowTintPresence));

        if (!tinted && slowTintPresence <= 0f) slowTint = null;
    }

    private void ShowSlowTint(Color tint)
    {
        bool visible = tint.a > 0f;
        bool unchanged = visible == slowTintColor.a > 0f
            && Mathf.Abs(tint.r - slowTintColor.r) < TintStep
            && Mathf.Abs(tint.g - slowTintColor.g) < TintStep
            && Mathf.Abs(tint.b - slowTintColor.b) < TintStep
            && Mathf.Abs(tint.a - slowTintColor.a) < TintStep;
        if (unchanged) return;

        slowTintColor = tint;
        for (int i = 0; i < tintFlashParts.Length; i++)
            tintFlashParts[i].SetTint(tint);
        tintPlainParts.Apply(tint);
    }

    public void SetStats(float newMoveSpeed, float newContactDamage, float newControlResistance)
    {
        moveSpeed = newMoveSpeed;
        contactDamage = newContactDamage;
        controlResistance = Mathf.Clamp01(newControlResistance);

        if (agent != null)
        {
            agent.speed = moveSpeed;
        }
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody>();

        if (agent != null)
        {
            useNavMesh = true;
            agent.speed = moveSpeed;
            agent.acceleration = 8f;
            agent.angularSpeed = 120f;
            agent.stoppingDistance = 0.5f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            if (rb != null)
            {
                rb.isKinematic = true;
            }
        }
        else if (rb != null)
        {
            useNavMesh = false;
            rb.freezeRotation = true;
            rb.isKinematic = false;
        }

        tintFlashParts = GetComponentsInChildren<DamageTween>(true);
        tintPlainParts = new RendererTint(PartsWithoutFlash());
    }

    private Renderer[] PartsWithoutFlash()
    {
        Renderer[] parts = GetComponentsInChildren<Renderer>(true);
        var plain = new List<Renderer>(parts.Length);
        foreach (Renderer part in parts)
        {
            if (!(part is MeshRenderer) && !(part is SkinnedMeshRenderer)) continue;

            bool flashes = false;
            for (int i = 0; i < tintFlashParts.Length && !flashes; i++)
                flashes = tintFlashParts[i].Covers(part);

            if (!flashes) plain.Add(part);
        }

        return plain.ToArray();
    }

    private void OnEnable()
    {

        player = GameObject.FindGameObjectWithTag("Player")?.transform;

        isKnockedBack = false;
        knockbackTimer = 0f;
        knockbackVelocity = Vector3.zero;

        separation = Vector3.zero;

        slowMultiplier = 1f;
        slowEndTime = -1f;

        slowTint = null;
        slowTintEndTime = -1f;
        slowTintStrength = 0f;
        slowTintPresence = 0f;
        slowTintColor = Color.clear;

        isDetouring       = false;
        stuckTimer        = 0f;
        lastCheckPosition = transform.position;
        pathUpdateTimer   = Random.Range(0f, pathUpdateInterval);

        if (agent != null)
        {
            agent.enabled = true;
            agent.speed = moveSpeed;
            agent.avoidancePriority = Random.Range(1, 100);
        }

        if (rb != null)
        {
            rb.isKinematic = useNavMesh;
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
        }

        if (UpdateManager.Instance != null)
        {
            UpdateManager.Instance.Register(this as IUpdateable);
            if (!useNavMesh && rb != null) UpdateManager.Instance.Register(this as IFixedUpdateable);
        }

        EnemySeparationManager.Register(this);
    }

    private void OnDisable()
    {

        if (UpdateManager.Instance != null)
        {
            UpdateManager.Instance.Unregister(this as IUpdateable);
            UpdateManager.Instance.Unregister(this as IFixedUpdateable);
        }

        EnemySeparationManager.Unregister(this);
        tintPlainParts?.Clear();
    }

    public void OnUpdate(float deltaTime)
    {
        if (deltaTime <= 0f) return;
        if (slowTint != null) UpdateSlowTint(deltaTime);
        if (player == null)
        {
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
            if (player == null) return;
        }

        if (isKnockedBack)
        {
            knockbackTimer -= deltaTime;
            if (knockbackTimer <= 0f)
            {
                EndKnockback();
            }
            return;
        }

        if (useNavMesh && agent != null && agent.isOnNavMesh)
        {
            agent.speed = MoveSpeed * CurrentSpeedMultiplier();

            stuckTimer += deltaTime;
            if (stuckTimer >= StuckCheckInterval)
            {
                stuckTimer = 0f;
                if (Vector3.Distance(transform.position, lastCheckPosition) < StuckMoveThreshold)
                    TryDetour();
                lastCheckPosition = transform.position;
            }

            if (isDetouring)
            {
                if (!agent.pathPending && agent.remainingDistance < 1.2f)
                    isDetouring = false;
            }
            else
            {
                pathUpdateTimer += deltaTime;
                if (pathUpdateTimer >= pathUpdateInterval)
                {
                    pathUpdateTimer = 0f;

                    Vector3 toPlayer = player.position - transform.position;
                    toPlayer.y = 0f;
                    Vector3 destination = toPlayer.magnitude > attackRadius
                        ? player.position - toPlayer.normalized * attackRadius
                        : transform.position;
                    agent.SetDestination(destination);
                }
            }

            if (separation.sqrMagnitude > 0.0001f)
            {
                agent.Move(new Vector3(separation.x, 0f, separation.z) * deltaTime);
            }
        }

        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f && CurrentSpeedMultiplier() > 0f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);

            if (applyToVisual1 && visual1 != null)
            {
                visual1.rotation = Quaternion.Slerp(
                    visual1.rotation,
                    targetRotation,
                    rotationSpeed1 * deltaTime
                );
            }

            if (applyToVisual2 && visual2 != null)
            {
                visual2.rotation = Quaternion.Slerp(
                    visual2.rotation,
                    targetRotation,
                    rotationSpeed2 * deltaTime
                );
            }
        }
    }

    public void OnFixedUpdate(float fixedDeltaTime)
    {

        if (isKnockedBack && rb != null)
        {
            rb.linearVelocity = knockbackVelocity;
            return;
        }

        if (!useNavMesh && rb != null && player != null)
        {
            float currentSpeed = MoveSpeed * CurrentSpeedMultiplier();
            Vector3 direction = (player.position - transform.position).normalized;
            rb.linearVelocity = new Vector3(
                direction.x * currentSpeed + separation.x,
                rb.linearVelocity.y,
                direction.z * currentSpeed + separation.z);
        }
    }

    public void WarpTo(Vector3 position)
    {
        if (isKnockedBack) EndKnockback();
        isKnockedBack = false;
        knockbackTimer = 0f;
        knockbackVelocity = Vector3.zero;
        isDetouring = false;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.Warp(position);
        }
        else
        {
            transform.position = position;
        }
    }

    private void TryDetour()
    {
        if (player == null || agent == null || !agent.isOnNavMesh)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[Detour:{name}] IGNORADO — player={player != null} agent={agent != null} onNavMesh={agent?.isOnNavMesh}");
#endif
            return;
        }

        Vector3 awayFromPlayer = transform.position - player.position;
        awayFromPlayer.y = 0f;
        if (awayFromPlayer.sqrMagnitude < 0.01f)
            awayFromPlayer = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
        awayFromPlayer.Normalize();

        Vector3 perp   = Vector3.Cross(awayFromPlayer, Vector3.up) * Random.Range(-0.8f, 0.8f);
        Vector3 target = player.position + (awayFromPlayer + perp).normalized * DetourDistance;

        UnityEngine.AI.NavMeshHit hit;
        if (UnityEngine.AI.NavMesh.SamplePosition(target, out hit, 8f, UnityEngine.AI.NavMesh.AllAreas))
        {
            isDetouring = true;
            agent.SetDestination(hit.position);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[Detour:{name}] Desviando a {hit.position} (dist al jugador={Vector3.Distance(transform.position, player.position):F1}m)");
#endif
        }
        else
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[Detour:{name}] SamplePosition FALLÓ — no hay NavMesh cerca de {target}");
#endif
        }
    }

    public bool ApplyKnockback(Vector3 direction, float force, float duration)
    {
        float resistance = ControlResistance;
        force *= 1f - resistance;
        duration *= 1f - resistance;
        if (force <= 0f || duration <= 0f || force * duration < minimumKnockbackDistance) return false;

        if (agent != null && agent.enabled)
        {
            agent.enabled = false;
        }

        if (rb != null && rb.isKinematic)
        {
            rb.isKinematic = false;
        }

        isKnockedBack = true;
        knockbackTimer = duration;
        knockbackVelocity = new Vector3(direction.x * force, 0f, direction.z * force);

        if (rb != null)
        {
            rb.linearVelocity = knockbackVelocity;
            UpdateManager.Instance?.Register(this as IFixedUpdateable);
        }

        return true;
    }

    private void EndKnockback()
    {
        isKnockedBack = false;
        knockbackVelocity = Vector3.zero;
        if (useNavMesh) UpdateManager.Instance?.Unregister(this as IFixedUpdateable);

        if (useNavMesh && agent != null)
        {
            agent.enabled = true;
            if (rb != null)
            {
                rb.isKinematic = true;
            }
        }
        else if (rb != null)
        {
            rb.isKinematic = false;
        }
    }
}

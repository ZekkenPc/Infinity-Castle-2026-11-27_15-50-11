using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Fuego azul (fuego fatuo) de la segunda pelea contra el Vampiro. Vuela por la sala con un NavMeshAgent
/// sobre la NavMesh 2D de NavMeshPlus: persigue al jugador esquivando paredes, repisas y suelo,
/// lo muerde al tocarlo y se aleja un momento antes de volver a atacar.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class BatController : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float repathInterval = 0.25f;
    [Tooltip("Altura sobre el jugador a la que apunta (vuela a la altura de su cabeza)")]
    [SerializeField] private float targetHeight = 1.2f;
    [Tooltip("Segundos que se aleja después de morder")]
    [SerializeField] private float retreatTime = 0.8f;
    [SerializeField] private float retreatDistance = 4f;

    [Header("Ataque")]
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private int contactDamage = 1;
    [SerializeField] private float contactInterval = 1f;
    [SerializeField] private Vector2 biteSize = new Vector2(0.9f, 0.7f);

    [Tooltip("Velocidad si no hay NavMesh (vuela en línea recta hacia el jugador)")]
    [SerializeField] private float fallbackSpeed = 3.5f;

    [Header("Visual")]
    [SerializeField] private Transform visual;
    [Tooltip("Velocidad del parpadeo de la llama")]
    [SerializeField] private float flapSpeed = 11f;

    private NavMeshAgent agent;
    private Health health;
    private Transform player;
    private Health playerHealth;
    private float nextRepath, nextBite, retreatUntil;
    private Vector3 retreatPoint;
    private Vector3 baseScale = Vector3.one;
    private bool usingNavMesh;
    private float flickerOffset; // desfase para que las dos llamas no parpadeen igual

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        // NavMesh 2D (plano XY): el agente no gira el objeto ni lo endereza al plano
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        if (visual != null) baseScale = visual.localScale;
        flickerOffset = Random.Range(0f, 10f);
    }

    private void OnEnable()
    {
        health.OnDied += HandleDied;
        // Al activarse (inicio de la pelea) se coloca sobre la NavMesh más cercana
        usingNavMesh = NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4f, NavMesh.AllAreas) &&
                       agent.Warp(hit.position);
        if (usingNavMesh)
            Debug.Log($"Infinity Castle: {name} vuela con NavMesh.");
        else
        {
            // Sin NavMesh horneada: vuela directo hacia el jugador (para que la pelea no se rompa)
            agent.enabled = false;
            Debug.LogWarning($"Infinity Castle: {name} no encontró NavMesh; vuela en línea recta. " +
                             "Revisa que NavMesh2D tenga NavMeshSurface y CollectSources2d.");
        }
    }

    private void OnDisable() => health.OnDied -= HandleDied;

    private void Update()
    {
        if (health.IsDead) return;
        if (player == null) FindPlayer();

        Flap();

        if (player == null || playerHealth == null || playerHealth.IsDead) return;

        Vector3 target = Time.time < retreatUntil ? retreatPoint : player.position + Vector3.up * targetHeight;
        if (usingNavMesh && agent.enabled && agent.isOnNavMesh)
        {
            if (Time.time >= nextRepath)
            {
                nextRepath = Time.time + repathInterval;
                agent.SetDestination(target);
            }
        }
        else
        {
            target.z = transform.position.z;
            transform.position = Vector3.MoveTowards(transform.position, target, fallbackSpeed * Time.deltaTime);
        }

        TryBite();
    }

    private void TryBite()
    {
        if (Time.time < nextBite) return;
        Collider2D hit = Physics2D.OverlapBox(transform.position, biteSize, 0f, playerLayer);
        if (hit == null) return;

        Health h = hit.GetComponentInParent<Health>();
        if (h != null && h.TakeDamage(contactDamage, transform.position))
        {
            nextBite = Time.time + contactInterval;
            // Se aleja hacia arriba y hacia atrás antes de volver a atacar
            float side = Mathf.Sign(transform.position.x - player.position.x);
            if (Mathf.Approximately(side, 0f)) side = 1f;
            retreatPoint = transform.position + new Vector3(side * retreatDistance, retreatDistance * 0.6f, 0f);
            retreatUntil = Time.time + retreatTime;
            nextRepath = 0f;
        }
    }

    private void Flap()
    {
        if (visual == null) return;
        // La llama parpadea (se estira y encoge) y se mece de lado a lado
        float t = Time.time + flickerOffset;
        float s = 1f + Mathf.Sin(t * flapSpeed) * 0.07f + Mathf.Sin(t * flapSpeed * 1.7f) * 0.04f;
        visual.localScale = new Vector3(baseScale.x / Mathf.Sqrt(s), baseScale.y * s, baseScale.z);
        visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.6f) * 8f);
    }

    private void HandleDied()
    {
        if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        agent.enabled = false;
    }

    private void FindPlayer()
    {
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc == null) return;
        player = pc.transform;
        playerHealth = pc.GetComponent<Health>();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position, new Vector3(biteSize.x, biteSize.y, 0f));
    }
}

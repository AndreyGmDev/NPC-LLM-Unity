using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class NpcCapsuleController : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private Transform player;
    [SerializeField] private NpcDialogue dialogue;
    [SerializeField] private Transform missionTarget;

    [Header("Seguir")]
    [SerializeField, Min(0.5f)] private float followDistance = 2.5f;
    [SerializeField, Min(0.05f)] private float repathInterval = 0.2f;
    [SerializeField] private float rotationSpeed = 8f;

    [Header("Alerta")]
    [SerializeField, Min(0f)] private float alertDuration = 8f;

    [Header("Missão")]
    [SerializeField, Min(0.1f)] private float missionArrivalDistance = 0.6f;
    [SerializeField, Min(1f)] private float missionWaitDistance = 6f;

    [Header("Conversa")]
    [SerializeField, Min(0.5f)] private float greetDistance = 3f;
    [SerializeField] private float conversationCooldown = 15f;

    private NavMeshAgent agent;
    private float repathTimer;
    private float alertTimer;
    private float conversationCooldownTimer;
    private bool hasGreetedThisEncounter;

    public event System.Action<NpcIntent> IntentChanged;

    public NpcIntent CurrentIntent { get; private set; } = NpcIntent.Neutro;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.stoppingDistance = followDistance;

        if (player == null)
            Debug.LogWarning("Player não definido no Inspector.");

        if (dialogue == null)
            Debug.LogWarning("Dialogue não definido no Inspector.");

        if (missionTarget == null)
            Debug.LogWarning("Mission Target não definido no Inspector.");
    }

    public void ApplyIntent(NpcIntent intent)
    {
        if (intent == NpcIntent.Missao && missionTarget == null)
        {
            Debug.LogWarning("Nenhum destino definido.");
            return;
        }

        if (intent == NpcIntent.Alerta)
            alertTimer = alertDuration;

        if (intent == CurrentIntent)
            return;

        CurrentIntent = intent;
        repathTimer = 0f;

        if (agent.isOnNavMesh)
            agent.ResetPath();

        IntentChanged?.Invoke(intent);
    }

    private void Update()
    {
        if (conversationCooldownTimer > 0f)
            conversationCooldownTimer -= Time.deltaTime;

        if (player == null || !agent.isOnNavMesh)
            return;

        switch (CurrentIntent)
        {
            case NpcIntent.Neutro:
                FollowPlayer();
                UpdateGreeting();
                break;
            case NpcIntent.Alerta:
                HoldGuard();
                break;
            case NpcIntent.Missao:
                GuidePlayer();
                break;
        }
    }

    private void FollowPlayer()
    {
        agent.isStopped = false;
        agent.stoppingDistance = followDistance;

        repathTimer -= Time.deltaTime;
        if (repathTimer > 0f)
            return;

        repathTimer = repathInterval;
        agent.SetDestination(player.position);
    }

    private void HoldGuard()
    {
        agent.isStopped = true;
        FaceTarget(player.position);

        alertTimer -= Time.deltaTime;
        if (alertTimer <= 0f)
            ApplyIntent(NpcIntent.Neutro);
    }

    private void GuidePlayer()
    {
        agent.stoppingDistance = missionArrivalDistance;

        bool playerTooFar = HorizontalDistance(transform.position, player.position) > missionWaitDistance;
        agent.isStopped = playerTooFar;

        if (playerTooFar)
        {
            FaceTarget(player.position);
            return;
        }

        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            agent.SetDestination(missionTarget.position);
        }

        if (!agent.pathPending && agent.hasPath && agent.remainingDistance <= missionArrivalDistance)
            ApplyIntent(NpcIntent.Neutro);
    }

    private void UpdateGreeting()
    {
        float distance = HorizontalDistance(transform.position, player.position);

        if (distance > greetDistance + 0.5f)
        {
            hasGreetedThisEncounter = false;
            return;
        }

        if (distance > greetDistance)
            return;

        if (agent.velocity.sqrMagnitude < 0.01f)
            FaceTarget(player.position);

        if (hasGreetedThisEncounter || conversationCooldownTimer > 0f || dialogue == null)
            return;

        dialogue.StartConversation();
        hasGreetedThisEncounter = true;
        conversationCooldownTimer = conversationCooldown;
    }

    private void FaceTarget(Vector3 target)
    {
        Vector3 direction = target - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, followDistance);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, greetDistance);

        if (missionTarget == null)
            return;

        Gizmos.color = Color.blue;
        Gizmos.DrawLine(transform.position, missionTarget.position);
        Gizmos.DrawWireSphere(missionTarget.position, missionArrivalDistance);
    }
}

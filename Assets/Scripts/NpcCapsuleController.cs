using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class NpcCapsuleController : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private Transform player;
    [SerializeField] private NpcDialogue dialogue;

    [Header("Seguir")]
    [SerializeField, Min(0.5f)] private float followDistance = 2.5f;
    [SerializeField, Min(0.05f)] private float repathInterval = 0.2f;
    [SerializeField] private float rotationSpeed = 8f;

    [Header("Conversa")]
    [SerializeField, Min(0.5f)] private float greetDistance = 3f;
    [SerializeField] private float conversationCooldown = 15f;

    private NavMeshAgent agent;
    private float repathTimer;
    private float conversationCooldownTimer;
    private bool hasGreetedThisEncounter;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.stoppingDistance = followDistance;

        if (player == null)
        {
            var playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (dialogue == null)
            dialogue = GetComponent<NpcDialogue>();
    }

    private void Update()
    {
        if (conversationCooldownTimer > 0f)
            conversationCooldownTimer -= Time.deltaTime;

        if (player == null || !agent.isOnNavMesh)
            return;

        FollowPlayer();
        UpdateGreeting();
    }

    private void FollowPlayer()
    {
        repathTimer -= Time.deltaTime;
        if (repathTimer > 0f)
            return;

        repathTimer = repathInterval;
        agent.SetDestination(player.position);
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
    }
}

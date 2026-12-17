using System.Collections;
using UnityEngine;

public sealed class EnemyAgent : MonoBehaviour
{
    [SerializeField] private GameConfig config;
    [SerializeField] private Transform player;
    [SerializeField] private ProjectilePool projectilePool;
    [SerializeField] private Vector3 patrolCenter;
    [SerializeField] private float patrolRadius = 4f;
    [SerializeField] private float detectionRadius = 7f;
    private Vector3 target;
    private float nextShot;

    public void Initialize(GameConfig gameConfig, Transform targetPlayer, ProjectilePool pool, Vector3 center, float radius, float range)
    {
        config = gameConfig; player = targetPlayer; projectilePool = pool;
        patrolCenter = center; patrolRadius = radius; detectionRadius = range;
        PickTarget();
    }
    public void Configure(GameConfig gameConfig, Transform targetPlayer, ProjectilePool pool)
    {
        config = gameConfig;
        player = targetPlayer;
        projectilePool = pool;
        if (patrolCenter == Vector3.zero && transform.position != Vector3.zero)
            patrolCenter = new Vector3(transform.position.x, 0f, transform.position.z);
        if (patrolRadius <= 0f) patrolRadius = config.PatrolRadius;
        if (detectionRadius <= 0f) detectionRadius = patrolRadius;
        PickTarget();
    }
    private void Update()
    {
        if (!GameState.IsPlaying || GameState.IsFinished || player == null) return;
        Vector3 flatTarget = new Vector3(target.x, transform.position.y, target.z);
        transform.position = Vector3.MoveTowards(transform.position, flatTarget, 2f * Time.deltaTime);
        if (Vector3.Distance(transform.position, flatTarget) < 0.15f) PickTarget();
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude <= detectionRadius * detectionRadius)
        {
            if (direction.sqrMagnitude > 0.01f) transform.forward = direction.normalized;
            if (Time.time >= nextShot)
            {
                nextShot = Time.time + config.EnemyFireInterval;
                projectilePool.Fire(transform.position + Vector3.up * 0.65f, player.position + Vector3.up * 0.65f);
            }
        }
    }
    private void PickTarget()
    {
        Vector2 offset = Random.insideUnitCircle * patrolRadius;
        target = patrolCenter + new Vector3(offset.x, 0f, offset.y);
    }
}

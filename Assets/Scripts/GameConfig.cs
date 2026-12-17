using UnityEngine;

[CreateAssetMenu(menuName = "Rescue Game/Game Configuration", fileName = "GameConfig")]
public sealed class GameConfig : ScriptableObject
{
    [Header("Player")]
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField, Min(0.1f)] private float moveSpeed = 7f;
    [SerializeField, Min(0.01f)] private float movementSharpness = 14f;
    [SerializeField, Min(0.1f)] private float dodgeSpeed = 14f;
    [SerializeField, Min(0.05f)] private float dodgeDuration = 0.22f;
    [SerializeField, Min(0f)] private float dodgeCooldown = 1.1f;
    [Header("Combat")]
    [SerializeField, Min(0f)] private float enemyHitDamage = 20f;
    [SerializeField, Min(0.1f)] private float bulletSpeed = 10f;
    [SerializeField, Min(0.1f)] private float enemyFireInterval = 1.1f;
    [SerializeField, Min(0)] private int bulletPoolCount = 24;
    [Header("Rescue")]
    [SerializeField, Min(0)] private int maximumHostages = 10;
    [SerializeField, Min(0.1f)] private float hostageSpacing = 0.9f;
    [SerializeField, Min(0.1f)] private float patrolRadius = 4.5f;

    public float MaxHealth => maxHealth;
    public float MoveSpeed => moveSpeed;
    public float MovementSharpness => movementSharpness;
    public float DodgeSpeed => dodgeSpeed;
    public float DodgeDuration => dodgeDuration;
    public float DodgeCooldown => dodgeCooldown;
    public float EnemyHitDamage => enemyHitDamage;
    public float BulletSpeed => bulletSpeed;
    public float EnemyFireInterval => enemyFireInterval;
    public int BulletPoolCount => bulletPoolCount;
    public int MaximumHostages => maximumHostages;
    public float HostageSpacing => hostageSpacing;
    public float PatrolRadius => patrolRadius;
}

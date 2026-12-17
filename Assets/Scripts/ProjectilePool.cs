using System.Collections.Generic;
using UnityEngine;

public sealed class ProjectilePool : MonoBehaviour
{
    [SerializeField] private GameConfig config;
    [SerializeField] private Material projectileMaterial;
    private readonly Queue<EnemyProjectile> available = new();

    public void Initialize(GameConfig gameConfig)
    {
        config = gameConfig;
        for (int i = 0; i < config.BulletPoolCount; i++)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Pooled Enemy Bullet";
            sphere.transform.localScale = Vector3.one * 0.24f;
            sphere.GetComponent<Renderer>().sharedMaterial = projectileMaterial;
            SphereCollider collider = sphere.GetComponent<SphereCollider>();
            collider.isTrigger = true;
            Rigidbody body = sphere.AddComponent<Rigidbody>();
            body.useGravity = false; body.isKinematic = true;
            EnemyProjectile projectile = sphere.AddComponent<EnemyProjectile>();
            projectile.Initialize(this, config.BulletSpeed, config.EnemyHitDamage);
            sphere.SetActive(false);
            available.Enqueue(projectile);
        }
    }
    public void Fire(Vector3 origin, Vector3 target)
    {
        if (available.Count == 0) return;
        EnemyProjectile projectile = available.Dequeue();
        projectile.Launch(origin, target);
    }
    internal void Return(EnemyProjectile projectile)
    {
        projectile.gameObject.SetActive(false);
        available.Enqueue(projectile);
    }
}

public sealed class EnemyProjectile : MonoBehaviour
{
    private ProjectilePool pool;
    private float speed;
    private float damage;
    private Vector3 direction;
    private float life;
    internal void Initialize(ProjectilePool owner, float velocity, float hitDamage)
    { pool = owner; speed = velocity; damage = hitDamage; }
    internal void Launch(Vector3 origin, Vector3 target)
    {
        transform.position = origin;
        direction = (target - origin).normalized;
        life = 4f;
        gameObject.SetActive(true);
    }
    private void Update()
    {
        transform.position += direction * (speed * Time.deltaTime);
        life -= Time.deltaTime;
        if (life <= 0f) pool.Return(this);
    }
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        PlayerHealth health = other.GetComponent<PlayerHealth>();
        if (health != null) health.TakeDamage(damage);
        pool.Return(this);
    }
}

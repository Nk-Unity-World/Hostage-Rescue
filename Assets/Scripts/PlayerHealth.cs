using UnityEngine;
using UnityEngine.Events;
using System;

public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField] private GameConfig config;
    [SerializeField] private UnityEvent<float, float> onHealthChanged = new();
    private float currentHealth;
    private bool invulnerable;
    public float CurrentHealth => currentHealth;
    public float MaximumHealth => config != null ? config.MaxHealth : 100f;
    public bool IsAlive => currentHealth > 0f;
    public event Action<float, float> HealthChanged;

    public void Initialize(GameConfig gameConfig)
    {
        config = gameConfig;
        currentHealth = config != null ? config.MaxHealth : 100f;
        Publish();
    }

    private void Awake()
    {
        currentHealth = config != null ? config.MaxHealth : 100f;
        Publish();
    }

    public void SetInvulnerable(bool value) => invulnerable = value;

    public void TakeDamage(float amount)
    {
        if (!IsAlive || invulnerable || amount <= 0f) return;
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        Publish();
        if (currentHealth <= 0f) GameEvents.RaiseGameOver();
    }

    private void Publish()
    {
        float max = config != null ? config.MaxHealth : 100f;
        GameEvents.RaiseHealth(currentHealth, max);
        HealthChanged?.Invoke(currentHealth, max);
        onHealthChanged?.Invoke(currentHealth, max);
    }
}

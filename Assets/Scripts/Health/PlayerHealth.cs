using UnityEngine;
using System;
using System.Collections.Generic; 


public class PlayerHealth : MonoBehaviour
{
    #region Variables
    [Header("Health Stats")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float startHealth = 100f;

    [Header("Damage Cooldown")]
    [Tooltip("After taking damage, further damage is ignored for this many seconds (0 = off).")]
    [SerializeField, Min(0f)] private float invulnerabilityDuration = 1f;

    [Header("Regen Stats")]
    [SerializeField] private bool regenEnabled = true;
    [SerializeField] private float regenDelay = 5f;
    [SerializeField] private float regenPerSecond = 3f;

    private float timeSinceDamage;
    private float invulnerableUntil;
    public float MaxHealth => maxHealth;
    public float CurrentHealth { get; private set; }
    public float Normalized => maxHealth > 0f ? CurrentHealth / maxHealth : 0f;
    public bool IsDead => CurrentHealth <= 0f;
    public bool IsFull => CurrentHealth >= maxHealth;
    public bool IsInvulnerable => Time.time < invulnerableUntil;

    public event Action<float, float> OnHealthChanged; // Event for future sound and visual effects
    public event Action<float> OnDamaged;
    public event Action OnDied;
    #endregion

    #region Monobehavior Methods
    private void Awake()
    {
        CurrentHealth = Mathf.Clamp(startHealth, 0f, maxHealth);
    }

    private void Update()
    {
        if (IsDead)
        {
            return;
        }

        timeSinceDamage += Time.deltaTime;

        if (regenEnabled && timeSinceDamage >= regenDelay)
        {
            Heal(regenPerSecond * Time.deltaTime);
        }
    }
    #endregion

    #region API
    public float TakeDamage(float amount)
    {
        // Ignores damage while dead or while the damage cooldown is still running
        if (IsDead || amount <= 0f || IsInvulnerable)
        {
            return 0f;
        }

        float dealt = Mathf.Min(amount, CurrentHealth);
        CurrentHealth -= dealt;
        timeSinceDamage = 0f;

        if (invulnerabilityDuration > 0f)
        {
            invulnerableUntil = Time.time + invulnerabilityDuration;
        }

        OnDamaged?.Invoke(dealt);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0f)
        {
            OnDied?.Invoke();
        }

        return dealt;
    }

    public float Heal(float amount)
    {
        if (IsDead || amount <= 0f)
        {
            return 0f;
        }

        float healed = Mathf.Min(amount, maxHealth - CurrentHealth);
        if (healed <= 0f)
        {
            return 0f;
        }

        CurrentHealth += healed;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        return healed;
    }

    // Void versions for the Inspector's UnityEvent dropdown (it only lists methods that return void)
    public void ApplyDamage(float amount) => TakeDamage(amount);
    public void ApplyHeal(float amount) => Heal(amount);
    #endregion
}

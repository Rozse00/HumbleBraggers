using UnityEngine;

public class WallpaperMan : MonoBehaviour, IInteractable
{
    public enum WallpaperManState { Hidden, Telegraph, Exposed, Dead }

    #region Variables
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private PlayerHealth playerHealth; 
    [SerializeField] private PlayerHealth ownHealth; // WallpaperMan Health, reused PlayerHealth script to save time. Untick regeneration in the editor
    [SerializeField] private Orb orb;
    [SerializeField] private ExorcistAgent exorcist; // Read-only reference for the Wallpaper Man to see what the Exorcist is prioritizing
    [Tooltip("The GameObjects of the agents he can order. Each needs a component implementing IOrderable.")]
    [SerializeField] private GameObject munchkinAgent;
    [SerializeField] private GameObject lurkerAgent;

    [Header("Visuals & Audio")]
    [SerializeField] private GameObject visual;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip telegraphCue;
    [SerializeField] private AudioClip appearCue;

    [Header("Wall Positions")]
    [SerializeField] private Transform[] wallPoints; // Empty objects placed on walls where he can emerge. Rotate them so his sprite faces into the room.

    [Header("Timing")]
    [SerializeField] private float initialDelay = 20f;    // calm period at the start of the game
    [SerializeField] private float decisionInterval = 4f;
    [SerializeField] private float appearCooldown = 20f;  // between his own appearances
    [SerializeField] private float orderCooldown = 12f;   // between orders to subordinates
    [SerializeField] private float telegraphTime = 2f;    // warning sound before he emerges
    [SerializeField] private float exposedDuration = 10f;
    [SerializeField] private float hitRetreatDelay = 1.5f; // When the player hits him, he leaves after at most this many seconds.

    [Header("Attacks")]
    [SerializeField] private float drainPerSecond = 3f;
    [SerializeField] private float attackRange = 3f;
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float attackInterval = 2f;
    [SerializeField] private float firstAttackDelay = 1f; // Wind-up time before first strike

    [Header("Taking Damage")]
    [SerializeField] private float damagePerHit = 20f;

    [Header("Decisions")]
    [SerializeField, Range(0f, 1f)] private float minUtility = 0.25f;
    [SerializeField] private float jitter = 2f; // Randomness when choosing a wall position.
    [SerializeField] private bool logDecisions = true;

    public WallpaperManState State { get; private set; } = WallpaperManState.Hidden;

    // Performance measures
    public float TotalOrbDrained { get; private set; }
    public float TotalDamageToPlayer { get; private set; }
    public int Appearances { get; private set; }

    private IOrderable munchkinOrders;
    private IOrderable lurkerOrders;
    private Transform currentPoint;
    private Transform lastPoint;

    private float decisionTimer;
    private float appearCooldownTimer;
    private float orderCooldownTimer;
    private float stateTimer;
    private float attackTimer;
    #endregion

    #region Monobehavior Methods
    private void Awake()
    {
        if (ownHealth == null) ownHealth = GetComponent<PlayerHealth>();

        if (munchkinAgent != null) munchkinOrders = munchkinAgent.GetComponent<IOrderable>();
        if (lurkerAgent != null) lurkerOrders = lurkerAgent.GetComponent<IOrderable>();
        if (munchkinAgent != null && munchkinOrders == null)
            Debug.LogWarning("[WallpaperMan] The Munchkin object has no IOrderable component.", this);
        if (lurkerAgent != null && lurkerOrders == null)
            Debug.LogWarning("[WallpaperMan] The Lurker object has no IOrderable component.", this);

        if (visual != null) visual.SetActive(false);

        appearCooldownTimer = initialDelay;
        orderCooldownTimer = initialDelay;
        decisionTimer = decisionInterval;
    }

    private void OnEnable()
    {
        if (ownHealth != null) ownHealth.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        if (ownHealth != null) ownHealth.OnDied -= HandleDied;
    }

    private void Update()
    {
        switch (State)
        {
            case WallpaperManState.Hidden: TickHidden(); break;
            case WallpaperManState.Telegraph: TickTelegraph(); break;
            case WallpaperManState.Exposed: TickExposed(); break;
        }
    }
    #endregion

    #region State Ticks
    private void TickHidden()
    {
        appearCooldownTimer -= Time.deltaTime;
        orderCooldownTimer -= Time.deltaTime;
        decisionTimer -= Time.deltaTime;

        if (decisionTimer > 0f) return;

        decisionTimer = decisionInterval;
        Decide();
    }

    private void TickTelegraph()
    {
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f) Emerge();
    }

    private void TickExposed()
    {
        stateTimer -= Time.deltaTime;

        // ACTUATOR: Drain the orb while exposed
        if (orb != null)
        {
            TotalOrbDrained += orb.Drain(drainPerSecond * Time.deltaTime);
        }

        // ACTUATOR: Strike the player if they come close
        bool playerInRange = player != null && playerHealth != null && FlatDistance(player.position, transform.position) <= attackRange;

        if (playerInRange)
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f)
            {
                attackTimer = attackInterval;
                TotalDamageToPlayer += playerHealth.TakeDamage(attackDamage);
            }
        }
        else
        {
            attackTimer = firstAttackDelay; // wind-up restarts when the player backs off
        }

        if (stateTimer <= 0f) Retreat();
    }
    #endregion

    #region Decision Making (utility)
    private void Decide()
    {
        // SENSORS
        float orbFraction = (orb != null && orb.MaxEnergy > 0f) ? orb.Energy / orb.MaxEnergy : 0f;
        float playerHp = playerHealth != null ? playerHealth.Normalized : 1f;
        float ownHp = ownHealth != null ? ownHealth.Normalized : 1f;
        float exorcistBusy = (exorcist != null && exorcist.Target != null) ? 1f : 0f;

        bool canAppear = appearCooldownTimer <= 0f && wallPoints != null && wallPoints.Length > 0;
        bool canOrder = orderCooldownTimer <= 0f;
        bool munchkinReady = canOrder && munchkinOrders != null && munchkinOrders.CanReceiveOrder;
        bool lurkerReady = canOrder && lurkerOrders != null && lurkerOrders.CanReceiveOrder;

        // UTILITY of each action (0 = not possible or pointless, 1 = ideal)
        //  Appear himself : worth more while the orb has energy to drain and he is healthy
        //  Order Munchkin : worth more with a full orb and when the Exorcist is already busy
        //  Order Lurker   : worth more as the player gets weaker and as the orb runs low
        float uAppear = canAppear ? 0.6f * orbFraction + 0.4f * ownHp : 0f;
        float uMunchkin = munchkinReady ? 0.5f * orbFraction + 0.5f * exorcistBusy : 0f;
        float uLurker = lurkerReady ? 0.2f + 0.4f * (1f - playerHp) + 0.4f * (1f - orbFraction) : 0f;

        float best = Mathf.Max(uAppear, Mathf.Max(uMunchkin, uLurker));
        if (best < minUtility) return;

        if (best == uAppear)
        {
            Transform point = PickWallPoint();
            if (point == null) return;

            if (logDecisions) Debug.Log($"[WallpaperMan] Appear (utility {uAppear:F2})");
            BeginTelegraph(point);
        }
        else if (best == uMunchkin)
        {
            if (munchkinOrders.ReceiveOrder(Mathf.Clamp01(uMunchkin)))
            {
                orderCooldownTimer = orderCooldown;
                if (logDecisions) Debug.Log($"[WallpaperMan] Ordered the Munchkin (utility {uMunchkin:F2})");
            }
        }
        else
        {
            if (lurkerOrders.ReceiveOrder(Mathf.Clamp01(uLurker)))
            {
                orderCooldownTimer = orderCooldown;
                if (logDecisions) Debug.Log($"[WallpaperMan] Ordered the Lurker (utility {uLurker:F2})");
            }
        }
    }

    // Healthy player: emerge far away and drain safely. Weak player: emerge close and go for the kill.
    private Transform PickWallPoint()
    {
        if (wallPoints == null || wallPoints.Length == 0 || player == null) return null;

        float aggression = playerHealth != null ? 1f - playerHealth.Normalized : 0f;

        Transform best = null;
        float bestScore = float.NegativeInfinity;

        foreach (Transform point in wallPoints)
        {
            if (point == null || point == lastPoint) continue;

            float distance = FlatDistance(player.position, point.position);
            float score = Mathf.Lerp(distance, -distance, aggression) + jitter * Random.value;

            if (score > bestScore)
            {
                bestScore = score;
                best = point;
            }
        }

        // If the only point is the one he just used, use it anyway
        return best != null ? best : lastPoint;
    }
    #endregion

    #region State Transitions
    private void BeginTelegraph(Transform point)
    {
        currentPoint = point;
        transform.SetPositionAndRotation(point.position, point.rotation);

        State = WallpaperManState.Telegraph;
        stateTimer = telegraphTime;

        if (audioSource != null && telegraphCue != null) audioSource.PlayOneShot(telegraphCue);
    }

    private void Emerge()
    {
        State = WallpaperManState.Exposed;
        stateTimer = exposedDuration;
        attackTimer = firstAttackDelay;
        Appearances++;

        if (visual != null) visual.SetActive(true);
        if (audioSource != null && appearCue != null) audioSource.PlayOneShot(appearCue);
    }

    private void Retreat()
    {
        if (visual != null) visual.SetActive(false);

        lastPoint = currentPoint;
        State = WallpaperManState.Hidden;
        appearCooldownTimer = appearCooldown;
        decisionTimer = decisionInterval;
    }

    private void HandleDied()
    {
        State = WallpaperManState.Dead;
        if (visual != null) visual.SetActive(false);
        // GameManager listens to the same health's OnDied and shows the win screen.
    }
    #endregion

    #region IInteractable (the player hits him with Interact)
    public string InteractionPrompt => "Attack";

    public bool CanInteract(GameObject interactor)
    {
        return State == WallpaperManState.Exposed && ownHealth != null && !ownHealth.IsDead;
    }

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor)) return;

        float dealt = ownHealth.TakeDamage(damagePerHit);

        // A solid hit sends him back into the wall sooner
        if (dealt > 0f) stateTimer = Mathf.Min(stateTimer, hitRetreatDelay);
    }
    #endregion

    #region Helpers
    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }
    #endregion
}

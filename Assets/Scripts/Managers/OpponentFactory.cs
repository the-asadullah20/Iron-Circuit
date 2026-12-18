using UnityEngine;
using IronCircuit.Audio;
using IronCircuit.Effects;

/// <summary>
/// Factory Pattern: Creates fully configured opponent GameObjects from OpponentData ScriptableObjects.
/// Eliminates manual Inspector wiring — just pass the data and spawn position.
/// </summary>
public static class OpponentFactory
{
    /// <summary>
    /// Creates a complete opponent fighter GameObject with all required components.
    /// Uses data from OpponentData ScriptableObject to configure stats, visuals, and AI.
    /// </summary>
    /// <param name="data">The ScriptableObject containing opponent stats and identity.</param>
    /// <param name="spawnPosition">World position to spawn the opponent at.</param>
    /// <param name="sprite">Optional pre-loaded sprite. If null, uses data.portrait.</param>
    /// <returns>A fully configured opponent GameObject ready for combat.</returns>
    public static GameObject CreateOpponent(OpponentData data, Vector3 spawnPosition, Sprite sprite = null)
    {
        if (data == null)
        {
            Debug.LogError("OpponentFactory: Cannot create opponent — OpponentData is null!");
            return null;
        }

        // 1. Create root GameObject
        GameObject enemy = new GameObject(data.opponentName);
        enemy.tag = "Enemy";
        enemy.transform.position = spawnPosition;
        enemy.transform.localScale = new Vector3(1.6f, 1.6f, 1f);

        // 2. Visual Layer — SpriteRenderer
        var sr = enemy.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : data.portrait;
        sr.color = Color.white;
        sr.sortingOrder = 5;

        // 3. Physics Layer — Rigidbody2D + Collider
        var rb = enemy.AddComponent<Rigidbody2D>();
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.gravityScale = 3f;

        var col = enemy.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.2f, 1.8f);
        col.offset = new Vector2(0f, 0.9f);

        // 4. Combat Layer — HealthSystem (configured from OpponentData)
        var health = enemy.AddComponent<HealthSystem>();
        health.maxHealth = data.maxHealth;

        // 5. AI Layer — EnemyAIController (configured from OpponentData)
        var ai = enemy.AddComponent<EnemyAIController>();
        ai.opponentData = data;

        // 6. Tell System (telegraph warning before special attacks)
        enemy.AddComponent<EnemyTellSystem>();

        // 7. Visual Feedback — Hit Flash
        enemy.AddComponent<HitFlash>();

        // 8. Attack Hitbox (child object)
        CreateHitboxChild(enemy, data);

        Debug.Log($"OpponentFactory: Created '{data.opponentName}' at {spawnPosition} | HP: {data.maxHealth} | Speed: {data.moveSpeed} | Aggro: {data.aggression}");

        return enemy;
    }

    /// <summary>
    /// Creates the attack hitbox as a child of the opponent.
    /// Hitbox is positioned opposite to the player (left side by default).
    /// </summary>
    private static void CreateHitboxChild(GameObject parent, OpponentData data)
    {
        GameObject hitboxObj = new GameObject("AttackHitbox");
        hitboxObj.transform.SetParent(parent.transform);
        hitboxObj.transform.localPosition = new Vector3(-1.1f, 0.9f, 0);

        var hitCol = hitboxObj.AddComponent<BoxCollider2D>();
        hitCol.isTrigger = true;
        hitCol.size = new Vector2(1.5f, 1.5f);

        var hitbox = hitboxObj.AddComponent<AttackHitbox>();
        hitbox.lightDamage = data.lightDamage;
        hitbox.heavyDamage = data.heavyDamage;
        hitbox.specialDamage = data.specialDamage;
    }

    /// <summary>
    /// Convenience method: Creates the player character (Kade Ferris).
    /// </summary>
    public static GameObject CreatePlayer(Vector3 spawnPosition, Sprite sprite = null)
    {
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = spawnPosition;
        player.transform.localScale = new Vector3(1.5f, 1.5f, 1f);

        var sr = player.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = Color.white;
        sr.sortingOrder = 5;

        var rb = player.AddComponent<Rigidbody2D>();
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.gravityScale = 3f;

        var col = player.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1f, 1.8f);
        col.offset = new Vector2(0f, 0.9f);

        player.AddComponent<HealthSystem>();
        player.AddComponent<ComboManager>();
        player.AddComponent<OverclockMeter>();
        player.AddComponent<PlayerController>();
        player.AddComponent<HitFlash>();

        // Player Hitbox Child
        GameObject hitboxObj = new GameObject("AttackHitbox");
        hitboxObj.transform.SetParent(player.transform);
        hitboxObj.transform.localPosition = new Vector3(1.1f, 0.9f, 0);

        var hitCol = hitboxObj.AddComponent<BoxCollider2D>();
        hitCol.isTrigger = true;
        hitCol.size = new Vector2(1.5f, 1.5f);

        hitboxObj.AddComponent<AttackHitbox>();

        return player;
    }
}

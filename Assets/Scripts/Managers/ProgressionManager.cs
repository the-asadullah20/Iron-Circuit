using UnityEngine;

/// <summary>
/// Singleton manager that handles game progression and unlocks for the player character.
/// </summary>
public class ProgressionManager : MonoBehaviour
{
    public static ProgressionManager Instance { get; private set; }

    [Header("Unlock States")]
    public bool hasDashAttackUnlocked;
    public bool hasParryUnlocked;
    public bool hasExtendedBurstUnlocked;
    public bool hasExtendedComboUnlocked;

    private const string UNLOCKS_KEY = "CampaignUnlocks";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Applies unlocks based on the recently defeated opponent index.
    /// </summary>
    public void ApplyUnlocks(int defeatedOpponentIndex, PlayerController player, ComboManager combo, OverclockMeter overclock)
    {
        switch (defeatedOpponentIndex)
        {
            case 0: // Rourke
                hasDashAttackUnlocked = true;
                if (player != null) player.hasDashAttack = true;
                break;
            case 1: // Calder
                hasParryUnlocked = true;
                if (player != null) player.parryWindow = 0.25f;
                break;
            case 2: // Brandt
                hasExtendedBurstUnlocked = true;
                if (overclock != null) overclock.burstDuration = 6f;
                break;
            case 3: // Osei
                hasExtendedComboUnlocked = true;
                if (combo != null) combo.maxComboCount = 4;
                break;
        }

        SaveUnlocks();
    }

    /// <summary>
    /// Reapplies all previously unlocked features (useful when continuing a game).
    /// </summary>
    public void ApplyAllUnlocks(PlayerController player, ComboManager combo, OverclockMeter overclock)
    {
        LoadUnlocks();
        
        if (hasDashAttackUnlocked && player != null) player.hasDashAttack = true;
        if (hasParryUnlocked && player != null) player.parryWindow = 0.25f;
        if (hasExtendedBurstUnlocked && overclock != null) overclock.burstDuration = 6f;
        if (hasExtendedComboUnlocked && combo != null) combo.maxComboCount = 4;
    }

    private void SaveUnlocks()
    {
        int state = 0;
        if (hasDashAttackUnlocked) state |= 1 << 0;
        if (hasParryUnlocked) state |= 1 << 1;
        if (hasExtendedBurstUnlocked) state |= 1 << 2;
        if (hasExtendedComboUnlocked) state |= 1 << 3;

        PlayerPrefs.SetInt(UNLOCKS_KEY, state);
        PlayerPrefs.Save();
    }

    private void LoadUnlocks()
    {
        int state = PlayerPrefs.GetInt(UNLOCKS_KEY, 0);

        hasDashAttackUnlocked = (state & (1 << 0)) != 0;
        hasParryUnlocked = (state & (1 << 1)) != 0;
        hasExtendedBurstUnlocked = (state & (1 << 2)) != 0;
        hasExtendedComboUnlocked = (state & (1 << 3)) != 0;
    }
}

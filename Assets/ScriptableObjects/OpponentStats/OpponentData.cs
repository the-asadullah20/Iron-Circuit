using UnityEngine;

[CreateAssetMenu(fileName = "New Opponent", menuName = "IronCircuit/Opponent Data")]
public class OpponentData : ScriptableObject
{
    [Header("Identity")]
    public string opponentName;
    public Sprite portrait;
    public Color characterColor = Color.white;
    public string arenaSceneName;

    [Header("Base Stats")]
    public float maxHealth = 100f;
    public float moveSpeed = 3f;
    [Range(0f, 1f)]
    public float aggression = 0.5f;

    [Header("Combat Stats")]
    public float lightDamage = 5f;
    public float heavyDamage = 12f;
    public float specialDamage = 20f;
    public float tellDuration = 1.2f;
    public string specialAttackType;

    [Header("Notes")]
    [TextArea(3, 10)]
    public string description;
}

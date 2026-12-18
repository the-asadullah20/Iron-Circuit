using UnityEngine;

/// <summary>
/// Trauma-based camera shake. Hits add trauma; the offset is trauma squared and
/// sampled from smooth sines, so small hits barely move and the shake always ends.
/// The offset is applied by the fight camera. It never moves a fighter's body.
/// </summary>
public class ScreenShake : MonoBehaviour
{
    public static ScreenShake Instance { get; private set; }
    public static Vector3 CurrentShakeOffset = Vector3.zero;

    /// <summary>0 hides shake, 1 is the full tuned amount. Settings writes this.</summary>
    public static float UserScale = 0.65f;

    const float DecayPerSecond = 1.35f;
    const float MaxOffsetX = 0.16f;
    const float MaxOffsetY = 0.07f;

    float _trauma;
    float _time;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(this);
    }

    void Update()
    {
        if (_trauma <= 0f)
        {
            CurrentShakeOffset = Vector3.zero;
            return;
        }

        float dt = Time.unscaledDeltaTime;
        _trauma = Mathf.Max(0f, _trauma - DecayPerSecond * dt);
        _time += dt * 28f;
        float punch = _trauma * _trauma * Mathf.Clamp01(UserScale);
        float x = (Mathf.Sin(_time * 1.7f) * 0.65f + Mathf.Sin(_time * 3.1f + 1.3f) * 0.35f) * MaxOffsetX * punch;
        float y = (Mathf.Sin(_time * 2.3f + 0.6f) * 0.6f + Mathf.Sin(_time * 1.1f) * 0.4f) * MaxOffsetY * punch;
        CurrentShakeOffset = new Vector3(x, y, 0f);
    }

    public void AddTrauma(float amount)
    {
        _trauma = Mathf.Clamp01(_trauma + amount);
    }

    public void Shake(float duration, float magnitude)
    {
        AddTrauma(Mathf.Clamp(magnitude * 3.4f, 0.04f, 0.85f));
    }

    public void ShakeLight() => AddTrauma(0.18f);
    public void ShakeHeavy() => AddTrauma(0.42f);
    public void ShakeSlam() => AddTrauma(0.7f);
    public void ShakeKO() => AddTrauma(0.9f);
}

using System.Collections;
using UnityEngine;

/// <summary>
/// Brief hit freeze. The timer is real-time, so it still ends while time is slowed.
/// A newer hit owns the restore, and a paused game (time scale at 0) is left paused.
/// </summary>
public class HitStop : MonoBehaviour
{
    static HitStop _instance;
    int _generation;

    void Awake()
    {
        if (_instance == null) _instance = this;
        else Destroy(this);
    }

    public static void DoHitStop(float duration)
    {
        if (_instance == null) return;
        _instance.StartCoroutine(_instance.Freeze(duration));
    }

    public static void LightHit() => DoHitStop(0.045f);
    public static void HeavyHit() => DoHitStop(0.08f);
    public static void CritHit() => DoHitStop(0.11f);
    public static void KOHit() => DoHitStop(0.16f);

    IEnumerator Freeze(float duration)
    {
        int id = ++_generation;
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(duration);
        if (id == _generation && Time.timeScale > 0.01f && Time.timeScale < 0.5f)
            Time.timeScale = 1f;
    }
}

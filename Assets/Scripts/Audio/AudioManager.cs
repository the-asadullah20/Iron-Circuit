using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using IronCircuit.Audio;

/// <summary>
/// Singleton Audio Manager that handles all music and SFX playback.
/// Uses string keys to trigger predefined sound clips.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [System.Serializable]
    public class SoundClip
    {
        public string name;
        public AudioClip clip;
        [Range(0, 1)] public float volume = 1f;
    }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource _musicSource;
    [SerializeField] private AudioSource _sfxSource;

    [Header("Libraries")]
    [SerializeField] private SoundClip[] _musicTracks;
    [SerializeField] private SoundClip[] _sfxClips;

    // Fast lookup dictionaries
    private Dictionary<string, SoundClip> _sfxDict;
    private Dictionary<string, SoundClip> _musicDict;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeDictionaries();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializeDictionaries()
    {
        _sfxDict = new Dictionary<string, SoundClip>();
        foreach (var sc in _sfxClips)
        {
            if (!_sfxDict.ContainsKey(sc.name))
                _sfxDict.Add(sc.name, sc);
        }

        _musicDict = new Dictionary<string, SoundClip>();
        foreach (var mt in _musicTracks)
        {
            if (!_musicDict.ContainsKey(mt.name))
                _musicDict.Add(mt.name, mt);
        }
    }

    /// <summary>
    /// Plays a sound effect once.
    /// </summary>
    /// <param name="name">Name of the SFX clip (e.g. 'hit_light').</param>
    public void PlaySFX(string name)
    {
        if (_sfxDict != null && _sfxDict.TryGetValue(name, out SoundClip sc))
        {
            if (_sfxSource != null && sc.clip != null) _sfxSource.PlayOneShot(sc.clip, sc.volume);
        }
        else
        {
            // Procedural Audio Fallback
            string lower = name.ToLower();
            if (lower.Contains("heavy")) ProceduralAudio.PlayHeavyPunch();
            else if (lower.Contains("hit") || lower.Contains("punch") || lower.Contains("attack")) ProceduralAudio.PlayLightPunch();
            else if (lower.Contains("whoosh") || lower.Contains("swing")) ProceduralAudio.PlayWhoosh();
            else if (lower.Contains("dash")) ProceduralAudio.PlayDash();
            else if (lower.Contains("block") || lower.Contains("parry")) ProceduralAudio.PlayBlock();
            else if (lower.Contains("ko")) ProceduralAudio.PlayKO();
            else ProceduralAudio.PlayLightPunch();
        }
    }

    /// <summary>
    /// Crossfades into a new music track.
    /// </summary>
    /// <param name="name">Name of the music track.</param>
    public void PlayMusic(string name)
    {
        if (_musicDict != null && _musicDict.TryGetValue(name, out SoundClip sc))
        {
            if (_musicSource.clip == sc.clip) return; // Already playing
            StartCoroutine(CrossfadeMusicRoutine(sc));
        }
        else
        {
            ProceduralAudio.Instance?.PlayBGM();
        }
    }

    /// <summary>
    /// Fades out current music and stops it.
    /// </summary>
    public void StopMusic()
    {
        StartCoroutine(FadeOutMusicRoutine(1f));
    }

    public void SetMusicVolume(float volume)
    {
        _musicSource.volume = Mathf.Clamp01(volume);
    }

    public void SetSFXVolume(float volume)
    {
        _sfxSource.volume = Mathf.Clamp01(volume);
    }

    private IEnumerator CrossfadeMusicRoutine(SoundClip newTrack, float duration = 1f)
    {
        // Fade out
        if (_musicSource.isPlaying)
        {
            yield return StartCoroutine(FadeOutMusicRoutine(duration / 2f));
        }

        // Fade in new track
        _musicSource.clip = newTrack.clip;
        _musicSource.Play();

        float t = 0;
        while (t < duration / 2f)
        {
            t += Time.deltaTime;
            _musicSource.volume = Mathf.Lerp(0f, newTrack.volume, t / (duration / 2f));
            yield return null;
        }
        _musicSource.volume = newTrack.volume;
    }

    private IEnumerator FadeOutMusicRoutine(float duration)
    {
        float startVolume = _musicSource.volume;
        float t = 0;

        while (t < duration)
        {
            t += Time.deltaTime;
            _musicSource.volume = Mathf.Lerp(startVolume, 0f, t / duration);
            yield return null;
        }

        _musicSource.Stop();
        _musicSource.volume = startVolume; // reset for next play
    }
}

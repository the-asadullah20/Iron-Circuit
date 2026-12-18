using System.Collections;
using UnityEngine;

namespace IronCircuit.Audio
{
    /// <summary>
    /// Generates high-quality procedural 16-bit PCM audio waveforms at runtime.
    /// Features:
    /// 1. Unique Stage-Specific BGM for every single arena (Scrap Ring, Catwalks, Furnace Deck, Overseer's Ring)
    /// 2. Attack-Specific Musical Stingers and SFX (Normal Punch, Heavy Strike, Kick, Critical Hit, Special Burst)
    /// 3. Zero external file dependencies — 100% standalone and reliable across Windows, WebGL, and Editor.
    /// </summary>
    public class ProceduralAudio : MonoBehaviour
    {
        public static ProceduralAudio Instance { get; private set; }

        private AudioSource _sfxSource;
        private AudioSource _stingerSource;
        private AudioSource _musicSource;

        // Core SFX
        private AudioClip _lightPunchClip;
        private AudioClip _heavyPunchClip;
        private AudioClip _boneCrushClip;
        private AudioClip _kickClip;
        private AudioClip _grappleClip;
        private AudioClip _groundSlamClip;
        private AudioClip _dizzyStarsClip;
        private AudioClip _whooshClip;
        private AudioClip _dashClip;
        private AudioClip _blockClip;
        private AudioClip _gongClip;
        private AudioClip _koClip;
        private AudioClip _lightningClip;
        private AudioClip _swordSlashClip;
        private AudioClip _footstepClip;
        private AudioClip _clashClip;
        private AudioClip _parryClip;

        private AudioSource[] _oneShots;
        private int _oneShotCursor;
        private float _musicSlider = 0.7f;
        private float _sfxGain = 0.81f;
        private float _duck = 1f;

        // Battle Cries (Procedural Voice Roar Synthesis)
        private AudioClip _battleCryKadeClip;
        private AudioClip _battleCryRourkeClip;
        private AudioClip _battleCryCalderClip;
        private AudioClip _battleCryBrandtClip;
        private AudioClip _battleCrySableClip;

        // Stage-Specific BGM Tracks
        private AudioClip _bgmScrapRing;
        private AudioClip _bgmCatwalks;
        private AudioClip _bgmFurnaceDeck;
        private AudioClip _bgmOverseersRing;
        private string _currentTrackKey = "";

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeAudioSources();
                GenerateClips();
                SetMusicVolume(IronCircuit.Save.CampaignSave.Data.music);
                SetSfxVolume(IronCircuit.Save.CampaignSave.Data.sfx);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializeAudioSources()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.volume = 0.95f;

            _stingerSource = gameObject.AddComponent<AudioSource>();
            _stingerSource.playOnAwake = false;
            _stingerSource.volume = 0.85f;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.volume = 0.55f;

            _oneShots = new AudioSource[4];
            for (int i = 0; i < _oneShots.Length; i++)
            {
                _oneShots[i] = gameObject.AddComponent<AudioSource>();
                _oneShots[i].playOnAwake = false;
            }
        }

        private void GenerateClips()
        {
            // Visceral Heavy Combat SFX (Tekken-grade crunch and impact)
            _lightPunchClip = CreatePunchClip(0.14f, 135f, 55f, 0.35f);
            _heavyPunchClip = CreateHeavyBoomClip(0.28f, 110f, 40f);
            _boneCrushClip = CreateBoneCrushClip(0.22f);
            _kickClip = CreateKickClip(0.18f);
            _grappleClip = CreateGrappleClip(0.18f);
            _groundSlamClip = CreateGroundSlamClip(0.50f);
            _dizzyStarsClip = CreateDizzyStarsClip(1.4f);

            _whooshClip = CreateWhooshClip(0.14f, 650f, 160f);
            _dashClip = CreateDashClip(0.22f);
            _blockClip = CreateBlockClip(0.26f, 1300f);
            _gongClip = CreateGongClip(2.0f, 130f);
            _koClip = CreateKOClip(1.5f);
            _lightningClip = CreateLightningClip(0.26f);
            _swordSlashClip = CreateSwordSlashClip(0.20f);
            _footstepClip = CreateFootstepClip();
            _clashClip = CreateClashClip();
            _parryClip = CreateParryClip();

            // Procedural Fighter Vocal Battle Cries
            _battleCryKadeClip = CreateBattleCryClip(220f, 750f, 1300f, 0.25f, 0.85f, "Voice_Kade");
            _battleCryRourkeClip = CreateBattleCryClip(95f, 500f, 900f, 0.45f, 1.10f, "Voice_Rourke");
            _battleCryCalderClip = CreateBattleCryClip(320f, 900f, 1800f, 0.15f, 0.75f, "Voice_Calder");
            _battleCryBrandtClip = CreateBattleCryClip(110f, 550f, 1050f, 0.50f, 1.05f, "Voice_Brandt");
            _battleCrySableClip = CreateBattleCryClip(190f, 650f, 1400f, 0.20f, 0.80f, "Voice_Sable");

            // 4 Distinct Stage BGM Tracks
            _bgmScrapRing = CreateScrapRingBGM(16f, 134f);
            _bgmCatwalks = CreateCatwalksBGM(16f, 120f);
            _bgmFurnaceDeck = CreateFurnaceDeckBGM(16f, 142f);
            _bgmOverseersRing = CreateOverseersRingBGM(16f, 126f);
        }

        // ==========================================
        // PUBLIC PLAYBACK METHODS (Pure Heavy Impact, NO Synthesizer Beeps)
        // ==========================================

        public static void PlayLightPunch() => Instance?.PlaySFX(Instance._lightPunchClip, 0.85f);
        public static void PlayHeavyPunch() => Instance?.PlaySFX(Instance._heavyPunchClip, 1.0f);
        public static void PlayWhoosh() => Instance?.PlaySFX(Instance._whooshClip, 0.65f);
        public static void PlayDash() => Instance?.PlaySFX(Instance._dashClip, 0.75f);
        public static void PlayBlock() => Instance?.PlaySFX(Instance._blockClip, 0.95f);
        public static void PlayGong() => Instance?.PlaySFX(Instance._gongClip, 1.0f);
        public static void PlayKO() => Instance?.PlaySFX(Instance._koClip, 1.0f);
        public static void PlayLightning() => Instance?.PlaySFX(Instance._lightningClip, 0.95f);
        public static void PlaySwordSlash() => Instance?.PlaySFX(Instance._swordSlashClip, 0.9f);
        public static void PlayFootstep(float volume = 1f) => Instance?.PlayVaried(Instance._footstepClip, 0.28f * volume, 0.08f);
        public static void PlaySwordClash() => Instance?.PlayClash(Instance._clashClip, 0.72f);
        public static void PlayParry() => Instance?.PlayClash(Instance._parryClip, 0.8f);

        public static void SetMusicVolume(float slider01)
        {
            if (Instance == null) return;
            Instance._musicSlider = Mathf.Clamp01(slider01);
            Instance.ApplyMusicVolume();
        }

        public static void SetSfxVolume(float slider01)
        {
            if (Instance == null) return;
            float gain = Mathf.Clamp01(slider01);
            Instance._sfxGain = gain * gain;
        }

        public static void PlayBattleCry(string fighterName)
        {
            if (Instance == null) return;
            string key = fighterName != null ? fighterName.ToUpper() : "";
            if (key.Contains("ROURKE"))
                Instance.PlaySFX(Instance._battleCryRourkeClip, 1.0f);
            else if (key.Contains("CALDER"))
                Instance.PlaySFX(Instance._battleCryCalderClip, 0.95f);
            else if (key.Contains("BRANDT"))
                Instance.PlaySFX(Instance._battleCryBrandtClip, 1.0f);
            else if (key.Contains("SABLE"))
                Instance.PlaySFX(Instance._battleCrySableClip, 0.95f);
            else
                Instance.PlaySFX(Instance._battleCryKadeClip, 1.0f);
        }

        /// <summary>
        /// Visceral katana slash + knuckle punch.
        /// </summary>
        public static void PlayLightAttackAudio()
        {
            if (Instance == null) return;
            Instance.PlaySFX(Instance._swordSlashClip, 0.85f);
            Instance.PlaySFX(Instance._lightPunchClip, 0.75f);
        }

        /// <summary>
        /// Massive sub-bass ground punch + bone crush + sword cleave.
        /// </summary>
        public static void PlayHeavyAttackAudio()
        {
            if (Instance == null) return;
            Instance.PlaySFX(Instance._heavyPunchClip, 1.0f);
            Instance.PlaySFX(Instance._boneCrushClip, 0.95f);
            Instance.PlaySFX(Instance._swordSlashClip, 0.85f);
        }

        /// <summary>
        /// Fast aerodynamic whip whoosh + martial arts rib-crack.
        /// </summary>
        public static void PlayKickAttackAudio()
        {
            if (Instance == null) return;
            Instance.PlaySFX(Instance._kickClip, 0.95f);
            Instance.PlaySFX(Instance._whooshClip, 0.8f);
        }

        /// <summary>
        /// Critical counter hit: Double heavy impact + lightning detonation.
        /// </summary>
        public static void PlayCriticalAttackAudio()
        {
            if (Instance == null) return;
            Instance.PlaySFX(Instance._heavyPunchClip, 1.0f);
            Instance.PlaySFX(Instance._boneCrushClip, 1.0f);
            Instance.PlaySFX(Instance._lightningClip, 0.9f);
        }

        /// <summary>
        /// Tekken Grapple Latch sound.
        /// </summary>
        public static void PlayGrappleLatchAudio()
        {
            if (Instance == null) return;
            Instance.PlaySFX(Instance._grappleClip, 1.0f);
            Instance.PlaySFX(Instance._lightPunchClip, 0.7f);
        }

        /// <summary>
        /// Earth-shattering ground slam when opponent crashes onto the concrete deck.
        /// </summary>
        public static void PlayGroundSlamAudio()
        {
            if (Instance == null) return;
            Instance.PlaySFX(Instance._groundSlamClip, 1.0f);
            Instance.PlaySFX(Instance._boneCrushClip, 0.95f);
        }

        /// <summary>
        /// Sparkling anime stars chime ringing above the head during stun.
        /// </summary>
        public static void PlayDizzyStarsAudio()
        {
            if (Instance == null) return;
            Instance.PlaySFX(Instance._dizzyStarsClip, 0.80f);
        }

        public void PlaySFX(AudioClip clip, float vol = 1f)
        {
            PlayVaried(clip, vol, 0.025f);
        }

        void PlayVaried(AudioClip clip, float vol, float jitter)
        {
            if (clip == null) return;
            AudioSource source = _oneShots != null && _oneShots.Length > 0
                ? _oneShots[_oneShotCursor++ % _oneShots.Length]
                : _sfxSource;
            if (source == null) return;
            source.pitch = 1f + Random.Range(-jitter, jitter);
            source.PlayOneShot(clip, vol * _sfxGain);
        }

        void PlayClash(AudioClip clip, float vol)
        {
            PlayVaried(clip, vol, 0.04f);
            if (_duckRoutine != null) StopCoroutine(_duckRoutine);
            _duckRoutine = StartCoroutine(DuckMusic());
        }

        Coroutine _duckRoutine;

        void ApplyMusicVolume()
        {
            if (_musicSource == null) return;
            float gain = _musicSlider * _musicSlider;
            _musicSource.volume = gain * 0.55f * _duck;
        }

        IEnumerator DuckMusic()
        {
            _duck = 0.72f;
            ApplyMusicVolume();
            yield return new WaitForSecondsRealtime(0.18f);
            _duck = 1f;
            ApplyMusicVolume();
            _duckRoutine = null;
        }

        AudioClip CreateFootstepClip()
        {
            return CreateNoiseBurst(0.07f, 90f, 180f, 0.55f, "SFX_Footstep");
        }

        AudioClip CreateClashClip()
        {
            return CreateNoiseBurst(0.12f, 900f, 2200f, 0.35f, "SFX_Clash");
        }

        AudioClip CreateParryClip()
        {
            return CreateNoiseBurst(0.09f, 1400f, 2600f, 0.25f, "SFX_Parry");
        }

        AudioClip CreateNoiseBurst(float duration, float startFreq, float endFreq, float noiseAmount, string name)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];
            float phase = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float env = Mathf.Exp(-t * 10f);
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float tone = Mathf.Sin(phase);
                float noise = (Random.value * 2f - 1f) * noiseAmount;
                samples[i] = Mathf.Clamp((tone * (1f - noiseAmount) + noise) * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Guaranteed stage-based music playback. Switches instantly per stage!
        /// </summary>
        public static void PlayStageByIndex(int stageIndex)
        {
            if (Instance == null) return;

            AudioClip target = Instance._bgmScrapRing;
            string key = "ScrapRing";

            switch (stageIndex)
            {
                case 1:
                    target = Instance._bgmCatwalks;
                    key = "Catwalks";
                    break;
                case 2:
                    target = Instance._bgmFurnaceDeck;
                    key = "FurnaceDeck";
                    break;
                case 3:
                    target = Instance._bgmOverseersRing;
                    key = "OverseersRing";
                    break;
                default:
                    target = Instance._bgmScrapRing;
                    key = "ScrapRing";
                    break;
            }

            if (Instance._currentTrackKey != key || !Instance._musicSource.isPlaying)
            {
                Instance._currentTrackKey = key;
                Instance._musicSource.Stop();
                Instance._musicSource.clip = target;
                Instance._musicSource.loop = true;
                Instance._musicSource.Play();
            }
        }

        public static void PlayStageBGM(string stageName)
        {
            if (Instance == null) return;

            string s = (stageName ?? "").ToLower();
            int idx = 0;
            if (s.Contains("catwalk") || s.Contains("calder") || s.Contains("stage2")) idx = 1;
            else if (s.Contains("workshop") || s.Contains("osei")) idx = 1;
            else if (s.Contains("furnace") || s.Contains("brandt") || s.Contains("stage3")) idx = 2;
            else if (s.Contains("broadcast") || s.Contains("priya")) idx = 2;
            else if (s.Contains("overseer") || s.Contains("sable") || s.Contains("final") || s.Contains("stage4")) idx = 3;

            PlayStageByIndex(idx);
        }

        public void PlayBGM()
        {
            PlayStageByIndex(0);
        }

        // ==============================================================
        // PROCEDURAL WAVEFORM SYNTHESIZERS (44.1 kHz Mono)
        // ==============================================================

        private AudioClip CreateHeavyBoomClip(float duration, float startFreq, float endFreq)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Exp(-t * 5f);
                float freq = Mathf.Lerp(startFreq, endFreq, Mathf.Pow(t, 0.5f));
                float sub = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * 0.85f;
                float punchCrunch = (Random.value * 2f - 1f) * Mathf.Max(0f, 1f - t * 14f) * 0.45f;
                float mixed = (sub + punchCrunch) * env;
                samples[i] = Mathf.Clamp(Mathf.Sin(mixed * 1.5f), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_HeavyBoom", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateBoneCrushClip(float duration)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Exp(-t * 8f);
                float noise = (Random.value * 2f - 1f) * Mathf.Exp(-t * 18f);
                float crack = Mathf.Sin(2f * Mathf.PI * 450f * (i / (float)sampleRate)) * Mathf.Exp(-t * 24f);
                float thud = Mathf.Sin(2f * Mathf.PI * 75f * (i / (float)sampleRate)) * env * 0.7f;
                samples[i] = Mathf.Clamp((noise * 0.5f + crack * 0.3f + thud) * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_BoneCrush", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateKickClip(float duration)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Exp(-t * 7f);
                float freq = Mathf.Lerp(340f, 65f, t);
                float sine = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate));
                float whip = (Random.value * 2f - 1f) * Mathf.Max(0f, 1f - t * 8f) * 0.4f;
                samples[i] = Mathf.Clamp((sine + whip) * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_Kick", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateGrappleClip(float duration)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Exp(-t * 12f);
                float snap = Mathf.Sin(2f * Mathf.PI * 280f * (i / (float)sampleRate)) * env;
                float rustle = (Random.value * 2f - 1f) * Mathf.Exp(-t * 20f) * 0.6f;
                samples[i] = Mathf.Clamp((snap + rustle) * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_Grapple", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateGroundSlamClip(float duration)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Exp(-t * 3.5f);
                float freq = Mathf.Lerp(60f, 22f, t);
                float rumble = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * 0.9f;
                float crunch = (Random.value * 2f - 1f) * Mathf.Exp(-t * 16f) * 0.8f;
                float debris = (Random.value * 2f - 1f) * Mathf.Exp(-t * 6f) * 0.25f;
                float mixed = (rumble + crunch + debris) * env;
                samples[i] = Mathf.Clamp(Mathf.Sin(mixed * 1.6f), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_GroundSlam", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateDizzyStarsClip(float duration)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            float[] notes = new float[] { 880f, 1046.5f, 1318.5f, 1760f };
            int stepSamples = sampleCount / 4;

            for (int i = 0; i < sampleCount; i++)
            {
                int noteIdx = (i / stepSamples) % notes.Length;
                int sub = i % stepSamples;
                float subT = (float)sub / stepSamples;
                float env = Mathf.Exp(-subT * 5.5f);
                float f = notes[noteIdx];
                float chime = Mathf.Sin(2f * Mathf.PI * f * (sub / (float)sampleRate)) * 0.7f +
                              Mathf.Sin(2f * Mathf.PI * (f * 2.01f) * (sub / (float)sampleRate)) * 0.3f;
                samples[i] = Mathf.Clamp(chime * env * 0.5f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_DizzyStars", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreatePunchClip(float duration, float startFreq, float endFreq, float noiseAmount)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Exp(-t * 15f); // Meaty, rapid punch decay
                float currentFreq = Mathf.Lerp(startFreq, endFreq, t);
                float thud = Mathf.Sin(2f * Mathf.PI * currentFreq * (i / (float)sampleRate));
                // Crisp leather impact snap in first 10ms
                float snap = (Random.value * 2f - 1f) * Mathf.Exp(-t * 42f) * 0.65f;

                samples[i] = Mathf.Clamp((thud * 0.8f + snap * 0.5f) * env * 1.3f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_Punch", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateWhooshClip(float duration, float startFreq, float endFreq)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Sin(t * Mathf.PI);
                float noise = (Random.value * 2f - 1f);
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                float filtered = noise * Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate));

                samples[i] = Mathf.Clamp(filtered * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_Whoosh", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateDashClip(float duration)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Pow(1f - t, 1.8f);
                float freq = Mathf.Lerp(900f, 250f, t);
                float sine = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate));
                float noise = (Random.value * 2f - 1f) * 0.4f;

                samples[i] = Mathf.Clamp((sine + noise) * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_Dash", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateBlockClip(float duration, float ringFreq)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Exp(-t * 14f);
                float sine1 = Mathf.Sin(2f * Mathf.PI * ringFreq * (i / (float)sampleRate));
                float sine2 = Mathf.Sin(2f * Mathf.PI * (ringFreq * 1.58f) * (i / (float)sampleRate));
                float noise = (Random.value * 2f - 1f) * Mathf.Max(0f, 1f - t * 8f) * 0.35f;

                samples[i] = Mathf.Clamp((sine1 * 0.6f + sine2 * 0.4f + noise) * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_Block", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateGongClip(float duration, float baseFreq)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Exp(-t * 2.5f);
                float f1 = Mathf.Sin(2f * Mathf.PI * baseFreq * (i / (float)sampleRate));
                float f2 = Mathf.Sin(2f * Mathf.PI * (baseFreq * 2.02f) * (i / (float)sampleRate)) * 0.5f;
                float f3 = Mathf.Sin(2f * Mathf.PI * (baseFreq * 3.14f) * (i / (float)sampleRate)) * 0.25f;

                samples[i] = Mathf.Clamp((f1 + f2 + f3) * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_Gong", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateKOClip(float duration)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Exp(-t * 3.0f);
                float bassFreq = Mathf.Lerp(80f, 30f, t);
                float bass = Mathf.Sin(2f * Mathf.PI * bassFreq * (i / (float)sampleRate)) * 0.8f;
                float boom = Mathf.Sin(2f * Mathf.PI * 45f * (i / (float)sampleRate)) * 0.4f;

                samples[i] = Mathf.Clamp((bass + boom) * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_KO", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateLightningClip(float duration)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Exp(-t * 8f);
                float carrierFreq = Mathf.Lerp(1200f, 220f, t);
                float modFreq = 160f;
                float mod = Mathf.Sin(2f * Mathf.PI * modFreq * (i / (float)sampleRate)) * 300f;
                float buzz = Mathf.Sin(2f * Mathf.PI * (carrierFreq + mod) * (i / (float)sampleRate));
                float noise = (Random.value > 0.85f ? (Random.value * 2f - 1f) : 0f) * 0.7f;
                samples[i] = Mathf.Clamp((buzz * 0.5f + noise * 0.5f) * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_LightningZap", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateSwordSlashClip(float duration)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Sin(t * Mathf.PI);
                // Clean steel blade resonance (380Hz to 160Hz downward slice)
                float bladeFreq = Mathf.Lerp(380f, 160f, t);
                float blade = Mathf.Sin(2f * Mathf.PI * bladeFreq * (i / (float)sampleRate)) * 0.45f;
                // Aerodynamic cutting wind whoosh
                float whoosh = (Random.value * 2f - 1f) * Mathf.Sin(t * Mathf.PI) * 0.55f;

                samples[i] = Mathf.Clamp((blade + whoosh) * env * 1.25f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_SwordSlash", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateBattleCryClip(float baseFreq, float f1, float f2, float grit, float duration, string name)
        {
            int sampleRate = 22050;
            int totalSamples = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float progress = t / duration;

                // Punchy battle cry envelope (quick attack, sustained yell, dramatic decay)
                float env = progress < 0.08f ? (progress / 0.08f) : Mathf.Exp(-(progress - 0.08f) * 2.8f);

                // Pitch modulation: slight upward surge of battle adrenaline
                float pitchMod = baseFreq * (1.0f + Mathf.Sin(progress * Mathf.PI * 0.7f) * 0.35f);

                // Vocal cord pulse wave
                float phase = (t * pitchMod) % 1.0f;
                float voice = (phase < 0.5f ? 1f : -1f);

                // Throat gravel / grit noise
                float noise = (Random.value * 2f - 1f) * grit;

                // Formant acoustic resonances (Vowel sound "AAAAH / OOOORAH")
                float formantA = Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.6f;
                float formantB = Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.4f;

                float sample = (voice + noise) * (formantA + formantB);
                samples[i] = Mathf.Clamp(sample * env * 0.85f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateMusicalStinger(float duration, float[] frequencies, float intensity)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float env = Mathf.Exp(-t * 6f);
                float sum = 0f;

                for (int f = 0; f < frequencies.Length; f++)
                {
                    float freq = frequencies[f];
                    // Sub-saw tooth harmonic warmth
                    float harmonic = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * 0.7f +
                                     Mathf.Sin(2f * Mathf.PI * (freq * 2f) * (i / (float)sampleRate)) * 0.3f;
                    sum += harmonic;
                }

                sum = (sum / frequencies.Length) * env * intensity;
                samples[i] = Mathf.Clamp(sum, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("Stinger_Musical", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // ==============================================================
        // 4 UNIQUE STAGE BGM SYNTHESIZERS
        // ==============================================================

        // STAGE 1: SCRAP RING (Gritty underground breakbeat, 134 BPM)
        private AudioClip CreateScrapRingBGM(float loopSeconds, float bpm)
        {
            int sampleRate = 22050; // High performance mono
            int totalSamples = Mathf.CeilToInt(sampleRate * loopSeconds);
            float[] samples = new float[totalSamples];
            int samplesPerBeat = Mathf.CeilToInt(sampleRate * (60f / bpm));

            // Heavy industrial bass: D, F, G, Bb
            float[] bassNotes = new float[] { 73.42f, 73.42f, 87.31f, 98.0f, 73.42f, 116.54f, 98.0f, 87.31f };

            for (int i = 0; i < totalSamples; i++)
            {
                int beatIdx = (i / samplesPerBeat) % bassNotes.Length;
                int subSample = i % samplesPerBeat;
                float beatT = (float)subSample / samplesPerBeat;

                // 1. Hard 808 kick on beats 1 & 3
                float kick = 0f;
                if ((i / samplesPerBeat) % 2 == 0)
                {
                    float kickEnv = Mathf.Pow(Mathf.Clamp01(1f - beatT * 4f), 3f);
                    float kickFreq = Mathf.Lerp(140f, 42f, Mathf.Clamp01(beatT * 5f));
                    kick = Mathf.Sin(2f * Mathf.PI * kickFreq * (subSample / (float)sampleRate)) * kickEnv * 0.8f;
                }

                // 2. Scrap metal clap on beats 2 & 4
                float clap = 0f;
                if ((i / samplesPerBeat) % 2 == 1)
                {
                    float clapEnv = Mathf.Exp(-beatT * 14f);
                    clap = (Random.value * 2f - 1f) * clapEnv * 0.45f;
                }

                // 3. Gritty distorted bass
                float bassFreq = bassNotes[beatIdx];
                float bassEnv = Mathf.Pow(1f - (beatT % 0.25f) / 0.25f, 2f);
                float bassSaw = ((2f * ((bassFreq * (i / (float)sampleRate)) % 1f)) - 1f) * bassEnv * 0.32f;

                samples[i] = Mathf.Clamp(kick + clap + bassSaw, -1f, 1f) * 0.82f;
            }

            AudioClip clip = AudioClip.Create("BGM_ScrapRing", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // STAGE 2: CATWALKS (Soaring Melodic Synthwave, 120 BPM)
        private AudioClip CreateCatwalksBGM(float loopSeconds, float bpm)
        {
            int sampleRate = 22050;
            int totalSamples = Mathf.CeilToInt(sampleRate * loopSeconds);
            float[] samples = new float[totalSamples];
            int samplesPerBeat = Mathf.CeilToInt(sampleRate * (60f / bpm));

            // Melodic Aeolian mode: A, C, D, E, G
            float[] melodyNotes = new float[] { 220f, 261.63f, 293.66f, 329.63f, 392f, 329.63f, 293.66f, 261.63f };

            for (int i = 0; i < totalSamples; i++)
            {
                int beatIdx = (i / samplesPerBeat) % melodyNotes.Length;
                int subSample = i % samplesPerBeat;
                float beatT = (float)subSample / samplesPerBeat;

                // 1. Soft cyber kick (Four-on-the-floor)
                float kickEnv = Mathf.Pow(Mathf.Clamp01(1f - beatT * 3f), 2.5f);
                float kickFreq = Mathf.Lerp(120f, 50f, Mathf.Clamp01(beatT * 4f));
                float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * (subSample / (float)sampleRate)) * kickEnv * 0.55f;

                // 2. High crisp hi-hat
                int hatSample = i % (samplesPerBeat / 2);
                float hatT = (float)hatSample / (samplesPerBeat / 2f);
                float hat = (Random.value * 2f - 1f) * Mathf.Exp(-hatT * 22f) * 0.18f;

                // 3. Soaring airy synth lead
                float leadFreq = melodyNotes[beatIdx];
                float lead = Mathf.Sin(2f * Mathf.PI * leadFreq * (i / (float)sampleRate)) * 0.28f +
                             Mathf.Sin(2f * Mathf.PI * (leadFreq * 2f) * (i / (float)sampleRate)) * 0.12f;

                samples[i] = Mathf.Clamp(kick + hat + lead, -1f, 1f) * 0.85f;
            }

            AudioClip clip = AudioClip.Create("BGM_Catwalks", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // STAGE 3: FURNACE DECK (Pounding Industrial Techno, 142 BPM)
        private AudioClip CreateFurnaceDeckBGM(float loopSeconds, float bpm)
        {
            int sampleRate = 22050;
            int totalSamples = Mathf.CeilToInt(sampleRate * loopSeconds);
            float[] samples = new float[totalSamples];
            int samplesPerBeat = Mathf.CeilToInt(sampleRate * (60f / bpm));

            // Low heavy root: E (41.2Hz / 82.4Hz)
            float rootFreq = 82.41f;

            for (int i = 0; i < totalSamples; i++)
            {
                int subSample = i % samplesPerBeat;
                float beatT = (float)subSample / samplesPerBeat;

                // 1. Pounding Industrial Heavy Kick on EVERY beat
                float kickEnv = Mathf.Pow(Mathf.Clamp01(1f - beatT * 3.8f), 3f);
                float kickFreq = Mathf.Lerp(160f, 38f, Mathf.Clamp01(beatT * 5f));
                float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * (subSample / (float)sampleRate)) * kickEnv * 0.85f;

                // 2. Distorted Molten Saw Bass
                float saw = ((2f * ((rootFreq * (i / (float)sampleRate)) % 1f)) - 1f) * 0.35f;
                // Periodic filter sweep
                float filter = Mathf.Sin(2f * Mathf.PI * 0.25f * (i / (float)sampleRate)) * 0.5f + 0.5f;

                // 3. Metallic Steam hiss
                float steam = 0f;
                if ((i / samplesPerBeat) % 4 == 3)
                {
                    steam = (Random.value * 2f - 1f) * Mathf.Exp(-beatT * 8f) * 0.3f;
                }

                samples[i] = Mathf.Clamp(kick + (saw * filter) + steam, -1f, 1f) * 0.85f;
            }

            AudioClip clip = AudioClip.Create("BGM_FurnaceDeck", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // STAGE 4: OVERSEER'S RING (Dark Gothic Synth-Noir Finale, 126 BPM)
        private AudioClip CreateOverseersRingBGM(float loopSeconds, float bpm)
        {
            int sampleRate = 22050;
            int totalSamples = Mathf.CeilToInt(sampleRate * loopSeconds);
            float[] samples = new float[totalSamples];
            int samplesPerBeat = Mathf.CeilToInt(sampleRate * (60f / bpm));

            // Chilling C-minor / Eb / G / Bb progression
            float[] progression = new float[] { 65.41f, 77.78f, 98.00f, 116.54f };

            for (int i = 0; i < totalSamples; i++)
            {
                int barIdx = (i / (samplesPerBeat * 4)) % progression.Length;
                int subSample = i % samplesPerBeat;
                float beatT = (float)subSample / samplesPerBeat;

                // 1. Deep cinematic taiko kick
                float kick = 0f;
                if ((i / samplesPerBeat) % 2 == 0)
                {
                    float kickEnv = Mathf.Pow(Mathf.Clamp01(1f - beatT * 2.8f), 3f);
                    float kickFreq = Mathf.Lerp(110f, 32f, Mathf.Clamp01(beatT * 4f));
                    kick = Mathf.Sin(2f * Mathf.PI * kickFreq * (subSample / (float)sampleRate)) * kickEnv * 0.8f;
                }

                // 2. Void Cathedral Bell pulse
                float bellFreq = progression[barIdx] * 4f;
                float bell = Mathf.Sin(2f * Mathf.PI * bellFreq * (i / (float)sampleRate)) * 0.25f +
                             Mathf.Sin(2f * Mathf.PI * (bellFreq * 2.4f) * (i / (float)sampleRate)) * 0.12f;

                // 3. Dark dramatic sub-bass
                float sub = Mathf.Sin(2f * Mathf.PI * progression[barIdx] * (i / (float)sampleRate)) * 0.35f;

                samples[i] = Mathf.Clamp(kick + bell + sub, -1f, 1f) * 0.85f;
            }

            AudioClip clip = AudioClip.Create("BGM_OverseersRing", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}

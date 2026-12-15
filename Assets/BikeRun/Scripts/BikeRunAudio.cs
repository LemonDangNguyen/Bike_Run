using UnityEngine;

namespace BikeRun
{
    /// <summary>
    /// Lightweight Procedural Racing Audio Engine (0 KB APK overhead!).
    /// Synthesizes crisp, pleasant arcade SFX at startup:
    /// - Continuous dynamic wind rush & tire roll loop scaling smoothly with bike speed & Nitro
    /// - 3-2-1-GO countdown beeps
    /// - Ascending musical coin combo chimes
    /// - Overtake / Near-Miss / Drafting whooshes
    /// - Nitro Overdrive ignition roar
    /// - Takedown bump & Clean Landing thump
    /// - Checkpoint chime & Victory fanfare
    /// </summary>
    public class BikeRunAudio : MonoBehaviour
    {
        public static BikeRunAudio Instance { get; private set; }

        public bool IsMuted => BikeRunSettings.IsAllAudioMuted;

        private AudioSource _sfxSource;
        private AudioSource _windLoopSource;

        private AudioClip _clipBeepLow;
        private AudioClip _clipBeepGo;
        private AudioClip _clipCoin;
        private AudioClip _clipWhoosh;
        private AudioClip _clipNitro;
        private AudioClip _clipImpact;
        private AudioClip _clipLand;
        private AudioClip _clipCheckpoint;
        private AudioClip _clipVictory;
        private AudioClip _clipWindLoop;

        private float _lastCoinTime;
        private int _coinComboPitch;

        private void Awake()
        {
            Instance = this;
            BikeRunSettings.EnsureLoaded();

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _windLoopSource = gameObject.AddComponent<AudioSource>();
            _windLoopSource.playOnAwake = false;
            _windLoopSource.loop = true;
            _windLoopSource.spatialBlend = 0f;
            _windLoopSource.volume = 0f;

            GenerateAllClips();
            _windLoopSource.clip = _clipWindLoop;
            _windLoopSource.Play();
        }

        public void ToggleMute()
        {
            if (BikeRunSettings.IsAllAudioMuted)
            {
                BikeRunSettings.SfxVolumeStep = 5;
                BikeRunSettings.AmbientVolumeStep = 4;
            }
            else
            {
                BikeRunSettings.SfxVolumeStep = 0;
                BikeRunSettings.AmbientVolumeStep = 0;
                if (_windLoopSource != null) _windLoopSource.volume = 0f;
            }
        }

        public void UpdateWindAndRolling(float speedMps, bool isRacing, bool isBoosting, bool isDrafting)
        {
            if (_windLoopSource == null) return;
            float ambScale = BikeRunSettings.AmbientVolume01;
            if (ambScale <= 0.001f || !isRacing || Time.timeScale < 0.01f)
            {
                _windLoopSource.volume = Mathf.Lerp(_windLoopSource.volume, 0f, Time.unscaledDeltaTime * 10f);
                return;
            }

            float spd01 = Mathf.Clamp01(speedMps / 22f);
            float targetVol = (Mathf.Lerp(0.03f, 0.24f, spd01) + (isBoosting ? 0.14f : 0f) + (isDrafting ? 0.08f : 0f)) * ambScale;
            float targetPitch = Mathf.Lerp(0.75f, 1.55f, spd01) + (isBoosting ? 0.35f : 0f) + (isDrafting ? 0.18f : 0f);

            _windLoopSource.volume = Mathf.Lerp(_windLoopSource.volume, targetVol, Time.deltaTime * 6f);
            _windLoopSource.pitch = Mathf.Lerp(_windLoopSource.pitch, targetPitch, Time.deltaTime * 6f);
        }

        public void PlayCountdown(bool isGo)
        {
            PlayOneShot(isGo ? _clipBeepGo : _clipBeepLow, isGo ? 0.55f : 0.42f, 1f);
        }

        public void PlayCoin()
        {
            if (Time.time - _lastCoinTime < 0.75f)
                _coinComboPitch = Mathf.Min(_coinComboPitch + 1, 8);
            else
                _coinComboPitch = 0;

            _lastCoinTime = Time.time;
            float pitch = 1.0f + _coinComboPitch * 0.065f;
            PlayOneShot(_clipCoin, 0.40f, pitch);
        }

        public void PlayWhoosh(float pitch = 1.0f) => PlayOneShot(_clipWhoosh, 0.45f, pitch);
        public void PlayNitro() => PlayOneShot(_clipNitro, 0.58f, 1.0f);
        public void PlayTakedown() => PlayOneShot(_clipImpact, 0.62f, 0.95f);
        public void PlayHazardHit() => PlayOneShot(_clipImpact, 0.42f, 0.65f);
        public void PlayLanding() => PlayOneShot(_clipLand, 0.38f, 1.0f);
        public void PlayCheckpoint() => PlayOneShot(_clipCheckpoint, 0.50f, 1.0f);
        public void PlayVictory() => PlayOneShot(_clipVictory, 0.58f, 1.0f);

        private void PlayOneShot(AudioClip clip, float volume, float pitch)
        {
            float sfxScale = BikeRunSettings.SfxVolume01;
            if (sfxScale <= 0.001f || clip == null || _sfxSource == null) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, volume * sfxScale);
        }

        private void GenerateAllClips()
        {
            const int sr = 22050;
            _clipBeepLow    = CreateTone("SFX_BeepLow", sr, 0.14f, 520f, 520f, 0.6f);
            _clipBeepGo     = CreateTone("SFX_BeepGo",  sr, 0.28f, 880f, 1046f, 0.75f);
            _clipCoin       = CreateCoinChime(sr);
            _clipWhoosh     = CreateNoiseSweep("SFX_Whoosh", sr, 0.26f, 0.15f, 0.95f);
            _clipNitro      = CreateNitroRoar(sr);
            _clipImpact     = CreateImpactThump("SFX_Impact", sr, 0.20f, 180f, 52f);
            _clipLand       = CreateImpactThump("SFX_Land",   sr, 0.12f, 130f, 48f);
            _clipCheckpoint = CreateChord("SFX_Checkpoint", sr, 0.36f, new[] { 587.3f, 880f, 1174.6f });
            _clipVictory    = CreateFanfare(sr);
            _clipWindLoop   = CreateWindLoop(sr);
        }

        private static AudioClip CreateTone(string name, int sr, float dur, float f0, float f1, float amp)
        {
            int len = Mathf.CeilToInt(sr * dur);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Sin(Mathf.Min(1f, t * 12f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.6f);
                float freq = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * freq / sr;
                data[i] = (Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 2f) * 0.2f) * env * amp;
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCoinChime(int sr)
        {
            float dur = 0.19f;
            int len = Mathf.CeilToInt(sr * dur);
            float[] data = new float[len];
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float f = t < 0.38f ? 1046.5f : 1567.98f;
                p1 += 2f * Mathf.PI * f / sr;
                p2 += 2f * Mathf.PI * (f * 2f) / sr;
                float env = Mathf.Pow(1f - t, 1.8f);
                data[i] = (Mathf.Sin(p1) * 0.75f + Mathf.Sin(p2) * 0.25f) * env * 0.65f;
            }
            var clip = AudioClip.Create("SFX_Coin", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseSweep(string name, int sr, float dur, float startCut, float endCut)
        {
            int len = Mathf.CeilToInt(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(101);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float alpha = Mathf.Lerp(startCut, endCut, Mathf.Sin(t * Mathf.PI));
                lp = Mathf.Lerp(lp, white, alpha * 0.45f);
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = lp * env * 0.7f;
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNitroRoar(int sr)
        {
            float dur = 0.52f;
            int len = Mathf.CeilToInt(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(202);
            float lp = 0f, ph = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.22f);
                float freq = Mathf.Lerp(160f, 520f, Mathf.Pow(t, 0.65f));
                ph += 2f * Mathf.PI * freq / sr;
                float env = Mathf.Sin(Mathf.Min(1f, t * 8f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.1f);
                data[i] = (lp * 0.65f + Mathf.Sin(ph) * 0.35f) * env * 0.78f;
            }
            var clip = AudioClip.Create("SFX_Nitro", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateImpactThump(string name, int sr, float dur, float f0, float f1)
        {
            int len = Mathf.CeilToInt(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(303);
            float ph = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float freq = Mathf.Lerp(f0, f1, Mathf.Pow(t, 0.4f));
                ph += 2f * Mathf.PI * freq / sr;
                float env = Mathf.Pow(1f - t, 2.2f);
                float crunch = (float)(rng.NextDouble() * 2.0 - 1.0) * (1f - t) * 0.35f;
                data[i] = (Mathf.Sin(ph) * 0.75f + crunch) * env * 0.85f;
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChord(string name, int sr, float dur, float[] freqs)
        {
            int len = Mathf.CeilToInt(sr * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float sec = i / (float)sr;
                float env = Mathf.Sin(Mathf.Min(1f, t * 14f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.5f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * sec);
                data[i] = (sum / freqs.Length) * env * 0.7f;
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFanfare(int sr)
        {
            float dur = 0.72f;
            int len = Mathf.CeilToInt(sr * dur);
            float[] data = new float[len];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float sec = i / (float)sr;
                int nIdx = Mathf.Clamp(Mathf.FloorToInt(t * notes.Length), 0, notes.Length - 1);
                float localT = (t * notes.Length) - nIdx;
                float env = Mathf.Pow(1f - localT * 0.7f, 1.4f) * (1f - t * 0.4f);
                float f = notes[nIdx];
                data[i] = (Mathf.Sin(2f * Mathf.PI * f * sec) * 0.7f + Mathf.Sin(2f * Mathf.PI * f * 1.5f * sec) * 0.3f) * env * 0.65f;
            }
            var clip = AudioClip.Create("SFX_Victory", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateWindLoop(int sr)
        {
            int len = sr * 2; // Seamless 2-second filtered pink-ish wind + subtle rolling hum
            float[] data = new float[len];
            var rng = new System.Random(404);
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < len; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 = Mathf.Lerp(lp1, white, 0.08f);
                lp2 = Mathf.Lerp(lp2, lp1, 0.14f);
                float t = i / (float)len;
                float hum = Mathf.Sin(t * 2f * Mathf.PI * 110f) * 0.04f;
                data[i] = (lp2 * 2.2f + hum) * 0.55f;
            }
            var clip = AudioClip.Create("SFX_WindLoop", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

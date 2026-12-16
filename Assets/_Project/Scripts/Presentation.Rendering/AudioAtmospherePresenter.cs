using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using UnityEngine;

namespace ConcreteWinter.Presentation.Rendering
{
    /// <summary>
    /// Procedural Web/Desktop-safe audio atmosphere & SFX engine implementing the 4 RTPC buses:
    /// RTPC_WindIntensity, RTPC_IndoorOcclusion, RTPC_Hypothermia, and RTPC_SanityLow.
    /// Zero external FMOD bank dependency so standalone Windows build always has live sound.
    /// </summary>
    public sealed class AudioAtmospherePresenter : MonoBehaviour
    {
        private AudioSource _windSource;
        private AudioLowPassFilter _windLowPass;
        private AudioSource _heartSource;
        private AudioSource _sfxSource;

        private readonly Dictionary<AudioCueId, AudioClip> _sfxClips = new Dictionary<AudioCueId, AudioClip>();
        private readonly List<IDisposable> _subs = new List<IDisposable>();

        [Range(0f, 1f)] public float MasterVolume = 0.7f;
        [Range(0f, 1f)] public float AmbientVolume = 0.65f;
        [Range(0f, 1f)] public float SfxVolume = 0.8f;

        private float _rtpcWind = 0.4f;
        private float _rtpcIndoorOcclusion;
        private float _rtpcHypothermia;
        private float _rtpcSanityLow;

        public void Bind(IEventBus eventBus)
        {
            DisposeSubs();
            if (eventBus == null) return;

            _subs.Add(eventBus.Subscribe<WeatherChangedEvent>(evt =>
            {
                _rtpcWind = Mathf.Clamp01(evt.Weather.WindLevel / 8.0f);
            }));

            _subs.Add(eventBus.Subscribe<ThermalStateChangedEvent>(evt =>
            {
                _rtpcIndoorOcclusion = evt.Thermal.IsIndoors ? 1.0f : 0.0f;
                _rtpcHypothermia = evt.Thermal.BodyTempC < 34.8f
                    ? Mathf.Clamp01((34.8f - evt.Thermal.BodyTempC) / 3.5f)
                    : 0f;
            }));

            _subs.Add(eventBus.Subscribe<SurvivalStateChangedEvent>(evt =>
            {
                _rtpcSanityLow = evt.Survival.Sanity < 45f
                    ? Mathf.Clamp01((45f - evt.Survival.Sanity) / 45f)
                    : 0f;
            }));

            _subs.Add(eventBus.Subscribe<AudioCueEvent>(evt => PlayCue(evt.Cue, evt.Intensity)));
        }

        private void Awake()
        {
            _windSource = gameObject.AddComponent<AudioSource>();
            _windSource.loop = true;
            _windSource.playOnAwake = false;
            _windSource.clip = BuildWindLoopClip();
            _windLowPass = gameObject.AddComponent<AudioLowPassFilter>();
            _windLowPass.cutoffFrequency = 1800f;
            _windSource.Play();

            var heartGo = new GameObject("Hypothermia_Heartbeat_Source");
            heartGo.transform.SetParent(transform, false);
            _heartSource = heartGo.AddComponent<AudioSource>();
            _heartSource.loop = true;
            _heartSource.playOnAwake = false;
            _heartSource.clip = BuildHeartbeatLoopClip();
            _heartSource.volume = 0f;
            _heartSource.Play();

            var sfxGo = new GameObject("SFX_OneShot_Source");
            sfxGo.transform.SetParent(transform, false);
            _sfxSource = sfxGo.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            BuildSfxLibrary();
        }

        private void Update()
        {
            if (_windSource != null)
            {
                float occlusionAtten = Mathf.Lerp(1.0f, 0.35f, _rtpcIndoorOcclusion);
                _windSource.volume = MasterVolume * AmbientVolume * (0.14f + 0.36f * _rtpcWind) * occlusionAtten;
            }

            if (_windLowPass != null)
            {
                _windLowPass.cutoffFrequency = Mathf.Lerp(2200f, 340f, _rtpcIndoorOcclusion);
            }

            if (_heartSource != null)
            {
                _heartSource.volume = MasterVolume * (_rtpcHypothermia * 0.45f + _rtpcSanityLow * 0.15f);
            }
        }

        private void OnDestroy() => DisposeSubs();

        private void DisposeSubs()
        {
            for (int i = 0; i < _subs.Count; i++) _subs[i].Dispose();
            _subs.Clear();
        }

        public void PlayCue(AudioCueId cue, float intensity = 1f)
        {
            if (_sfxSource == null || !_sfxClips.TryGetValue(cue, out var clip) || clip == null) return;
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(MasterVolume * SfxVolume * intensity));
        }

        private void BuildSfxLibrary()
        {
            _sfxClips[AudioCueId.FootstepSnow] = BuildNoiseBurst(0.09f, 450f, 0.35f);
            _sfxClips[AudioCueId.AxeChopWood] = BuildToneBurst(0.16f, 175f, 80f, 0.65f, noiseMix: 0.35f);
            _sfxClips[AudioCueId.AxeBreachMetal] = BuildToneBurst(0.26f, 620f, 210f, 0.75f, noiseMix: 0.45f);
            _sfxClips[AudioCueId.FireIgnite] = BuildNoiseBurst(0.28f, 1200f, 0.4f);
            _sfxClips[AudioCueId.CookBoil] = BuildToneBurst(0.24f, 320f, 410f, 0.35f, noiseMix: 0.25f);
            _sfxClips[AudioCueId.CoinDrop] = BuildToneBurst(0.18f, 1480f, 1960f, 0.45f, noiseMix: 0f);
            _sfxClips[AudioCueId.GuardWhistle] = BuildToneBurst(0.32f, 2100f, 2400f, 0.5f, noiseMix: 0.1f);
            _sfxClips[AudioCueId.DogBark] = BuildToneBurst(0.15f, 260f, 140f, 0.6f, noiseMix: 0.3f);
            _sfxClips[AudioCueId.MaskToggle] = BuildNoiseBurst(0.12f, 650f, 0.3f);
            _sfxClips[AudioCueId.JournalWrite] = BuildNoiseBurst(0.14f, 1600f, 0.25f);
            _sfxClips[AudioCueId.AlertBellRing] = BuildToneBurst(0.35f, 1760f, 1740f, 0.6f, noiseMix: 0.05f);
            _sfxClips[AudioCueId.RadioStatic] = BuildNoiseBurst(0.35f, 2200f, 0.35f);
            _sfxClips[AudioCueId.GlassStep] = BuildNoiseBurst(0.18f, 3400f, 0.55f);
        }

        private static AudioClip BuildWindLoopClip()
        {
            const int sr = 22050;
            const int len = sr * 3;
            var samples = new float[len];
            var rng = new System.Random(101);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float mod = 0.55f + 0.45f * Mathf.Sin((float)i / len * Mathf.PI * 4f);
                lp = lp * 0.94f + white * 0.06f;
                samples[i] = lp * mod * 1.8f;
            }
            var clip = AudioClip.Create("WindLoop", len, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildHeartbeatLoopClip()
        {
            const int sr = 22050;
            const int len = sr;
            var samples = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env1 = t < 0.14f ? Mathf.Sin(t / 0.14f * Mathf.PI) : 0f;
                float env2 = (t > 0.24f && t < 0.36f) ? Mathf.Sin((t - 0.24f) / 0.12f * Mathf.PI) * 0.7f : 0f;
                float tone = Mathf.Sin(2f * Mathf.PI * 52f * t);
                samples[i] = tone * (env1 + env2) * 0.8f;
            }
            var clip = AudioClip.Create("HeartbeatLoop", len, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildToneBurst(float duration, float startHz, float endHz, float gain, float noiseMix)
        {
            const int sr = 22050;
            int len = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
            var samples = new float[len];
            var rng = new System.Random(42);
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                float hz = Mathf.Lerp(startHz, endHz, u);
                phase += 2f * Mathf.PI * hz / sr;
                float env = (1f - u) * (1f - u);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * noiseMix;
                samples[i] = (Mathf.Sin(phase) * (1f - noiseMix) + noise) * env * gain;
            }
            var clip = AudioClip.Create("ToneSfx", len, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildNoiseBurst(float duration, float pseudoCutoff, float gain)
        {
            const int sr = 22050;
            int len = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
            var samples = new float[len];
            var rng = new System.Random(99);
            float alpha = Mathf.Clamp01(pseudoCutoff / sr * 2.5f);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * (1f - alpha) + w * alpha;
                samples[i] = lp * (1f - u) * gain * 2.0f;
            }
            var clip = AudioClip.Create("NoiseSfx", len, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}

using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using UnityEngine;

namespace ConcreteWinter.Presentation.Rendering
{
    /// <summary>
    /// Drives _GlobalWetness / _GlobalSnowAmount, calibrated day/night lighting & fog,
    /// alpha-blended rain streaks vs soft pixel snow particles, and transparent 192cm boot footprints.
    /// </summary>
    public sealed class WeatherVisualPresenter : MonoBehaviour
    {
        private static readonly int GlobalWetnessId = Shader.PropertyToID("_GlobalWetness");
        private static readonly int GlobalSnowAmountId = Shader.PropertyToID("_GlobalSnowAmount");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private sealed class FootprintItem
        {
            public GameObject Go;
            public MeshRenderer Renderer;
            public float AgeSeconds;
        }

        [SerializeField, Range(0f, 1f)] private float _wetnessOverride = -1f;
        [SerializeField, Range(0f, 1f)] private float _snowOverride = -1f;
        [SerializeField] private Light _directionalLight;
        [SerializeField] private ParticleSystem _snowParticles;
        [SerializeField] private ParticleSystem _rainParticles;
        [SerializeField] private Texture2D _footprintTexture;
        [SerializeField] private Texture2D _snowTexture;
        [SerializeField] private Texture2D _rainTexture;

        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private readonly List<FootprintItem> _footprints = new List<FootprintItem>();
        private Material _footprintMat;
        private Material _snowMat;
        private Material _rainMat;
        private MaterialPropertyBlock _mpb;

        private float _wetness = 0.65f;
        private float _snowAmount = 0.20f;
        private bool _isDaylight = true;
        private WeatherStageId _stage = WeatherStageId.FreezingRain;
        private float _visibilityMeters = 35f;
        private bool _isDarkMall;
        private Vector3 _lastFootprintPos;
        private float _stepSide = 1f;

        public void ConfigureReferences(
            Light directionalLight,
            Texture2D footprintTexture,
            Texture2D snowParticleTex,
            Texture2D rainStreakTex = null)
        {
            _directionalLight = directionalLight;
            _footprintTexture = footprintTexture;
            _snowTexture = snowParticleTex;
            _rainTexture = rainStreakTex;
            EnsurePrecipitationSystems();
        }

        public void Bind(IEventBus eventBus, WeatherSnapshot initialWeather)
        {
            DisposeSubs();
            if (eventBus == null) return;

            ApplyWeather(initialWeather);
            _subs.Add(eventBus.Subscribe<WeatherChangedEvent>(evt => ApplyWeather(evt.Weather)));
            _subs.Add(eventBus.Subscribe<ZoneChangedEvent>(evt =>
            {
                _isDarkMall = evt.CurrentZone == ZoneId.AbandonedMall;
                RefreshAtmosphere();
            }));
        }

        public void RecordProtagonistStep(Vector3 worldPos, Vector3 moveDir)
        {
            if (_snowAmount < 0.12f && _wetness < 0.45f) return;
            if (Vector3.Distance(worldPos, _lastFootprintPos) < 0.78f) return;

            _lastFootprintPos = worldPos;
            _stepSide = -_stepSide;
            SpawnFootprint(worldPos, moveDir);
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (_directionalLight == null)
            {
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (l.type == LightType.Directional)
                    {
                        _directionalLight = l;
                        break;
                    }
                }
            }
        }

        private void OnEnable() => PushShaderGlobals();

        private void Update()
        {
            if (_wetnessOverride >= 0f || _snowOverride >= 0f) PushShaderGlobals();

            if (Camera.main != null)
            {
                Vector3 camPos = Camera.main.transform.position;
                Vector3 followPos = new Vector3(camPos.x, 9f, camPos.z);
                if (_snowParticles != null) _snowParticles.transform.position = followPos;
                if (_rainParticles != null) _rainParticles.transform.position = followPos;
            }

            for (int i = _footprints.Count - 1; i >= 0; i--)
            {
                var fp = _footprints[i];
                fp.AgeSeconds += Time.deltaTime;
                if (fp.AgeSeconds >= 15f)
                {
                    Destroy(fp.Go);
                    _footprints.RemoveAt(i);
                    continue;
                }

                float alpha = Mathf.Clamp01(1f - fp.AgeSeconds / 15f) * 0.42f;
                fp.Renderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, new Color(0.10f, 0.13f, 0.17f, alpha));
                fp.Renderer.SetPropertyBlock(_mpb);
            }
        }

        private void OnDestroy()
        {
            DisposeSubs();
            if (_footprintMat != null) Destroy(_footprintMat);
            if (_snowMat != null) Destroy(_snowMat);
            if (_rainMat != null) Destroy(_rainMat);
        }

        private void DisposeSubs()
        {
            for (int i = 0; i < _subs.Count; i++) _subs[i].Dispose();
            _subs.Clear();
        }

        private void ApplyWeather(WeatherSnapshot weather)
        {
            _wetness = weather.GroundWetness;
            _snowAmount = weather.SnowAmount;
            _isDaylight = weather.IsDaylight;
            _stage = weather.StageId;
            _visibilityMeters = weather.VisibilityMeters;
            PushShaderGlobals();
            RefreshAtmosphere();
        }

        private void RefreshAtmosphere()
        {
            var cam = Camera.main;
            if (_directionalLight != null)
            {
                if (_isDarkMall)
                {
                    _directionalLight.intensity = 0.24f;
                    _directionalLight.color = new Color(0.24f, 0.30f, 0.42f, 1f);
                }
                else if (_isDaylight)
                {
                    _directionalLight.intensity = _stage == WeatherStageId.ExtremeBlizzard ? 0.85f : 1.30f;
                    _directionalLight.color = new Color(0.76f, 0.84f, 0.94f, 1f);
                }
                else
                {
                    _directionalLight.intensity = 0.42f;
                    _directionalLight.color = new Color(0.36f, 0.48f, 0.68f, 1f);
                }
            }

            RenderSettings.ambientLight = _isDarkMall
                ? new Color(0.11f, 0.14f, 0.19f, 1f)
                : (_isDaylight ? new Color(0.30f, 0.36f, 0.44f, 1f) : new Color(0.13f, 0.17f, 0.24f, 1f));

            Color skyFogColor = _isDarkMall
                ? new Color(0.03f, 0.04f, 0.06f, 1f)
                : (_stage == WeatherStageId.ExtremeBlizzard
                    ? new Color(0.46f, 0.53f, 0.60f, 1f)
                    : (_isDaylight ? new Color(0.20f, 0.26f, 0.34f, 1f) : new Color(0.09f, 0.13f, 0.19f, 1f)));

            if (cam != null)
            {
                cam.backgroundColor = skyFogColor;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = skyFogColor;
            if (_isDarkMall)
            {
                RenderSettings.fogStartDistance = 10.5f;
                RenderSettings.fogEndDistance = 28.0f;
            }
            else if (_stage == WeatherStageId.ExtremeBlizzard)
            {
                RenderSettings.fogStartDistance = 7f;
                RenderSettings.fogEndDistance = Mathf.Max(14f, _visibilityMeters + 12f);
            }
            else
            {
                RenderSettings.fogStartDistance = 22f;
                RenderSettings.fogEndDistance = 58f;
            }

            // Dual precipitation mode: rain streaks in FreezingRain/SpringThaw, soft snow in winter stages
            bool isRainStage = _stage == WeatherStageId.FreezingRain || _stage == WeatherStageId.SpringThaw;
            if (_rainParticles != null)
            {
                var em = _rainParticles.emission;
                em.rateOverTime = (_isDarkMall || !isRainStage) ? 0f : 120f;
            }
            if (_snowParticles != null)
            {
                var em = _snowParticles.emission;
                if (_isDarkMall)
                    em.rateOverTime = 0f;
                else if (_stage == WeatherStageId.ExtremeBlizzard)
                    em.rateOverTime = 220f;
                else if (!isRainStage)
                    em.rateOverTime = 95f;
                else
                    em.rateOverTime = 18f; // sleet flurries during freezing rain
            }
        }

        private void EnsurePrecipitationSystems()
        {
            Shader particleShader = Shader.Find("ConcreteWinter/PixelWeatherParticle")
                                    ?? Shader.Find("Sprites/Default");

            if (_snowParticles == null)
            {
                var go = new GameObject("Weather_SnowParticles");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(0f, 9f, 0f);
                _snowParticles = go.AddComponent<ParticleSystem>();
                var main = _snowParticles.main;
                main.loop = true;
                main.startLifetime = 3.2f;
                main.startSpeed = 1.6f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
                main.maxParticles = 600;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startColor = new Color(0.86f, 0.92f, 0.98f, 0.68f);

                var shape = _snowParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(26f, 0.5f, 26f);

                var vel = _snowParticles.velocityOverLifetime;
                vel.enabled = true;
                vel.x = new ParticleSystem.MinMaxCurve(-1.2f);
                vel.y = new ParticleSystem.MinMaxCurve(-2.4f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.5f);

                _snowMat = new Material(particleShader);
                if (_snowTexture != null) _snowMat.SetTexture("_BaseMap", _snowTexture);
                _snowMat.SetColor("_BaseColor", new Color(0.88f, 0.94f, 1.0f, 0.72f));
                go.GetComponent<ParticleSystemRenderer>().sharedMaterial = _snowMat;
            }

            if (_rainParticles == null)
            {
                var go = new GameObject("Weather_RainParticles");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(0f, 9f, 0f);
                _rainParticles = go.AddComponent<ParticleSystem>();
                var main = _rainParticles.main;
                main.loop = true;
                main.startLifetime = 1.1f;
                main.startSpeed = 10.5f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.36f);
                main.maxParticles = 450;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startColor = new Color(0.68f, 0.80f, 0.92f, 0.45f);

                var shape = _rainParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(24f, 0.5f, 24f);

                var vel = _rainParticles.velocityOverLifetime;
                vel.enabled = true;
                vel.x = new ParticleSystem.MinMaxCurve(-1.6f);
                vel.y = new ParticleSystem.MinMaxCurve(-11.0f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.4f);

                _rainMat = new Material(particleShader);
                if (_rainTexture != null) _rainMat.SetTexture("_BaseMap", _rainTexture);
                _rainMat.SetColor("_BaseColor", new Color(0.72f, 0.84f, 0.96f, 0.50f));
                var pr = go.GetComponent<ParticleSystemRenderer>();
                pr.sharedMaterial = _rainMat;
                pr.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            }
        }

        private void SpawnFootprint(Vector3 pos, Vector3 moveDir)
        {
            if (_footprints.Count >= 42) return;
            if (_footprintMat == null)
            {
                Shader sh = Shader.Find("ConcreteWinter/PixelWeatherParticle") ?? Shader.Find("Sprites/Default");
                if (sh == null) return;
                _footprintMat = new Material(sh);
                if (_footprintTexture != null) _footprintMat.SetTexture("_BaseMap", _footprintTexture);
            }

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "BootFootprint";
            Destroy(quad.GetComponent<Collider>());
            Vector3 lateral = Vector3.Cross(Vector3.up, moveDir.sqrMagnitude > 0.01f ? moveDir.normalized : Vector3.forward) * (0.16f * _stepSide);
            quad.transform.position = new Vector3(pos.x + lateral.x, 0.025f, pos.z + lateral.z);
            float yaw = moveDir.sqrMagnitude > 0.01f ? Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg : 0f;
            quad.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
            quad.transform.localScale = new Vector3(0.28f, 0.36f, 1f);

            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _footprintMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _footprints.Add(new FootprintItem { Go = quad, Renderer = mr, AgeSeconds = 0f });
        }

        private void PushShaderGlobals()
        {
            float w = _wetnessOverride >= 0f ? _wetnessOverride : _wetness;
            float s = _snowOverride >= 0f ? _snowOverride : _snowAmount;
            Shader.SetGlobalFloat(GlobalWetnessId, Mathf.Clamp01(w));
            Shader.SetGlobalFloat(GlobalSnowAmountId, Mathf.Clamp01(s));
        }
    }
}

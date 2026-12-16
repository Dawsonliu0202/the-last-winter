using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Simulation;
using UnityEngine;

namespace ConcreteWinter.Presentation.World
{
    /// <summary>
    /// Registers an active BarrelStoveHeatSource (+28C, 3.2m) into SimulationEngine
    /// and drives a flickering warm orange URP PointLight ("一米温暖").
    /// </summary>
    public sealed class BarrelStovePresenter : MonoBehaviour
    {
        [SerializeField] private Light _fireLight;
        [SerializeField] private float _baseIntensity = 12.0f;
        [SerializeField] private float _flickerAmplitude = 2.2f;
        [SerializeField] private float _flickerSpeed = 7.5f;

        private BarrelStoveHeatSource _heatSource;
        private HeatSourceRegistry _registry;

        public void Bind(HeatSourceRegistry registry)
        {
            if (_registry != null && _heatSource != null)
            {
                _registry.Unregister(_heatSource);
            }

            _registry = registry;
            _heatSource = new BarrelStoveHeatSource(
                gameObject.name,
                new Vector2D(transform.position.x, transform.position.z),
                isActive: true);
            _registry?.Register(_heatSource);
        }

        private void Awake()
        {
            if (_fireLight == null)
            {
                _fireLight = GetComponentInChildren<Light>();
            }
        }

        private void Update()
        {
            if (_heatSource != null)
            {
                _heatSource.Position = new Vector2D(transform.position.x, transform.position.z);
            }

            if (_fireLight != null)
            {
                float noise = Mathf.PerlinNoise(Time.time * _flickerSpeed, 13.7f) - 0.5f;
                _fireLight.intensity = Mathf.Max(4f, _baseIntensity + noise * _flickerAmplitude);
            }
        }

        private void OnDestroy()
        {
            if (_registry != null && _heatSource != null)
            {
                _registry.Unregister(_heatSource);
            }
        }
    }
}

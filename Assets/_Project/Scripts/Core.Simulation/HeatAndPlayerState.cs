using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class BarrelStoveHeatSource : IHeatSource
    {
        public string SourceId { get; }
        public Vector2D Position { get; set; }
        public bool IsActive { get; set; }
        public float CenterHeatC { get; }
        public float EffectiveRadius { get; }

        public BarrelStoveHeatSource(
            string sourceId,
            Vector2D position,
            bool isActive = true,
            float centerHeatC = 28.0f,
            float effectiveRadius = 3.2f)
        {
            SourceId = sourceId ?? throw new ArgumentNullException(nameof(sourceId));
            Position = position;
            IsActive = isActive;
            CenterHeatC = centerHeatC;
            EffectiveRadius = effectiveRadius;
        }

        public float GetHeatAtDistance(float distMeters)
        {
            if (!IsActive || distMeters < 0f || distMeters > EffectiveRadius)
                return 0f;

            // Inverse-square simplified radiation falloff matching docs/03 ("一米温暖")
            return CenterHeatC / (1.0f + 0.25f * distMeters * distMeters);
        }
    }

    public sealed class HeatSourceRegistry
    {
        private readonly List<IHeatSource> _sources = new List<IHeatSource>();

        public IReadOnlyList<IHeatSource> Sources => _sources;

        public void Register(IHeatSource source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (!_sources.Contains(source))
            {
                _sources.Add(source);
            }
        }

        public void Unregister(IHeatSource source)
        {
            if (source != null)
            {
                _sources.Remove(source);
            }
        }

        public float SampleHeatBonusAt(Vector2D position)
        {
            float total = 0f;
            for (int i = 0; i < _sources.Count; i++)
            {
                var src = _sources[i];
                if (!src.IsActive) continue;
                float dist = Vector2D.Distance(position, src.Position);
                total += src.GetHeatAtDistance(dist);
            }
            return total;
        }
    }

    public sealed class PlayerThermalState
    {
        public Vector2D Position { get; set; } = new Vector2D(0f, 0f);
        public float BodyTempC { get; set; } = 37.0f;
        public float CoatWindproof { get; set; } = 0.45f; // R_windproof: 0.45 base, up to 0.80
        public float CoatWetness { get; set; } = 0.0f;    // 0.0 .. 1.0
        public bool IsWearingMask { get; set; } = true;
        public bool IsIndoors { get; set; } = false;
        public float ShelterWindBlock { get; set; } = 0.0f; // 0.0 .. 1.0
        public bool IsSleeping { get; set; } = false;
        public BeddingTier SleepingBedding { get; set; } = BeddingTier.BareConcrete;
        public bool IsBeddingWet { get; set; } = false;
    }
}

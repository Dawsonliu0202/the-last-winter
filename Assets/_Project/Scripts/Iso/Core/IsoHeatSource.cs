using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>Heat emitted by a barrel stove / fire barrel in the continuous world.</summary>
    public sealed class IsoStoveHeatSource : IHeatSource
    {
        public IsoStoveState State { get; }
        public Vector2D Position { get; set; }
        public string SourceId { get; }
        public float EffectiveRadius { get; set; } = 3.4f;
        public float BaseHeatC { get; set; } = 26f;

        public IsoStoveHeatSource(string sourceId, Vector2D position, IsoStoveState state)
        {
            SourceId = sourceId ?? throw new ArgumentNullException(nameof(sourceId));
            Position = position;
            State = state ?? throw new ArgumentNullException(nameof(state));
        }

        public bool IsActive => State != null && State.IsLit;

        public float GetHeatAtDistance(float distMeters)
        {
            if (!IsActive || distMeters < 0f || distMeters > EffectiveRadius) return 0f;
            float center = BaseHeatC + Math.Max(0f, State.LastFuelHeatBonusC - 18f) * 0.6f;
            return center / (1f + 0.25f * distMeters * distMeters);
        }
    }
}

using System.Collections.Generic;

namespace ConcreteWinter.Core.Contracts
{
    public struct WorldHoverInfo
    {
        public bool Active;
        public string Label;
        public string SubLabel;
        public Vector2D WorldPosition;
        public float HeightOffset;
        public bool RequiresHold;
    }

    public struct WorldActionProgress
    {
        public bool Active;
        public float Progress01;
        public string Label;
        public Vector2D WorldPosition;
        public float HeightOffset;
    }

    public struct WorldFloatingNotice
    {
        public int Id;
        public string Text;
        public Vector2D WorldPosition;
        public float HeightOffset;
        public float AgeSeconds;
        public float LifetimeSeconds;
        public bool IsPositive;
    }

    public struct WorldNpcBadge
    {
        public string NpcId;
        public string BadgeSymbol;
        public string BarkText;
        public Vector2D WorldPosition;
        public float HeightOffset;
        public bool IsAlert;
    }

    public interface IWorldFeedbackSource
    {
        WorldHoverInfo HoverInfo { get; }
        WorldActionProgress ActionProgress { get; }
        IReadOnlyList<WorldFloatingNotice> FloatingNotices { get; }
        IReadOnlyList<WorldNpcBadge> NpcBadges { get; }
    }
}

using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>
    /// Generic multi-building, multi-floor world registry. Each floor (ground district,
    /// upstairs clinics, unfinished tower floors, mall upper levels, basements) lives as
    /// its own keyed IsoWorld with isolated collision, discovery fog and stove heat sources.
    /// </summary>
    public sealed partial class IsoGameSession
    {
        public const string GroundFloorId = "ground";
        public const string PharmacyFloor2Id = "pharmacy_f2";

        public string CurrentFloorId { get; private set; } = GroundFloorId;
        public int WorldCount => _floorWorlds.Count;
        public IReadOnlyCollection<string> FloorIds => _floorWorlds.Keys;
        internal IReadOnlyDictionary<string, IsoWorld> FloorWorlds => _floorWorlds;
        internal IReadOnlyDictionary<string, HashSet<IsoCell>> DiscoveredByFloorId => _discoveredByFloorId;

        internal void RestoreFloorPlacement(string floorId, float targetX, float targetY)
        {
            string resolvedId = (!string.IsNullOrEmpty(floorId) && _floorWorlds.ContainsKey(floorId))
                ? floorId
                : GroundFloorId;
            CurrentFloorId = resolvedId;
            World = _floorWorlds[resolvedId];
            Survival.CurrentFloor = _floorIndices.TryGetValue(resolvedId, out int idx) ? idx : 0;
            RebindActiveHeatSources();
            PlayerGridX = targetX;
            PlayerGridY = targetY;
            Player.Position = new Vector2D(PlayerGridX, PlayerGridY);
            _lastGlassCell = new IsoCell(IsoWorld.RoundToCell(PlayerGridX), IsoWorld.RoundToCell(PlayerGridY));
        }

        private readonly Dictionary<string, IsoWorld> _floorWorlds = new Dictionary<string, IsoWorld>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _floorIndices = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, HashSet<IsoCell>> _discoveredByFloorId = new Dictionary<string, HashSet<IsoCell>>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<IsoStoveHeatSource>> _stovesByFloorId = new Dictionary<string, List<IsoStoveHeatSource>>(StringComparer.Ordinal);

        public void RegisterFloor(string floorId, int floorIndex, IsoWorld world)
        {
            if (string.IsNullOrWhiteSpace(floorId)) throw new ArgumentException("Floor id is required.", nameof(floorId));
            if (world == null) throw new ArgumentNullException(nameof(world));

            _floorWorlds[floorId] = world;
            _floorIndices[floorId] = floorIndex;
            if (!_discoveredByFloorId.ContainsKey(floorId))
            {
                _discoveredByFloorId[floorId] = new HashSet<IsoCell>();
            }
            RegisterHeatSourcesForFloor(floorId, world);
        }

        public IsoWorld GetFloorWorld(string floorId)
        {
            if (string.IsNullOrEmpty(floorId)) return _floorWorlds.TryGetValue(GroundFloorId, out var g) ? g : World;
            return _floorWorlds.TryGetValue(floorId, out var world) ? world : null;
        }

        public IsoWorld GetFloorWorld(int floor)
        {
            if (floor == 0) return GetFloorWorld(GroundFloorId);
            if (floor == 1 && _floorWorlds.TryGetValue(PharmacyFloor2Id, out var pharmacy)) return pharmacy;
            foreach (var kv in _floorIndices)
            {
                if (kv.Value == floor && _floorWorlds.TryGetValue(kv.Key, out var world))
                {
                    return world;
                }
            }
            return null;
        }

        public HashSet<IsoCell> GetDiscoveredCells(string floorId)
        {
            string key = string.IsNullOrEmpty(floorId) ? GroundFloorId : floorId;
            if (!_discoveredByFloorId.TryGetValue(key, out var set))
            {
                set = new HashSet<IsoCell>();
                _discoveredByFloorId[key] = set;
            }
            return set;
        }

        public bool SwitchToFloor(string targetFloorId, float targetX, float targetY, bool notify = true, string customMessage = "")
        {
            string resolvedId = string.IsNullOrEmpty(targetFloorId) ? GroundFloorId : targetFloorId;
            if (!_floorWorlds.TryGetValue(resolvedId, out var targetWorld)) return false;

            CurrentFloorId = resolvedId;
            World = targetWorld;
            Survival.CurrentFloor = _floorIndices.TryGetValue(resolvedId, out int idx) ? idx : 0;
            RebindActiveHeatSources();

            PlayerGridX = targetX;
            PlayerGridY = targetY;
            Player.Position = new Vector2D(PlayerGridX, PlayerGridY);
            _lastGlassCell = null;
            UpdateEnvironmentContext();
            DiscoverAround(PlayerGridX, PlayerGridY, 3);

            if (notify && !string.IsNullOrEmpty(customMessage))
            {
                Notify(customMessage);
            }
            FloorChanged?.Invoke(Survival.CurrentFloor);
            NotifyChanged();
            return true;
        }

        private IsoActionResult TravelFloor(IsoEntity stairs)
        {
            if (stairs?.Stairs == null) return IsoActionResult.Fail("这里没有楼梯。");
            string targetId = !string.IsNullOrEmpty(stairs.Stairs.TargetFloorId)
                ? stairs.Stairs.TargetFloorId
                : (stairs.Stairs.Target == IsoStairsTarget.PharmacySecondFloor ? PharmacyFloor2Id : GroundFloorId);

            if (!_floorWorlds.ContainsKey(targetId)) return IsoActionResult.Fail("楼层还没有准备好。");

            string text = !string.IsNullOrEmpty(stairs.Stairs.TravelMessage)
                ? stairs.Stairs.TravelMessage
                : (targetId == GroundFloorId ? "顺着木梯回到一楼。" : "踩着窄木梯上了二楼。");

            SwitchToFloor(targetId, stairs.Stairs.TargetX, stairs.Stairs.TargetY, notify: true, customMessage: text);
            return IsoActionResult.Ok(text, "door_creak");
        }
    }
}

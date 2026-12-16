using System.Collections.Generic;
using ConcreteWinter.Iso.Core;
using UnityEngine;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// Turns the pure grid session into authored sprites: tiles, cut-away wall blocks,
    /// roofs, props, characters, stoves and pickups. No geometry is generated here; all
    /// visible pixels come from the asset library.
    /// </summary>
    public sealed class IsoWorldView : MonoBehaviour
    {
        private const int TileOrder = -10000;
        private const int WorldOrderBase = 1000;
        private const int RoofOrder = 20000;
        private const int RingOrder = 21000;

        private IsoGameSession _session;
        private IsoAssetLibrary _library;
        private Transform _root;
        private IsoEntity _hovered;
        private SpriteRenderer _ring;
        private GameObject _ringGo;

        private readonly Dictionary<string, IsoEntityView> _entityViews = new Dictionary<string, IsoEntityView>();
        private readonly Dictionary<string, GameObject> _roofGroups = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, GameObject> _frontWallGroups = new Dictionary<string, GameObject>();
        private string _activeBuildingId = "\u0000";
        private bool _subscribed;

        public IsoEntity Hovered => _hovered;

        public void Bind(IsoGameSession session, IsoAssetLibrary library)
        {
            _session = session;
            _library = library;
            if (_root != null) Destroy(_root.gameObject);
            _entityViews.Clear();
            _roofGroups.Clear();
            _frontWallGroups.Clear();
            _hovered = null;
            _activeBuildingId = "\u0000";

            _root = new GameObject("Iso_World_Visuals").transform;
            _root.SetParent(transform, false);

            BuildTiles();
            BuildWalls();
            BuildRoofs();
            BindEntities();
            BuildRing();
        }

        private void BuildBackdrop()
        {
            // A dark snowfield fills the space outside the authored district so the camera
            // never looks into the void when the player walks near a map edge. It is a
            // single tiled sprite and sits behind every ground tile.
            var sprite = _library.World("tile_bg_snowfield");
            if (sprite == null) return;
            var go = new GameObject("Backdrop_Snowfield");
            go.transform.SetParent(_root, false);
            go.transform.position = new Vector3(
                (_session.World.Width - _session.World.Height) * 0.5f,
                -(_session.World.Width + _session.World.Height - 2) * 0.25f,
                0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(260f, 180f);
            sr.sortingOrder = TileOrder - 10;
            // Darker than the playable snow so map edges read as "beyond the district",
            // not as more walkable ground.
            sr.color = new Color(0.62f, 0.68f, 0.72f, 1f);
        }

        private void BuildTiles()
        {
            BuildBackdrop();
            var root = new GameObject("Ground").transform;
            root.SetParent(_root, false);
            for (int y = 0; y < _session.World.Height; y++)
            {
                for (int x = 0; x < _session.World.Width; x++)
                {
                    var tile = _session.World.GetTile(x, y);
                    var go = new GameObject($"T_{x}_{y}");
                    go.transform.SetParent(root, false);
                    go.transform.position = IsoMath.GridToWorld(x, y);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _library.World(tile.ArtKey);
                    sr.sortingOrder = TileOrder;
                    sr.color = Color.white;
                }
            }
        }

        private void BuildWalls()
        {
            var rearRoot = new GameObject("Walls_Rear").transform;
            rearRoot.SetParent(_root, false);

            for (int y = 0; y < _session.World.Height; y++)
            {
                for (int x = 0; x < _session.World.Width; x++)
                {
                    var tile = _session.World.GetTile(x, y);
                    if (!tile.IsWall || string.IsNullOrEmpty(tile.WallArtKey)) continue;

                    Transform parent = rearRoot;
                    if (tile.HideWallWhenInside && !string.IsNullOrEmpty(tile.BuildingId))
                    {
                        if (!_frontWallGroups.TryGetValue(tile.BuildingId, out var front))
                        {
                            front = new GameObject("Walls_Front_" + tile.BuildingId);
                            front.transform.SetParent(_root, false);
                            _frontWallGroups[tile.BuildingId] = front;
                        }
                        parent = front.transform;
                    }

                    var building = string.IsNullOrEmpty(tile.BuildingId) ? null : _session.World.FindBuilding(tile.BuildingId);
                    int tiers = building != null ? Mathf.Max(1, building.WallTiers) : 1;
                    for (int tier = 0; tier < tiers; tier++)
                    {
                        var go = new GameObject($"Wall_{x}_{y}_t{tier}");
                        go.transform.SetParent(parent, false);
                        var center = IsoMath.GridToWorld(x, y);
                        go.transform.position = new Vector3(center.x, center.y - IsoMath.WallLift + tier * IsoMath.RoofLift, 0f);
                        var sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = _library.World(tile.WallArtKey);
                        sr.sortingOrder = WorldOrderBase + (x + y) * 20;
                    }
                }
            }
        }

        private void BuildRoofs()
        {
            for (int b = 0; b < _session.World.Buildings.Count; b++)
            {
                var building = _session.World.Buildings[b];
                if (!building.HideRoofWhenInside) continue;

                var group = new GameObject("Roof_" + building.Id);
                group.transform.SetParent(_root, false);
                _roofGroups[building.Id] = group;

                var sprite = _library.World(building.RoofArtKey);
                for (int y = building.MinY; y <= building.MaxY; y++)
                {
                    for (int x = building.MinX; x <= building.MaxX; x++)
                    {
                        if (!_session.World.InBounds(x, y)) continue;
                        var go = new GameObject($"RoofTile_{x}_{y}");
                        go.transform.SetParent(group.transform, false);
                        var center = IsoMath.GridToWorld(x, y);
                        go.transform.position = new Vector3(center.x, center.y + building.RoofLift, 0f);
                        var sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = sprite;
                        // Depth-sort each roof tile rather than parking every roof on
                        // top. A character standing in front of a shop must draw over
                        // its roof edge, while a character behind it stays occluded.
                        sr.sortingOrder = WorldOrderBase + (x + y) * 20 + 2;
                    }
                }
            }
        }

        private void BindEntities()
        {
            foreach (var entity in _session.World.Entities)
            {
                if (entity.Removed) continue;
                CreateEntityView(entity);
            }
        }

        private void BuildRing()
        {
            _ringGo = new GameObject("SelectionRing");
            _ringGo.transform.SetParent(_root, false);
            _ring = _ringGo.AddComponent<SpriteRenderer>();
            _ring.sprite = _library.World("fx_selection_ring");
            _ring.sortingOrder = RingOrder;
            _ring.color = new Color(1f, 0.86f, 0.55f, 0.95f);
            _ringGo.SetActive(false);
        }

        private IsoEntityView CreateEntityView(IsoEntity entity)
        {
            var go = new GameObject("Entity_" + entity.Id);
            go.transform.SetParent(_root, false);
            var view = go.AddComponent<IsoEntityView>();
            int order = EntitySortOrder(entity);
            view.Initialize(entity, _library, order);
            _entityViews[entity.Id] = view;
            return view;
        }

        public static Vector3 EntityBasePosition(IsoEntity entity)
        {
            var center = IsoMath.GridToWorld(entity.X, entity.Y);
            if (entity.RoofMounted)
            {
                return new Vector3(center.x, center.y + entity.RoofHeight, 0f);
            }
            float lift;
            if (entity.Door != null || (entity.Kind != IsoEntityKind.Npc && entity.Kind != IsoEntityKind.Dog && entity.Kind != IsoEntityKind.Pickup)) lift = -0.5f;
            else if (entity.Kind == IsoEntityKind.Npc || entity.Kind == IsoEntityKind.Dog) lift = -0.12f;
            else lift = -0.35f;
            return new Vector3(center.x, center.y + lift, 0f);
        }

        public static int EntitySortOrder(IsoEntity entity)
        {
            int depth = Mathf.RoundToInt((entity.X + entity.Y) * 20f);
            if (entity.RoofMounted) return WorldOrderBase + Mathf.RoundToInt((entity.X + entity.Y) * 20f) + 6 + entity.SortBias;
            return WorldOrderBase + depth + entity.SortBias;
        }

        private void LateUpdate()
        {
            if (_session == null) return;

            SyncEntityViews();
            UpdateCutaway();
            UpdateHoverRing();

            foreach (var kv in _entityViews)
            {
                var view = kv.Value;
                if (view == null || view.Entity == null || view.Entity.Removed) continue;
                if (view.gameObject.activeSelf) view.TickVisuals(view.Entity == _hovered);
            }
        }

        private void SyncEntityViews()
        {
            foreach (var entity in _session.World.Entities)
            {
                if (entity.Removed)
                {
                    if (_entityViews.TryGetValue(entity.Id, out var gone))
                    {
                        if (gone != null) Destroy(gone.gameObject);
                        _entityViews.Remove(entity.Id);
                    }
                    continue;
                }
                if (!_entityViews.ContainsKey(entity.Id)) CreateEntityView(entity);
            }
        }

        private void UpdateCutaway()
        {
            string activeId = string.Empty;
            var b = _session.World.GetBuildingAt(_session.PlayerGridX, _session.PlayerGridY);
            if (b != null && b.HideRoofWhenInside) activeId = b.Id;

            if (activeId == _activeBuildingId) return;
            _activeBuildingId = activeId;

            foreach (var kv in _roofGroups)
            {
                if (kv.Value != null) kv.Value.SetActive(kv.Key != activeId);
            }
            foreach (var kv in _frontWallGroups)
            {
                if (kv.Value != null) kv.Value.SetActive(kv.Key != activeId);
            }
            foreach (var kv in _entityViews)
            {
                var view = kv.Value;
                if (view == null || view.Entity == null) continue;
                bool hidden = !string.IsNullOrEmpty(activeId) && view.Entity.CutawayWithBuilding &&
                              string.Equals(view.Entity.BuildingId, activeId);
                view.gameObject.SetActive(!hidden);
            }
        }

        public void SetHovered(IsoEntity entity)
        {
            if (_hovered == entity) return;
            _hovered = entity;
        }

        private void UpdateHoverRing()
        {
            if (_ringGo == null) return;
            if (_hovered == null || _hovered.Removed)
            {
                if (_ringGo.activeSelf) _ringGo.SetActive(false);
                return;
            }
            if (!_ringGo.activeSelf) _ringGo.SetActive(true);
            var center = IsoMath.GridToWorld(_hovered.X, _hovered.Y);
            _ringGo.transform.position = new Vector3(center.x, center.y - 0.12f, 0f);
            var s = Mathf.Max(1f, Mathf.Max(1f, _hovered.Cells.Count * 0.75f));
            _ringGo.transform.localScale = new Vector3(s, s, 1f);
        }

        public IsoEntityView FindView(IsoEntity entity)
        {
            if (entity == null) return null;
            _entityViews.TryGetValue(entity.Id, out var view);
            return view;
        }

        public bool IsEntityClickable(IsoEntityView view)
        {
            return view != null && view.Entity != null && !view.Entity.Removed && view.gameObject.activeInHierarchy && view.Entity.IsInteractive;
        }

        public IsoEntity FindEntityAtWorldPoint(Vector2 worldPoint)
        {
            var hits = Physics2D.OverlapPointAll(worldPoint);
            IsoEntityView best = null;
            int bestOrder = int.MinValue;
            for (int i = 0; i < hits.Length; i++)
            {
                var view = hits[i].GetComponentInParent<IsoEntityView>();
                if (!IsEntityClickable(view)) continue;
                int order = view.Renderer != null ? view.Renderer.sortingOrder : int.MinValue;
                if (order > bestOrder)
                {
                    bestOrder = order;
                    best = view;
                }
            }
            return best?.Entity;
        }
    }
}

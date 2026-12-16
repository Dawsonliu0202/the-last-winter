using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Simulation;
using ConcreteWinter.Presentation.Rendering;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;

namespace ConcreteWinter.Presentation.World
{
    /// <summary>
    /// Builds and streams the 7 enclosed 44m x 44m districts of Grayport with distant city skyline horizons,
    /// marked asphalt roads, crosswalks, raised sidewalks, glowing 24h storefronts, streetlamps,
    /// physical colliders on walls/locked doors, steam/spark FX, and interactive raycast targets.
    /// </summary>
    public sealed class GrayportWorldPresenter : MonoBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        [Header("Core Materials")]
        [SerializeField] private Material _billboardTemplateMat;
        [SerializeField] private Material _groundAsphaltMat;
        [SerializeField] private Material _groundDirtMat;
        [SerializeField] private Material _groundMallTileMat;
        [SerializeField] private Material _concretePillarMat;
        [SerializeField] private Material _brickWallMat;
        [SerializeField] private Material _roofDitherMat;

        [Header("Urban Architectural Textures")]
        [SerializeField] private Texture2D _texRoadMarked;
        [SerializeField] private Texture2D _texCrosswalk;
        [SerializeField] private Texture2D _texSidewalk;
        [SerializeField] private Texture2D _texStorefront24h;
        [SerializeField] private Texture2D _texPharmacyFront;
        [SerializeField] private Texture2D _texOverpassConcrete;
        [SerializeField] private Texture2D _texFrozenRiver;
        [SerializeField] private Texture2D _texMallShelf;

        [Header("Pixel Sprites & FX")]
        [SerializeField] private Texture2D _sprPasserby;
        [SerializeField] private Texture2D _sprPasserbyAlt1;
        [SerializeField] private Texture2D _sprPasserbyAlt2;
        [SerializeField] private Texture2D _sprLaoZhou;
        [SerializeField] private Texture2D _sprLaoLang;
        [SerializeField] private Texture2D _sprGuard;
        [SerializeField] private Texture2D _sprThug;
        [SerializeField] private Texture2D _sprDogIdle;
        [SerializeField] private Texture2D _sprDogHostile;
        [SerializeField] private Texture2D _sprBarrelStove;
        [SerializeField] private Texture2D _sprBarrelStoveAlt;
        [SerializeField] private Texture2D _sprChimneyStove;
        [SerializeField] private Texture2D _sprCardboard;
        [SerializeField] private Texture2D _sprFoamBed;
        [SerializeField] private Texture2D _sprWoodBed;
        [SerializeField] private Texture2D _sprWindbreak;
        [SerializeField] private Texture2D _sprAlertBells;
        [SerializeField] private Texture2D _sprStorageCrate;
        [SerializeField] private Texture2D _sprTreeStump;
        [SerializeField] private Texture2D _sprTwigs;
        [SerializeField] private Texture2D _sprTrashBin;
        [SerializeField] private Texture2D _sprWoodFurniture;
        [SerializeField] private Texture2D _sprRollingShutter;
        [SerializeField] private Texture2D _sprZooGate;
        [SerializeField] private Texture2D _sprScrapPile;
        [SerializeField] private Texture2D _sprCoalPile;
        [SerializeField] private Texture2D _sprAtmKiosk;
        [SerializeField] private Texture2D _sprShopCounter;
        [SerializeField] private Texture2D _sprRadioProp;
        [SerializeField] private Texture2D _sprLegacyCorpse;
        [SerializeField] private Texture2D _sprMemoryClue;
        [SerializeField] private Texture2D _sprFerrisWheel;
        [SerializeField] private Texture2D _sprGlassShards;
        [SerializeField] private Texture2D _sprSignpost;
        [SerializeField] private Texture2D _sprStreetlamp;
        [SerializeField] private Texture2D _sprAbandonedCar;
        [SerializeField] private Texture2D _sprDeadTree;
        [SerializeField] private Texture2D _sprBusStop;
        [SerializeField] private Texture2D _sprSubwayCanopy;
        [SerializeField] private Texture2D _sprChainFence;
        [SerializeField] private Texture2D _sprCircusArch;
        [SerializeField] private Texture2D _sprBearSign;
        [SerializeField] private Texture2D _sprSkylineBackdrop;
        [SerializeField] private Texture2D _texEmberSoft;
        [SerializeField] private Texture2D _texSteamSoft;

        private SimulationEngine _sim;
        private IsometricPerspectiveCameraRig _cameraRig;
        private readonly Dictionary<ZoneId, GameObject> _zoneRoots = new Dictionary<ZoneId, GameObject>();
        private readonly Dictionary<ZoneId, FloorVisibilityManager> _floorManagers = new Dictionary<ZoneId, FloorVisibilityManager>();
        private readonly List<WorldEntityView> _nodeViews = new List<WorldEntityView>();
        private readonly List<ShelterSiteView> _shelterViews = new List<ShelterSiteView>();
        private readonly List<AiActorView> _aiViews = new List<AiActorView>();
        private readonly List<Material> _runtimeMaterials = new List<Material>();
        private NavMeshSurface _localNavSurface;
        private ZoneId _activeZone = (ZoneId)(-1);
        private int _activeFloor = -1;
        private int _passerbySeed;

        public IReadOnlyList<WorldEntityView> NodeViews => _nodeViews;
        public IReadOnlyList<ShelterSiteView> ShelterViews => _shelterViews;
        public IReadOnlyList<AiActorView> AiViews => _aiViews;

        public void ConfigureMaterialsAndUrbanTextures(
            Material billboardTemplate, Material groundAsphalt, Material groundDirt, Material groundMallTile,
            Material concretePillar, Material brickWall, Material roofDither,
            Texture2D roadMarked, Texture2D crosswalk, Texture2D sidewalk, Texture2D storefront24h,
            Texture2D pharmacyFront, Texture2D overpassConcrete, Texture2D frozenRiver, Texture2D mallShelf)
        {
            _billboardTemplateMat = billboardTemplate;
            _groundAsphaltMat = groundAsphalt;
            _groundDirtMat = groundDirt;
            _groundMallTileMat = groundMallTile;
            _concretePillarMat = concretePillar;
            _brickWallMat = brickWall;
            _roofDitherMat = roofDither;

            _texRoadMarked = roadMarked;
            _texCrosswalk = crosswalk;
            _texSidewalk = sidewalk;
            _texStorefront24h = storefront24h;
            _texPharmacyFront = pharmacyFront;
            _texOverpassConcrete = overpassConcrete;
            _texFrozenRiver = frozenRiver;
            _texMallShelf = mallShelf;
        }

        public void ConfigureSpritesAndFx(
            Texture2D passerby, Texture2D passerbyAlt1, Texture2D passerbyAlt2,
            Texture2D laoZhou, Texture2D laoLang, Texture2D guard, Texture2D thug,
            Texture2D dogIdle, Texture2D dogHostile, Texture2D barrelStove, Texture2D barrelStoveAlt, Texture2D chimneyStove,
            Texture2D cardboard, Texture2D foamBed, Texture2D woodBed, Texture2D windbreak,
            Texture2D alertBells, Texture2D storageCrate, Texture2D treeStump, Texture2D twigs,
            Texture2D trashBin, Texture2D woodFurniture, Texture2D rollingShutter, Texture2D zooGate,
            Texture2D scrapPile, Texture2D coalPile, Texture2D atmKiosk, Texture2D shopCounter,
            Texture2D radioProp, Texture2D legacyCorpse, Texture2D memoryClue, Texture2D ferrisWheel,
            Texture2D glassShards, Texture2D signpost, Texture2D streetlamp, Texture2D abandonedCar,
            Texture2D deadTree, Texture2D busStop, Texture2D subwayCanopy, Texture2D chainFence,
            Texture2D circusArch, Texture2D bearSign, Texture2D skylineBackdrop,
            Texture2D emberSoft, Texture2D steamSoft)
        {
            _sprPasserby = passerby;
            _sprPasserbyAlt1 = passerbyAlt1;
            _sprPasserbyAlt2 = passerbyAlt2;
            _sprLaoZhou = laoZhou;
            _sprLaoLang = laoLang;
            _sprGuard = guard;
            _sprThug = thug;
            _sprDogIdle = dogIdle;
            _sprDogHostile = dogHostile;
            _sprBarrelStove = barrelStove;
            _sprBarrelStoveAlt = barrelStoveAlt;
            _sprChimneyStove = chimneyStove;
            _sprCardboard = cardboard;
            _sprFoamBed = foamBed;
            _sprWoodBed = woodBed;
            _sprWindbreak = windbreak;
            _sprAlertBells = alertBells;
            _sprStorageCrate = storageCrate;
            _sprTreeStump = treeStump;
            _sprTwigs = twigs;
            _sprTrashBin = trashBin;
            _sprWoodFurniture = woodFurniture;
            _sprRollingShutter = rollingShutter;
            _sprZooGate = zooGate;
            _sprScrapPile = scrapPile;
            _sprCoalPile = coalPile;
            _sprAtmKiosk = atmKiosk;
            _sprShopCounter = shopCounter;
            _sprRadioProp = radioProp;
            _sprLegacyCorpse = legacyCorpse;
            _sprMemoryClue = memoryClue;
            _sprFerrisWheel = ferrisWheel;
            _sprGlassShards = glassShards;
            _sprSignpost = signpost;
            _sprStreetlamp = streetlamp;
            _sprAbandonedCar = abandonedCar;
            _sprDeadTree = deadTree;
            _sprBusStop = busStop;
            _sprSubwayCanopy = subwayCanopy;
            _sprChainFence = chainFence;
            _sprCircusArch = circusArch;
            _sprBearSign = bearSign;
            _sprSkylineBackdrop = skylineBackdrop;
            _texEmberSoft = emberSoft;
            _texSteamSoft = steamSoft;
        }

        public void Bind(SimulationEngine sim, IsometricPerspectiveCameraRig cameraRig)
        {
            _sim = sim;
            _cameraRig = cameraRig;
            RebuildWorldVisuals();
            SwitchActiveZone(sim.Survival.CurrentZone, sim.Survival.CurrentFloor);
        }

        public void RebuildWorldVisuals()
        {
            ClearChildren();
            if (_sim == null) return;

            EnsureFallbackMaterials();
            _passerbySeed = 0;

            foreach (ZoneId zone in Enum.GetValues(typeof(ZoneId)))
            {
                var root = new GameObject($"Zone_{zone}");
                root.transform.SetParent(transform, false);
                _zoneRoots[zone] = root;

                var fvm = root.AddComponent<FloorVisibilityManager>();
                _floorManagers[zone] = fvm;

                BuildZoneGeometry(zone, root.transform, fvm);
            }

            foreach (var node in _sim.World.Nodes.Values)
            {
                if (!_zoneRoots.TryGetValue(node.Zone, out var root)) continue;
                var go = new GameObject();
                go.transform.SetParent(root.transform, false);
                var view = go.AddComponent<WorldEntityView>();
                var (tex, size) = ResolveNodeSprite(node.Kind);
                view.Initialize(node, _billboardTemplateMat, tex, size);
                _nodeViews.Add(view);
                _floorManagers[node.Zone].RegisterFloorObject(node.FloorIndex, go);
            }

            foreach (var shelter in _sim.World.Shelters.Values)
            {
                if (!_zoneRoots.TryGetValue(shelter.Zone, out var root)) continue;
                var go = new GameObject();
                go.transform.SetParent(root.transform, false);
                var view = go.AddComponent<ShelterSiteView>();
                view.Initialize(
                    shelter, _billboardTemplateMat,
                    _sprWindbreak, _sprCardboard, _sprFoamBed, _sprWoodBed,
                    _sprBarrelStove, _sprBarrelStoveAlt, _sprChimneyStove,
                    _sprAlertBells, _sprStorageCrate, _texEmberSoft, _texSteamSoft);
                _shelterViews.Add(view);
                _floorManagers[shelter.Zone].RegisterFloorObject(shelter.FloorIndex, go);
            }

            var aiRoot = new GameObject("AI_Actors_Container");
            aiRoot.transform.SetParent(transform, false);
            foreach (var actor in _sim.AiEcosystem.Actors)
            {
                var go = new GameObject();
                go.transform.SetParent(aiRoot.transform, false);
                var view = go.AddComponent<AiActorView>();
                var (tex, alt, size) = ResolveActorSprite(actor.Kind);
                view.Initialize(actor, _billboardTemplateMat, tex, alt, size);
                _aiViews.Add(view);
            }

            _activeZone = (ZoneId)(-1);
            _activeFloor = -1;
        }

        public void TriggerNodeHitEffect(string nodeId)
        {
            for (int i = 0; i < _nodeViews.Count; i++)
            {
                if (_nodeViews[i].NodeId == nodeId)
                {
                    _nodeViews[i].TriggerHitShake();
                    SpawnImpactBurst(_nodeViews[i].transform.position + Vector3.up * 0.7f);
                    break;
                }
            }
        }

        public void RefreshLocalNavMeshIncremental()
        {
            if (_localNavSurface == null)
            {
                _localNavSurface = gameObject.GetComponent<NavMeshSurface>() ?? gameObject.AddComponent<NavMeshSurface>();
                _localNavSurface.collectObjects = CollectObjects.Volume;
                _localNavSurface.size = new Vector3(16f, 6f, 16f);
            }
            if (_sim != null)
            {
                _localNavSurface.center = new Vector3(_sim.Player.Position.X, 0f, _sim.Player.Position.Z);
            }
            if (_localNavSurface.navMeshData == null)
                _localNavSurface.BuildNavMesh();
            else
                _localNavSurface.UpdateNavMesh(_localNavSurface.navMeshData);
        }

        private void Update()
        {
            if (_sim == null) return;

            if (_sim.Survival.CurrentZone != _activeZone || _sim.Survival.CurrentFloor != _activeFloor)
            {
                SwitchActiveZone(_sim.Survival.CurrentZone, _sim.Survival.CurrentFloor);
            }

            for (int i = 0; i < _nodeViews.Count; i++)
            {
                var nv = _nodeViews[i];
                if (nv.Node.Zone == _activeZone) nv.RefreshState();
            }

            for (int i = 0; i < _shelterViews.Count; i++)
            {
                var sv = _shelterViews[i];
                if (sv.Shelter.Zone == _activeZone) sv.RefreshVisuals();
            }

            for (int i = 0; i < _aiViews.Count; i++)
            {
                _aiViews[i].Sync(_activeZone, _activeFloor, _sim.AiEcosystem.LaoLangStatus);
            }
        }

        public void SwitchActiveZone(ZoneId zone, int floor)
        {
            _activeZone = zone;
            _activeFloor = floor;

            foreach (var kv in _zoneRoots)
            {
                if (kv.Value != null) kv.Value.SetActive(kv.Key == zone);
            }

            if (_floorManagers.TryGetValue(zone, out var fvm))
            {
                bool indoorRoofFade = zone == ZoneId.AbandonedMall || floor > 0 || zone == ZoneId.BridgeHub;
                fvm.SetActiveFloor(floor, fadeRoofs: indoorRoofFade);
            }

            if (_cameraRig != null)
            {
                _cameraRig.SetIndoorMode(zone == ZoneId.AbandonedMall || zone == ZoneId.UnfinishedBuilding);
            }
        }

        public (WorldNodeState Node, ShelterState Shelter, NpcEntityState Npc, Vector3 WorldAnchor, string VerbLabel) FindInteractionTarget(Ray? mouseRay, float maxRange = 3.5f)
        {
            if (_sim == null) return default;

            foreach (var nv in _nodeViews) nv.SetHighlighted(false);
            foreach (var av in _aiViews) av.SetHighlighted(false);

            Vector2D playerPos = _sim.Player.Position;

            // 1. Check mouse hover ray first if within generous reach (4.8m)
            if (mouseRay.HasValue)
            {
                var hits = Physics.RaycastAll(mouseRay.Value, 65f);
                Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var hit in hits)
                {
                    var nv = hit.collider.GetComponentInParent<WorldEntityView>();
                    if (nv != null && nv.gameObject.activeInHierarchy && nv.Node.Zone == _activeZone && nv.Node.FloorIndex == _activeFloor)
                    {
                        if (Vector2D.Distance(playerPos, nv.Node.Position) <= 5.0f)
                        {
                            nv.SetHighlighted(true);
                            return (nv.Node, null, null, nv.transform.position + Vector3.up * 1.45f, ResolveNodeVerb(nv.Node));
                        }
                    }

                    var sv = hit.collider.GetComponentInParent<ShelterSiteView>();
                    if (sv != null && sv.gameObject.activeInHierarchy && sv.Shelter.Zone == _activeZone && sv.Shelter.FloorIndex == _activeFloor)
                    {
                        if (Vector2D.Distance(playerPos, sv.Shelter.Position) <= 5.2f)
                        {
                            return (null, sv.Shelter, null, sv.transform.position + Vector3.up * 1.6f, $"生火 / 休息 · {sv.Shelter.DisplayName}");
                        }
                    }

                    var av = hit.collider.GetComponentInParent<AiActorView>();
                    if (av != null && av.gameObject.activeInHierarchy && (av.State.Kind == NpcKind.StrayDog || av.State.Kind == NpcKind.LaoLang || av.State.Kind == NpcKind.Thug))
                    {
                        if (Vector2D.Distance(playerPos, av.State.Position) <= 5.0f)
                        {
                            av.SetHighlighted(true);
                            return (null, null, av.State, av.transform.position + Vector3.up * 1.4f, ResolveNpcVerb(av.State));
                        }
                    }
                }
            }

            // 2. Fallback: nearest interactable within reach
            WorldNodeState bestNode = null;
            WorldEntityView bestNv = null;
            float bestDist = maxRange;

            foreach (var nv in _nodeViews)
            {
                if (nv.Node.Zone != _activeZone || nv.Node.FloorIndex != _activeFloor || !nv.gameObject.activeSelf) continue;
                float d = Vector2D.Distance(playerPos, nv.Node.Position);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestNode = nv.Node;
                    bestNv = nv;
                }
            }

            ShelterState bestShelter = null;
            ShelterSiteView bestSv = null;
            float bestShelterDist = maxRange;
            foreach (var sv in _shelterViews)
            {
                if (sv.Shelter.Zone != _activeZone || sv.Shelter.FloorIndex != _activeFloor) continue;
                float d = Vector2D.Distance(playerPos, sv.Shelter.Position);
                if (d < bestShelterDist)
                {
                    bestShelterDist = d;
                    bestShelter = sv.Shelter;
                    bestSv = sv;
                }
            }

            NpcEntityState bestNpc = null;
            AiActorView bestAv = null;
            float bestNpcDist = maxRange;
            foreach (var av in _aiViews)
            {
                if (!av.gameObject.activeSelf) continue;
                if (av.State.Kind != NpcKind.StrayDog && av.State.Kind != NpcKind.LaoLang) continue;
                float d = Vector2D.Distance(playerPos, av.State.Position);
                if (d < bestNpcDist)
                {
                    bestNpcDist = d;
                    bestNpc = av.State;
                    bestAv = av;
                }
            }

            if (bestNode != null && bestDist <= bestShelterDist && bestDist <= bestNpcDist)
            {
                bestNv?.SetHighlighted(true);
                return (bestNode, bestShelter, null, bestNv.transform.position + Vector3.up * 1.45f, ResolveNodeVerb(bestNode));
            }
            if (bestNpc != null && bestNpcDist <= bestShelterDist)
            {
                bestAv?.SetHighlighted(true);
                return (null, bestShelter, bestNpc, bestAv.transform.position + Vector3.up * 1.4f, ResolveNpcVerb(bestNpc));
            }
            if (bestShelter != null)
            {
                return (null, bestShelter, null, bestSv.transform.position + Vector3.up * 1.6f, $"生火 / 休息 · {bestShelter.DisplayName}");
            }

            return default;
        }

        private static string ResolveNodeVerb(WorldNodeState node)
        {
            if (node.IsLocked) return $"长按左键/Space 破拆 · {node.DisplayName}";
            return node.Kind switch
            {
                WorldNodeKind.TreeStump or WorldNodeKind.WoodFurniture => $"长按左键/Space 劈砍 · {node.DisplayName}",
                WorldNodeKind.LaoZhouShop or WorldNodeKind.ConvenienceStore or WorldNodeKind.Pharmacy => $"交易 · {node.DisplayName}",
                WorldNodeKind.ZonePortal => $"通行 · {node.DisplayName}",
                _ => $"翻找 / 拾取 · {node.DisplayName}"
            };
        }

        private static string ResolveNpcVerb(NpcEntityState npc)
        {
            return npc.Kind switch
            {
                NpcKind.StrayDog => npc.DogState == StrayDogState.Hostile ? "长按重击 / 蹲下[C]安抚" : $"投喂驯服 ({npc.DogFeedCount}/3)",
                NpcKind.LaoLang => "分食给老狼",
                NpcKind.Thug => "长按挥斧击退",
                _ => npc.DisplayName
            };
        }

        private void BuildZoneGeometry(ZoneId zone, Transform parent, FloorVisibilityManager fvm)
        {
            Material groundMat = zone switch
            {
                ZoneId.AbandonedMall => _groundMallTileMat,
                ZoneId.NorthWasteland or ZoneId.AbandonedPark => _groundDirtMat,
                _ => _groundAsphaltMat
            };

            var ground = CreateRoofMaskedGround(zone, parent, groundMat);
            fvm.RegisterFloorObject(0, ground);

            // Horizon cityscape ring on all outdoor zones to eliminate black void edges
            if (zone != ZoneId.AbandonedMall)
            {
                BuildSkylineHorizonRing(parent);
            }

            // Perimeter physical boundary walls/fences
            BuildZonePerimeter(zone, parent);

            switch (zone)
            {
                case ZoneId.BridgeHub:
                    BuildBridgeHub(parent, fvm);
                    break;
                case ZoneId.CommercialStreet:
                    BuildCommercialStreet(parent);
                    break;
                case ZoneId.OldResidential:
                    BuildOldResidential(parent, fvm);
                    break;
                case ZoneId.NorthWasteland:
                    BuildNorthWasteland(parent);
                    break;
                case ZoneId.UnfinishedBuilding:
                    BuildUnfinishedBuilding(parent, fvm);
                    break;
                case ZoneId.AbandonedPark:
                    BuildAbandonedPark(parent);
                    break;
                case ZoneId.AbandonedMall:
                    BuildAbandonedMall(parent, fvm);
                    break;
            }
        }

        private void BuildBridgeHub(Transform parent, FloorVisibilityManager fvm)
        {
            // Marked asphalt road & raised sidewalk along the south-north corridor
            CreateGroundStrip(parent, "Road_Asphalt", new Vector3(0f, 0.015f, -5.5f), new Vector2(8.5f, 15f), MakeGroundMaterial(_texRoadMarked, 1f, 0.7f));
            CreateGroundStrip(parent, "Crosswalk_South", new Vector3(0f, 0.02f, -10.5f), new Vector2(8.5f, 3.2f), MakeGroundMaterial(_texCrosswalk, 1f, 0.6f));
            CreateGroundStrip(parent, "Sidewalk_Underpass", new Vector3(0f, 0.018f, 2.5f), new Vector2(16f, 6.5f), MakeGroundMaterial(_texSidewalk, 0.5f, 0.1f));

            // Concrete overpass colonnade framing the central fire-barrel bay (no pillar dead-center!)
            Material overpassMat = MakeGroundMaterial(_texOverpassConcrete, 0.4f, 0.2f);
            float[] northCols = { -6.0f, -2.8f, 2.8f, 6.0f };
            for (int i = 0; i < northCols.Length; i++)
            {
                CreateSolidBox(parent, $"Overpass_Pillar_N_{i}", new Vector3(northCols[i], 2.4f, 4.4f), new Vector3(1.35f, 4.8f, 1.35f), overpassMat);
            }
            CreateSolidBox(parent, "Overpass_Pillar_S_L", new Vector3(-5.2f, 2.4f, -0.8f), new Vector3(1.35f, 4.8f, 1.35f), overpassMat);
            CreateSolidBox(parent, "Overpass_Pillar_S_R", new Vector3(5.2f, 2.4f, -0.8f), new Vector3(1.35f, 4.8f, 1.35f), overpassMat);
            var deck = CreateSolidBox(parent, "Overpass_Deck", new Vector3(0f, 5.1f, 2.0f), new Vector3(26f, 0.85f, 6.8f), _roofDitherMat, withCollider: false);
            fvm.RegisterRoofDither(deck.AddComponent<RoofDitherController>());

            // Lao Zhou's scrap shack on west side + warm bulb
            CreateSolidBox(parent, "LaoZhou_ShackWall", new Vector3(-6.8f, 1.4f, 4.2f), new Vector3(4.2f, 2.8f, 0.4f), _brickWallMat);
            CreateSolidBox(parent, "LaoZhou_ShackSide", new Vector3(-8.8f, 1.4f, 2.5f), new Vector3(0.4f, 2.8f, 3.6f), _brickWallMat);
            CreatePointLight(parent, "LaoZhou_WarmBulb", new Vector3(-5.2f, 2.5f, 3.0f), new Color(1.0f, 0.72f, 0.36f, 1f), 3.6f, 6.5f);

            // East Abandoned Bungalow
            CreateSolidBox(parent, "Bungalow_NorthWall", new Vector3(8.5f, 1.5f, 7.6f), new Vector3(5.2f, 3.0f, 0.4f), _brickWallMat);
            CreateSolidBox(parent, "Bungalow_EastWall", new Vector3(11.0f, 1.5f, 5.6f), new Vector3(0.4f, 3.0f, 4.4f), _brickWallMat);
            var bRoof = CreateSolidBox(parent, "Bungalow_Roof", new Vector3(8.5f, 3.1f, 5.6f), new Vector3(5.5f, 0.25f, 4.6f), _roofDitherMat, withCollider: false);
            fvm.RegisterRoofDither(bRoof.AddComponent<RoofDitherController>());

            // Steam vent mist emitter on west sidewalk
            CreateSteamVentEmitter(parent, new Vector3(-7.5f, 0.2f, -4.5f));

            // Streetlamps, abandoned snow-capped car, dead trees
            CreateStreetlamp(parent, new Vector3(-5.5f, 0f, -7.2f), warmAmber: true);
            CreateStreetlamp(parent, new Vector3(5.5f, 0f, -7.2f), warmAmber: true);
            CreatePropBillboard(parent, "Parked_Car", new Vector3(6.8f, 0f, -3.5f), new Vector2(2.4f, 1.5f), _sprAbandonedCar, solidCollider: true);
            CreatePropBillboard(parent, "DeadTree_NW", new Vector3(-11.5f, 0f, 9.5f), new Vector2(2.2f, 3.3f), _sprDeadTree, solidCollider: true);
        }

        private void BuildCommercialStreet(Transform parent)
        {
            // Wide horizontal asphalt boulevard + crosswalks + tiled sidewalks
            CreateGroundStrip(parent, "MainRoad_EW", new Vector3(0f, 0.015f, -0.8f), new Vector2(36f, 7.5f), MakeGroundMaterial(_texRoadMarked, 1f, 0.8f), rotate90: true);
            CreateGroundStrip(parent, "Crosswalk_Mid", new Vector3(0f, 0.02f, -0.8f), new Vector2(3.6f, 7.5f), MakeGroundMaterial(_texCrosswalk, 1f, 0.7f));
            CreateGroundStrip(parent, "Sidewalk_North", new Vector3(0f, 0.018f, 5.8f), new Vector2(34f, 6.0f), MakeGroundMaterial(_texSidewalk, 0.6f, 0.55f));
            CreateGroundStrip(parent, "Sidewalk_South", new Vector3(0f, 0.018f, -7.5f), new Vector2(34f, 5.8f), MakeGroundMaterial(_texSidewalk, 0.6f, 0.55f));

            // Glowing 24h Convenience Store + Pharmacy + ATM enclosure
            var storeMat = MakeUnlitSignMaterial(_texStorefront24h);
            CreateSolidBox(parent, "Store_24H_Facade", new Vector3(6.0f, 2.2f, 7.2f), new Vector3(6.2f, 4.4f, 2.6f), storeMat);
            CreatePointLight(parent, "Store_WindowSpill", new Vector3(6.0f, 2.2f, 4.8f), new Color(1.0f, 0.78f, 0.42f, 1f), 4.8f, 8.5f);

            var pharmMat = MakeUnlitSignMaterial(_texPharmacyFront);
            CreateSolidBox(parent, "Pharmacy_Facade", new Vector3(11.5f, 2.0f, -7.5f), new Vector3(5.2f, 4.0f, 2.4f), pharmMat);
            CreatePointLight(parent, "Pharmacy_GreenSpill", new Vector3(9.2f, 2.0f, -5.2f), new Color(0.40f, 0.92f, 0.68f, 1f), 3.4f, 6.5f);

            CreateSolidBox(parent, "ATM_Enclosure", new Vector3(-5.8f, 1.45f, 5.6f), new Vector3(3.2f, 2.9f, 0.45f), _concretePillarMat);
            CreatePropBillboard(parent, "ATM_KioskProp", new Vector3(-4.5f, 0f, 4.8f), new Vector2(1.25f, 1.75f), _sprAtmKiosk, solidCollider: false);
            CreatePointLight(parent, "ATM_CyanGlow", new Vector3(-4.5f, 1.6f, 4.0f), new Color(0.45f, 0.85f, 1.0f, 1f), 2.8f, 5.5f);

            // Subway canopy & bus stop & parked cars & streetlamps
            CreatePropBillboard(parent, "Subway_Canopy", new Vector3(-1.5f, 0f, -8.5f), new Vector2(3.6f, 2.8f), _sprSubwayCanopy, solidCollider: true);
            CreatePropBillboard(parent, "BusStop_Sign", new Vector3(-8.2f, 0f, 3.6f), new Vector2(1.4f, 2.2f), _sprBusStop, solidCollider: true);
            CreatePropBillboard(parent, "StreetCar_1", new Vector3(-7.8f, 0f, -1.8f), new Vector2(2.4f, 1.5f), _sprAbandonedCar, solidCollider: true);
            CreatePropBillboard(parent, "StreetCar_2", new Vector3(9.5f, 0f, 0.4f), new Vector2(2.4f, 1.5f), _sprAbandonedCar, solidCollider: true);

            CreateStreetlamp(parent, new Vector3(-9.5f, 0f, 3.4f), warmAmber: true);
            CreateStreetlamp(parent, new Vector3(1.5f, 0f, 3.4f), warmAmber: true);
            CreateStreetlamp(parent, new Vector3(-4.5f, 0f, -4.8f), warmAmber: false);
            CreateStreetlamp(parent, new Vector3(6.5f, 0f, -4.8f), warmAmber: true);
        }

        private void BuildOldResidential(Transform parent, FloorVisibilityManager fvm)
        {
            CreateGroundStrip(parent, "River_FrozenBank", new Vector3(0f, 0.015f, -11.5f), new Vector2(38f, 7.0f), MakeGroundMaterial(_texFrozenRiver, 0.6f, 0.4f));
            CreateGroundStrip(parent, "Sidewalk_River", new Vector3(0f, 0.018f, -4.5f), new Vector2(34f, 6.0f), MakeGroundMaterial(_texSidewalk, 0.5f, 0.6f));

            CreateSolidBox(parent, "Tenement_Block_N", new Vector3(6.5f, 2.5f, 9.2f), new Vector3(12f, 5.0f, 2.5f), _brickWallMat);
            CreateSolidBox(parent, "GuardBooth_Walls", new Vector3(-3.5f, 1.3f, 4.6f), new Vector3(3.4f, 2.6f, 0.4f), _brickWallMat);
            var boothRoof = CreateSolidBox(parent, "GuardBooth_Roof", new Vector3(-3.5f, 2.7f, 3.2f), new Vector3(3.6f, 0.25f, 3.2f), _roofDitherMat, withCollider: false);
            fvm.RegisterRoofDither(boothRoof.AddComponent<RoofDitherController>());

            CreateStreetlamp(parent, new Vector3(-6.5f, 0f, -2.0f), warmAmber: true);
            CreatePropBillboard(parent, "River_DeadTree1", new Vector3(9.5f, 0f, -6.5f), new Vector2(2.2f, 3.2f), _sprDeadTree, solidCollider: true);
            CreatePropBillboard(parent, "River_DeadTree2", new Vector3(-9.8f, 0f, -7.2f), new Vector2(2.0f, 3.0f), _sprDeadTree, solidCollider: true);
        }

        private void BuildNorthWasteland(Transform parent)
        {
            Material fenceMat = _concretePillarMat;
            for (int x = -12; x <= 12; x += 6)
            {
                CreatePropBillboard(parent, $"DeadTree_{x}", new Vector3(x, 0f, 10.5f), new Vector2(2.4f, 3.4f), _sprDeadTree, solidCollider: true);
            }
            CreatePropBillboard(parent, "Wasteland_TreeL", new Vector3(-11.0f, 0f, -3.5f), new Vector2(2.3f, 3.3f), _sprDeadTree, solidCollider: true);
            CreatePropBillboard(parent, "Wasteland_TreeR", new Vector3(10.5f, 0f, 3.5f), new Vector2(2.3f, 3.3f), _sprDeadTree, solidCollider: true);
            CreateSolidBox(parent, "Rusty_RailTrack_1", new Vector3(0f, 0.06f, -5.8f), new Vector3(30f, 0.12f, 0.22f), fenceMat, withCollider: false);
            CreateSolidBox(parent, "Rusty_RailTrack_2", new Vector3(0f, 0.06f, -4.4f), new Vector3(30f, 0.12f, 0.22f), fenceMat, withCollider: false);
        }

        private void BuildUnfinishedBuilding(Transform parent, FloorVisibilityManager fvm)
        {
            Material colMat = MakeGroundMaterial(_texOverpassConcrete, 0.5f, 0.2f);
            for (int cx = -7; cx <= 7; cx += 7)
            {
                for (int cz = -6; cz <= 6; cz += 6)
                {
                    CreateSolidBox(parent, $"RebarCol_{cx}_{cz}", new Vector3(cx, 2.2f, cz), new Vector3(0.75f, 4.4f, 0.75f), colMat);
                }
            }
            // Floor 1 concrete slab + enclosed foreman office walls around bld_door_1 (-5, -2)
            var slab = CreateSolidBox(parent, "Floor1_Slab", new Vector3(0f, 0.04f, 0f), new Vector3(22f, 0.08f, 22f), colMat, withCollider: false);
            fvm.RegisterFloorObject(1, slab);

            var fWall1 = CreateSolidBox(parent, "Foreman_WallW", new Vector3(-8.5f, 1.5f, -5.0f), new Vector3(0.4f, 3.0f, 6.2f), _brickWallMat);
            var fWall2 = CreateSolidBox(parent, "Foreman_WallN", new Vector3(-7.0f, 1.5f, -2.0f), new Vector3(1.8f, 3.0f, 0.4f), _brickWallMat);
            var fWall3 = CreateSolidBox(parent, "Foreman_WallE", new Vector3(-3.0f, 1.5f, -5.0f), new Vector3(0.4f, 3.0f, 6.2f), _brickWallMat);
            fvm.RegisterFloorObject(1, fWall1);
            fvm.RegisterFloorObject(1, fWall2);
            fvm.RegisterFloorObject(1, fWall3);
        }

        private void BuildAbandonedPark(Transform parent)
        {
            CreatePropBillboard(parent, "Landmark_FerrisWheel", new Vector3(-1.5f, 0f, 10.5f), new Vector2(5.2f, 5.2f), _sprFerrisWheel, solidCollider: true);
            CreatePropBillboard(parent, "Circus_Arch", new Vector3(6.5f, 0f, 5.0f), new Vector2(3.6f, 3.0f), _sprCircusArch, solidCollider: true);
            CreatePropBillboard(parent, "Park_Tree_1", new Vector3(9.5f, 0f, -5.5f), new Vector2(2.2f, 3.2f), _sprDeadTree, solidCollider: true);
            CreatePropBillboard(parent, "Park_Tree_2", new Vector3(-9.5f, 0f, -6.0f), new Vector2(2.2f, 3.2f), _sprDeadTree, solidCollider: true);

            // Old Bear Enclosure (NW corner around (-6.5, 6.5) gated by park_zoo_gate)
            CreatePropBillboard(parent, "Bear_Sign", new Vector3(-4.2f, 0f, 5.2f), new Vector2(1.25f, 1.5f), _sprBearSign, solidCollider: false);
            CreatePropBillboard(parent, "Zoo_Fence_E", new Vector3(-4.3f, 0f, 8.2f), new Vector2(2.6f, 2.0f), _sprChainFence, solidCollider: true);
            CreatePropBillboard(parent, "Zoo_Fence_S", new Vector3(-9.2f, 0f, 6.5f), new Vector2(2.6f, 2.0f), _sprChainFence, solidCollider: true);
        }

        private void BuildAbandonedMall(Transform parent, FloorVisibilityManager fvm)
        {
            Material shelfMat = MakeGroundMaterial(_texMallShelf, 0.5f, 0f);
            CreateSolidBox(parent, "Mall_NorthWall", new Vector3(0f, 2.2f, 13.0f), new Vector3(26f, 4.4f, 0.6f), _concretePillarMat);
            CreateSolidBox(parent, "Mall_Shelf_Left", new Vector3(-7.6f, 1.2f, 2.2f), new Vector3(2.4f, 2.4f, 1.0f), shelfMat);
            CreateSolidBox(parent, "Mall_Shelf_Mid", new Vector3(-1.5f, 1.2f, 5.8f), new Vector3(4.2f, 2.4f, 0.9f), shelfMat);
            CreateSolidBox(parent, "Mall_Shelf_Right", new Vector3(7.0f, 1.2f, -1.5f), new Vector3(1.2f, 2.4f, 5.2f), shelfMat);

            // Dim green emergency exit bulbs + pale skylight shaft so interior remains readable yet eerie
            CreatePointLight(parent, "Mall_ExitLight_NW", new Vector3(-6.2f, 2.7f, 4.5f), new Color(0.32f, 0.92f, 0.60f, 1f), 3.4f, 11.0f);
            CreatePointLight(parent, "Mall_ExitLight_SE", new Vector3(5.8f, 2.7f, -4.0f), new Color(0.36f, 0.85f, 0.68f, 1f), 3.0f, 10.0f);
            CreatePointLight(parent, "Mall_SkylightFill", new Vector3(0f, 3.6f, 0.5f), new Color(0.45f, 0.58f, 0.78f, 1f), 2.2f, 14.0f);

            var roof = CreateSolidBox(parent, "Mall_DarkRoof", new Vector3(0f, 4.8f, 0f), new Vector3(28f, 0.35f, 28f), _roofDitherMat, withCollider: false);
            roof.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var roofCtrl = roof.AddComponent<RoofDitherController>();
            roofCtrl.SetMinOpacity(0f);
            fvm.RegisterRoofDither(roofCtrl);
        }

        private void BuildSkylineHorizonRing(Transform parent)
        {
            if (_sprSkylineBackdrop == null) return;
            var mat = MakeUnlitSignMaterial(_sprSkylineBackdrop, alphaClip: true);
            (Vector3 Pos, float Yaw)[] edges =
            {
                (new Vector3(0f, 5.2f, 25.5f), 0f),
                (new Vector3(0f, 5.2f, -25.5f), 180f),
                (new Vector3(25.5f, 5.2f, 0f), 90f),
                (new Vector3(-25.5f, 5.2f, 0f), -90f)
            };
            foreach (var (pos, yaw) in edges)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "Skyline_Horizon";
                q.transform.SetParent(parent, false);
                q.transform.localPosition = pos;
                q.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                q.transform.localScale = new Vector3(54f, 13.5f, 1f);
                Destroy(q.GetComponent<Collider>());
                q.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
        }

        private void BuildZonePerimeter(ZoneId zone, Transform parent)
        {
            // Invisible boundary colliders at +-14.5m + chain-link fences on visible edges
            float bound = 14.5f;
            CreateInvisibleBarrier(parent, "Bound_N", new Vector3(0f, 1.5f, bound), new Vector3(30f, 3f, 0.5f));
            CreateInvisibleBarrier(parent, "Bound_S", new Vector3(0f, 1.5f, -bound), new Vector3(30f, 3f, 0.5f));
            CreateInvisibleBarrier(parent, "Bound_E", new Vector3(bound, 1.5f, 0f), new Vector3(0.5f, 3f, 30f));
            CreateInvisibleBarrier(parent, "Bound_W", new Vector3(-bound, 1.5f, 0f), new Vector3(0.5f, 3f, 30f));

            if (zone == ZoneId.NorthWasteland || zone == ZoneId.AbandonedPark)
            {
                for (int x = -12; x <= 12; x += 4)
                {
                    if (Mathf.Abs(x) <= 2) continue; // leave road gap
                    CreatePropBillboard(parent, $"PerimeterFence_S_{x}", new Vector3(x, 0f, -13.5f), new Vector2(3.6f, 1.8f), _sprChainFence, solidCollider: false);
                }
            }
        }

        private void CreateStreetlamp(Transform parent, Vector3 pos, bool warmAmber)
        {
            CreatePropBillboard(parent, "Streetlamp", pos, new Vector2(1.0f, 3.2f), _sprStreetlamp, solidCollider: true);
            Color c = warmAmber ? new Color(1.0f, 0.70f, 0.32f, 1f) : new Color(0.60f, 0.84f, 1.0f, 1f);
            CreatePointLight(parent, "Lamp_Light", pos + new Vector3(0.4f, 2.7f, 0f), c, 3.6f, 8.0f);
        }

        private void CreateSteamVentEmitter(Transform parent, Vector3 pos)
        {
            var go = new GameObject("SteamVent_Mist");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 2.5f;
            main.startSpeed = 0.7f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
            main.startColor = new Color(0.80f, 0.88f, 0.94f, 0.25f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = new ParticleSystem.MinMaxCurve(1.1f);
            var sh = Shader.Find("ConcreteWinter/PixelWeatherParticle") ?? Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            if (_texSteamSoft != null) mat.SetTexture("_BaseMap", _texSteamSoft);
            _runtimeMaterials.Add(mat);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        }

        private void SpawnImpactBurst(Vector3 pos)
        {
            var go = new GameObject("ImpactBurst");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.duration = 0.35f;
            main.startLifetime = 0.35f;
            main.startSpeed = 3.2f;
            main.startSize = 0.12f;
            main.startColor = new Color(1.0f, 0.72f, 0.28f, 0.95f);
            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;
            var sh = Shader.Find("ConcreteWinter/PixelWeatherParticle") ?? Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            if (_texEmberSoft != null) mat.SetTexture("_BaseMap", _texEmberSoft);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            Destroy(go, 1.0f);
        }

        private GameObject CreateRoofMaskedGround(ZoneId zone, Transform parent, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "Ground_32ppm";
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(4.4f, 1f, 4.4f); // 44m x 44m full vista

            var mf = go.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Mesh mesh = Instantiate(mf.sharedMesh);
                var verts = mesh.vertices;
                var colors = new Color[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                {
                    float wx = verts[i].x * 4.4f;
                    float wz = verts[i].z * 4.4f;
                    bool underCover = zone == ZoneId.AbandonedMall
                                      || (zone == ZoneId.BridgeHub && wz > -1.4f && wz < 5.4f && Mathf.Abs(wx) < 12.5f);
                    colors[i] = new Color(underCover ? 0f : 1f, 1f, 1f, 1f);
                }
                mesh.colors = colors;
                mf.sharedMesh = mesh;
            }

            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.receiveShadows = true;
            return go;
        }

        private void CreateGroundStrip(Transform parent, string name, Vector3 pos, Vector2 size, Material mat, bool rotate90 = false)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = pos;
            quad.transform.localRotation = Quaternion.Euler(90f, rotate90 ? 90f : 0f, 0f);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            Destroy(quad.GetComponent<Collider>());
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.receiveShadows = true;
        }

        private static GameObject CreateSolidBox(Transform parent, string objName, Vector3 pos, Vector3 scale, Material mat, bool withCollider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (!withCollider) Destroy(go.GetComponent<Collider>());
            var mr = go.GetComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static void CreateInvisibleBarrier(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            bc.isTrigger = false;
        }

        private static void CreatePointLight(Transform parent, string name, Vector3 pos, Color col, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private void CreatePropBillboard(Transform parent, string objName, Vector3 pos, Vector2 size, Texture2D tex, bool solidCollider)
        {
            var root = new GameObject(objName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Sprite";
            quad.transform.SetParent(root.transform, false);
            quad.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            Destroy(quad.GetComponent<Collider>());

            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _billboardTemplateMat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            mr.receiveShadows = true;
            if (tex != null)
            {
                var mpb = new MaterialPropertyBlock();
                mr.GetPropertyBlock(mpb);
                mpb.SetTexture(BaseMapId, tex);
                mr.SetPropertyBlock(mpb);
            }

            if (solidCollider)
            {
                var col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.8f, 0f);
                col.size = new Vector3(Mathf.Min(1.6f, size.x * 0.65f), 1.6f, 0.8f);
                col.isTrigger = false;
            }
        }

        private Material MakeGroundMaterial(Texture2D tex, float tileScale, float snowMult)
        {
            var sh = Shader.Find("ConcreteWinter/SnowWetGround") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(sh);
            if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_TileScale")) mat.SetFloat("_TileScale", tileScale);
            if (mat.HasProperty("_SnowMultiplier")) mat.SetFloat("_SnowMultiplier", snowMult);
            _runtimeMaterials.Add(mat);
            return mat;
        }

        private Material MakeUnlitSignMaterial(Texture2D tex, bool alphaClip = false)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            if (alphaClip && mat.HasProperty("_AlphaClip"))
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.5f);
                mat.EnableKeyword("_ALPHATEST_ON");
            }
            _runtimeMaterials.Add(mat);
            return mat;
        }

        private (Texture2D Tex, Vector2 Size) ResolveNodeSprite(WorldNodeKind kind)
        {
            return kind switch
            {
                WorldNodeKind.TrashBin or WorldNodeKind.BakeryBackdoor => (_sprTrashBin, new Vector2(1.0f, 1.12f)),
                WorldNodeKind.TreeBranchPile => (_sprTwigs, new Vector2(1.0f, 0.75f)),
                WorldNodeKind.TreeStump => (_sprTreeStump, new Vector2(1.05f, 1.05f)),
                WorldNodeKind.WoodFurniture => (_sprWoodFurniture, new Vector2(1.25f, 1.12f)),
                WorldNodeKind.RollingShutter => (_sprRollingShutter, new Vector2(2.2f, 2.0f)),
                WorldNodeKind.ZooIronGate => (_sprZooGate, new Vector2(2.2f, 2.0f)),
                WorldNodeKind.ScrapPile => (_sprScrapPile, new Vector2(1.05f, 0.90f)),
                WorldNodeKind.CoalPile => (_sprCoalPile, new Vector2(1.05f, 0.90f)),
                WorldNodeKind.LaoZhouShop => (_sprStorageCrate, new Vector2(1.25f, 1.25f)),
                WorldNodeKind.ConvenienceStore or WorldNodeKind.Pharmacy => (_sprShopCounter, new Vector2(1.5f, 1.5f)),
                WorldNodeKind.RadioProp => (_sprRadioProp, new Vector2(0.75f, 0.75f)),
                WorldNodeKind.LegacyCorpse => (_sprLegacyCorpse, new Vector2(1.25f, 1.0f)),
                WorldNodeKind.MemoryClue => (_sprMemoryClue, new Vector2(0.75f, 0.75f)),
                WorldNodeKind.GlassShards => (_sprGlassShards, new Vector2(1.1f, 0.7f)),
                WorldNodeKind.ZonePortal => (_sprSignpost, new Vector2(1.0f, 1.5f)),
                _ => (_sprCardboard, new Vector2(1.0f, 1.0f))
            };
        }

        private (Texture2D Primary, Texture2D Alt, Vector2 Size) ResolveActorSprite(NpcKind kind)
        {
            if (kind == NpcKind.Passerby)
            {
                int idx = (_passerbySeed++) % 3;
                Texture2D pTex = idx switch
                {
                    1 => _sprPasserbyAlt1 ?? _sprPasserby,
                    2 => _sprPasserbyAlt2 ?? _sprPasserby,
                    _ => _sprPasserby
                };
                return (pTex, null, new Vector2(2.0f, 2.0f));
            }
            return kind switch
            {
                NpcKind.LaoZhou => (_sprLaoZhou, null, new Vector2(2.0f, 2.0f)),
                NpcKind.LaoLang => (_sprLaoLang, null, new Vector2(2.0f, 2.0f)),
                NpcKind.SecurityGuard => (_sprGuard, null, new Vector2(2.0f, 2.0f)),
                NpcKind.Thug => (_sprThug, null, new Vector2(2.0f, 2.0f)),
                NpcKind.StrayDog => (_sprDogIdle, _sprDogHostile, new Vector2(36f / 32f, 28f / 32f)),
                _ => (_sprPasserby, null, new Vector2(2.0f, 2.0f))
            };
        }

        private void EnsureFallbackMaterials()
        {
            var urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (_billboardTemplateMat == null)
            {
                _billboardTemplateMat = new Material(Shader.Find("ConcreteWinter/LitPixelBillboard") ?? urpLit);
            }
            if (_groundAsphaltMat == null) _groundAsphaltMat = new Material(Shader.Find("ConcreteWinter/SnowWetGround") ?? urpLit);
            if (_groundDirtMat == null) _groundDirtMat = _groundAsphaltMat;
            if (_groundMallTileMat == null) _groundMallTileMat = _groundAsphaltMat;
            if (_concretePillarMat == null) _concretePillarMat = _groundAsphaltMat;
            if (_brickWallMat == null) _brickWallMat = _groundAsphaltMat;
            if (_roofDitherMat == null) _roofDitherMat = new Material(Shader.Find("ConcreteWinter/RoofDither") ?? urpLit);
        }

        private void ClearChildren()
        {
            _zoneRoots.Clear();
            _floorManagers.Clear();
            _nodeViews.Clear();
            _shelterViews.Clear();
            _aiViews.Clear();
            for (int i = 0; i < _runtimeMaterials.Count; i++)
            {
                if (_runtimeMaterials[i] != null) Destroy(_runtimeMaterials[i]);
            }
            _runtimeMaterials.Clear();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }
    }
}

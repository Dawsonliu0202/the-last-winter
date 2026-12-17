using System.Collections.Generic;
using ConcreteWinter.Iso.Core;
using ConcreteWinter.Iso.Core.WorldGen;
using UnityEngine;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// Chunked 2D isometric world renderer:
    /// - Packs ground tile sprites into a point-filtered atlas and bakes each 16x16 chunk
    ///   into a single MeshRenderer (reducing a 112x82 map from 9,184 ground GameObjects to
    ///   42 chunks, and a 320x240 sandbox from 76,800 to 300 chunks).
    /// - Groups rear walls into 16x16 chunks and frustum-culls ground, wall and roof chunks
    ///   against the active orthographic camera every frame.
    /// - Preserves exact per-cell isometric depth sorting for walls, roofs, props and actors.
    /// </summary>
    public sealed class IsoWorldView : MonoBehaviour
    {
        public const int ChunkSize = 16;

        private const int TileOrder = -10000;
        private const int WorldOrderBase = 1000;
        private const int RingOrder = 21000;
        private const float CullMarginWorld = 6.5f;

        private sealed class ChunkGroup
        {
            public GameObject Root;
            public Rect WorldRect;
            public Mesh Mesh;
        }

        private IsoGameSession _session;
        private IsoAssetLibrary _library;
        private Transform _root;
        private IsoEntity _hovered;
        private SpriteRenderer _ring;
        private GameObject _ringGo;

        private Texture2D _groundAtlas;
        private Texture2D _roofAtlas;
        private Material _roofMaterial;
        private Material _groundMaterial;
        private readonly List<ChunkGroup> _groundChunks = new List<ChunkGroup>();
        private readonly List<ChunkGroup> _wallChunks = new List<ChunkGroup>();
        private readonly Dictionary<string, ChunkGroup> _roofGroups = new Dictionary<string, ChunkGroup>();
        private readonly Dictionary<string, GameObject> _frontWallGroups = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, IsoEntityView> _entityViews = new Dictionary<string, IsoEntityView>();
        private string _activeBuildingId = "\u0000";

        public IsoEntity Hovered => _hovered;
        public int TotalGroundChunks => _groundChunks.Count;
        public int ActiveGroundChunks { get; private set; }
        public int TotalWallChunks => _wallChunks.Count;
        public int ActiveWallChunks { get; private set; }

        public void Bind(IsoGameSession session, IsoAssetLibrary library)
        {
            _session = session;
            _library = library;
            ReleaseResources();

            _root = new GameObject("Iso_World_Visuals").transform;
            _root.SetParent(transform, false);

            BuildBackdrop();
            BuildChunkedGround();
            BuildChunkedWalls();
            BuildRoofs();
            BindEntities();
            BuildRing();
            UpdateChunkVisibility(force: true);
        }

        private void OnDestroy()
        {
            ReleaseResources();
        }

        private void ReleaseResources()
        {
            for (int i = 0; i < _groundChunks.Count; i++)
            {
                if (_groundChunks[i].Mesh != null) Destroy(_groundChunks[i].Mesh);
            }
            _groundChunks.Clear();
            _wallChunks.Clear();
            _roofGroups.Clear();
            _frontWallGroups.Clear();
            _entityViews.Clear();
            _hovered = null;
            _activeBuildingId = "\u0000";

            if (_groundMaterial != null)
            {
                Destroy(_groundMaterial);
                _groundMaterial = null;
            }
            if (_groundAtlas != null)
            {
                Destroy(_groundAtlas);
                _groundAtlas = null;
            }
            for (int i = 0; i < _roofGroups.Count; i++)
            {
                // ChunkGroup.Mesh on roofs is the per-building baked plane
            }
            if (_roofMaterial != null)
            {
                Destroy(_roofMaterial);
                _roofMaterial = null;
            }
            if (_roofAtlas != null)
            {
                Destroy(_roofAtlas);
                _roofAtlas = null;
            }
            if (_root != null)
            {
                Destroy(_root.gameObject);
                _root = null;
            }
        }

        private void BuildBackdrop()
        {
            var sprite = _library.World("tile_bg_snowfield");
            if (sprite == null) return;
            var go = new GameObject("Backdrop_Snowfield");
            go.transform.SetParent(_root, false);
            int w = _session.World.Width;
            int h = _session.World.Height;
            go.transform.position = new Vector3(
                (w - h) * 0.5f,
                -(w + h - 2) * 0.25f,
                0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(Mathf.Max(720f, (w + h) * 1.55f), Mathf.Max(460f, (w + h) * 1.05f));
            sr.sortingOrder = TileOrder - 10;
            sr.color = new Color(0.62f, 0.68f, 0.72f, 1f);
        }

        private void BuildChunkedGround()
        {
            var world = _session.World;
            var groundRoot = new GameObject("Ground_Chunks").transform;
            groundRoot.SetParent(_root, false);

            // 1. Collect all unique readable ground sprites and pack them into a crisp point atlas.
            var uniqueKeys = new List<string>();
            var keyToIndex = new Dictionary<string, int>();
            for (int y = 0; y < world.Height; y++)
            {
                for (int x = 0; x < world.Width; x++)
                {
                    string key = world.GetTile(x, y).ArtKey ?? string.Empty;
                    if (keyToIndex.ContainsKey(key)) continue;
                    var sp = _library.World(key);
                    if (sp != null && sp.texture != null && sp.texture.isReadable)
                    {
                        keyToIndex[key] = uniqueKeys.Count;
                        uniqueKeys.Add(key);
                    }
                }
            }

            Dictionary<string, Rect> uvByKey = null;
            if (uniqueKeys.Count > 0)
            {
                uvByKey = BuildGroundAtlas(uniqueKeys);
            }

            int chunksX = (world.Width + ChunkSize - 1) / ChunkSize;
            int chunksY = (world.Height + ChunkSize - 1) / ChunkSize;

            for (int cy = 0; cy < chunksY; cy++)
            {
                for (int cx = 0; cx < chunksX; cx++)
                {
                    int x0 = cx * ChunkSize;
                    int y0 = cy * ChunkSize;
                    int x1 = Mathf.Min(world.Width, x0 + ChunkSize);
                    int y1 = Mathf.Min(world.Height, y0 + ChunkSize);

                    var chunkGo = new GameObject($"GroundChunk_{cx}_{cy}");
                    chunkGo.transform.SetParent(groundRoot, false);

                    var verts = new List<Vector3>(256 * 4);
                    var uvs = new List<Vector2>(256 * 4);
                    var colors = new List<Color>(256 * 4);
                    var tris = new List<int>(256 * 6);

                    float minX = float.MaxValue;
                    float minY = float.MaxValue;
                    float maxX = float.MinValue;
                    float maxY = float.MinValue;

                    for (int y = y0; y < y1; y++)
                    {
                        for (int x = x0; x < x1; x++)
                        {
                            var tile = world.GetTile(x, y);
                            Vector2 center = IsoMath.GridToWorld(x, y);
                            var sp = _library.World(tile.ArtKey);
                            float halfW = sp != null ? sp.bounds.extents.x : 1f;
                            float halfH = sp != null ? sp.bounds.extents.y : 0.5f;

                            if (center.x - halfW < minX) minX = center.x - halfW;
                            if (center.x + halfW > maxX) maxX = center.x + halfW;
                            if (center.y - halfH < minY) minY = center.y - halfH;
                            if (center.y + halfH > maxY) maxY = center.y + halfH;

                            if (uvByKey != null && uvByKey.TryGetValue(tile.ArtKey ?? string.Empty, out Rect uvRect))
                            {
                                int vBase = verts.Count;
                                verts.Add(new Vector3(center.x - halfW, center.y - halfH, 0f));
                                verts.Add(new Vector3(center.x + halfW, center.y - halfH, 0f));
                                verts.Add(new Vector3(center.x + halfW, center.y + halfH, 0f));
                                verts.Add(new Vector3(center.x - halfW, center.y + halfH, 0f));

                                uvs.Add(new Vector2(uvRect.xMin, uvRect.yMin));
                                uvs.Add(new Vector2(uvRect.xMax, uvRect.yMin));
                                uvs.Add(new Vector2(uvRect.xMax, uvRect.yMax));
                                uvs.Add(new Vector2(uvRect.xMin, uvRect.yMax));

                                colors.Add(Color.white);
                                colors.Add(Color.white);
                                colors.Add(Color.white);
                                colors.Add(Color.white);

                                tris.Add(vBase + 0);
                                tris.Add(vBase + 2);
                                tris.Add(vBase + 1);
                                tris.Add(vBase + 0);
                                tris.Add(vBase + 3);
                                tris.Add(vBase + 2);
                            }
                            else
                            {
                                // Graceful fallback if a sprite was not imported as readable.
                                var tileGo = new GameObject($"T_{x}_{y}");
                                tileGo.transform.SetParent(chunkGo.transform, false);
                                tileGo.transform.position = center;
                                var sr = tileGo.AddComponent<SpriteRenderer>();
                                sr.sprite = sp;
                                sr.sortingOrder = TileOrder;
                                sr.color = Color.white;
                            }
                        }
                    }

                    Mesh mesh = null;
                    if (verts.Count > 0 && _groundMaterial != null)
                    {
                        mesh = new Mesh { name = $"GroundMesh_{cx}_{cy}" };
                        mesh.SetVertices(verts);
                        mesh.SetUVs(0, uvs);
                        mesh.SetColors(colors);
                        mesh.SetTriangles(tris, 0);
                        mesh.RecalculateBounds();

                        var mf = chunkGo.AddComponent<MeshFilter>();
                        mf.sharedMesh = mesh;
                        var mr = chunkGo.AddComponent<MeshRenderer>();
                        mr.sharedMaterial = _groundMaterial;
                        mr.sortingOrder = TileOrder;
                        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                    }

                    if (minX > maxX) { minX = maxX = 0f; minY = maxY = 0f; }
                    _groundChunks.Add(new ChunkGroup
                    {
                        Root = chunkGo,
                        WorldRect = Rect.MinMaxRect(minX, minY, maxX, maxY),
                        Mesh = mesh
                    });
                }
            }
        }

        private Dictionary<string, Rect> BuildGroundAtlas(List<string> keys)
        {
            const int pad = 2;
            int maxW = 64;
            int maxH = 32;
            for (int i = 0; i < keys.Count; i++)
            {
                var sp = _library.World(keys[i]);
                if (sp == null) continue;
                int w = Mathf.RoundToInt(sp.rect.width);
                int h = Mathf.RoundToInt(sp.rect.height);
                if (w > maxW) maxW = w;
                if (h > maxH) maxH = h;
            }

            int cellW = maxW + pad * 2;
            int cellH = maxH + pad * 2;
            int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(keys.Count)));
            int rows = Mathf.Max(1, Mathf.CeilToInt((float)keys.Count / cols));
            int atlasW = Mathf.NextPowerOfTwo(cols * cellW);
            int atlasH = Mathf.NextPowerOfTwo(rows * cellH);

            _groundAtlas = new Texture2D(atlasW, atlasH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "IsoGroundChunkAtlas"
            };
            var clear = new Color32[atlasW * atlasH];
            _groundAtlas.SetPixels32(clear);

            var uvs = new Dictionary<string, Rect>(keys.Count);
            for (int i = 0; i < keys.Count; i++)
            {
                var sp = _library.World(keys[i]);
                if (sp == null || sp.texture == null) continue;

                int c = i % cols;
                int r = i / cols;
                int dstX = c * cellW + pad;
                int dstY = r * cellH + pad;
                int sx = Mathf.RoundToInt(sp.rect.x);
                int sy = Mathf.RoundToInt(sp.rect.y);
                int sw = Mathf.RoundToInt(sp.rect.width);
                int sh = Mathf.RoundToInt(sp.rect.height);

                Color[] pixels = sp.texture.GetPixels(sx, sy, sw, sh);
                _groundAtlas.SetPixels(dstX, dstY, sw, sh, pixels);

                // Slight half-texel inset keeps point sampling locked strictly inside the tile.
                float epsX = 0.05f / atlasW;
                float epsY = 0.05f / atlasH;
                uvs[keys[i]] = Rect.MinMaxRect(
                    (float)dstX / atlasW + epsX,
                    (float)dstY / atlasH + epsY,
                    (float)(dstX + sw) / atlasW - epsX,
                    (float)(dstY + sh) / atlasH - epsY);
            }

            _groundAtlas.Apply(false, true);

            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                _groundMaterial = new Material(shader)
                {
                    name = "IsoGroundChunkMat",
                    mainTexture = _groundAtlas
                };
            }
            return uvs;
        }

        private void BuildChunkedWalls()
        {
            var world = _session.World;
            var rearRoot = new GameObject("Walls_Rear_Chunks").transform;
            rearRoot.SetParent(_root, false);

            var rearChunkByCoord = new Dictionary<(int cx, int cy), ChunkGroup>();

            for (int y = 0; y < world.Height; y++)
            {
                for (int x = 0; x < world.Width; x++)
                {
                    var tile = world.GetTile(x, y);
                    if (!tile.IsWall || string.IsNullOrEmpty(tile.WallArtKey)) continue;

                    var building = string.IsNullOrEmpty(tile.BuildingId) ? null : world.FindBuilding(tile.BuildingId);
                    int tiers = building != null ? Mathf.Max(1, building.WallTiers) : 1;
                    Vector2 center = IsoMath.GridToWorld(x, y);

                    Transform parent;
                    ChunkGroup rearChunk = null;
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
                    else
                    {
                        var key = (x / ChunkSize, y / ChunkSize);
                        if (!rearChunkByCoord.TryGetValue(key, out rearChunk))
                        {
                            var go = new GameObject($"WallChunk_{key.Item1}_{key.Item2}");
                            go.transform.SetParent(rearRoot, false);
                            rearChunk = new ChunkGroup
                            {
                                Root = go,
                                WorldRect = Rect.MinMaxRect(center.x - 1.5f, center.y - 1.5f, center.x + 1.5f, center.y + 4.5f)
                            };
                            rearChunkByCoord[key] = rearChunk;
                            _wallChunks.Add(rearChunk);
                        }
                        parent = rearChunk.Root.transform;
                    }

                    for (int tier = 0; tier < tiers; tier++)
                    {
                        var go = new GameObject($"Wall_{x}_{y}_t{tier}");
                        go.transform.SetParent(parent, false);
                        float wy = center.y - IsoMath.WallLift + tier * IsoMath.RoofLift;
                        go.transform.position = new Vector3(center.x, wy, 0f);
                        var sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = _library.World(tile.WallArtKey);
                        sr.sortingOrder = WorldOrderBase + (x + y) * 20;

                        // Sparse facade overlay (window / shutter / crack / fascia) drawn one
                        // order above its base wall. Detail cells are rare (a few hundred over
                        // the whole map) and cull with their chunk like any other wall object.
                        if (!string.IsNullOrEmpty(tile.WallDetailArtKey) && _library.HasWorld(tile.WallDetailArtKey))
                        {
                            var detGo = new GameObject($"WallDetail_{x}_{y}_t{tier}");
                            detGo.transform.SetParent(parent, false);
                            detGo.transform.position = new Vector3(center.x, wy, 0f);
                            var detSr = detGo.AddComponent<SpriteRenderer>();
                            detSr.sprite = _library.World(tile.WallDetailArtKey);
                            detSr.sortingOrder = WorldOrderBase + (x + y) * 20 + 1;
                        }

                        if (rearChunk != null)
                        {
                            rearChunk.WorldRect = Encapsulate(rearChunk.WorldRect, center.x - 1.2f, wy - 0.5f, center.x + 1.2f, wy + 3.0f);
                        }
                    }
                }
            }
        }

        /// <summary>Roof tile art key for one footprint cell (border rim vs hash-varied interior).</summary>
        private string RoofKeyFor(IsoBuilding building, int x, int y, int roofSeed)
        {
            string key = RoofSurfacePlanner.IsPerimeter(building, x, y)
                ? RoofSurfacePlanner.EdgeKey(building.RoofArtKey)
                : RoofSurfacePlanner.VariantKey(building.RoofArtKey, x, y, roofSeed);
            if (!_library.HasWorld(key)) key = building.RoofArtKey;
            return key;
        }

        /// <summary>
        /// Bakes each building's whole roof plane into ONE mesh backed by a shared point-filtered
        /// roof atlas. A 320x240 city used to spawn ~9,000 roof GameObjects; a 448x320 city would
        /// spawn ~16,000, which is the thing that actually blocks map expansion.
        /// </summary>
        private void BuildRoofs()
        {
            // 1. Collect every roof art key used by any building, then build one atlas.
            var keys = new List<string>();
            var seen = new HashSet<string>();
            for (int b = 0; b < _session.World.Buildings.Count; b++)
            {
                var building = _session.World.Buildings[b];
                if (!building.HideRoofWhenInside) continue;
                int roofSeed = IsoWorldGenContext.Hash(building.MinX, building.MinY, 377);
                for (int y = building.MinY; y <= building.MaxY; y++)
                {
                    for (int x = building.MinX; x <= building.MaxX; x++)
                    {
                        if (!_session.World.InBounds(x, y)) continue;
                        if (building.Footprint != null && !building.Footprint.Contains(x, y)) continue;
                        string key = RoofKeyFor(building, x, y, roofSeed);
                        if (seen.Add(key)) keys.Add(key);
                    }
                }
            }

            Dictionary<string, Rect> uvByKey = null;
            if (keys.Count > 0) uvByKey = BuildRoofAtlas(keys);

            // 2. Bake one quad mesh per building.
            for (int b = 0; b < _session.World.Buildings.Count; b++)
            {
                var building = _session.World.Buildings[b];
                if (!building.HideRoofWhenInside) continue;

                var group = new GameObject("Roof_" + building.Id);
                group.transform.SetParent(_root, false);

                var verts = new List<Vector3>(256);
                var uvs = new List<Vector2>(256);
                var tris = new List<int>(384);
                float minX = float.MaxValue, minY = float.MaxValue;
                float maxX = float.MinValue, maxY = float.MinValue;

                int roofSeed = IsoWorldGenContext.Hash(building.MinX, building.MinY, 377);
                for (int y = building.MinY; y <= building.MaxY; y++)
                {
                    for (int x = building.MinX; x <= building.MaxX; x++)
                    {
                        if (!_session.World.InBounds(x, y)) continue;
                        if (building.Footprint != null && !building.Footprint.Contains(x, y)) continue;

                        string key = RoofKeyFor(building, x, y, roofSeed);
                        if (uvByKey == null || !uvByKey.TryGetValue(key, out Rect uvRect)) continue;

                        var sp = _library.World(key);
                        float halfW = sp != null ? sp.bounds.extents.x : 1f;
                        float halfH = sp != null ? sp.bounds.extents.y : 0.5f;
                        var center = IsoMath.GridToWorld(x, y);
                        float ry = center.y + building.RoofLift;

                        int vBase = verts.Count;
                        verts.Add(new Vector3(center.x - halfW, ry - halfH, 0f));
                        verts.Add(new Vector3(center.x + halfW, ry - halfH, 0f));
                        verts.Add(new Vector3(center.x + halfW, ry + halfH, 0f));
                        verts.Add(new Vector3(center.x - halfW, ry + halfH, 0f));
                        uvs.Add(new Vector2(uvRect.xMin, uvRect.yMin));
                        uvs.Add(new Vector2(uvRect.xMax, uvRect.yMin));
                        uvs.Add(new Vector2(uvRect.xMax, uvRect.yMax));
                        uvs.Add(new Vector2(uvRect.xMin, uvRect.yMax));
                        tris.Add(vBase + 0); tris.Add(vBase + 2); tris.Add(vBase + 1);
                        tris.Add(vBase + 0); tris.Add(vBase + 3); tris.Add(vBase + 2);

                        if (center.x - halfW < minX) minX = center.x - halfW;
                        if (center.x + halfW > maxX) maxX = center.x + halfW;
                        if (ry - halfH < minY) minY = ry - halfH;
                        if (ry + halfH > maxY) maxY = ry + halfH;
                    }
                }

                Mesh mesh = null;
                if (verts.Count > 0 && _roofMaterial != null)
                {
                    mesh = new Mesh { name = "RoofMesh_" + building.Id };
                    mesh.SetVertices(verts);
                    mesh.SetUVs(0, uvs);
                    mesh.SetTriangles(tris, 0);
                    mesh.RecalculateBounds();
                    var mf = group.AddComponent<MeshFilter>();
                    mf.sharedMesh = mesh;
                    var mr = group.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = _roofMaterial;
                    // One order per building: roofs never interleave with actors (the roof plane
                    // sits above the play surface); keeping per-building order is enough.
                    mr.sortingOrder = WorldOrderBase + (building.MinX + building.MinY) * 20 + 2;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }

                if (minX > maxX) { minX = maxX = 0f; minY = maxY = 0f; }
                _roofGroups[building.Id] = new ChunkGroup
                {
                    Root = group,
                    WorldRect = Rect.MinMaxRect(minX, minY, maxX, maxY),
                    Mesh = mesh
                };
            }
        }

        private Dictionary<string, Rect> BuildRoofAtlas(List<string> keys)
        {
            const int pad = 2;
            int maxW = 64, maxH = 40;
            for (int i = 0; i < keys.Count; i++)
            {
                var sp = _library.World(keys[i]);
                if (sp == null) continue;
                int w = Mathf.RoundToInt(sp.rect.width);
                int h = Mathf.RoundToInt(sp.rect.height);
                if (w > maxW) maxW = w;
                if (h > maxH) maxH = h;
            }

            int cellW = maxW + pad * 2;
            int cellH = maxH + pad * 2;
            int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(keys.Count)));
            int rows = Mathf.Max(1, Mathf.CeilToInt((float)keys.Count / cols));
            int atlasW = Mathf.NextPowerOfTwo(cols * cellW);
            int atlasH = Mathf.NextPowerOfTwo(rows * cellH);

            _roofAtlas = new Texture2D(atlasW, atlasH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "IsoRoofAtlas"
            };
            _roofAtlas.SetPixels32(new Color32[atlasW * atlasH]);

            var uvs = new Dictionary<string, Rect>(keys.Count);
            for (int i = 0; i < keys.Count; i++)
            {
                var sp = _library.World(keys[i]);
                if (sp == null || sp.texture == null || !sp.texture.isReadable) continue;

                int c = i % cols;
                int r = i / cols;
                int dstX = c * cellW + pad;
                int dstY = r * cellH + pad;
                int sx = Mathf.RoundToInt(sp.rect.x);
                int sy = Mathf.RoundToInt(sp.rect.y);
                int sw = Mathf.RoundToInt(sp.rect.width);
                int sh = Mathf.RoundToInt(sp.rect.height);

                Color[] pixels = sp.texture.GetPixels(sx, sy, sw, sh);
                _roofAtlas.SetPixels(dstX, dstY, sw, sh, pixels);

                float epsX = 0.05f / atlasW;
                float epsY = 0.05f / atlasH;
                uvs[keys[i]] = Rect.MinMaxRect(
                    (float)dstX / atlasW + epsX,
                    (float)dstY / atlasH + epsY,
                    (float)(dstX + sw) / atlasW - epsX,
                    (float)(dstY + sh) / atlasH - epsY);
            }

            _roofAtlas.Apply(false, true);
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                _roofMaterial = new Material(shader)
                {
                    name = "IsoRoofMat",
                    mainTexture = _roofAtlas
                };
            }
            return uvs;
        }

        private static Rect Encapsulate(Rect r, float xMin, float yMin, float xMax, float yMax)
        {
            return Rect.MinMaxRect(
                Mathf.Min(r.xMin, xMin),
                Mathf.Min(r.yMin, yMin),
                Mathf.Max(r.xMax, xMax),
                Mathf.Max(r.yMax, yMax));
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
            UpdateChunkVisibility(force: false);
            UpdateHoverRing();

            foreach (var kv in _entityViews)
            {
                var view = kv.Value;
                if (view == null || view.Entity == null || view.Entity.Removed) continue;
                view.SyncPosition();
                if (view.gameObject.activeSelf) view.TickVisuals(view.Entity == _hovered);
            }
        }

        private void UpdateChunkVisibility(bool force)
        {
            var cam = Camera.main;
            if (cam == null) return;
            float halfH = cam.orthographicSize + CullMarginWorld;
            float halfW = cam.orthographicSize * cam.aspect + CullMarginWorld;
            Vector3 cp = cam.transform.position;
            Rect camRect = Rect.MinMaxRect(cp.x - halfW, cp.y - halfH, cp.x + halfW, cp.y + halfH);

            int activeGround = 0;
            for (int i = 0; i < _groundChunks.Count; i++)
            {
                var c = _groundChunks[i];
                bool visible = c.WorldRect.Overlaps(camRect);
                if (visible) activeGround++;
                if (c.Root != null && (force || c.Root.activeSelf != visible)) c.Root.SetActive(visible);
            }
            ActiveGroundChunks = activeGround;

            int activeWall = 0;
            for (int i = 0; i < _wallChunks.Count; i++)
            {
                var c = _wallChunks[i];
                bool visible = c.WorldRect.Overlaps(camRect);
                if (visible) activeWall++;
                if (c.Root != null && (force || c.Root.activeSelf != visible)) c.Root.SetActive(visible);
            }
            ActiveWallChunks = activeWall;

            foreach (var kv in _roofGroups)
            {
                var c = kv.Value;
                bool visible = kv.Key != _activeBuildingId && c.WorldRect.Overlaps(camRect);
                if (c.Root != null && (force || c.Root.activeSelf != visible)) c.Root.SetActive(visible);
            }

            // Frustum-cull entity GameObjects on large 320x240 worlds while honoring building cutaway.
            foreach (var kv in _entityViews)
            {
                var view = kv.Value;
                if (view == null || view.Entity == null || view.Entity.Removed) continue;
                bool cutawayHidden = !string.IsNullOrEmpty(_activeBuildingId) && view.Entity.CutawayWithBuilding &&
                                     string.Equals(view.Entity.BuildingId, _activeBuildingId);
                if (cutawayHidden)
                {
                    if (view.gameObject.activeSelf) view.gameObject.SetActive(false);
                    continue;
                }
                Vector3 wp = EntityBasePosition(view.Entity);
                bool inView = wp.x >= camRect.xMin - 4f && wp.x <= camRect.xMax + 4f &&
                              wp.y >= camRect.yMin - 5f && wp.y <= camRect.yMax + 5f;
                if (force || view.gameObject.activeSelf != inView)
                {
                    view.gameObject.SetActive(inView);
                }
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
                if (kv.Value?.Root != null) kv.Value.Root.SetActive(kv.Key != activeId);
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
            var s = Mathf.Max(1f, _hovered.Cells.Count * 0.75f);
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

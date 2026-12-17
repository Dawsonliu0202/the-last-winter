using System;
using System.Collections.Generic;
using ConcreteWinter.Iso.Core;
using ConcreteWinter.Iso.Core.WorldGen;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// Pointer-drag and scroll-wheel receiver attached to the full-screen map viewport.
    /// </summary>
    public sealed class IsoMapViewportInput : MonoBehaviour, IDragHandler, IScrollHandler
    {
        public Action<Vector2> OnDragDelta;
        public Action<float> OnScrollDelta;

        public void OnDrag(PointerEventData eventData)
        {
            OnDragDelta?.Invoke(eventData.delta);
        }

        public void OnScroll(PointerEventData eventData)
        {
            OnScrollDelta?.Invoke(eventData.scrollDelta.y);
        }
    }

    /// <summary>
    /// Stage 2 full-screen interactive navigation map for the 320x240 Grayport sandbox:
    /// - Mouse wheel zoom (0.5x - 3.0x) and +/- buttons
    /// - Left-click drag panning inside a clipped RectMask2D viewport
    /// - Auto-center on player & one-click re-center
    /// - Floor switcher tabs across all registered floors (ground + 5 upper floors)
    /// - Zoom-adaptive Chinese landmark labels with automatic screen-space collision avoidance
    /// - Live icons for player, shelters, traders, clues and stairs
    /// </summary>
    public sealed partial class IsoUi
    {
        private const float MapMinZoom = 0.5f;
        private const float MapMaxZoom = 3.0f;
        private const float MapViewW = 632f;
        private const float MapViewH = 360f;

        private string _mapFloorId = IsoGameSession.GroundFloorId;
        private float _mapZoom = 1.0f;
        private Vector2 _mapPan = Vector2.zero; // grid-center offset in viewport logical pixels
        private RectTransform _mapContentRoot;
        private RectTransform _mapOverlayPinsRoot;
        private Text _mapZoomLabel;

        public void QaSetMapView(float zoom, string floorId = null)
        {
            if (_overlayKind != OverlayKind.Map) return;
            if (!string.IsNullOrEmpty(floorId)) _mapFloorId = floorId;
            _mapZoom = Mathf.Clamp(zoom, MapMinZoom, MapMaxZoom);
            CenterMapOnPlayerOrCenter();
            ClearOverlay();
            BuildMapScreen();
        }

        private void BuildMapScreen()
        {
            var session = _game.Session;
            if (session == null) return;

            if (string.IsNullOrEmpty(_mapFloorId) || session.GetFloorWorld(_mapFloorId) == null)
            {
                _mapFloorId = session.CurrentFloorId;
            }
            var targetWorld = session.GetFloorWorld(_mapFloorId) ?? session.World;

            var panel = Panel(_overlayContent, "MapPanel", "ui_panel_dark", 30f, 38f, 900f, 474f);
            string locName = session.World.GetLocationName(session.PlayerGridX, session.PlayerGridY);
            TxtAt(panel.transform, "Title", "灰港市勘测地图", 24, AmberBright, TextAnchor.MiddleLeft, 20f, 8f, 260f, 30f);
            TxtAt(panel.transform, "Where", $"{locName}  ·  第 {session.Clock.Day} 天 {session.Clock.CurrentTime.Hour:00}:{session.Clock.CurrentTime.Minute:00}", 12, Muted, TextAnchor.MiddleLeft, 240f, 16f, 420f, 18f);
            Btn(panel.transform, "Close", "收起地图 M", 782f, 10f, 98f, 28f, () => _game.ResumeGame(), 12);

            // Floor switcher tabs (y = 42, h = 24)
            var floors = session.FloorRegistrations;
            float tabX = 20f;
            for (int i = 0; i < floors.Count; i++)
            {
                var fl = floors[i];
                bool active = string.Equals(fl.FloorId, _mapFloorId, StringComparison.Ordinal);
                string shortName = ShortFloorTabLabel(fl.FloorId, fl.DisplayName);
                float tabW = Mathf.Clamp(shortName.Length * 13f + 18f, 68f, 128f);
                string capturedFloor = fl.FloorId;
                var tabBtn = Btn(panel.transform, "FloorTab_" + i, shortName, tabX, 42f, tabW, 24f, () =>
                {
                    _mapFloorId = capturedFloor;
                    _mapZoom = string.Equals(capturedFloor, IsoGameSession.GroundFloorId, StringComparison.Ordinal) ? 1.0f : 1.0f;
                    CenterMapOnPlayerOrCenter();
                    ClearOverlay();
                    BuildMapScreen();
                }, 12, true, active ? AmberBright : Bone);
                ApplySelectedStyle(tabBtn, active);
                tabX += tabW + 6f;
                if (tabX > 650f) break;
            }

            // Clipped map viewport (x = 20, y = 72, w = 632, h = 360)
            var frame = Panel(panel.transform, "MapViewportFrame", "ui_panel_inset", 20f, 72f, MapViewW, MapViewH, raycast: true);
            var maskGo = new GameObject("MapViewportMask", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            maskGo.transform.SetParent(frame.transform, false);
            var maskImg = maskGo.GetComponent<Image>();
            maskImg.color = new Color(0.11f, 0.13f, 0.15f, 1f);
            maskImg.raycastTarget = true;
            var maskRt = maskGo.GetComponent<RectTransform>();
            PlaceStretch(maskRt, new Vector2(4f, 4f), new Vector2(-4f, -4f));

            var dragInput = maskGo.AddComponent<IsoMapViewportInput>();
            dragInput.OnDragDelta = delta =>
            {
                float scaleFactor = _canvas != null && _canvas.scaleFactor > 0.01f ? _canvas.scaleFactor : 1f;
                _mapPan += delta / scaleFactor;
                ClampMapPan(targetWorld);
                RefreshMapTransform(targetWorld, session);
            };
            dragInput.OnScrollDelta = scrollY =>
            {
                if (Mathf.Abs(scrollY) < 0.01f) return;
                float step = scrollY > 0f ? 0.25f : -0.25f;
                SetMapZoom(_mapZoom + step, targetWorld, session);
            };

            // Inner map content (map RawImage + pins/labels)
            var contentGo = new GameObject("MapContent", typeof(RectTransform));
            contentGo.transform.SetParent(maskRt, false);
            _mapContentRoot = contentGo.GetComponent<RectTransform>();
            _mapContentRoot.anchorMin = _mapContentRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _mapContentRoot.pivot = new Vector2(0.5f, 0.5f);

            var tex = BuildMapTextureForFloor(session, _mapFloorId, targetWorld);
            var rawGo = new GameObject("MapImage", typeof(RectTransform), typeof(RawImage));
            rawGo.transform.SetParent(_mapContentRoot, false);
            var raw = rawGo.GetComponent<RawImage>();
            raw.texture = tex;
            raw.raycastTarget = false;
            Stretch(raw.rectTransform);

            var pinsGo = new GameObject("MapPins", typeof(RectTransform));
            pinsGo.transform.SetParent(_mapContentRoot, false);
            _mapOverlayPinsRoot = pinsGo.GetComponent<RectTransform>();
            Stretch(_mapOverlayPinsRoot);

            // Zoom & center toolbar directly below map viewport (y = 438)
            Btn(panel.transform, "ZoomOut", "－ 缩小", 20f, 438f, 82f, 26f, () => SetMapZoom(_mapZoom - 0.35f, targetWorld, session), 12);
            Btn(panel.transform, "ZoomIn", "＋ 放大", 108f, 438f, 82f, 26f, () => SetMapZoom(_mapZoom + 0.35f, targetWorld, session), 12);
            Btn(panel.transform, "CenterHero", "定位玩家", 198f, 438f, 94f, 26f, () =>
            {
                _mapFloorId = session.CurrentFloorId;
                CenterMapOnPlayerOrCenter();
                ClearOverlay();
                BuildMapScreen();
            }, 12, true, AmberBright);
            Btn(panel.transform, "Overview", "全城总览", 300f, 438f, 94f, 26f, () =>
            {
                _mapZoom = 0.85f;
                _mapPan = Vector2.zero;
                RefreshMapTransform(targetWorld, session);
            }, 12);
            _mapZoomLabel = TxtAt(panel.transform, "ZoomVal", $"缩放 {_mapZoom:F1}×", 12, Amber, TextAnchor.MiddleRight, 530f, 441f, 120f, 20f);

            // Right sidebar: Legend & floor info (x = 664, w = 216)
            var side = Panel(panel.transform, "MapSidebar", "ui_panel_inset", 664f, 72f, 216f, 392f);
            TxtAt(side.transform, "SideTitle", "图例与标注", 12, AmberBright, TextAnchor.MiddleLeft, 12f, 8f, 190f, 18f);

            AddLegend(side.transform, 12f, 30f, new Color32(0xD9, 0xCF, 0xBA, 255), "已探索雪地");
            AddLegend(side.transform, 12f, 48f, new Color32(0x9A, 0x8D, 0x76, 255), "未探索轮廓");
            AddLegend(side.transform, 12f, 66f, new Color32(0x58, 0x5B, 0x5E, 255), "主干道路");
            AddLegend(side.transform, 12f, 84f, new Color32(0x2C, 0x27, 0x23, 255), "建筑与墙体");
            AddLegend(side.transform, 12f, 102f, new Color32(0xD0, 0xB5, 0x86, 255), "可进入室内");
            AddLegend(side.transform, 12f, 120f, new Color32(0x76, 0xA8, 0xB8, 255), "南岸灰港冻河");

            TxtAt(side.transform, "IconLegendTitle", "地标图标", 12, AmberBright, TextAnchor.MiddleLeft, 12f, 146f, 190f, 18f);
            AddLegend(side.transform, 12f, 168f, new Color32(0xE0, 0x45, 0x35, 255), "当前位置");
            AddLegend(side.transform, 12f, 186f, new Color32(0xF0, 0xA4, 0x46, 255), "庇护所 / 据点");
            AddLegend(side.transform, 12f, 204f, new Color32(0x7F, 0xC8, 0x72, 255), "商店 / 老周");
            AddLegend(side.transform, 12f, 222f, new Color32(0x64, 0xC4, 0xEC, 255), "线索 / 楼梯");

            string scaleInfo =
                $"地图尺寸：{targetWorld.Width} × {targetWorld.Height}\n" +
                $"可进入建筑：{targetWorld.Buildings.Count} 处\n" +
                $"世界种子：{session.RunConfig.WorldSeed}\n\n" +
                "操作说明：\n" +
                "· 滚轮缩放（0.5×–3.0×）\n" +
                "· 左键拖拽平移地图\n" +
                "· 放大后显示细部地标";
            TxtAt(side.transform, "Notes", scaleInfo, 12, Muted, TextAnchor.UpperLeft, 12f, 248f, 192f, 134f);

            ClampMapPan(targetWorld);
            RefreshMapTransform(targetWorld, session);
        }

        private void CenterMapOnPlayerOrCenter()
        {
            var session = _game.Session;
            if (session == null) return;
            var w = session.GetFloorWorld(_mapFloorId) ?? session.World;
            if (!string.Equals(_mapFloorId, session.CurrentFloorId, StringComparison.Ordinal))
            {
                _mapPan = Vector2.zero;
                return;
            }
            Vector2 mapSize = ComputeMapPixelSize(w);
            float normX = (session.PlayerGridX / Mathf.Max(1f, w.Width)) - 0.5f;
            float normY = 0.5f - (session.PlayerGridY / Mathf.Max(1f, w.Height));
            _mapPan = new Vector2(-normX * mapSize.x, -normY * mapSize.y);
            ClampMapPan(w);
        }

        private Vector2 ComputeMapPixelSize(IsoWorld w)
        {
            float baseCell = Mathf.Min((MapViewW - 16f) / Mathf.Max(1, w.Width), (MapViewH - 16f) / Mathf.Max(1, w.Height));
            float cell = baseCell * _mapZoom;
            return new Vector2(w.Width * cell, w.Height * cell);
        }

        private void ClampMapPan(IsoWorld w)
        {
            Vector2 size = ComputeMapPixelSize(w);
            float maxX = Mathf.Max(0f, (size.x - (MapViewW - 24f)) * 0.5f + 40f);
            float maxY = Mathf.Max(0f, (size.y - (MapViewH - 24f)) * 0.5f + 40f);
            _mapPan.x = Mathf.Clamp(_mapPan.x, -maxX, maxX);
            _mapPan.y = Mathf.Clamp(_mapPan.y, -maxY, maxY);
        }

        private void SetMapZoom(float nextZoom, IsoWorld w, IsoGameSession session)
        {
            float prev = _mapZoom;
            _mapZoom = Mathf.Clamp(nextZoom, MapMinZoom, MapMaxZoom);
            if (Mathf.Approximately(prev, _mapZoom)) return;
            _mapPan *= (_mapZoom / Mathf.Max(0.1f, prev));
            ClampMapPan(w);
            RefreshMapTransform(w, session);
        }

        private void RefreshMapTransform(IsoWorld world, IsoGameSession session)
        {
            if (_mapContentRoot == null) return;
            Vector2 size = ComputeMapPixelSize(world);
            _mapContentRoot.sizeDelta = size;
            _mapContentRoot.anchoredPosition = _mapPan;
            if (_mapZoomLabel != null) _mapZoomLabel.text = $"缩放 {_mapZoom:F1}×";
            RebuildMapPinsAndLabels(world, session, size);
        }

        private void RebuildMapPinsAndLabels(IsoWorld world, IsoGameSession session, Vector2 mapPixelSize)
        {
            if (_mapOverlayPinsRoot == null) return;
            for (int i = _mapOverlayPinsRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(_mapOverlayPinsRoot.GetChild(i).gameObject);
            }

            float cellX = mapPixelSize.x / Mathf.Max(1f, world.Width);
            float cellY = mapPixelSize.y / Mathf.Max(1f, world.Height);
            int allowedZoomTier = _mapZoom < 1.0f ? 0 : (_mapZoom < 1.75f ? 1 : 2);
            var discoveredSet = session.GetDiscoveredCells(_mapFloorId);
            var placedLabelRects = new List<Rect>();

            // 1. Landmarks & icons (sorted by priority: District -> Shelter/Trader/Clue -> Building)
            var landmarks = session.Landmarks;
            for (int i = 0; i < landmarks.Count; i++)
            {
                var lm = landmarks[i];
                if (!string.Equals(lm.FloorId, _mapFloorId, StringComparison.Ordinal)) continue;

                bool discovered = lm.MinZoomTier == 0 || IsNearDiscovered(discoveredSet, lm.GridX, lm.GridY);
                float px = lm.GridX * cellX;
                float py = lm.GridY * cellY;

                // Always draw icon dots for discovered Shelter / Trader / Clue / Stairs
                if (lm.Kind == IsoLandmarkKind.Shelter || lm.Kind == IsoLandmarkKind.Trader ||
                    lm.Kind == IsoLandmarkKind.Clue || lm.Kind == IsoLandmarkKind.Stairs)
                {
                    if (discovered || lm.MinZoomTier <= 1)
                    {
                        Color dotColor = lm.Kind switch
                        {
                            IsoLandmarkKind.Shelter => Amber,
                            IsoLandmarkKind.Trader => new Color32(0x7F, 0xC8, 0x72, 255),
                            _ => new Color32(0x64, 0xC4, 0xEC, 255)
                        };
                        var dotGo = new GameObject("Pin_" + lm.Id, typeof(RectTransform), typeof(Image));
                        dotGo.transform.SetParent(_mapOverlayPinsRoot, false);
                        var dotImg = dotGo.GetComponent<Image>();
                        dotImg.color = dotColor;
                        dotImg.raycastTarget = false;
                        Place(dotImg.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(px, -py), new Vector2(7f, 7f));
                    }
                }

                // Adaptive label tier check + automatic non-overlap check
                if (lm.MinZoomTier > allowedZoomTier) continue;
                if (lm.MinZoomTier == 2 && !discovered && _mapZoom < 2.2f) continue;

                float estW = Mathf.Clamp(lm.Name.Length * 11f + 10f, 44f, 148f);
                float estH = 16f;
                var candidateRect = new Rect(px - estW * 0.5f, py - 18f, estW, estH);
                bool overlaps = false;
                for (int r = 0; r < placedLabelRects.Count; r++)
                {
                    if (placedLabelRects[r].Overlaps(candidateRect))
                    {
                        overlaps = true;
                        break;
                    }
                }
                if (overlaps) continue;
                placedLabelRects.Add(candidateRect);

                // Dark translucent pill behind label for maximum contrast on snowy & sepia map
                var bgGo = new GameObject("LblBg_" + lm.Id, typeof(RectTransform), typeof(Image));
                bgGo.transform.SetParent(_mapOverlayPinsRoot, false);
                var bgImg = bgGo.GetComponent<Image>();
                bgImg.color = lm.Kind == IsoLandmarkKind.District
                    ? new Color(0.08f, 0.11f, 0.14f, 0.84f)
                    : new Color(0.08f, 0.10f, 0.13f, 0.72f);
                bgImg.raycastTarget = false;
                Place(bgImg.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(px, -(py - 10f)), new Vector2(estW, estH));

                Color textCol = lm.Kind == IsoLandmarkKind.District ? AmberBright : Bone;
                var txt = Txt(bgGo.transform, "Txt", lm.Name, 12, textCol, TextAnchor.MiddleCenter);
                Stretch(txt.rectTransform);
            }

            // 1b. Upper-floor automatic stairs / stove / clue markers for non-ground floors
            if (!string.Equals(_mapFloorId, IsoGameSession.GroundFloorId, StringComparison.Ordinal))
            {
                for (int i = 0; i < world.Entities.Count; i++)
                {
                    var e = world.Entities[i];
                    Color? pinCol = null;
                    string shortName = null;
                    if (e.Stairs != null)
                    {
                        pinCol = new Color32(0x64, 0xC4, 0xEC, 255);
                        shortName = e.DisplayName;
                    }
                    else if (e.Stove != null)
                    {
                        pinCol = Amber;
                        shortName = e.DisplayName;
                    }
                    else if (e.Node != null && e.Node.Kind == ConcreteWinter.Core.Contracts.WorldNodeKind.MemoryClue)
                    {
                        pinCol = new Color32(0x64, 0xC4, 0xEC, 255);
                        shortName = e.DisplayName;
                    }
                    if (!pinCol.HasValue) continue;

                    float px = e.X * cellX;
                    float py = e.Y * cellY;
                    var dotGo = new GameObject("FloorPin_" + e.Id, typeof(RectTransform), typeof(Image));
                    dotGo.transform.SetParent(_mapOverlayPinsRoot, false);
                    var dotImg = dotGo.GetComponent<Image>();
                    dotImg.color = pinCol.Value;
                    dotImg.raycastTarget = false;
                    Place(dotImg.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(px, -py), new Vector2(8f, 8f));

                    float estW = Mathf.Clamp(shortName.Length * 11f + 10f, 52f, 160f);
                    var candidateRect = new Rect(px - estW * 0.5f, py - 20f, estW, 16f);
                    bool overlaps = false;
                    for (int r = 0; r < placedLabelRects.Count; r++)
                    {
                        if (placedLabelRects[r].Overlaps(candidateRect)) { overlaps = true; break; }
                    }
                    if (overlaps) continue;
                    placedLabelRects.Add(candidateRect);

                    var bgGo = new GameObject("FloorLbl_" + e.Id, typeof(RectTransform), typeof(Image));
                    bgGo.transform.SetParent(_mapOverlayPinsRoot, false);
                    var bgImg = bgGo.GetComponent<Image>();
                    bgImg.color = new Color(0.08f, 0.10f, 0.13f, 0.78f);
                    bgImg.raycastTarget = false;
                    Place(bgImg.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(px, -(py - 12f)), new Vector2(estW, 16f));
                    var txt = Txt(bgGo.transform, "Txt", shortName, 12, Bone, TextAnchor.MiddleCenter);
                    Stretch(txt.rectTransform);
                }
            }

            // 2. Live player marker on top when viewing the player's current floor
            if (string.Equals(_mapFloorId, session.CurrentFloorId, StringComparison.Ordinal))
            {
                float hx = session.PlayerGridX * cellX;
                float hy = session.PlayerGridY * cellY;
                var marker = Img(_mapOverlayPinsRoot, "HeroMarker", "icon_location", false, false);
                marker.color = new Color32(0xE8, 0x3E, 0x2E, 255);
                Place(marker.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(hx, -hy), new Vector2(16f, 16f));
            }
        }

        private static bool IsNearDiscovered(HashSet<IsoCell> discovered, float gx, float gy)
        {
            if (discovered == null || discovered.Count == 0) return false;
            int cx = IsoWorld.RoundToCell(gx);
            int cy = IsoWorld.RoundToCell(gy);
            for (int dy = -6; dy <= 6; dy += 3)
            {
                for (int dx = -6; dx <= 6; dx += 3)
                {
                    if (discovered.Contains(new IsoCell(cx + dx, cy + dy))) return true;
                }
            }
            return false;
        }

        private static string ShortFloorTabLabel(string floorId, string displayName)
        {
            return floorId switch
            {
                IsoGameSession.GroundFloorId => "地面·灰港",
                IsoGameSession.PharmacyFloor2Id => "药房2F",
                "railway_f2" => "家属楼2F",
                "unfinished_f2" => "烂尾楼2F",
                "unfinished_f3" => "烂尾楼3F",
                "mall_f2" => "商场2F",
                _ => string.IsNullOrEmpty(displayName) ? floorId : displayName
            };
        }

        private Texture2D BuildMapTextureForFloor(IsoGameSession session, string floorId, IsoWorld world)
        {
            int w = world.Width;
            int h = world.Height;
            if (_mapTexture == null || _mapTexture.width != w || _mapTexture.height != h)
            {
                if (_mapTexture != null) Destroy(_mapTexture);
                _mapTexture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    name = "IsoMapTexture_" + floorId
                };
            }

            var discovered = session.GetDiscoveredCells(floorId);
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                int rowOut = (h - 1 - y) * w;
                for (int x = 0; x < w; x++)
                {
                    var tile = world.GetTile(x, y);
                    bool seen = discovered.Contains(new IsoCell(x, y));
                    pixels[rowOut + x] = MapColor(tile, seen);
                }
            }
            _mapTexture.SetPixels32(pixels);
            _mapTexture.Apply(false, false);
            return _mapTexture;
        }

        private static Color32 MapColor(IsoTile tile, bool discovered)
        {
            if (tile.Kind == IsoTileKind.Void) return new Color32(0x30, 0x38, 0x40, 255);

            if (!discovered)
            {
                if (tile.IsWall) return new Color32(0x52, 0x47, 0x38, 255);
                switch (tile.Kind)
                {
                    case IsoTileKind.Road: return new Color32(0x70, 0x6D, 0x64, 255);
                    case IsoTileKind.Sidewalk: return new Color32(0x8F, 0x87, 0x78, 255);
                    case IsoTileKind.UnderConcrete: return new Color32(0x7D, 0x75, 0x67, 255);
                    case IsoTileKind.StoreFloor: return new Color32(0xAF, 0x98, 0x72, 255);
                    case IsoTileKind.HomeFloor: return new Color32(0x97, 0x7E, 0x5E, 255);
                    case IsoTileKind.SnowDirt: return new Color32(0xBE, 0xB3, 0x9E, 255);
                    case IsoTileKind.Ice: return new Color32(0x6D, 0x93, 0xA2, 255);
                    default: return new Color32(0xD4, 0xCA, 0xB5, 255);
                }
            }

            if (tile.IsWall) return new Color32(0x24, 0x20, 0x1C, 255);
            switch (tile.Kind)
            {
                case IsoTileKind.Road: return new Color32(0x4E, 0x53, 0x58, 255);
                case IsoTileKind.Sidewalk: return new Color32(0xA4, 0x9B, 0x8B, 255);
                case IsoTileKind.UnderConcrete: return new Color32(0x6C, 0x64, 0x58, 255);
                case IsoTileKind.StoreFloor: return new Color32(0xD6, 0xBA, 0x88, 255);
                case IsoTileKind.HomeFloor: return new Color32(0xA6, 0x7C, 0x56, 255);
                case IsoTileKind.SnowDirt: return new Color32(0xC2, 0xB6, 0xA0, 255);
                case IsoTileKind.Ice: return new Color32(0x76, 0xA8, 0xB8, 255);
                default: return new Color32(0xE2, 0xDA, 0xC8, 255);
            }
        }

        private void AddLegend(Transform parent, float x, float y, Color32 color, string label)
        {
            var sw = new GameObject("Swatch", typeof(RectTransform), typeof(Image));
            sw.transform.SetParent(parent, false);
            var img = sw.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            Place(img.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(12f, 12f));
            TxtAt(parent, "Legend", label, 12, Muted, TextAnchor.MiddleLeft, x + 18f, y - 2f, 164f, 18f);
        }
    }
}

using System.Collections;
using System.IO;
using ConcreteWinter.Iso.Core;
using UnityEngine;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// Internal capture/scenario driver, active only when launched with -isoqa=&lt;dir&gt;.
    /// Stage 2 tours the full 320x240 Grayport sandbox across all 6 districts, composite
    /// multi-room interiors, multi-floor upper levels, north forest, curving frozen river
    /// and the zoomable full-screen navigation map.
    /// </summary>
    public sealed class IsoQaDriver : MonoBehaviour
    {
        private IsoGame _game;
        private string _outDir;

        public void Begin(IsoGame game, string outputDir)
        {
            _game = game;
            _outDir = outputDir;
            Directory.CreateDirectory(_outDir);
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return WaitRealtime(1.0f);
            yield return Capture("01_title");

            _game.StartNewGame();
            yield return WaitRealtime(1.1f);
            Debug.Log($"[IsoQA] map={_game.Session.World.Width}x{_game.Session.World.Height} buildings={_game.Session.World.Buildings.Count} floors={_game.Session.WorldCount} groundChunks={_game.WorldView.ActiveGroundChunks}/{_game.WorldView.TotalGroundChunks} wallChunks={_game.WorldView.ActiveWallChunks}/{_game.WorldView.TotalWallChunks} screen={Screen.width}x{Screen.height}");
            LogFacadeStats();
            yield return Capture("02_west_overpass_start");

            // 1. West District: Scrapyard, Bungalows & Rail Yard
            yield return Visit(47f, 97f, "03_west_scrapyard");
            yield return Visit(16f, 129f, "04_west_bungalow_interior");
            yield return Visit(32f, 155f, "05_west_railyard");

            // 2. NW Residential: Gatehouse, Residential Compound & Railway Flats 1F/2F
            yield return Visit(90f, 80f, "06_nw_gatehouse_interior");
            yield return Visit(176f, 70f, "07_nw_railway_flats_1f");
            var railStairs = _game.Session.World.FindEntity("railway_stairs_up");
            if (railStairs != null)
            {
                _game.HandleWorldAction(railStairs, _game.Session.GetDefaultAction(railStairs));
                yield return WaitRealtime(0.7f);
                yield return Capture("08_nw_railway_flats_2f");
                var railDown = _game.Session.World.FindEntity("railway_stairs_down");
                if (railDown != null) _game.HandleWorldAction(railDown, _game.Session.GetDefaultAction(railDown));
                yield return WaitRealtime(0.5f);
            }

            // 3. Central Commercial Street: ATM, 24H Store Interior, Pharmacy 1F/2F, Subway Plaza
            yield return Visit(93f, 105f, "09_central_atm_kiosk");
            yield return Visit(116f, 105f, "10_central_store_interior");
            yield return Visit(140f, 104f, "11_central_pharmacy_1f");
            var pharmUp = _game.Session.World.FindEntity("pharmacy_stairs_up");
            if (pharmUp != null)
            {
                _game.HandleWorldAction(pharmUp, _game.Session.GetDefaultAction(pharmUp));
                yield return WaitRealtime(0.7f);
                yield return Capture("12_central_pharmacy_2f");
                var pharmDown = _game.Session.World.FindEntity("pharmacy_stairs_down");
                if (pharmDown != null) _game.HandleWorldAction(pharmDown, _game.Session.GetDefaultAction(pharmDown));
                yield return WaitRealtime(0.5f);
            }
            yield return Visit(95f, 128f, "13_central_subway_plaza");

            // 4. East Ruins: Qingyun Unfinished Tower 1F -> 2F -> 3F & New Century Mall 1F -> 2F
            yield return Visit(257f, 102f, "14_east_unfinished_front");
            yield return Visit(257f, 84f, "15_east_unfinished_1f");
            var u12 = _game.Session.World.FindEntity("unfinished_stairs_1_to_2");
            if (u12 != null)
            {
                _game.HandleWorldAction(u12, _game.Session.GetDefaultAction(u12));
                yield return WaitRealtime(0.7f);
                yield return Capture("16_east_unfinished_2f");
                var u23 = _game.Session.World.FindEntity("unfinished_stairs_2_to_3");
                if (u23 != null)
                {
                    _game.HandleWorldAction(u23, _game.Session.GetDefaultAction(u23));
                    yield return WaitRealtime(0.7f);
                    yield return Capture("17_east_unfinished_3f_rooftop");
                    var u32 = _game.Session.World.FindEntity("unfinished_stairs_3_to_2");
                    if (u32 != null) _game.HandleWorldAction(u32, _game.Session.GetDefaultAction(u32));
                    yield return WaitRealtime(0.4f);
                }
                var u21 = _game.Session.World.FindEntity("unfinished_stairs_2_to_1");
                if (u21 != null) _game.HandleWorldAction(u21, _game.Session.GetDefaultAction(u21));
                yield return WaitRealtime(0.5f);
            }

            yield return Visit(272f, 142f, "18_east_mall_1f_atrium");
            var mallUp = _game.Session.World.FindEntity("mall_stairs_up");
            if (mallUp != null)
            {
                _game.HandleWorldAction(mallUp, _game.Session.GetDefaultAction(mallUp));
                yield return WaitRealtime(0.7f);
                yield return Capture("19_east_mall_2f_warehouse");
                var mallDown = _game.Session.World.FindEntity("mall_stairs_down");
                if (mallDown != null) _game.HandleWorldAction(mallDown, _game.Session.GetDefaultAction(mallDown));
                yield return WaitRealtime(0.5f);
            }

            // 5. SE District: Starlight Amusement Park & Old Zoo Ruins
            yield return Visit(258f, 186f, "20_se_starlight_park");
            yield return Visit(246f, 208f, "21_se_old_zoo_interior");

            // 6. North Forest Woodland & South Curving Frozen River + Pier + Broken Bridge
            yield return Visit(144f, 25f, "22_north_forest_ranger_cabin");
            yield return Visit(138f, 196f, "23_south_curving_river_pier");
            yield return Visit(64f, 198f, "24_south_broken_bridge");

            // 6b. Expanded 448x320 city: east industrial strip + south ferry landing
            yield return Visit(336f, 100f, "28_east_industrial_row");
            yield return Visit(392f, 130f, "29_east_warehouse_interior");
            yield return Visit(186f, 282f, "30_south_ferry");
            yield return Visit(138f, 246f, "31_river_cordon_gate");

            // 7. Full-screen Zoomable Map verification (Overview 0.85x, Zoomed 1.8x, Floor 2F tab)
            _game.PlayerController.Teleport(140f, 115f);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.35f);
            _game.OpenMap();
            yield return WaitRealtime(0.35f);
            _game.Ui.QaSetMapView(0.85f);
            yield return WaitRealtime(0.3f);
            yield return Capture("25_map_overview");
            _game.Ui.QaSetMapView(1.85f);
            yield return WaitRealtime(0.3f);
            yield return Capture("26_map_zoomed");
            _game.Ui.QaSetMapView(1.0f, "mall_f2");
            yield return WaitRealtime(0.3f);
            yield return Capture("27_map_mall_f2");
            _game.ResumeGame();
            yield return WaitRealtime(0.25f);

            // 8. Save round-trip sanity check on 320x240 world
            _game.PlayerController.Teleport(IsoSliceWorldBuilder.StartGridX, IsoSliceWorldBuilder.StartGridY);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.3f);
            bool savedOk = _game.ManualSaveActiveSlot();
            _game.ReturnToTitle();
            yield return WaitRealtime(0.4f);
            _game.ContinueLatestSave();
            yield return WaitRealtime(0.5f);
            Debug.Log($"[IsoQA] stage2RoundTrip saved={savedOk} map={_game.Session.World.Width}x{_game.Session.World.Height} floor={_game.Session.CurrentFloorId} pos={_game.Session.PlayerGridX:F1},{_game.Session.PlayerGridY:F1}");

            Debug.Log("[IsoQA] capture sequence complete.");
            yield return WaitRealtime(0.2f);
            Application.Quit();
        }

        /// <summary>Facade composition counters for the docs/13 acceptance record.</summary>
        private void LogFacadeStats()
        {
            var world = _game.Session.World;
            int exterior = 0, detail = 0, signs = 0, interior = 0, bases = 0;
            var baseKeys = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
            var detailKinds = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
            for (int y = 0; y < world.Height; y++)
            {
                for (int x = 0; x < world.Width; x++)
                {
                    var tile = world.GetTile(x, y);
                    if (!tile.IsWall) continue;
                    var building = string.IsNullOrEmpty(tile.BuildingId) ? null : world.FindBuilding(tile.BuildingId);
                    bool perimeter = building != null &&
                        (x == building.MinX || x == building.MaxX || y == building.MinY || y == building.MaxY);
                    if (perimeter)
                    {
                        exterior++;
                        if (tile.WallArtKey != null && tile.WallArtKey.StartsWith("wall_base_", System.StringComparison.Ordinal))
                        {
                            bases++;
                            baseKeys.Add(tile.WallArtKey);
                        }
                    }
                    else if (building != null)
                    {
                        interior++;
                    }
                    if (!string.IsNullOrEmpty(tile.WallDetailArtKey))
                    {
                        detail++;
                        detailKinds.Add(tile.WallDetailArtKey);
                        if (tile.WallDetailArtKey.StartsWith("wall_det_sign_", System.StringComparison.Ordinal)) signs++;
                    }
                }
            }
            float coverage = exterior + interior > 0 ? (float)detail / (exterior + interior) : 0f;
            float baseRatio = exterior > 0 ? (float)bases / exterior : 0f;
            int nonRect = 0, carved = 0;
            foreach (var b in world.Buildings)
            {
                if (b.Footprint == null || b.Footprint.IsRectangle) continue;
                nonRect++;
                carved += (b.MaxX - b.MinX + 1) * (b.MaxY - b.MinY + 1) - b.Footprint.CellCount;
            }
            Debug.Log($"[IsoQA] facade exterior={exterior} baseCoverage={baseRatio:P1} baseVariants={baseKeys.Count} detail={detail} detailCoverage={coverage:P1} detailKinds={detailKinds.Count} signs={signs} interior={interior} nonRectFootprints={nonRect} carvedCells={carved}");
        }

        private IEnumerator Visit(float x, float y, string shotName)        {
            _game.PlayerController.Teleport(x, y);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.65f);
            yield return Capture(shotName);
        }

        private IEnumerator Capture(string name)
        {
            string path = Path.Combine(_outDir, name + ".png");
            if (File.Exists(path)) File.Delete(path);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            yield return null;
            yield return null;
            for (int i = 0; i < 40 && !File.Exists(path); i++) yield return null;
            Debug.Log("[IsoQA] " + path + (File.Exists(path) ? " ok" : " missing"));
            yield return WaitRealtime(0.06f);
        }

        private static IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }
    }
}

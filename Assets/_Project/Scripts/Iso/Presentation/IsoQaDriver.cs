using System.Collections;
using System.IO;
using ConcreteWinter.Iso.Core;
using UnityEngine;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// Internal capture/scenario driver, active only when the player is launched with
    /// -isoqa=&lt;output directory&gt;. It exercises the real game methods and captures
    /// the real screen (including UGUI) for visual verification; normal launches ignore it.
    /// </summary>
    public sealed class IsoQaDriver : MonoBehaviour
    {
        private IsoGame _game;
        private string _outDir;
        private int _shotIndex;

        public void Begin(IsoGame game, string outputDir)
        {
            _game = game;
            _outDir = outputDir;
            Directory.CreateDirectory(_outDir);
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return WaitRealtime(1.2f);
            yield return Capture("01_title");

            _game.StartNewGame();
            yield return WaitRealtime(1.3f);
            var heroes = FindObjectsByType<IsoPlayerController>(FindObjectsSortMode.None);
            int heroSprites = 0;
            foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (sr.sprite != null && sr.sprite.name.StartsWith("hero_")) heroSprites++;
            }
            Debug.Log($"[IsoQA] map={_game.Session.World.Width}x{_game.Session.World.Height} heroes={heroes.Length} heroSprites={heroSprites} screen={Screen.width}x{Screen.height}");
            yield return Capture("02_gameplay_underpass");

            var fire = _game.Session.World.FindEntity("home_fire");
            _game.OpenItemPicker(fire, IsoGame.PickerMode.Fuel);
            yield return WaitRealtime(0.35f);
            yield return Capture("03_fuel_picker");

            var fuelSlots = _game.Session.GetFuelSlots();
            if (fuelSlots.Count > 0) _game.ChoosePickerItem(fuelSlots[0]);
            yield return WaitRealtime(0.4f);

            fire = _game.Session.World.FindEntity("home_fire");
            if (fire != null)
            {
                var actions = _game.Session.GetActions(fire);
                foreach (var action in actions)
                {
                    if (action.Id == IsoActionIds.Ignite && action.Enabled)
                    {
                        _game.HandleWorldAction(fire, action);
                        break;
                    }
                }
            }
            yield return WaitRealtime(0.8f);
            yield return Capture("04_fire_lit");

            // Inventory and map surfaces.
            // Stand directly in front of the store roof edge to exercise roof/character
            // depth sorting and the visible south-facing entrance.
            _game.PlayerController.Teleport(36f, 17f);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.8f);
            yield return Capture("04b_storefront_player");
            _game.PlayerController.Teleport(10f, 11f);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.35f);

            _game.OpenInventory();
            yield return WaitRealtime(0.35f);
            yield return Capture("05_inventory");
            _game.ResumeGame();
            yield return WaitRealtime(0.2f);

            _game.OpenMap();
            yield return WaitRealtime(0.35f);
            yield return Capture("06_map");
            _game.ResumeGame();
            yield return WaitRealtime(0.2f);

            // Enter the convenience store and show the cut-away interior.
            _game.PlayerController.Teleport(36f, 14f);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.9f);
            yield return Capture("07_store_interior");

            var shelf = _game.Session.World.FindEntity("store_shelf_food");
            if (shelf != null)
            {
                _game.PlayerController.Teleport(34f, 14f);
            _game.QaSnapCameraToPlayer();
                yield return WaitRealtime(0.35f);
                var action = _game.Session.GetDefaultAction(shelf);
                if (action != null && action.Enabled) _game.HandleWorldAction(shelf, action);
                yield return WaitRealtime(0.5f);
                yield return Capture("08_container");
                _game.UiTakeFromContainer(shelf, -1, true);
                yield return WaitRealtime(0.35f);
                yield return Capture("09_container_taken");
                _game.ResumeGame();
                yield return WaitRealtime(0.25f);
            }

            // New east/south districts: outside, inside, and a map after the walk-through.
            _game.PlayerController.Teleport(60f, 16f);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.9f);
            yield return Capture("14_pharmacy_exterior");

            // Open the pharmacy door through the same interaction path as a click, then
            // walk through the doorway with A* to prove the entrance is usable.
            var pharmacyDoor = _game.Session.World.FindEntity("pharmacy_door_0");
            if (pharmacyDoor != null && pharmacyDoor.Door != null)
            {
                var openAction = _game.Session.GetDefaultAction(pharmacyDoor);
                if (openAction != null) _game.PlayerController.RequestAction(pharmacyDoor, openAction);
                yield return WaitRealtime(0.8f);
                _game.PlayerController.QaWalkTo(60, 13);
                yield return WaitRealtime(2.2f);
                Debug.Log($"[IsoQA] pharmacy door open={pharmacyDoor.Door.IsOpen} player={_game.PlayerController.GridX:F2},{_game.PlayerController.GridY:F2} building={_game.Session.World.GetBuildingAt(60, 13)?.Id}");
            }
            yield return WaitRealtime(0.4f);
            yield return Capture("15_pharmacy_interior");

            _game.PlayerController.Teleport(59f, 36.5f);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.9f);
            yield return Capture("16_repair_front");

            _game.PlayerController.Teleport(59f, 28f);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.9f);
            yield return Capture("17_repair_interior");

            _game.PlayerController.Teleport(23f, 46.5f);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.9f);
            yield return Capture("18_bus_garage_front");

            _game.PlayerController.Teleport(11f, 47f);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.9f);
            yield return Capture("19_bus_garage_interior");

            _game.PlayerController.Teleport(45.5f, 46.5f);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.9f);
            yield return Capture("20_railway_front");

            _game.PlayerController.Teleport(38f, 47f);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.9f);
            yield return Capture("21_railway_interior");

            _game.PlayerController.Teleport(40f, 40f);
            _game.QaSnapCameraToPlayer();
            yield return WaitRealtime(0.9f);
            yield return Capture("22_south_street");

            _game.OpenMap();
            yield return WaitRealtime(0.4f);
            yield return Capture("23_map_after_tour");
            _game.ResumeGame();
            yield return WaitRealtime(0.25f);

            _game.OpenPauseFromPlaying();
            yield return WaitRealtime(0.3f);
            yield return Capture("24_pause");
            _game.OpenSettingsFromPause();
            yield return WaitRealtime(0.3f);
            yield return Capture("25_settings");
            _game.CloseSettings();
            yield return WaitRealtime(0.2f);
            _game.ResumeGame();
            yield return WaitRealtime(0.2f);

            // Lao Zhou dialogue.
            var laozhou = _game.Session.World.FindEntity("laozhou");
            if (laozhou != null)
            {
                _game.PlayerController.Teleport(16f, 9f);
            _game.QaSnapCameraToPlayer();
                yield return WaitRealtime(0.5f);
                var talk = _game.Session.GetDefaultAction(laozhou);
                if (talk != null) _game.HandleWorldAction(laozhou, talk);
                yield return WaitRealtime(0.35f);
                yield return Capture("26_dialogue");
                _game.ResumeGame();
                yield return WaitRealtime(0.2f);
            }

            // Bunk rest picker.
            var bed = _game.Session.World.FindEntity("home_bedroll");
            if (bed != null)
            {
                _game.PlayerController.Teleport(8f, 12f);
            _game.QaSnapCameraToPlayer();
                yield return WaitRealtime(0.5f);
                _game.OpenRestPicker(bed);
                yield return WaitRealtime(0.35f);
                yield return Capture("27_rest_picker");
                _game.ResumeGame();
                yield return WaitRealtime(0.2f);
            }

            yield return Capture("28_final");
            Debug.Log("[IsoQA] capture sequence complete.");
            yield return WaitRealtime(0.2f);
            Application.Quit();
        }

        private IEnumerator Capture(string name)
        {
            _shotIndex++;
            string path = Path.Combine(_outDir, name + ".png");
            if (File.Exists(path)) File.Delete(path);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            yield return null;
            yield return null;
            for (int i = 0; i < 40 && !File.Exists(path); i++) yield return null;
            Debug.Log("[IsoQA] " + path + (File.Exists(path) ? " ok" : " missing"));
            yield return WaitRealtime(0.08f);
        }

        private static IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }
    }
}



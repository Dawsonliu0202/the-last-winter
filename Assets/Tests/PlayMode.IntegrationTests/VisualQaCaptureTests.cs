using System;
using System.Collections;
using System.IO;
using ConcreteWinter.App.Bootstrap;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using ConcreteWinter.Presentation.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ConcreteWinter.Tests.PlayMode
{
    [TestFixture]
    public sealed class VisualQaCaptureTests
    {
        private const string OutputDir =
            @"C:\Users\27808\.gemini\antigravity\brain\689cd886-7f8d-4985-af3d-216e71e9db01\scratch\visual_qa";

        [UnityTest]
        public IEnumerator CaptureVisualQaScreenshots()
        {
            if (Environment.GetEnvironmentVariable("CW_CAPTURE_QA") != "1")
            {
                Assert.Pass("Skipped unless CW_CAPTURE_QA=1.");
                yield break;
            }

            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Fail("Visual QA requires GPU rendering (do not pass -nographics).");
                yield break;
            }

            Directory.CreateDirectory(OutputDir);

            var loadOp = SceneManager.LoadSceneAsync("ConcreteWinter_Main", LoadSceneMode.Single);
            Assert.That(loadOp, Is.Not.Null);
            while (!loadOp.isDone) yield return null;

            yield return WaitFrames(8);

            var scope = UnityEngine.Object.FindFirstObjectByType<GameLifetimeScope>();
            Assert.That(scope, Is.Not.Null);
            var gateway = scope.Container.Resolve(typeof(IGameSessionGateway)) as IGameSessionGateway;
            Assert.That(gateway, Is.Not.Null);
            var uiRoot = UnityEngine.Object.FindFirstObjectByType<UiRootController>();
            Assert.That(uiRoot, Is.Not.Null);

            // 1. Title Screen
            yield return CaptureFrame("01_title.png");

            // 2. New Game Config Modal
            ClickButtonByText("开启新游戏");
            yield return WaitFrames(3);
            yield return CaptureFrame("02_new_game.png");

            // 3. Start New Game -> Bridge Hub + Clean HUD
            gateway.StartNewGame("视觉验收档", GameMode.Story45Days, new DifficultyProfile());
            string slotId = gateway.ActiveSlot.SlotId;
            yield return WaitFrames(10);
            yield return CaptureFrame("03_bridge_hub_hud.png");

            // 4. Commercial Street (roads, crosswalk, 24h shop, NPCs)
            gateway.ActiveEngine.Commands.Dispatch(new TravelZoneCommand(ZoneId.CommercialStreet, 0));
            yield return WaitFrames(8);
            yield return CaptureFrame("04_commercial_street.png");

            // 5. Inventory Modal (4x4 icon grid + portrait + craft cards)
            ClickButtonByText("背包 [Tab]");
            yield return WaitFrames(3);
            yield return CaptureFrame("05_inventory_modal.png");

            // 6. Stove Modal (back to Bridge Hub)
            uiRoot.SendMessage("CloseAllInGameModals");
            gateway.ActiveEngine.Commands.Dispatch(new TravelZoneCommand(ZoneId.BridgeHub, 0));
            yield return WaitFrames(4);
            uiRoot.SendMessage("HandleExternalModalRequest", "shelter:shelter_bridge_underpass");
            yield return WaitFrames(3);
            yield return CaptureFrame("06_stove_modal.png");

            // 7. Trade Modal (Lao Zhou / Shop)
            uiRoot.SendMessage("CloseAllInGameModals");
            uiRoot.SendMessage("HandleExternalModalRequest", "shop:hub_laozhou");
            yield return WaitFrames(3);
            yield return CaptureFrame("07_trade_modal.png");

            // 8. Journal Modal (kraft notebook + memories + route map)
            uiRoot.SendMessage("CloseAllInGameModals");
            uiRoot.SendMessage("HandleExternalModalRequest", "journal");
            yield return WaitFrames(3);
            yield return CaptureFrame("08_journal_modal.png");

            // 9. Abandoned Park (Ferris wheel, circus arch, bear enclosure)
            uiRoot.SendMessage("CloseAllInGameModals");
            gateway.ActiveEngine.Commands.Dispatch(new TravelZoneCommand(ZoneId.AbandonedPark, 0));
            yield return WaitFrames(8);
            yield return CaptureFrame("09_abandoned_park.png");

            // 10. Abandoned Mall (indoor shelves, roof dither, hand light)
            gateway.ActiveEngine.Commands.Dispatch(new TravelZoneCommand(ZoneId.AbandonedMall, 0));
            gateway.ActiveEngine.Commands.Dispatch(new ToggleLightCommand(true));
            yield return WaitFrames(8);
            yield return CaptureFrame("10_abandoned_mall.png");

            gateway.DeleteSlot(slotId);
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static void ClickButtonByText(string exactOrPrefix)
        {
            var buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var b in buttons)
            {
                var txt = b.GetComponentInChildren<Text>();
                if (txt != null && txt.text.Contains(exactOrPrefix, StringComparison.Ordinal))
                {
                    b.onClick.Invoke();
                    return;
                }
            }
            Assert.Fail($"Button containing '{exactOrPrefix}' not found.");
        }

        private static IEnumerator CaptureFrame(string filename)
        {
            var cam = Camera.main;
            Assert.That(cam, Is.Not.Null, "Camera.main missing.");
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();

            RenderMode prevMode = canvas != null ? canvas.renderMode : RenderMode.ScreenSpaceOverlay;
            Camera prevWorldCam = canvas != null ? canvas.worldCamera : null;
            float prevPlaneDist = canvas != null ? canvas.planeDistance : 100f;
            float prevNear = cam.nearClipPlane;

            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.Create();

            try
            {
                cam.nearClipPlane = 0.3f;
                cam.targetTexture = rt;
                if (canvas != null)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = cam;
                    canvas.planeDistance = 1.0f;
                    Canvas.ForceUpdateCanvases();
                }

                yield return null;
                cam.Render();

                var prevActive = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                tex.Apply();
                RenderTexture.active = prevActive;

                byte[] png = tex.EncodeToPNG();
                UnityEngine.Object.Destroy(tex);
                File.WriteAllBytes(Path.Combine(OutputDir, filename), png);
            }
            finally
            {
                cam.targetTexture = null;
                cam.nearClipPlane = prevNear;
                if (canvas != null)
                {
                    canvas.renderMode = prevMode;
                    canvas.worldCamera = prevWorldCam;
                    canvas.planeDistance = prevPlaneDist;
                    Canvas.ForceUpdateCanvases();
                }
                rt.Release();
                UnityEngine.Object.Destroy(rt);
            }
        }
    }
}

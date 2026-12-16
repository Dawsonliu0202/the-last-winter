using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using ConcreteWinter.App.Bootstrap;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ConcreteWinter.Tests.PlayMode
{
    [TestFixture]
    public sealed class MainGamePlayModeTests
    {
        [Test]
        public void AllMonoBehaviours_HaveOneClassPerFileMatchingFilename()
        {
            string scriptsRoot = Path.Combine(Application.dataPath, "_Project", "Scripts");
            var classRegex = new Regex(@"\bclass\s+([A-Za-z_][A-Za-z0-9_]*)\s*:\s*[^{]*\b(MonoBehaviour|LifetimeScope)\b");

            foreach (string cs in Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(cs);
                var matches = classRegex.Matches(text);
                if (matches.Count == 0) continue;

                Assert.That(matches.Count, Is.EqualTo(1), $"File declares multiple MonoBehaviours: {cs}");
                string className = matches[0].Groups[1].Value;
                string fileName = Path.GetFileNameWithoutExtension(cs);
                Assert.That(fileName, Is.EqualTo(className), $"MonoBehaviour filename mismatch in {cs}");
            }
        }

        [UnityTest]
        public IEnumerator MainScene_BootsStartNewGameTravelAndSaveLoadWithoutErrors()
        {
            string mainScenePath = "Assets/_Project/Scenes/ConcreteWinter_Main.unity";
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), mainScenePath)))
            {
                Assert.Ignore("ConcreteWinter_Main.unity has not been generated yet.");
                yield break;
            }

            var loadOp = SceneManager.LoadSceneAsync("ConcreteWinter_Main", LoadSceneMode.Single);
            Assert.That(loadOp, Is.Not.Null);
            while (!loadOp.isDone) yield return null;
            yield return null;

            var scope = UnityEngine.Object.FindFirstObjectByType<GameLifetimeScope>();
            Assert.That(scope, Is.Not.Null);

            var gateway = scope.Container.Resolve(typeof(IGameSessionGateway)) as IGameSessionGateway;
            Assert.That(gateway, Is.Not.Null);

            gateway.StartNewGame("PlayMode测试档", GameMode.Story45Days, new DifficultyProfile());
            yield return null;

            Assert.That(gateway.HasActiveSession, Is.True);
            Assert.That(gateway.ActiveEngine, Is.Not.Null);

            string slotId = gateway.ActiveSlot.SlotId;
            gateway.ActiveEngine.Commands.Dispatch(new TravelZoneCommand(ZoneId.UnfinishedBuilding, 0));
            yield return null;
            Assert.That(gateway.ActiveEngine.Survival.CurrentZone, Is.EqualTo(ZoneId.UnfinishedBuilding));

            Assert.That(gateway.SaveCurrentSlot(false), Is.True);
            Assert.That(gateway.LoadSlot(slotId), Is.True);
            yield return null;

            Assert.That(gateway.ActiveEngine.Survival.CurrentZone, Is.EqualTo(ZoneId.UnfinishedBuilding));
            gateway.DeleteSlot(slotId);
        }
    }
}

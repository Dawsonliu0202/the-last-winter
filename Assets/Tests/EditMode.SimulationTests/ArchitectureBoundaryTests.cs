using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    [TestFixture]
    public sealed class ArchitectureBoundaryTests
    {
        private static readonly string[] ExpectedCoreAssemblies =
        {
            "Core.Contracts",
            "Core.Data",
            "Core.Simulation",
            "Core.Persistence"
        };

        private static readonly string[] ExpectedAllScriptAssemblies =
        {
            "Core.Contracts",
            "Core.Data",
            "Core.Simulation",
            "Core.Persistence",
            "Presentation.Rendering",
            "Presentation.World",
            "Presentation.UI",
            "App.Bootstrap",
            "Editor"
        };

        [Test]
        public void AllAsmdefFilesExist_AndCoreAssembliesAreStrictlyUnidirectionalWithoutEngine()
        {
            string scriptsRoot = WorkspacePaths.ScriptsRootDir;
            var asmdefs = new Dictionary<string, JObject>(StringComparer.Ordinal);

            foreach (string folder in ExpectedAllScriptAssemblies)
            {
                string folderPath = Path.Combine(scriptsRoot, folder);
                Assert.That(Directory.Exists(folderPath), Is.True, $"Missing script module folder: {folder}");

                string[] files = Directory.GetFiles(folderPath, "*.asmdef", SearchOption.TopDirectoryOnly);
                Assert.That(files.Length, Is.EqualTo(1), $"Expected 1 .asmdef in {folder}");
                var json = JObject.Parse(File.ReadAllText(files[0]));
                asmdefs[json["name"]!.Value<string>()!] = json;
            }

            foreach (string coreFolder in ExpectedCoreAssemblies)
            {
                string asmName = "ConcreteWinter." + coreFolder;
                Assert.That(asmdefs.ContainsKey(asmName), Is.True, $"Missing core asmdef: {asmName}");
                var json = asmdefs[asmName];
                Assert.That(json["autoReferenced"]!.Value<bool>(), Is.False, $"{asmName} must disable autoReferenced");
                Assert.That(json["noEngineReferences"]!.Value<bool>(), Is.True, $"{asmName} must set noEngineReferences=true");

                var refs = json["references"]!.Select(t => t.Value<string>()!).ToList();
                foreach (string r in refs)
                {
                    Assert.That(r.StartsWith("Unity", StringComparison.Ordinal), Is.False, $"{asmName} cannot reference Unity assembly {r}");
                    Assert.That(r.Contains("Presentation"), Is.False, $"{asmName} cannot depend upward on {r}");
                    Assert.That(r.Contains("Bootstrap"), Is.False, $"{asmName} cannot depend upward on {r}");
                }
            }

            // Verify Contracts has zero references
            var contractsRefs = asmdefs["ConcreteWinter.Core.Contracts"]["references"]!.ToObject<string[]>()!;
            Assert.That(contractsRefs, Is.Empty, "Core.Contracts must have zero assembly references");
        }

        [Test]
        public void CoreCSharpFiles_ContainZeroUnityEngineOrEditorReferences()
        {
            string scriptsRoot = WorkspacePaths.ScriptsRootDir;
            foreach (string coreFolder in ExpectedCoreAssemblies)
            {
                string dir = Path.Combine(scriptsRoot, coreFolder);
                foreach (string csFile in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories))
                {
                    string text = File.ReadAllText(csFile);
                    Assert.That(text, Does.Not.Contain("using UnityEngine"), $"Forbidden UnityEngine in {csFile}");
                    Assert.That(text, Does.Not.Contain("using UnityEditor"), $"Forbidden UnityEditor in {csFile}");
                }
            }
        }
    }
}

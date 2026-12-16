using System;
using System.IO;

namespace ConcreteWinter.Tests.EditMode
{
    internal static class WorkspacePaths
    {
        public static string FindRepoRoot()
        {
            string[] seeds =
            {
                Directory.GetCurrentDirectory(),
                AppContext.BaseDirectory,
                Path.GetDirectoryName(typeof(WorkspacePaths).Assembly.Location) ?? string.Empty
            };

            foreach (string seed in seeds)
            {
                string dir = seed;
                for (int i = 0; i < 10 && !string.IsNullOrEmpty(dir); i++)
                {
                    if (File.Exists(Path.Combine(dir, "ProjectSettings", "ProjectVersion.txt")))
                    {
                        return dir;
                    }
                    dir = Directory.GetParent(dir)?.FullName;
                }
            }
            throw new DirectoryNotFoundException("Could not locate Concrete Winter workspace root.");
        }

        public static string ConfigDataDir => Path.Combine(FindRepoRoot(), "Assets", "_Project", "ConfigData");
        public static string ScriptsRootDir => Path.Combine(FindRepoRoot(), "Assets", "_Project", "Scripts");
        public static string ArtRootDir => Path.Combine(FindRepoRoot(), "Assets", "_Project", "Art");
    }
}

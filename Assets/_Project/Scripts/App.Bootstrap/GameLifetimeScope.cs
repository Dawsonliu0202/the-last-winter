using System.IO;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Persistence;
using ConcreteWinter.Core.Simulation;
using ConcreteWinter.Presentation.Rendering;
using ConcreteWinter.Presentation.UI;
using ConcreteWinter.Presentation.World;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace ConcreteWinter.App.Bootstrap
{
    /// <summary>
    /// Root VContainer DI container assembling Pure C# Core layers with Unity Presentation presenters.
    /// Automatically detects whether the scene is the full ConcreteWinter_Main game or M0 Showcase.
    /// </summary>
    public sealed class GameLifetimeScope : LifetimeScope
    {
        [SerializeField] private string _configSubPath = "_Project/ConfigData";

        protected override void Configure(IContainerBuilder builder)
        {
            string streamingConfigDir = Path.Combine(Application.streamingAssetsPath, "ConfigData");
            string editorConfigDir = Path.Combine(Application.dataPath, _configSubPath);
            string configDir = Directory.Exists(streamingConfigDir) ? streamingConfigDir : editorConfigDir;

            IConfigRepository configRepo = JsonConfigLoader.LoadFromDirectory(configDir);
            builder.RegisterInstance(configRepo);

            var uiRoot = FindFirstObjectByType<UiRootController>();
            if (uiRoot != null)
            {
                // Full Game Session Mode (ConcreteWinter_Main.unity)
                string savesDir = Path.Combine(Application.persistentDataPath, "ConcreteWinter", "Saves");
                ISaveRepository saveRepo = new FileSaveRepository(savesDir);
                builder.RegisterInstance(saveRepo);

                builder.RegisterComponentInHierarchy<IsometricPerspectiveCameraRig>();
                builder.RegisterComponentInHierarchy<WeatherVisualPresenter>();
                builder.RegisterComponentInHierarchy<AudioAtmospherePresenter>();
                builder.RegisterComponentInHierarchy<ProtagonistController>();
                builder.RegisterComponentInHierarchy<GrayportWorldPresenter>();
                builder.RegisterComponentInHierarchy<UiRootController>();

                builder.Register<GameSessionController>(Lifetime.Singleton)
                    .As<IGameSessionGateway>()
                    .As<IStartable>()
                    .As<ITickable>();
            }
            else
            {
                // M0 Visual Showcase Compatibility Mode
                IReadOnlyDifficultyProvider difficulty = configRepo.Tables.DifficultyPresets.TryGetValue(
                    DifficultyPreset.Standard, out var presetCfg)
                    ? new StaticDifficultyProvider(presetCfg.ToDifficultyProfile())
                    : StaticDifficultyProvider.CreateStandard();

                builder.RegisterInstance(difficulty);
                builder.Register<IEventBus, InMemoryEventBus>(Lifetime.Singleton);
                builder.Register<IGameCommandDispatcher, GameCommandDispatcher>(Lifetime.Singleton);
                builder.Register<SimulationEngine>(Lifetime.Singleton);

                builder.RegisterComponentInHierarchy<IsometricPerspectiveCameraRig>();
                builder.RegisterComponentInHierarchy<WeatherVisualPresenter>();
                builder.RegisterComponentInHierarchy<ProtagonistController>();
                builder.RegisterComponentInHierarchy<BarrelStovePresenter>();
                builder.RegisterComponentInHierarchy<M0DebugOverlay>();
                builder.RegisterEntryPoint<M0SimulationRunner>();
            }
        }
    }

    public sealed class M0SimulationRunner : IStartable, ITickable
    {
        private readonly SimulationEngine _simulation;
        private readonly IsometricPerspectiveCameraRig _cameraRig;
        private readonly WeatherVisualPresenter _weatherPresenter;
        private readonly ProtagonistController _protagonist;
        private readonly BarrelStovePresenter _barrelStove;
        private readonly M0DebugOverlay _debugOverlay;

        public M0SimulationRunner(
            SimulationEngine simulation,
            IsometricPerspectiveCameraRig cameraRig,
            WeatherVisualPresenter weatherPresenter,
            ProtagonistController protagonist,
            BarrelStovePresenter barrelStove,
            M0DebugOverlay debugOverlay)
        {
            _simulation = simulation;
            _cameraRig = cameraRig;
            _weatherPresenter = weatherPresenter;
            _protagonist = protagonist;
            _barrelStove = barrelStove;
            _debugOverlay = debugOverlay;
        }

        public void Start()
        {
            if (_cameraRig != null && _protagonist != null)
            {
                _cameraRig.SetTarget(_protagonist.transform);
            }
            _weatherPresenter?.Bind(_simulation.EventBus, _simulation.Weather.Current);
            _protagonist?.Bind(_simulation, _cameraRig, _weatherPresenter);
            _barrelStove?.Bind(_simulation.HeatSources);
            _debugOverlay?.Bind(_simulation);
        }

        public void Tick()
        {
            _simulation.StepRealSeconds(Time.deltaTime);
        }
    }
}

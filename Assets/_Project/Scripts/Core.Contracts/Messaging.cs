using System;
using System.Collections.Generic;

namespace ConcreteWinter.Core.Contracts
{
    public interface IGameEvent
    {
    }

    public interface IEventBus
    {
        IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IGameEvent;
        void Publish<TEvent>(TEvent gameEvent) where TEvent : IGameEvent;
    }

    public interface IGameCommand
    {
    }

    public interface IGameCommandDispatcher
    {
        void Register<TCommand>(Action<TCommand> handler) where TCommand : IGameCommand;
        void Dispatch<TCommand>(TCommand command) where TCommand : IGameCommand;
    }

    public readonly struct TickAdvancedEvent : IGameEvent
    {
        public GameTime Time { get; }

        public TickAdvancedEvent(GameTime time)
        {
            Time = time;
        }
    }

    public readonly struct WeatherChangedEvent : IGameEvent
    {
        public WeatherSnapshot Weather { get; }

        public WeatherChangedEvent(WeatherSnapshot weather)
        {
            Weather = weather;
        }
    }

    public readonly struct ThermalStateChangedEvent : IGameEvent
    {
        public ThermalSnapshot Thermal { get; }

        public ThermalStateChangedEvent(ThermalSnapshot thermal)
        {
            Thermal = thermal;
        }
    }

    public readonly struct SurvivalStateChangedEvent : IGameEvent
    {
        public SurvivalSnapshot Survival { get; }

        public SurvivalStateChangedEvent(SurvivalSnapshot survival)
        {
            Survival = survival;
        }
    }

    public readonly struct InventoryChangedEvent : IGameEvent
    {
        public int SlotCapacity { get; }
        public float CarryWeightKg { get; }

        public InventoryChangedEvent(int slotCapacity, float carryWeightKg)
        {
            SlotCapacity = slotCapacity;
            CarryWeightKg = carryWeightKg;
        }
    }

    public readonly struct ZoneChangedEvent : IGameEvent
    {
        public ZoneId PreviousZone { get; }
        public ZoneId CurrentZone { get; }
        public int FloorIndex { get; }

        public ZoneChangedEvent(ZoneId previousZone, ZoneId currentZone, int floorIndex)
        {
            PreviousZone = previousZone;
            CurrentZone = currentZone;
            FloorIndex = floorIndex;
        }
    }

    public readonly struct MaskToggledEvent : IGameEvent
    {
        public bool IsWearingMask { get; }

        public MaskToggledEvent(bool isWearingMask)
        {
            IsWearingMask = isWearingMask;
        }
    }

    public readonly struct NoiseEmittedEvent : IGameEvent
    {
        public ZoneId Zone { get; }
        public Vector2D Position { get; }
        public float RadiusMeters { get; }
        public string SourceTag { get; }

        public NoiseEmittedEvent(ZoneId zone, Vector2D position, float radiusMeters, string sourceTag)
        {
            Zone = zone;
            Position = position;
            RadiusMeters = radiusMeters;
            SourceTag = sourceTag ?? string.Empty;
        }
    }

    public readonly struct SmokeEmittedEvent : IGameEvent
    {
        public ZoneId Zone { get; }
        public Vector2D Position { get; }
        public int SmokeLevel { get; }

        public SmokeEmittedEvent(ZoneId zone, Vector2D position, int smokeLevel)
        {
            Zone = zone;
            Position = position;
            SmokeLevel = smokeLevel;
        }
    }

    public readonly struct SleepInterruptedEvent : IGameEvent
    {
        public string Reason { get; }

        public SleepInterruptedEvent(string reason)
        {
            Reason = reason ?? string.Empty;
        }
    }

    public readonly struct StoryEventTriggeredEvent : IGameEvent
    {
        public StoryEventPrompt Prompt { get; }

        public StoryEventTriggeredEvent(StoryEventPrompt prompt)
        {
            Prompt = prompt;
        }
    }

    public readonly struct JournalEntryAddedEvent : IGameEvent
    {
        public JournalEntryRecord Entry { get; }

        public JournalEntryAddedEvent(JournalEntryRecord entry)
        {
            Entry = entry;
        }
    }

    public readonly struct EndingReachedEvent : IGameEvent
    {
        public EndingType Ending { get; }
        public string Title { get; }
        public string Epilogue { get; }
        public int DaysSurvived { get; }

        public EndingReachedEvent(EndingType ending, string title, string epilogue, int daysSurvived)
        {
            Ending = ending;
            Title = title ?? string.Empty;
            Epilogue = epilogue ?? string.Empty;
            DaysSurvived = daysSurvived;
        }
    }

    public readonly struct AudioCueEvent : IGameEvent
    {
        public AudioCueId Cue { get; }
        public float Intensity { get; }

        public AudioCueEvent(AudioCueId cue, float intensity = 1f)
        {
            Cue = cue;
            Intensity = intensity;
        }
    }

    public readonly struct ToastNotificationEvent : IGameEvent
    {
        public string Message { get; }
        public bool IsWarning { get; }

        public ToastNotificationEvent(string message, bool isWarning = false)
        {
            Message = message ?? string.Empty;
            IsWarning = isWarning;
        }
    }

    // ---- Commands ----

    public readonly struct ToggleMaskCommand : IGameCommand
    {
        public bool? ForceState { get; }

        public ToggleMaskCommand(bool? forceState = null)
        {
            ForceState = forceState;
        }
    }

    public readonly struct SetTimeScaleCommand : IGameCommand
    {
        public float TimeScale { get; }

        public SetTimeScaleCommand(float timeScale)
        {
            TimeScale = timeScale;
        }
    }

    public readonly struct ConsumeItemCommand : IGameCommand
    {
        public int SlotIndex { get; }

        public ConsumeItemCommand(int slotIndex)
        {
            SlotIndex = slotIndex;
        }
    }

    public readonly struct DropItemCommand : IGameCommand
    {
        public int SlotIndex { get; }
        public int Count { get; }

        public DropItemCommand(int slotIndex, int count = 1)
        {
            SlotIndex = slotIndex;
            Count = count;
        }
    }

    public readonly struct DisassembleItemCommand : IGameCommand
    {
        public int SlotIndex { get; }

        public DisassembleItemCommand(int slotIndex)
        {
            SlotIndex = slotIndex;
        }
    }

    public readonly struct CraftRecipeCommand : IGameCommand
    {
        public string RecipeId { get; }
        public string ShelterId { get; }

        public CraftRecipeCommand(string recipeId, string shelterId = "")
        {
            RecipeId = recipeId ?? string.Empty;
            ShelterId = shelterId ?? string.Empty;
        }
    }

    public readonly struct AddFuelCommand : IGameCommand
    {
        public string ShelterId { get; }
        public string FuelItemId { get; }

        public AddFuelCommand(string shelterId, string fuelItemId)
        {
            ShelterId = shelterId ?? string.Empty;
            FuelItemId = fuelItemId ?? string.Empty;
        }
    }

    public readonly struct LightStoveCommand : IGameCommand
    {
        public string ShelterId { get; }

        public LightStoveCommand(string shelterId)
        {
            ShelterId = shelterId ?? string.Empty;
        }
    }

    public readonly struct DryCoatCommand : IGameCommand
    {
        public string ShelterId { get; }
        public int Minutes { get; }

        public DryCoatCommand(string shelterId, int minutes = 30)
        {
            ShelterId = shelterId ?? string.Empty;
            Minutes = minutes;
        }
    }

    public readonly struct StartSleepCommand : IGameCommand
    {
        public string ShelterId { get; }
        public int Hours { get; }

        public StartSleepCommand(string shelterId, int hours = 6)
        {
            ShelterId = shelterId ?? string.Empty;
            Hours = hours;
        }
    }

    public readonly struct StopSleepCommand : IGameCommand
    {
    }

    public readonly struct ToggleBeggingCommand : IGameCommand
    {
        public bool? ForceState { get; }
        public BeggingZoneType ZoneType { get; }

        public ToggleBeggingCommand(bool? forceState = null, BeggingZoneType zoneType = BeggingZoneType.SubwayExit)
        {
            ForceState = forceState;
            ZoneType = zoneType;
        }
    }

    public readonly struct ToggleLightCommand : IGameCommand
    {
        public bool? ForceState { get; }

        public ToggleLightCommand(bool? forceState = null)
        {
            ForceState = forceState;
        }
    }

    public readonly struct SetCrouchCommand : IGameCommand
    {
        public bool IsCrouching { get; }

        public SetCrouchCommand(bool isCrouching)
        {
            IsCrouching = isCrouching;
        }
    }

    public readonly struct InteractNodeCommand : IGameCommand
    {
        public string NodeId { get; }
        public bool HeavyAction { get; }

        public InteractNodeCommand(string nodeId, bool heavyAction = false)
        {
            NodeId = nodeId ?? string.Empty;
            HeavyAction = heavyAction;
        }
    }

    public readonly struct UpgradeShelterCommand : IGameCommand
    {
        public string ShelterId { get; }
        public ShelterPartType PartType { get; }

        public UpgradeShelterCommand(string shelterId, ShelterPartType partType)
        {
            ShelterId = shelterId ?? string.Empty;
            PartType = partType;
        }
    }

    public readonly struct SellScrapCommand : IGameCommand
    {
        public int SlotIndex { get; }
        public int Count { get; }

        public SellScrapCommand(int slotIndex, int count = 1)
        {
            SlotIndex = slotIndex;
            Count = count;
        }
    }

    public readonly struct SellAllScrapCommand : IGameCommand
    {
    }

    public readonly struct BuyShopItemCommand : IGameCommand
    {
        public string ShopId { get; }
        public string ItemId { get; }
        public int Count { get; }

        public BuyShopItemCommand(string shopId, string itemId, int count = 1)
        {
            ShopId = shopId ?? string.Empty;
            ItemId = itemId ?? string.Empty;
            Count = count;
        }
    }

    public readonly struct TravelZoneCommand : IGameCommand
    {
        public ZoneId TargetZone { get; }
        public int TargetFloor { get; }

        public TravelZoneCommand(ZoneId targetZone, int targetFloor = 0)
        {
            TargetZone = targetZone;
            TargetFloor = targetFloor;
        }
    }

    public readonly struct ResolveStoryChoiceCommand : IGameCommand
    {
        public string EventId { get; }
        public string OptionId { get; }

        public ResolveStoryChoiceCommand(string eventId, string optionId)
        {
            EventId = eventId ?? string.Empty;
            OptionId = optionId ?? string.Empty;
        }
    }

    public readonly struct FeedStrayDogCommand : IGameCommand
    {
        public string NpcId { get; }

        public FeedStrayDogCommand(string npcId)
        {
            NpcId = npcId ?? string.Empty;
        }
    }

    public readonly struct SwingAxeCombatCommand : IGameCommand
    {
        public bool HeavySwing { get; }

        public SwingAxeCombatCommand(bool heavySwing = false)
        {
            HeavySwing = heavySwing;
        }
    }

    public readonly struct FeedLaoLangCommand : IGameCommand
    {
    }

    public readonly struct TransferStorageCommand : IGameCommand
    {
        public string ShelterId { get; }
        public int InventorySlotIndex { get; }
        public int StorageIndex { get; }
        public bool DepositToStorage { get; }

        public TransferStorageCommand(string shelterId, int inventorySlotIndex, int storageIndex, bool depositToStorage)
        {
            ShelterId = shelterId ?? string.Empty;
            InventorySlotIndex = inventorySlotIndex;
            StorageIndex = storageIndex;
            DepositToStorage = depositToStorage;
        }
    }
}

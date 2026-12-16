using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Simulation;

namespace ConcreteWinter.Core.Persistence
{
    public interface IGameSessionGateway
    {
        SimulationEngine ActiveEngine { get; }
        SaveSlotMeta ActiveSlot { get; }
        bool HasActiveSession { get; }
        bool MaskVignetteEnabled { get; set; }
        float MasterVolume { get; set; }
        string CurrentInteractionPrompt { get; }
        IWorldFeedbackSource WorldFeedback { get; }

        event Action OnSessionChanged;
        event Action<string> OnModalRequested;

        IReadOnlyList<SaveSlotMeta> ListSlots();
        IReadOnlyList<BackupSlotInfo> ListBackups(string slotId);
        GlobalMetaData LoadGlobalMeta();

        void StartNewGame(string slotName, GameMode mode, DifficultyProfile profile);
        bool LoadSlot(string slotId, string backupFileName = null);
        bool ContinueMostRecentSlot();
        void RenameSlot(string slotId, string newName);
        void DeleteSlot(string slotId);
        bool SaveCurrentSlot(bool isManual);
        void RewindToMorningIfAllowed();
        void EnterEndlessFromEnding();
        void ReturnToTitle();
        void QuitGame();
        void SetUiBlockingWorldInput(bool blocked);
        void RefreshShelterNavMesh();
    }
}

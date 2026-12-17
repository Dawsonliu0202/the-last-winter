using System;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Iso.Core;

namespace ConcreteWinter.Iso.Presentation
{
    public sealed partial class IsoGame
    {
        private StoryEventPrompt _pendingStoryPrompt;
        private EndingReachedEvent? _pendingEnding;
        private IsoEntity _tradeEntity;
        private IsoEntity _shelterBed;

        private void OnStoryEventTriggered(StoryEventPrompt prompt)
        {
            _pendingStoryPrompt = prompt;
            if (Screen == IsoScreen.Playing || Screen == IsoScreen.Craft || Screen == IsoScreen.Journal)
            {
                // Wait for the UI to return to Playing; modal screens are not torn down mid-click.
                TryShowPendingStoryOrEnding();
            }
        }

        private void OnEndingReached(EndingReachedEvent ending)
        {
            _pendingEnding = ending;
            if (Screen == IsoScreen.Playing || Screen == IsoScreen.Craft || Screen == IsoScreen.Journal)
            {
                TryShowPendingStoryOrEnding();
            }
        }

        private void TryShowPendingStoryOrEnding()
        {
            if (Session == null || Screen != IsoScreen.Playing) return;
            if (_pendingStoryPrompt != null)
            {
                var prompt = _pendingStoryPrompt;
                _pendingStoryPrompt = null;
                ShowStoryEvent(prompt);
                return;
            }
            if (_pendingEnding.HasValue)
            {
                _pendingEnding = null;
                ShowEnding();
            }
        }

        public void OpenCraft()
        {
            if (Screen != IsoScreen.Playing || Session == null) return;
            PlayUi("ui_open");
            SetHoverCursor(false);
            Screen = IsoScreen.Craft;
            Ui.ShowCraft();
        }

        public void OpenJournal()
        {
            if (Screen != IsoScreen.Playing || Session == null) return;
            PlayUi("ui_open");
            SetHoverCursor(false);
            Screen = IsoScreen.Journal;
            Ui.ShowJournal();
        }

        public void OpenShelter(IsoEntity bed)
        {
            if (Screen != IsoScreen.Playing || Session == null || bed == null) return;
            _shelterBed = bed;
            PlayUi("ui_open");
            SetHoverCursor(false);
            Screen = IsoScreen.Shelter;
            Ui.ShowShelter(bed);
        }

        public void ClaimShelter()
        {
            if (Session == null || _shelterBed == null) return;
            var result = Session.ClaimShelter(_shelterBed);
            PushToast(result.Message, !result.Success);
            PlayUi(result.Success ? "ui_confirm" : "ui_error");
            Ui.ShowShelter(_shelterBed);
        }

        public void UpgradeShelter(ShelterPartType part)
        {
            if (Session == null || _shelterBed == null) return;
            var result = Session.UpgradeShelter(_shelterBed, part);
            PushToast(result.Message, !result.Success);
            PlaySfx(result.Success ? "chop_wood" : "ui_error");
            Ui.ShowShelter(_shelterBed);
        }

        public void OpenTrade(IsoEntity entity)
        {
            if (Screen != IsoScreen.Playing || Session == null || entity == null) return;
            string shopId = Session.GetShopId(entity);
            if (string.IsNullOrEmpty(shopId))
            {
                PushToast("这里没有可交易的对象。", true);
                return;
            }
            PlayUi("ui_open");
            SetHoverCursor(false);
            _tradeEntity = entity;
            Screen = IsoScreen.Trade;
            Ui.ShowTrade(shopId);
        }

        public void RefreshTrade()
        {
            if (Session == null || _tradeEntity == null) return;
            string shopId = Session.GetShopId(_tradeEntity);
            Ui.ShowTrade(shopId);
        }

        public void CraftRecipe(string recipeId)
        {
            if (Session == null) return;
            var result = Session.CraftRecipe(recipeId);
            PushToast(result.Message, !result.Success);
            if (result.Success) PlaySfx("cook");
            else PlaySfx("ui_error");
            Ui.ShowCraft();
        }

        public void DisassembleItem(int slotIndex)
        {
            if (Session == null) return;
            var result = Session.DisassembleItem(slotIndex);
            PushToast(result.Message, !result.Success);
            if (result.Success) PlaySfx("item_drop");
            else PlaySfx("ui_error");
            Ui.ShowCraft();
        }

        public void BuyFromShop(string shopId, string itemId, int count = 1)
        {
            if (Session == null) return;
            var result = Session.BuyFromShop(shopId, itemId, count);
            PushToast(result.Message, !result.Success);
            if (result.Success) PlaySfx("coin_drop");
            else PlaySfx("ui_error");
            RefreshTrade();
        }

        public void SellScrap(int slotIndex, int count = 1)
        {
            if (Session == null) return;
            var result = Session.SellScrapSlot(slotIndex, count);
            PushToast(result.Message, !result.Success);
            if (result.Success) PlaySfx("coin_drop");
            else PlaySfx("ui_error");
            RefreshTrade();
        }

        public void SellAllScrap()
        {
            if (Session == null) return;
            var result = Session.SellAllScrap();
            PushToast(result.Message, !result.Success);
            if (result.Success) PlaySfx("coin_drop");
            else PlaySfx("ui_error");
            RefreshTrade();
        }

        private void ShowStoryEvent(StoryEventPrompt prompt)
        {
            if (prompt == null) return;
            if (Screen != IsoScreen.Playing) _pendingStoryPrompt = prompt;
            Screen = IsoScreen.StoryEvent;
            SetHoverCursor(false);
            Ui.ShowStoryEvent(prompt);
        }

        public void ChooseStoryOption(string optionId)
        {
            if (Session == null || Screen != IsoScreen.StoryEvent) return;
            var prompt = Session.Events.ActivePrompt;
            if (prompt == null)
            {
                ResumeGame();
                return;
            }
            var result = Session.ResolveStoryChoice(prompt.EventId, optionId);
            if (!result.Success)
            {
                PushToast(result.Message, true);
                PlaySfx("ui_error");
                return;
            }
            PlayUi("ui_confirm");
            if (Session.HasPendingStoryEvent)
            {
                ShowStoryEvent(Session.Events.ActivePrompt);
                return;
            }
            if (Session.HasReachedEnding)
            {
                ShowEnding();
                return;
            }
            Screen = IsoScreen.Playing;
            Ui.ShowGameplay(false);
        }

        private void OnFloorChanged(int floor)
        {
            if (Session == null || WorldView == null) return;
            WorldView.Bind(Session, Library);
            PlayerController?.Teleport(Session.PlayerGridX, Session.PlayerGridY);
            Ui?.OnSessionBound(Session, false);
            SnapsCameraToPlayer();
        }

        private void ShowEnding()
        {
            if (Session == null || !Session.HasReachedEnding || Screen == IsoScreen.Ending) return;
            RecordEndingMetaIfNeeded();
            Screen = IsoScreen.Ending;
            SetHoverCursor(false);
            Ui.ShowEnding();
        }

        public void EnterEndlessSandbox()
        {
            if (Session == null || !Session.HasReachedEnding) return;
            Session.EnterEndlessSandbox();
            PlayUi("ui_confirm");
            Screen = IsoScreen.Playing;
            Ui.ShowGameplay(false);
        }
    }
}

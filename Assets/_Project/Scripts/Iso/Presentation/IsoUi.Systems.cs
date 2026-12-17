using System;
using System.Collections.Generic;
using System.Text;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Simulation;
using ConcreteWinter.Iso.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// Modal interfaces for systems that have no home on the old HUD: crafting,
    /// trading, the handwritten city journal, story-event choices and the three endings.
    /// </summary>
    public sealed partial class IsoUi
    {
        private string _tradeShopId = string.Empty;
        private string _selectedRecipeId = string.Empty;
        private int _journalIndex = -1;
        private IsoEntity _shelterBedForUi;
        private ShelterPartType _shelterSelectedPart = ShelterPartType.WindbreakWall;

        public void ShowCraft()
        {
            _overlayKind = OverlayKind.Craft;
            BeginOverlay(0.68f, false);
            BuildCraftScreen();
        }

        public void ShowTrade(string shopId)
        {
            _tradeShopId = shopId ?? string.Empty;
            _overlayKind = OverlayKind.Trade;
            BeginOverlay(0.68f, false);
            BuildTradeScreen();
        }

        public void ShowJournal()
        {
            _overlayKind = OverlayKind.Journal;
            BeginOverlay(0.72f, false);
            BuildJournalScreen();
        }

        public void ShowStoryEvent(StoryEventPrompt prompt)
        {
            _overlayKind = OverlayKind.StoryEvent;
            BeginOverlay(0.78f, false);
            BuildStoryEventScreen(prompt);
        }

        public void ShowEnding()
        {
            _overlayKind = OverlayKind.Ending;
            BeginOverlay(0.84f, false);
            BuildEndingScreen();
        }

        public void ShowShelter(IsoEntity bed)
        {
            _shelterBedForUi = bed;
            _overlayKind = OverlayKind.Shelter;
            BeginOverlay(0.68f, false);
            BuildShelterScreen();
        }

        // ------------------------------------------------------------------ shelter

        private static readonly ShelterPartType[] ShelterParts =
        {
            ShelterPartType.WindbreakWall,
            ShelterPartType.SleepingLayer,
            ShelterPartType.HeatStove,
            ShelterPartType.AlertBell,
            ShelterPartType.StorageBox,
            ShelterPartType.RepairBench
        };

        private static string ShelterPartName(ShelterPartType part)
        {
            switch (part)
            {
                case ShelterPartType.WindbreakWall: return "防风墙";
                case ShelterPartType.SleepingLayer: return "睡眠层";
                case ShelterPartType.HeatStove: return "取暖炉";
                case ShelterPartType.AlertBell: return "警戒器";
                case ShelterPartType.StorageBox: return "储物箱";
                case ShelterPartType.RepairBench: return "修理台";
                default: return "部件";
            }
        }

        private static int CurrentShelterTier(ShelterState state, ShelterPartType part)
        {
            switch (part)
            {
                case ShelterPartType.WindbreakWall: return state.WindbreakTier;
                case ShelterPartType.SleepingLayer: return state.SleepingTier;
                case ShelterPartType.HeatStove: return state.StoveTier;
                case ShelterPartType.AlertBell: return state.HasAlertBell ? 1 : 0;
                case ShelterPartType.StorageBox: return state.HasStorageBox ? 1 : 0;
                case ShelterPartType.RepairBench: return state.HasRepairBench ? 1 : 0;
                default: return 0;
            }
        }

        private void BuildShelterScreen()
        {
            var session = _game.Session;
            var site = session?.GetShelterForBed(_shelterBedForUi);
            if (session == null || site == null)
            {
                _game.ResumeGame();
                return;
            }
            var state = site.State;
            var panel = Panel(_overlayContent, "ShelterPanel", "ui_panel_dark", 30f, 38f, 900f, 474f);
            TxtAt(panel.transform, "Title", "庇护所 · " + state.DisplayName, 24, AmberBright, TextAnchor.MiddleLeft, 22f, 10f, 520f, 30f);
            Btn(panel.transform, "Close", "关闭 Tab", 804f, 10f, 82f, 28f, () => _game.ResumeGame(), 12);
            string status = $"{(state.IsClaimed ? "已认领" : "未认领")}  ·  防风墙 {state.WindbreakTier}/3  ·  睡眠层 {state.SleepingTier}/3  ·  炉子 {state.StoveTier}/3  ·  " +
                            $"警戒器 {(state.HasAlertBell ? "有" : "无")}  ·  储物箱 {(state.HasStorageBox ? "有" : "无")}";
            TxtAt(panel.transform, "Status", status, 12, Muted, TextAnchor.MiddleLeft, 22f, 42f, 850f, 18f);
            string beddingName = session.ResolveBeddingTier(_shelterBedForUi) switch
            {
                BeddingTier.BareConcrete => "水泥地",
                BeddingTier.Tier1Cardboard => "硬纸板",
                BeddingTier.Tier2FoamPad => "泡沫板",
                BeddingTier.Tier3RaisedBed => "抬高木床",
                _ => "地面"
            };
            TxtAt(panel.transform, "Wind", $"庇护所设施风挡 {state.WindBlockBonus * 100f:F0}%  ·  当前床铺隔热：{beddingName}  ·  建造会消耗游戏时间。", 12, Muted, TextAnchor.MiddleLeft, 22f, 62f, 850f, 18f);

            for (int i = 0; i < ShelterParts.Length; i++)
            {
                var part = ShelterParts[i];
                bool selected = part == _shelterSelectedPart;
                int tier = CurrentShelterTier(state, part);
                var captured = part;
                var btn = Btn(panel.transform, "Part_" + i, $"{ShelterPartName(part)}    {tier} 级", 22f, 96f + i * 42f, 330f, 34f,
                    () => { _shelterSelectedPart = captured; ClearOverlay(); BuildShelterScreen(); }, 12, true,
                    selected ? AmberBright : Bone, TextAnchor.MiddleLeft);
                if (selected)
                {
                    var img = btn.GetComponent<Image>();
                    if (img != null)
                    {
                        img.sprite = _lib.Ui("ui_button_selected");
                        img.type = Image.Type.Sliced;
                    }
                }
            }

            var selectedPart = _shelterSelectedPart;
            int nextTier = IsoGameSession.NextShelterTier(state, selectedPart);
            var upgrade = session.Configs.GetShelterUpgrade(selectedPart, nextTier);
            TxtAt(panel.transform, "DetailTitle", ShelterPartName(selectedPart), 24, Bone, TextAnchor.UpperLeft, 386f, 86f, 470f, 40f);
            if (upgrade == null)
            {
                TxtAt(panel.transform, "Maxed", "该部件已达最高等级。", 12, Green, TextAnchor.UpperLeft, 386f, 134f, 460f, 30f);
            }
            else
            {
                var sb = new StringBuilder();
                sb.AppendLine(upgrade.Name);
                sb.AppendLine($"耗时：{upgrade.MinutesCost} 分钟");
                if (upgrade.WindBlockValue > 0f) sb.AppendLine($"风挡提升至 {(state.SiteType == ShelterSiteType.GuardBooth ? state.WindBlockBonus : upgrade.WindBlockValue) * 100f:F0}%");
                if (upgrade.HeatValue != 0f) sb.AppendLine($"睡眠/炉火体感 {upgrade.HeatValue:+0.0;-0.0;0.0}℃");
                if (upgrade.SmokeReduction > 0) sb.AppendLine($"浓烟暴露 -{upgrade.SmokeReduction}");
                sb.AppendLine();
                sb.AppendLine("材料：");
                for (int i = 0; i < upgrade.Ingredients.Count; i++)
                {
                    var ing = upgrade.Ingredients[i];
                    sb.AppendLine($"  · {session.GetItemName(ing.Id)} ×{ing.Count}（现有 {session.Inventory.GetItemCount(ing.Id)}）");
                }
                TxtAt(panel.transform, "DetailBody", sb.ToString(), 12, Muted, TextAnchor.UpperLeft, 386f, 134f, 470f, 220f);
                session.CanUpgradeShelter(_shelterBedForUi, selectedPart, out string reason);
                TxtAt(panel.transform, "CanUpgrade", string.IsNullOrEmpty(reason) ? "材料齐备，可以建造。" : reason, 12,
                    string.IsNullOrEmpty(reason) ? Green : Red, TextAnchor.MiddleLeft, 386f, 354f, 460f, 18f);
                Btn(panel.transform, "Upgrade", "建造 / 升级", 386f, 384f, 190f, 36f,
                    () => _game.UpgradeShelter(selectedPart), 12, string.IsNullOrEmpty(reason), AmberBright);
            }

            if (!state.IsClaimed)
            {
                Btn(panel.transform, "Claim", "先认领这个点位", 620f, 384f, 180f, 36f, () => _game.ClaimShelter(), 12, true);
            }
            TxtAt(panel.transform, "Footer", "防风墙挡风、睡眠层隔热、炉子提高火堆热值、警戒器夜间预警、储物箱提供 12 格仓储。  ·  Tab / Esc 关闭", 12,
                new Color(0.66f, 0.72f, 0.74f, 0.85f), TextAnchor.MiddleLeft, 22f, 444f, 850f, 18f);
        }

        // ------------------------------------------------------------------ craft

        private void BuildCraftScreen()
        {
            var session = _game.Session;
            if (session == null) return;
            var panel = Panel(_overlayContent, "CraftPanel", "ui_panel_dark", 30f, 38f, 900f, 478f);
            TxtAt(panel.transform, "Title", "制作 · 拆解 · 修理", 24, AmberBright, TextAnchor.MiddleLeft, 22f, 10f, 400f, 30f);
            Btn(panel.transform, "Close", "关闭 B", 804f, 10f, 82f, 28f, () => _game.ResumeGame(), 12);
            TxtAt(panel.transform, "Hint", "需要火堆或铁盆的配方，条件都写在右边。", 12, Muted, TextAnchor.MiddleLeft, 22f, 42f, 700f, 18f);

            var recipes = session.GetRecipes();
            if (recipes.Count == 0)
            {
                TxtAt(panel.transform, "Empty", "没有读到配方配置。", 12, Muted, TextAnchor.MiddleLeft, 24f, 70f, 400f, 20f);
            }
            else
            {
                bool selectedValid = false;
                for (int i = 0; i < recipes.Count; i++)
                {
                    if (string.Equals(recipes[i].Id, _selectedRecipeId, StringComparison.Ordinal)) { selectedValid = true; break; }
                }
                if (!selectedValid) _selectedRecipeId = recipes[0].Id;

                for (int i = 0; i < recipes.Count; i++)
                {
                    var recipe = recipes[i];
                    bool selected = string.Equals(recipe.Id, _selectedRecipeId, StringComparison.Ordinal);
                    string id = recipe.Id;
                    var btn = Btn(panel.transform, "Recipe_" + i, recipe.Name, 22f, 62f + i * 34f, 350f, 30f,
                        () => { _selectedRecipeId = id; ClearOverlay(); BuildCraftScreen(); }, 12, true,
                        selected ? AmberBright : Bone, TextAnchor.MiddleLeft);
                    if (selected)
                    {
                        var img = btn.GetComponent<Image>();
                        if (img != null)
                        {
                            img.sprite = _lib.Ui("ui_button_selected");
                            img.type = Image.Type.Sliced;
                        }
                    }
                }

                CraftRecipeConfig current = null;
                for (int i = 0; i < recipes.Count; i++)
                {
                    if (string.Equals(recipes[i].Id, _selectedRecipeId, StringComparison.Ordinal)) { current = recipes[i]; break; }
                }
                if (current != null)
                {
                    session.CanCraft(current, out string reason);
                    TxtAt(panel.transform, "DetailTitle", current.Name, 24, Bone, TextAnchor.UpperLeft, 392f, 60f, 470f, 50f);
                    var sb = new StringBuilder();
                    sb.AppendLine($"分类：{RecipeCategoryName(current.Category)}");
                    sb.AppendLine($"耗时：{current.MinutesCost} 分钟");
                    string req = "无";
                    if (current.RequiresFire && current.RequiresIronPot) req = "燃烧的火堆 + 铁盆";
                    else if (current.RequiresFire) req = "燃烧的火堆";
                    else if (current.RequiresIronPot) req = "铁盆";
                    sb.AppendLine($"条件：{req}");
                    sb.AppendLine();
                    sb.AppendLine("材料：");
                    if (current.Ingredients.Count == 0)
                    {
                        sb.AppendLine("  · 无需材料（需要雪水）");
                    }
                    else
                    {
                        for (int i = 0; i < current.Ingredients.Count; i++)
                        {
                            var ing = current.Ingredients[i];
                            sb.AppendLine($"  · {session.GetItemName(ing.Id)} ×{ing.Count}（现有 {session.Inventory.GetItemCount(ing.Id)}）");
                        }
                    }
                    sb.AppendLine();
                    if (!string.IsNullOrEmpty(current.OutputItemId))
                    {
                        sb.AppendLine($"产物：{session.GetItemName(current.OutputItemId)} ×{current.OutputCount}");
                    }
                    sb.AppendLine("效果：" + RecipeEffectText(current.EffectTag, session));
                    TxtAt(panel.transform, "DetailBody", sb.ToString(), 12, Muted, TextAnchor.UpperLeft, 392f, 116f, 470f, 232f);

                    if (string.IsNullOrEmpty(reason))
                    {
                        TxtAt(panel.transform, "CanCraft", "材料齐备，可以制作。", 12, Green, TextAnchor.MiddleLeft, 392f, 366f, 420f, 20f);
                    }
                    else
                    {
                        TxtAt(panel.transform, "CanCraft", reason, 12, Red, TextAnchor.MiddleLeft, 392f, 366f, 420f, 20f);
                    }

                    string rid = current.Id;
                    Btn(panel.transform, "Craft", "开始制作", 392f, 396f, 190f, 34f,
                        () => _game.CraftRecipe(rid), 12, string.IsNullOrEmpty(reason), AmberBright);
                }
            }

            TxtAt(panel.transform, "Footer", "拆解物品：在行囊里选中可拆解的废品，再点“拆解”。  ·  B / Tab 关闭", 12, new Color(0.66f, 0.72f, 0.74f, 0.85f), TextAnchor.MiddleLeft, 22f, 450f, 850f, 18f);
        }

        private static string RecipeCategoryName(RecipeCategory category)
        {
            switch (category)
            {
                case RecipeCategory.FieldCraft: return "野外制作";
                case RecipeCategory.GearUpgrade: return "装备升级";
                case RecipeCategory.StoveCook: return "炉火烹饪";
                default: return "制作";
            }
        }

        private static string RecipeEffectText(string effectTag, IsoGameSession session)
        {
            switch (effectTag)
            {
                case "UnlockWireHook": return "获得自制铁丝钩，翻垃圾时多翻出一件废品。";
                case "UnlockOilLamp": return "获得可反复点亮的油灯。";
                case "CoatNewspaperLining": return "大衣塞入报纸衬里，挡风 +15%；浸透后失效。";
                case "CoatCottonLining": return "大衣缝入棉絮，挡风提升到 0.80。";
                case "ExpandBackpack16": return "背包防水扩容到 16 格，负重上限 +5kg。";
                case "SharpenFireAxe": return "消防斧耐久 +40，锋利度 +0.12。";
                case "CookNoodles": return "得到热腾腾的挂面，记录第一次热食。";
                case "BoilSnowWater": return "得到可以暖手的开水。";
                case "HeatSpam": return "午餐肉罐头被加热，回温并留下热食效果。";
                case "ToastBread": return "临期面包被烤热，回温并留下热食效果。";
                default: return effectTag;
            }
        }

        // ------------------------------------------------------------------ trade

        private void BuildTradeScreen()
        {
            var session = _game.Session;
            if (session == null) return;
            string shopName = IsoShopCatalog.GetDisplayName(_tradeShopId);
            var panel = Panel(_overlayContent, "TradePanel", "ui_panel_dark", 30f, 38f, 900f, 478f);
            TxtAt(panel.transform, "Title", "交易 · " + shopName, 24, AmberBright, TextAnchor.MiddleLeft, 22f, 10f, 460f, 30f);
            Btn(panel.transform, "Close", "关闭 Tab", 804f, 10f, 82f, 28f, () => _game.ResumeGame(), 12);
            TxtAt(panel.transform, "Cash", $"现金 ¥{session.Survival.CashYuan:F1}   体面度 {session.Survival.Decency:F0}/100   当前天气 {WeatherName(session)}", 12, Bone, TextAnchor.MiddleLeft, 22f, 42f, 850f, 18f);
            string weatherNote = session.Weather.Current.StageId == WeatherStageId.ExtremeBlizzard
                ? "极寒暴雪：废品收购价 ×0.75，商品售价 ×1.15。"
                : "行情平稳：废品按标准价回收，商品按标准价出售。";
            TxtAt(panel.transform, "WeatherNote", weatherNote + "  戴面具进店更易被拒。", 12, Muted, TextAnchor.MiddleLeft, 22f, 64f, 850f, 18f);

            TxtAt(panel.transform, "SellTitle", "出售废品", 12, Amber, TextAnchor.MiddleLeft, 22f, 96f, 300f, 20f);
            bool buysScrap = IsoShopCatalog.BuysScrap(_tradeShopId);
            if (!buysScrap)
            {
                TxtAt(panel.transform, "NoScrap", "这家店只卖东西，不收废品。\n废品请去找废品站的老周过秤。", 12, Muted, TextAnchor.UpperLeft, 22f, 122f, 380f, 50f);
            }
            else
            {
                var scrapSlots = session.GetScrapSlots();
                if (scrapSlots.Count == 0)
                {
                    TxtAt(panel.transform, "NoScrapItems", "背包里没有可回收的废品。\n去翻垃圾桶、拆旧家电，或者拾荒。", 12, Muted, TextAnchor.UpperLeft, 22f, 122f, 380f, 50f);
                }
                else
                {
                    int rows = Math.Min(scrapSlots.Count, 9);
                    for (int i = 0; i < rows; i++)
                    {
                        int slotIndex = scrapSlots[i];
                        var entry = session.Inventory.GetSlot(slotIndex);
                        if (entry == null) continue;
                        string name = session.GetItemName(entry.ItemId);
                        float price = session.GetSellPrice(entry.ItemId);
                        int captured = slotIndex;
                        Btn(panel.transform, "Sell_" + i, $"{name} ×{entry.Count}    ¥{price:F2}/件", 22f, 118f + i * 30f, 400f, 28f,
                            () => _game.SellScrap(captured, 1), 12, true, Bone, TextAnchor.MiddleLeft);
                    }
                    Btn(panel.transform, "SellAll", "全部称重出售", 22f, 404f, 400f, 32f, () => _game.SellAllScrap(), 12, true, AmberBright);
                }
            }
            TxtAt(panel.transform, "SellHint", "点击一行卖出一件；老周信任度会随交易提高收购价。", 12, new Color(0.66f, 0.72f, 0.74f, 0.85f), TextAnchor.MiddleLeft, 22f, 442f, 410f, 18f);

            TxtAt(panel.transform, "BuyTitle", "购买", 12, Amber, TextAnchor.MiddleLeft, 460f, 96f, 300f, 20f);
            var stock = session.GetShopStock(_tradeShopId);
            if (stock.Count == 0)
            {
                TxtAt(panel.transform, "NoStock", "货架上暂时没有东西。", 12, Muted, TextAnchor.MiddleLeft, 460f, 122f, 300f, 20f);
            }
            else
            {
                int rows = Math.Min(stock.Count, 11);
                for (int i = 0; i < rows; i++)
                {
                    string itemId = stock[i];
                    var cfg = session.GetItemConfig(itemId);
                    if (cfg == null) continue;
                    float price = session.GetBuyPrice(itemId);
                    bool canBuy = price >= 0f && session.Survival.CashYuan >= price && session.Inventory.CanAddItem(itemId, 1);
                    string label = $"{cfg.Name}    ¥{price:F1}";
                    if (!session.Inventory.CanAddItem(itemId, 1)) label += "  [背包满]";
                    string capturedItem = itemId;
                    string shop = _tradeShopId;
                    Btn(panel.transform, "Buy_" + i, label, 460f, 114f + i * 28f, 420f, 26f,
                        () => _game.BuyFromShop(shop, capturedItem, 1), 12, canBuy, canBuy ? Bone : new Color(0.55f, 0.58f, 0.60f, 0.72f), TextAnchor.MiddleLeft);
                }
            }
            TxtAt(panel.transform, "Footer", "价格随天气、商店和难度变化。  ·  Tab / Esc 关闭", 12, new Color(0.66f, 0.72f, 0.74f, 0.85f), TextAnchor.MiddleLeft, 460f, 446f, 420f, 18f);
        }

        private static string WeatherName(IsoGameSession session)
        {
            var stage = session.Configs.GetWeatherStageForDay(session.Clock.Day);
            return stage != null ? stage.DisplayName : "寒冬";
        }

        // ------------------------------------------------------------------ journal

        private void BuildJournalScreen()
        {
            var session = _game.Session;
            if (session == null) return;
            var panel = Panel(_overlayContent, "JournalPanel", "ui_panel_dark", 30f, 38f, 900f, 478f);
            TxtAt(panel.transform, "Title", "城市流浪手记", 24, AmberBright, TextAnchor.MiddleLeft, 22f, 10f, 400f, 30f);
            Btn(panel.transform, "Close", "关闭 J", 804f, 10f, 82f, 28f, () => _game.ResumeGame(), 12);
            TxtAt(panel.transform, "Sub", "写下来的，都是那天发生的事。", 12, Muted, TextAnchor.MiddleLeft, 22f, 42f, 700f, 18f);

            var entries = session.Journal.Entries;
            if (entries.Count == 0)
            {
                TxtAt(panel.transform, "Empty", "手记还是空白。", 12, Muted, TextAnchor.UpperLeft, 28f, 70f, 300f, 40f);
            }
            else
            {
                if (_journalIndex < 0 || _journalIndex >= entries.Count) _journalIndex = entries.Count - 1;
                int first = Math.Max(0, entries.Count - 13);
                for (int i = first; i < entries.Count; i++)
                {
                    int idx = i;
                    bool selected = idx == _journalIndex;
                    string label = $"第 {entries[i].Day} 天 · {entries[i].Title}";
                    var btn = Btn(panel.transform, "Entry_" + i, label, 22f, 64f + (i - first) * 30f, 300f, 28f,
                        () => { _journalIndex = idx; ClearOverlay(); BuildJournalScreen(); }, 12, true,
                        selected ? AmberBright : Bone, TextAnchor.MiddleLeft);
                    if (selected)
                    {
                        var img = btn.GetComponent<Image>();
                        if (img != null)
                        {
                            img.sprite = _lib.Ui("ui_button_selected");
                            img.type = Image.Type.Sliced;
                        }
                    }
                }

                var entry = entries[_journalIndex];
                TxtAt(panel.transform, "EntryTitle", entry.Title, 24, Bone, TextAnchor.UpperLeft, 340f, 60f, 520f, 42f);
                string metaClock = entry.Clock.StartsWith("Day ", System.StringComparison.Ordinal)
                    ? "第 " + entry.Clock.Substring(4).Replace(" ", " 天 ")
                    : entry.Clock;
                TxtAt(panel.transform, "EntryMeta", metaClock + (entry.DistortedByLowSanity ? " · 字迹歪斜" : ""), 12, Amber, TextAnchor.MiddleLeft, 340f, 102f, 500f, 18f);
                TxtAt(panel.transform, "EntryText", entry.Text, 12, Bone, TextAnchor.UpperLeft, 340f, 126f, 520f, 150f);
            }

            TxtAt(panel.transform, "MemoryTitle", "记忆图鉴", 12, Amber, TextAnchor.MiddleLeft, 340f, 286f, 250f, 20f);
            string[,] memories =
            {
                { "quest_memory_bear", "黑熊饲喂本" },
                { "quest_memory_mask", "褪色马戏票根" },
                { "quest_memory_axe", "抢险中队编号牌" },
                { "quest_memory_lawsuit", "破损赔偿判决书" },
                { "quest_memory_wolf_note", "老狼告别纸条" }
            };
            for (int i = 0; i < 5; i++)
            {
                bool got = session.Survival.CollectedMemoryIds.Contains(memories[i, 0]);
                string label = got ? $"◆ {memories[i, 1]}" : $"◇ {memories[i, 1]}（未找到）";
                TxtAt(panel.transform, "Mem_" + i, label, 12, got ? Green : Muted, TextAnchor.MiddleLeft, 340f, 312f + i * 24f, 500f, 20f);
            }

            TxtAt(panel.transform, "Footer", $"已收集 {session.Survival.CollectedMemoryIds.Count}/5  ·  人性 {session.Survival.Humanity:F0}/100  ·  精神 {session.Survival.Sanity:F0}%", 12, new Color(0.66f, 0.72f, 0.74f, 0.9f), TextAnchor.MiddleLeft, 340f, 428f, 520f, 18f);
            TxtAt(panel.transform, "Footer2", "低精神时，新写下的字迹会变得颤抖歪斜。  ·  J / Tab 关闭", 12, new Color(0.66f, 0.72f, 0.74f, 0.75f), TextAnchor.MiddleLeft, 340f, 448f, 520f, 18f);

            if (session.Survival.IsBegging)
            {
                Btn(panel.transform, "StopBegging", "停止乞讨（G）", 22f, 440f, 180f, 30f, () =>
                {
                    session.ToggleBegging();
                }, 12);
            }
        }

        // ------------------------------------------------------------------ story event / ending

        private void BuildStoryEventScreen(StoryEventPrompt prompt)
        {
            if (prompt == null) return;
            var panel = Panel(_overlayContent, "StoryPanel", "ui_panel_paper", 30f, 38f, 900f, 474f);
            TxtAt(panel.transform, "Kicker", "灰港 · 第 " + _game.Session.Clock.Day + " 天", 12, new Color(0.38f, 0.25f, 0.16f, 1f), TextAnchor.MiddleLeft, 60f, 26f, 500f, 18f);
            TxtAt(panel.transform, "Title", prompt.Title, 24, new Color(0.17f, 0.11f, 0.08f, 1f), TextAnchor.UpperLeft, 60f, 52f, 780f, 54f);
            TxtAt(panel.transform, "Body", prompt.Body, 12, new Color(0.24f, 0.17f, 0.12f, 1f), TextAnchor.UpperLeft, 60f, 108f, 780f, 150f);

            int count = prompt.Options != null ? prompt.Options.Count : 0;
            for (int i = 0; i < count; i++)
            {
                var option = prompt.Options[i];
                string optionId = option.OptionId;
                float y = 260f + i * 62f;
                Btn(panel.transform, "Option_" + i, option.Label, 60f, y, 780f, 38f, () => _game.ChooseStoryOption(optionId), 12, true,
                    Bone, TextAnchor.MiddleLeft);
                if (!string.IsNullOrEmpty(option.Hint))
                {
                    TxtAt(panel.transform, "Hint_" + i, option.Hint, 12, new Color(0.36f, 0.27f, 0.19f, 1f), TextAnchor.MiddleLeft, 74f, y + 40f, 760f, 18f);
                }
            }
            TxtAt(panel.transform, "Footer", "选了就改不了，会记进手记。", 12, new Color(0.36f, 0.27f, 0.19f, 0.9f), TextAnchor.MiddleLeft, 60f, 446f, 700f, 18f);
        }

        private void BuildEndingScreen()
        {
            var session = _game.Session;
            if (session == null) return;
            var panel = Panel(_overlayContent, "EndingPanel", "ui_panel_paper", 30f, 38f, 900f, 474f);
            var ink = new Color(0.17f, 0.11f, 0.08f, 1f);
            var inkMuted = new Color(0.36f, 0.27f, 0.19f, 1f);
            string title;
            string body;
            switch (session.Survival.ReachedEnding)
            {
                case EndingType.WalkTheRoadAgain:
                    title = "结局三 · 重走来时路";
                    body = "融雪的阳光照进桥洞时，你在手记末页写下：“既然巅峰留不住，那就重走来时路。”你第一次摘下小丑面具，露出左颊旧伤疤，拎着背包向清晨早点摊的人流走去。";
                    break;
                case EndingType.ConcreteGhost:
                    title = "结局二 · 水泥幽灵";
                    body = "靠着“左眼人性，右眼兽性”的生存纪律，你熬过了最冷的 45 天。你磨亮消防斧、修补好大衣，戴着裂口小丑面具消失在灰港水泥森林的阴影里。";
                    break;
                default:
                    title = "结局一 · 无名寒夜";
                    body = "清晨的铲雪车轰鸣驶过，雪堆旁露出一角褪色的军大衣下摆和裂口小丑面具。那把消防斧安静插在冻土里，手记被冻硬翻开在最后一页。";
                    break;
            }

            TxtAt(panel.transform, "Title", title, 24, ink, TextAnchor.MiddleLeft, 60f, 28f, 780f, 40f);
            TxtAt(panel.transform, "Body", body, 12, ink, TextAnchor.UpperLeft, 60f, 78f, 780f, 110f);
            string stats = $"活到第 {session.Clock.Day} 天   人性 {session.Survival.Humanity:F0}/100   现金 ¥{session.Survival.CashYuan:F1}\n记忆碎片 {session.Survival.CollectedMemoryIds.Count}/5   手记 {session.Journal.Entries.Count} 篇   体面度 {session.Survival.Decency:F0}/100";
            TxtAt(panel.transform, "Stats", stats, 12, inkMuted, TextAnchor.UpperLeft, 60f, 200f, 780f, 45f);
            TxtAt(panel.transform, "Rule", "第四十六天清晨结算。人性、记忆和现金都够，才能走第三条路。", 12, inkMuted, TextAnchor.UpperLeft, 60f, 260f, 780f, 45f);

            if (session.Survival.IsAlive)
            {
                Btn(panel.transform, "Endless", "进入无尽寒冬沙盒", 60f, 338f, 250f, 40f, () => _game.EnterEndlessSandbox(), 12, true, AmberBright);
            }
            Btn(panel.transform, "Restart", "重新开始", 330f, 338f, 170f, 40f, () => _game.StartNewGame(), 12);
            Btn(panel.transform, "Title", "回到标题", 520f, 338f, 170f, 40f, () => _game.ReturnToTitle(), 12);
            TxtAt(panel.transform, "Footer", "无尽模式：每 15 天一次极寒寒潮，废墟资源会按低倍率再生。", 12, inkMuted, TextAnchor.MiddleLeft, 60f, 412f, 780f, 20f);
        }
    }
}

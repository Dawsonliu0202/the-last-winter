using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using ConcreteWinter.Iso.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// Title sub-screens for multi-slot save management (including 3-day morning backups
    /// and Ironman tombstones) and full New Game configuration (Story/Endless mode, 3 presets,
    /// 8 custom difficulty parameters, Ironman lock and World Seed).
    /// </summary>
    public sealed partial class IsoUi
    {
        private string _selectedSlotId = string.Empty;
        private string _pendingDeleteSlotId = string.Empty;
        private string _renameDraft = string.Empty;
        private int _slotPage;

        private string _newGameSlotName = string.Empty;
        private bool _newGameEndless;
        private int _newGameSeed = 20261215;
        private DifficultyProfile _newGameProfile = new DifficultyProfile();

        public void ShowSaveSlots()
        {
            _overlayKind = OverlayKind.SaveSlots;
            _pendingDeleteSlotId = string.Empty;
            BeginOverlay(0.68f, false);
            BuildSaveSlotsScreen();
        }

        public void ShowNewGameConfig()
        {
            _overlayKind = OverlayKind.NewGameConfig;
            int nextIndex = _game.ListSaveSlots().Count + 1;
            _newGameSlotName = $"灰港第 {nextIndex} 号档案";
            _newGameEndless = false;
            _newGameSeed = UnityEngine.Random.Range(100000, 9999999);
            ApplyNewGamePreset(DifficultyPreset.Standard, rebuild: false);
            BeginOverlay(0.68f, false);
            BuildNewGameConfigScreen();
        }

        private void RebuildSaveSlots()
        {
            if (_overlayKind != OverlayKind.SaveSlots) return;
            ClearOverlay();
            BuildSaveSlotsScreen();
        }

        private void RebuildNewGameConfig()
        {
            if (_overlayKind != OverlayKind.NewGameConfig) return;
            ClearOverlay();
            BuildNewGameConfigScreen();
        }

        private static string FormatPresetBadge(DifficultyPreset preset)
        {
            return preset switch
            {
                DifficultyPreset.Story => "苟活宽松",
                DifficultyPreset.HardcoreIronman => "极寒铁人",
                DifficultyPreset.Custom => "自定义",
                _ => "寒冬标准"
            };
        }

        private static string FormatSavePolicy(SavePolicy policy)
        {
            return policy switch
            {
                SavePolicy.FreeManualAndAuto => "随时存档 + 晨间备份",
                SavePolicy.IronmanPermadeath => "铁人永久锁（死亡封碑）",
                _ => "庇护所存档 + 晨间备份"
            };
        }

        private InputField MakeInputField(Transform parent, string name, float x, float y, float w, float h,
            string initialText, string placeholder, Action<string> onChanged, InputField.ContentType contentType = InputField.ContentType.Standard)
        {
            var bg = Img(parent, name, "ui_panel_inset", sliced: true, raycast: true);
            Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h));

            var ph = Txt(bg.transform, "Placeholder", placeholder, 12, new Color(0.60f, 0.66f, 0.68f, 0.72f), TextAnchor.MiddleLeft);
            Stretch(ph.rectTransform);
            ph.rectTransform.offsetMin = new Vector2(10f, 2f);
            ph.rectTransform.offsetMax = new Vector2(-10f, -2f);

            var txt = Txt(bg.transform, "Text", initialText ?? string.Empty, 12, Bone, TextAnchor.MiddleLeft);
            Stretch(txt.rectTransform);
            txt.rectTransform.offsetMin = new Vector2(10f, 2f);
            txt.rectTransform.offsetMax = new Vector2(-10f, -2f);
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;

            var input = bg.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = txt;
            input.placeholder = ph;
            input.text = initialText ?? string.Empty;
            input.contentType = contentType;
            input.caretColor = AmberBright;
            input.selectionColor = new Color(0.94f, 0.64f, 0.27f, 0.35f);
            input.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onChanged != null)
            {
                input.onValueChanged.AddListener(v => onChanged(v));
            }
            return input;
        }

        private void ApplySelectedStyle(Button btn, bool selected)
        {
            if (btn == null || !selected) return;
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = _lib.Ui("ui_button_selected");
                img.type = Image.Type.Sliced;
            }
        }

        // ------------------------------------------------------------------ Save Slot Manager

        private void BuildSaveSlotsScreen()
        {
            var panel = Panel(_overlayContent, "SaveSlotsPanel", "ui_panel_dark", 30f, 38f, 900f, 474f);
            TxtAt(panel.transform, "Title", "选择与管理存档", 24, AmberBright, TextAnchor.MiddleLeft, 22f, 10f, 360f, 32f);

            var global = _game.LoadGlobalMeta();
            string globalLine = $"无尽模式：{(global.EndlessModeUnlocked ? "已解锁" : "通关解锁（新游戏可直接试用）")}  ·  往日遗骸 {global.LegacyCorpseSites.Count} 处";
            TxtAt(panel.transform, "GlobalMeta", globalLine, 12, Muted, TextAnchor.MiddleLeft, 22f, 44f, 600f, 18f);

            Btn(panel.transform, "NewSlot", "+ 开启新寒冬", 630f, 12f, 144f, 30f, () => _game.OpenNewGameConfig(), 12, true, AmberBright);
            Btn(panel.transform, "Back", "返回标题", 784f, 12f, 94f, 30f, () => _game.ReturnToTitleFromSubmenu(), 12);

            var slots = _game.ListSaveSlots();
            if (slots.Count == 0)
            {
                TxtAt(panel.transform, "Empty", "还没有任何存档。\n\n点击右上角【+ 开启新寒冬】配置难度并创建第一份档案。", 12, Muted, TextAnchor.UpperLeft, 28f, 90f, 520f, 90f);
                TxtAt(panel.transform, "Footer", "所有存档均采用原子写入 + SHA-256 校验，非铁人模式每日 06:00 保留最多 3 份晨间备份。", 12, new Color(0.66f, 0.72f, 0.74f, 0.8f), TextAnchor.MiddleLeft, 22f, 444f, 850f, 18f);
                return;
            }

            SaveSlotMeta selected = null;
            for (int i = 0; i < slots.Count; i++)
            {
                if (string.Equals(slots[i].SlotId, _selectedSlotId, StringComparison.Ordinal))
                {
                    selected = slots[i];
                    break;
                }
            }
            if (selected == null)
            {
                selected = slots[0];
                _selectedSlotId = selected.SlotId;
                _renameDraft = selected.SlotName;
                _pendingDeleteSlotId = string.Empty;
            }

            // Left column: paginated list (5 per page)
            const int perPage = 5;
            int totalPages = Math.Max(1, (slots.Count + perPage - 1) / perPage);
            _slotPage = Mathf.Clamp(_slotPage, 0, totalPages - 1);
            int start = _slotPage * perPage;
            int end = Math.Min(slots.Count, start + perPage);

            for (int i = start; i < end; i++)
            {
                var slot = slots[i];
                int rowIndex = i - start;
                bool isSelected = string.Equals(slot.SlotId, _selectedSlotId, StringComparison.Ordinal);
                float y = 72f + rowIndex * 68f;
                string capturedId = slot.SlotId;
                string capturedName = slot.SlotName;

                var row = RowButton(panel.transform, "SlotRow_" + i, 22f, y, 468f, 60f, () =>
                {
                    _selectedSlotId = capturedId;
                    _renameDraft = capturedName;
                    _pendingDeleteSlotId = string.Empty;
                    RebuildSaveSlots();
                });
                ApplySelectedStyle(row, isSelected);

                string diffBadge = FormatPresetBadge(slot.Difficulty != null ? slot.Difficulty.Preset : DifficultyPreset.Standard);
                string modeName = slot.GameMode == GameMode.EndlessSandbox ? "无尽沙盒" : "45天剧情";
                string tombTag = slot.IsDeadTombstone ? "  【铁人墓碑】" : "";
                string header = $"{slot.SlotName}   [{diffBadge} · {modeName}]{tombTag}";
                TxtAt(row.transform, "Header", header, 12, slot.IsDeadTombstone ? Red : (isSelected ? AmberBright : Bone), TextAnchor.MiddleLeft, 12f, 6f, 444f, 22f);

                int hour = Mathf.Clamp(slot.ClockMinutes, 0, 1439) / 60;
                int min = Mathf.Clamp(slot.ClockMinutes, 0, 1439) % 60;
                string sub = $"第 {slot.DayCount} 天 {hour:00}:{min:00}  ·  {slot.CurrentZoneId}  ·  体温 {slot.BodyTemp:F1}℃  ·  ¥{slot.CashYuan:F1}";
                TxtAt(row.transform, "Sub", sub, 12, Muted, TextAnchor.MiddleLeft, 12f, 30f, 444f, 20f);
            }

            if (totalPages > 1)
            {
                Btn(panel.transform, "PrevPage", "上一页", 22f, 416f, 90f, 26f, () => { _slotPage--; RebuildSaveSlots(); }, 12, _slotPage > 0);
                TxtAt(panel.transform, "PageInfo", $"第 {_slotPage + 1} / {totalPages} 页（共 {slots.Count} 份档案）", 12, Muted, TextAnchor.MiddleCenter, 120f, 418f, 270f, 20f);
                Btn(panel.transform, "NextPage", "下一页", 400f, 416f, 90f, 26f, () => { _slotPage++; RebuildSaveSlots(); }, 12, _slotPage < totalPages - 1);
            }

            // Right column: selected slot details & management
            var detailBg = Panel(panel.transform, "DetailBox", "ui_panel_inset", 506f, 72f, 372f, 366f);
            TxtAt(detailBg.transform, "SlotTitle", selected.SlotName, 24, selected.IsDeadTombstone ? Red : AmberBright, TextAnchor.MiddleLeft, 14f, 10f, 344f, 30f);

            var diff = selected.Difficulty ?? new DifficultyProfile();
            string modeLabel = selected.GameMode == GameMode.EndlessSandbox ? "无尽寒冬沙盒" : "45 天剧情模式";
            int sh = Mathf.Clamp(selected.ClockMinutes, 0, 1439) / 60;
            int sm = Mathf.Clamp(selected.ClockMinutes, 0, 1439) % 60;
            string info =
                $"模式：{modeLabel}   难度：{FormatPresetBadge(diff.Preset)}\n" +
                $"存档规则：{FormatSavePolicy(diff.SavePolicy)}\n" +
                $"进度：第 {selected.DayCount} 天 {sh:00}:{sm:00}  ·  {selected.CurrentZoneId}\n" +
                $"状态：体温 {selected.BodyTemp:F1}℃  ·  现金 ¥{selected.CashYuan:F1}";
            if (selected.IsDeadTombstone)
            {
                info += $"\n墓碑死因：{selected.DeathReason}";
            }
            TxtAt(detailBg.transform, "Info", info, 12, selected.IsDeadTombstone ? new Color(0.95f, 0.70f, 0.65f, 1f) : Bone, TextAnchor.UpperLeft, 14f, 46f, 344f, 88f);

            string activeId = selected.SlotId;
            if (selected.IsDeadTombstone)
            {
                Btn(detailBg.transform, "LoadDisabled", "铁人墓碑 · 无法读取", 14f, 142f, 344f, 36f, null, 12, false, Red);
            }
            else
            {
                Btn(detailBg.transform, "LoadSlot", "读取此存档", 14f, 142f, 344f, 36f, () => _game.LoadSaveSlot(activeId), 12, true, AmberBright);
            }

            // Rename row
            MakeInputField(detailBg.transform, "RenameInput", 14f, 188f, 240f, 28f,
                string.IsNullOrEmpty(_renameDraft) ? selected.SlotName : _renameDraft,
                "输入新档案名", v => _renameDraft = v);
            Btn(detailBg.transform, "RenameBtn", "重命名", 262f, 188f, 96f, 28f, () =>
            {
                if (!string.IsNullOrWhiteSpace(_renameDraft))
                {
                    _game.RenameSaveSlot(activeId, _renameDraft);
                    RebuildSaveSlots();
                }
            }, 12);

            // Delete button (2-click confirm)
            bool confirmDel = string.Equals(_pendingDeleteSlotId, activeId, StringComparison.Ordinal);
            Btn(detailBg.transform, "DeleteBtn", confirmDel ? "再次点击确认永久删除！" : "删除此存档", 14f, 224f, 344f, 28f, () =>
            {
                if (confirmDel)
                {
                    _game.DeleteSaveSlot(activeId);
                    _selectedSlotId = string.Empty;
                    _pendingDeleteSlotId = string.Empty;
                    RebuildSaveSlots();
                }
                else
                {
                    _pendingDeleteSlotId = activeId;
                    RebuildSaveSlots();
                }
            }, 12, true, confirmDel ? Red : Muted);

            // Morning backups section
            TxtAt(detailBg.transform, "BackupTitle", "晨间备份（每日 06:00，最多 3 份）", 12, Amber, TextAnchor.MiddleLeft, 14f, 260f, 344f, 18f);
            if (diff.SavePolicy == SavePolicy.IronmanPermadeath)
            {
                TxtAt(detailBg.transform, "NoBackupIron", "铁人模式禁用晨间回档。", 12, Muted, TextAnchor.MiddleLeft, 14f, 284f, 344f, 20f);
            }
            else
            {
                var backups = _game.ListSlotBackups(activeId);
                if (backups.Count == 0)
                {
                    TxtAt(detailBg.transform, "NoBackup", "暂无晨间备份（度过次日 06:00 后自动生成）。", 12, Muted, TextAnchor.MiddleLeft, 14f, 284f, 344f, 20f);
                }
                else
                {
                    int show = Math.Min(3, backups.Count);
                    for (int b = 0; b < show; b++)
                    {
                        var bk = backups[b];
                        string bkFile = bk.FileName;
                        Btn(detailBg.transform, "Backup_" + b, $"回档至第 {bk.DayCount} 天清晨（{bk.FileName}）", 14f, 282f + b * 26f, 344f, 24f,
                            () => _game.LoadBackupSlot(activeId, bkFile), 12, true, Bone, TextAnchor.MiddleLeft);
                    }
                }
            }

            TxtAt(panel.transform, "Footer", "Esc 返回标题  ·  原子存档 + SHA-256 校验保护", 12, new Color(0.66f, 0.72f, 0.74f, 0.8f), TextAnchor.MiddleLeft, 22f, 446f, 850f, 18f);
        }

        // ------------------------------------------------------------------ New Game Config

        private void ApplyNewGamePreset(DifficultyPreset preset, bool rebuild)
        {
            if (preset == DifficultyPreset.Custom)
            {
                _newGameProfile.Preset = DifficultyPreset.Custom;
            }
            else if (_game.Configs?.Tables?.DifficultyPresets != null &&
                     _game.Configs.Tables.DifficultyPresets.TryGetValue(preset, out var cfg))
            {
                _newGameProfile = cfg.ToDifficultyProfile();
            }
            else
            {
                _newGameProfile = preset switch
                {
                    DifficultyPreset.Story => new DifficultyProfile
                    {
                        Preset = DifficultyPreset.Story,
                        AmbientTempOffsetCelsius = 4f,
                        ThermalLossMultiplier = 0.7f,
                        HungerDrainMultiplier = 0.75f,
                        SanityDrainMultiplier = 0.65f,
                        LootRichnessMultiplier = 1.35f,
                        ShopPriceMultiplier = 0.85f,
                        IllnessChanceMultiplier = 0.5f,
                        EnemyAggroMultiplier = 0.7f,
                        SavePolicy = SavePolicy.FreeManualAndAuto,
                        AllowDeathRewindToMorning = true
                    },
                    DifficultyPreset.HardcoreIronman => new DifficultyProfile
                    {
                        Preset = DifficultyPreset.HardcoreIronman,
                        AmbientTempOffsetCelsius = -4f,
                        ThermalLossMultiplier = 1.3f,
                        HungerDrainMultiplier = 1.25f,
                        SanityDrainMultiplier = 1.35f,
                        LootRichnessMultiplier = 0.75f,
                        ShopPriceMultiplier = 1.2f,
                        IllnessChanceMultiplier = 1.4f,
                        EnemyAggroMultiplier = 1.3f,
                        SavePolicy = SavePolicy.IronmanPermadeath,
                        AllowDeathRewindToMorning = false
                    },
                    _ => new DifficultyProfile()
                };
            }

            if (rebuild) RebuildNewGameConfig();
        }

        private void BuildNewGameConfigScreen()
        {
            var panel = Panel(_overlayContent, "NewGamePanel", "ui_panel_dark", 30f, 38f, 900f, 474f);
            TxtAt(panel.transform, "Title", "开启新寒冬", 24, AmberBright, TextAnchor.MiddleLeft, 22f, 10f, 340f, 32f);
            TxtAt(panel.transform, "Sub", "选择生存模式、难度预设或微调 8 项自定义参数与世界种子。", 12, Muted, TextAnchor.MiddleLeft, 22f, 44f, 640f, 18f);
            Btn(panel.transform, "Back", "返回标题", 784f, 12f, 94f, 30f, () => _game.ReturnToTitleFromSubmenu(), 12);

            // Left column: name, mode, presets, save policy, seed, summary
            TxtAt(panel.transform, "NameLabel", "档案名称", 12, Amber, TextAnchor.MiddleLeft, 22f, 68f, 120f, 18f);
            MakeInputField(panel.transform, "SlotNameInput", 22f, 88f, 382f, 28f, _newGameSlotName, "输入档案名称", v => _newGameSlotName = v);

            TxtAt(panel.transform, "ModeLabel", "游玩模式", 12, Amber, TextAnchor.MiddleLeft, 22f, 124f, 120f, 18f);
            var storyBtn = Btn(panel.transform, "ModeStory", "45 天剧情模式", 22f, 144f, 186f, 28f, () => { _newGameEndless = false; RebuildNewGameConfig(); }, 12, true, !_newGameEndless ? AmberBright : Bone);
            ApplySelectedStyle(storyBtn, !_newGameEndless);
            var endlessBtn = Btn(panel.transform, "ModeEndless", "无尽寒冬沙盒", 218f, 144f, 186f, 28f, () => { _newGameEndless = true; RebuildNewGameConfig(); }, 12, true, _newGameEndless ? AmberBright : Bone);
            ApplySelectedStyle(endlessBtn, _newGameEndless);

            TxtAt(panel.transform, "PresetLabel", "难度预设", 12, Amber, TextAnchor.MiddleLeft, 22f, 180f, 120f, 18f);
            var pStory = Btn(panel.transform, "PresetStory", "苟活宽松", 22f, 200f, 186f, 28f, () => ApplyNewGamePreset(DifficultyPreset.Story, true), 12, true, _newGameProfile.Preset == DifficultyPreset.Story ? AmberBright : Bone);
            ApplySelectedStyle(pStory, _newGameProfile.Preset == DifficultyPreset.Story);
            var pStd = Btn(panel.transform, "PresetStd", "寒冬标准（推荐）", 218f, 200f, 186f, 28f, () => ApplyNewGamePreset(DifficultyPreset.Standard, true), 12, true, _newGameProfile.Preset == DifficultyPreset.Standard ? AmberBright : Bone);
            ApplySelectedStyle(pStd, _newGameProfile.Preset == DifficultyPreset.Standard);
            var pIron = Btn(panel.transform, "PresetIron", "极寒铁人", 22f, 234f, 186f, 28f, () => ApplyNewGamePreset(DifficultyPreset.HardcoreIronman, true), 12, true, _newGameProfile.Preset == DifficultyPreset.HardcoreIronman ? Red : Bone);
            ApplySelectedStyle(pIron, _newGameProfile.Preset == DifficultyPreset.HardcoreIronman);
            var pCust = Btn(panel.transform, "PresetCustom", "自定义参数", 218f, 234f, 186f, 28f, () => ApplyNewGamePreset(DifficultyPreset.Custom, true), 12, true, _newGameProfile.Preset == DifficultyPreset.Custom ? AmberBright : Bone);
            ApplySelectedStyle(pCust, _newGameProfile.Preset == DifficultyPreset.Custom);

            TxtAt(panel.transform, "PolicyLabel", "存档策略 / 铁人锁", 12, Amber, TextAnchor.MiddleLeft, 22f, 270f, 200f, 18f);
            var polFree = Btn(panel.transform, "PolFree", "随时存档", 22f, 290f, 122f, 28f, () =>
            {
                _newGameProfile.SavePolicy = SavePolicy.FreeManualAndAuto;
                _newGameProfile.AllowDeathRewindToMorning = true;
                RebuildNewGameConfig();
            }, 12, true, _newGameProfile.SavePolicy == SavePolicy.FreeManualAndAuto ? AmberBright : Bone);
            ApplySelectedStyle(polFree, _newGameProfile.SavePolicy == SavePolicy.FreeManualAndAuto);

            var polShelter = Btn(panel.transform, "PolShelter", "庇护所存档", 152f, 290f, 122f, 28f, () =>
            {
                _newGameProfile.SavePolicy = SavePolicy.ShelterManualAndAuto;
                _newGameProfile.AllowDeathRewindToMorning = false;
                RebuildNewGameConfig();
            }, 12, true, _newGameProfile.SavePolicy == SavePolicy.ShelterManualAndAuto ? AmberBright : Bone);
            ApplySelectedStyle(polShelter, _newGameProfile.SavePolicy == SavePolicy.ShelterManualAndAuto);

            var polIron = Btn(panel.transform, "PolIron", "铁人永久锁", 282f, 290f, 122f, 28f, () =>
            {
                _newGameProfile.SavePolicy = SavePolicy.IronmanPermadeath;
                _newGameProfile.AllowDeathRewindToMorning = false;
                RebuildNewGameConfig();
            }, 12, true, _newGameProfile.SavePolicy == SavePolicy.IronmanPermadeath ? Red : Bone);
            ApplySelectedStyle(polIron, _newGameProfile.SavePolicy == SavePolicy.IronmanPermadeath);

            TxtAt(panel.transform, "SeedLabel", "世界种子", 12, Amber, TextAnchor.MiddleLeft, 22f, 326f, 120f, 18f);
            MakeInputField(panel.transform, "SeedInput", 22f, 346f, 266f, 28f, _newGameSeed.ToString(), "输入数字种子", v =>
            {
                if (int.TryParse(v, out int parsed)) _newGameSeed = parsed;
            }, InputField.ContentType.IntegerNumber);
            Btn(panel.transform, "RandSeed", "随机种子", 296f, 346f, 108f, 28f, () =>
            {
                _newGameSeed = UnityEngine.Random.Range(100000, 9999999);
                RebuildNewGameConfig();
            }, 12);

            string summary =
                $"当前配置：{(_newGameEndless ? "无尽寒冬沙盒" : "45 天剧情")} · {FormatPresetBadge(_newGameProfile.Preset)}\n" +
                $"存档规则：{FormatSavePolicy(_newGameProfile.SavePolicy)}\n" +
                $"世界种子：{_newGameSeed}";
            var summaryText = TxtAt(panel.transform, "Summary", summary, 12, Muted, TextAnchor.UpperLeft, 22f, 384f, 382f, 64f);

            // Right column: 8 custom parameter sliders
            TxtAt(panel.transform, "SlidersTitle", "8 项自定义难度参数", 12, Amber, TextAnchor.MiddleLeft, 428f, 68f, 300f, 18f);

            Action refreshSummary = () =>
            {
                summaryText.text =
                    $"当前配置：{(_newGameEndless ? "无尽寒冬沙盒" : "45 天剧情")} · {FormatPresetBadge(_newGameProfile.Preset)}\n" +
                    $"存档规则：{FormatSavePolicy(_newGameProfile.SavePolicy)}\n" +
                    $"世界种子：{_newGameSeed}";
            };

            AddDifficultySlider(panel.transform, 0, "气温偏移", -6f, 6f, _newGameProfile.AmbientTempOffsetCelsius,
                v => { _newGameProfile.AmbientTempOffsetCelsius = Mathf.Round(v * 2f) * 0.5f; _newGameProfile.Preset = DifficultyPreset.Custom; refreshSummary(); },
                v => $"{Mathf.Round(v * 2f) * 0.5f:+0.0;-0.0;0.0}℃");
            AddDifficultySlider(panel.transform, 1, "体温衰减倍率", 0.5f, 1.6f, _newGameProfile.ThermalLossMultiplier,
                v => { _newGameProfile.ThermalLossMultiplier = v; _newGameProfile.Preset = DifficultyPreset.Custom; refreshSummary(); },
                v => $"{v:F2}×");
            AddDifficultySlider(panel.transform, 2, "饱腹消耗倍率", 0.6f, 1.5f, _newGameProfile.HungerDrainMultiplier,
                v => { _newGameProfile.HungerDrainMultiplier = v; _newGameProfile.Preset = DifficultyPreset.Custom; refreshSummary(); },
                v => $"{v:F2}×");
            AddDifficultySlider(panel.transform, 3, "意志衰减倍率", 0.5f, 1.6f, _newGameProfile.SanityDrainMultiplier,
                v => { _newGameProfile.SanityDrainMultiplier = v; _newGameProfile.Preset = DifficultyPreset.Custom; refreshSummary(); },
                v => $"{v:F2}×");
            AddDifficultySlider(panel.transform, 4, "物资丰富度", 0.5f, 1.8f, _newGameProfile.LootRichnessMultiplier,
                v => { _newGameProfile.LootRichnessMultiplier = v; _newGameProfile.Preset = DifficultyPreset.Custom; refreshSummary(); },
                v => $"{v:F2}×");
            AddDifficultySlider(panel.transform, 5, "商店物价倍率", 0.7f, 1.5f, _newGameProfile.ShopPriceMultiplier,
                v => { _newGameProfile.ShopPriceMultiplier = v; _newGameProfile.Preset = DifficultyPreset.Custom; refreshSummary(); },
                v => $"{v:F2}×");
            AddDifficultySlider(panel.transform, 6, "伤病触发倍率", 0.25f, 1.8f, _newGameProfile.IllnessChanceMultiplier,
                v => { _newGameProfile.IllnessChanceMultiplier = v; _newGameProfile.Preset = DifficultyPreset.Custom; refreshSummary(); },
                v => $"{v:F2}×");
            AddDifficultySlider(panel.transform, 7, "敌对警惕倍率", 0.5f, 1.5f, _newGameProfile.EnemyAggroMultiplier,
                v => { _newGameProfile.EnemyAggroMultiplier = v; _newGameProfile.Preset = DifficultyPreset.Custom; refreshSummary(); },
                v => $"{v:F2}×");

            Btn(panel.transform, "StartConfigured", "踏入灰港 · 开始求生", 428f, 396f, 450f, 44f, () =>
            {
                var runCfg = new IsoRunConfig
                {
                    StartDay = 1,
                    StartMinuteOfDay = IsoSliceWorldBuilder.StartMinuteOfDay,
                    WorldSeed = _newGameSeed,
                    Difficulty = IsoWorldSaveMapper.CloneDifficulty(_newGameProfile),
                    EndlessMode = _newGameEndless,
                    Ironman = _newGameProfile.SavePolicy == SavePolicy.IronmanPermadeath,
                    ModeId = _newGameEndless ? "endless" : "story"
                };
                _game.StartConfiguredNewGame(_newGameSlotName, runCfg);
            }, 24, true, AmberBright);

            TxtAt(panel.transform, "Footer", "Esc 返回标题  ·  调整滑块会自动切换为自定义难度", 12, new Color(0.66f, 0.72f, 0.74f, 0.8f), TextAnchor.MiddleLeft, 22f, 448f, 850f, 18f);
        }

        private void AddDifficultySlider(Transform parent, int index, string label, float min, float max, float current,
            Action<float> onValueChanged, Func<float, string> formatter)
        {
            float y = 92f + index * 36f;
            TxtAt(parent, "DiffLabel_" + index, label, 12, Bone, TextAnchor.MiddleLeft, 428f, y, 130f, 20f);
            Text valText = null;
            float norm = Mathf.InverseLerp(min, max, current);
            MakeSlider(parent, 560f, y + 2f, 240f, norm, t =>
            {
                float actual = Mathf.Lerp(min, max, t);
                onValueChanged?.Invoke(actual);
                if (valText != null) valText.text = formatter(actual);
            });
            valText = TxtAt(parent, "DiffVal_" + index, formatter(current), 12, Amber, TextAnchor.MiddleRight, 808f, y, 70f, 20f);
        }
    }
}

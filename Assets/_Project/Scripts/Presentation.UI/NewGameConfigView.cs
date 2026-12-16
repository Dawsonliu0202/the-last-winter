using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    public sealed class NewGameConfigView : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private Action _onClose;

        private InputField _nameInput;
        private GameMode _selectedMode = GameMode.Story45Days;
        private DifficultyProfile _profile = new DifficultyProfile();
        private Text _summaryText;
        private Text _modeText;
        private GameObject _customSlidersContainer;
        private Button _endlessBtn;

        private readonly List<(Slider Slider, Text Label, Func<float, string> Format)> _sliderRows = new List<(Slider, Text, Func<float, string>)>();

        public void Build(Transform canvasRoot, IGameSessionGateway gateway, Action onClose)
        {
            _gateway = gateway;
            _onClose = onClose;

            var modal = UiStyleFactory.CreateCenteredModal(canvasRoot, "NewGameConfigModal", 880f, 640f, UiStyleFactory.PanelBg);
            var card = modal.transform.Find("Card");

            UiStyleFactory.CreateAnchoredText(card, "开启新游戏", 24, UiStyleFactory.TextPrimary,
                new Vector2(0f, 1f), new Vector2(0.75f, 1f), new Vector2(24f, -54f), new Vector2(0f, -14f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var closeBtn = UiStyleFactory.CreateButton(card, "取消", UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 15, () => _onClose?.Invoke(), 34f);
            var crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.offsetMin = new Vector2(-120f, -54f);
            crt.offsetMax = new Vector2(-20f, -18f);

            // Slot name + Mode row
            _nameInput = UiStyleFactory.CreateInputField(card, "输入存档名称", "灰港第 1 号档案", 38f);
            var nrt = _nameInput.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0f, 1f);
            nrt.anchorMax = new Vector2(0.52f, 1f);
            nrt.offsetMin = new Vector2(24f, -104f);
            nrt.offsetMax = new Vector2(0f, -66f);

            var modeRow = new GameObject("ModeRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            modeRow.transform.SetParent(card, false);
            var mrt = modeRow.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.54f, 1f);
            mrt.anchorMax = new Vector2(1f, 1f);
            mrt.offsetMin = new Vector2(0f, -104f);
            mrt.offsetMax = new Vector2(-24f, -66f);
            var mhlg = modeRow.GetComponent<HorizontalLayoutGroup>();
            mhlg.spacing = 8f;
            mhlg.childControlWidth = true;
            mhlg.childControlHeight = true;

            UiStyleFactory.CreateButton(modeRow.transform, "灰港四十五日", new Color(0.22f, 0.34f, 0.45f, 1f), UiStyleFactory.TextPrimary, 14, () =>
            {
                _selectedMode = GameMode.Story45Days;
                RefreshSummary();
            }, 36f);

            _endlessBtn = UiStyleFactory.CreateButton(modeRow.transform, "无尽冬夜", UiStyleFactory.CardBg, UiStyleFactory.ColdCyan, 14, () =>
            {
                _selectedMode = GameMode.EndlessSandbox;
                RefreshSummary();
            }, 36f);

            // Preset Tabs
            var presetRow = new GameObject("PresetRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            presetRow.transform.SetParent(card, false);
            var prt = presetRow.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0f, 1f);
            prt.anchorMax = new Vector2(1f, 1f);
            prt.offsetMin = new Vector2(24f, -154f);
            prt.offsetMax = new Vector2(-24f, -114f);
            var phlg = presetRow.GetComponent<HorizontalLayoutGroup>();
            phlg.spacing = 10f;
            phlg.childControlWidth = true;
            phlg.childControlHeight = true;

            UiStyleFactory.CreateButton(presetRow.transform, "剧情宽松", new Color(0.20f, 0.35f, 0.28f, 1f), UiStyleFactory.TextPrimary, 14, () => ApplyPreset(DifficultyPreset.Story), 38f);
            UiStyleFactory.CreateButton(presetRow.transform, "寒冬标准 (推荐)", new Color(0.22f, 0.31f, 0.42f, 1f), UiStyleFactory.TextPrimary, 14, () => ApplyPreset(DifficultyPreset.Standard), 38f);
            UiStyleFactory.CreateButton(presetRow.transform, "极寒铁人", new Color(0.48f, 0.18f, 0.18f, 1f), UiStyleFactory.TextPrimary, 14, () => ApplyPreset(DifficultyPreset.HardcoreIronman), 38f);
            UiStyleFactory.CreateButton(presetRow.transform, "自定义条件", UiStyleFactory.CardBg, UiStyleFactory.WarmAmber, 14, () => ApplyPreset(DifficultyPreset.Custom), 38f);

            // Summary strip
            _modeText = UiStyleFactory.CreateAnchoredText(card, "", 13, UiStyleFactory.ColdCyan,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -182f), new Vector2(-24f, -158f));

            _summaryText = UiStyleFactory.CreateAnchoredText(card, "", 14, UiStyleFactory.TextPrimary,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -214f), new Vector2(-24f, -182f));

            // 8 Custom Sliders Grid
            _customSlidersContainer = UiStyleFactory.CreatePanel(card, "SlidersBox", UiStyleFactory.CardBg,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 76f), new Vector2(-24f, -220f));
            var vlg = _customSlidersContainer.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 12, 12);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            AddSliderRow("气温偏移 (℃)", -6f, 6f, () => _profile.AmbientTempOffsetCelsius, v => { _profile.AmbientTempOffsetCelsius = v; _profile.Preset = DifficultyPreset.Custom; }, v => $"{v:+0.0;-0.0;0.0}℃");
            AddSliderRow("体温衰减倍率", 0.5f, 1.6f, () => _profile.ThermalLossMultiplier, v => { _profile.ThermalLossMultiplier = v; _profile.Preset = DifficultyPreset.Custom; }, v => $"{v:F2}×");
            AddSliderRow("192cm 饱腹消耗倍率", 0.6f, 1.5f, () => _profile.HungerDrainMultiplier, v => { _profile.HungerDrainMultiplier = v; _profile.Preset = DifficultyPreset.Custom; }, v => $"{v:F2}×");
            AddSliderRow("意志孤寂衰减倍率", 0.5f, 1.6f, () => _profile.SanityDrainMultiplier, v => { _profile.SanityDrainMultiplier = v; _profile.Preset = DifficultyPreset.Custom; }, v => $"{v:F2}×");
            AddSliderRow("废墟物资丰富度", 0.5f, 1.8f, () => _profile.LootRichnessMultiplier, v => { _profile.LootRichnessMultiplier = v; _profile.Preset = DifficultyPreset.Custom; }, v => $"{v:F2}×");
            AddSliderRow("北方商店物价倍率", 0.7f, 1.5f, () => _profile.ShopPriceMultiplier, v => { _profile.ShopPriceMultiplier = v; _profile.Preset = DifficultyPreset.Custom; }, v => $"{v:F2}×");
            AddSliderRow("伤病触发频率倍率", 0.25f, 1.8f, () => _profile.IllnessChanceMultiplier, v => { _profile.IllnessChanceMultiplier = v; _profile.Preset = DifficultyPreset.Custom; }, v => $"{v:F2}×");
            AddSliderRow("敌对警惕攻击倍率", 0.5f, 1.5f, () => _profile.EnemyAggroMultiplier, v => { _profile.EnemyAggroMultiplier = v; _profile.Preset = DifficultyPreset.Custom; }, v => $"{v:F2}×");

            var savePolicyRow = new GameObject("SavePolicyRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            savePolicyRow.transform.SetParent(_customSlidersContainer.transform, false);
            savePolicyRow.AddComponent<LayoutElement>().preferredHeight = 32f;
            var shlg = savePolicyRow.GetComponent<HorizontalLayoutGroup>();
            shlg.spacing = 8f;
            shlg.childControlWidth = true;
            shlg.childControlHeight = true;

            UiStyleFactory.CreateButton(savePolicyRow.transform, "随时存档", UiStyleFactory.PanelBg, UiStyleFactory.TextPrimary, 13, () =>
            {
                _profile.SavePolicy = SavePolicy.FreeManualAndAuto;
                _profile.AllowDeathRewindToMorning = true;
                RefreshSummary();
            }, 30f);
            UiStyleFactory.CreateButton(savePolicyRow.transform, "庇护所存档", UiStyleFactory.PanelBg, UiStyleFactory.TextPrimary, 13, () =>
            {
                _profile.SavePolicy = SavePolicy.ShelterManualAndAuto;
                _profile.AllowDeathRewindToMorning = false;
                RefreshSummary();
            }, 30f);
            UiStyleFactory.CreateButton(savePolicyRow.transform, "铁人永久锁", new Color(0.45f, 0.16f, 0.16f, 1f), UiStyleFactory.TextPrimary, 13, () =>
            {
                _profile.SavePolicy = SavePolicy.IronmanPermadeath;
                _profile.AllowDeathRewindToMorning = false;
                RefreshSummary();
            }, 30f);

            // Start button
            var startBtn = UiStyleFactory.CreateButton(card, "进入灰港 · 开始求生",
                new Color(0.60f, 0.34f, 0.14f, 1f), UiStyleFactory.TextPrimary, 18, () =>
                {
                    string name = string.IsNullOrWhiteSpace(_nameInput.text) ? "灰港求生档案" : _nameInput.text.Trim();
                    _gateway.StartNewGame(name, _selectedMode, _profile);
                }, 46f);
            var srt = startBtn.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.25f, 0f);
            srt.anchorMax = new Vector2(0.75f, 0f);
            srt.offsetMin = new Vector2(0f, 16f);
            srt.offsetMax = new Vector2(0f, 62f);
        }

        public void Refresh()
        {
            if (_gateway == null) return;
            int nextIndex = _gateway.ListSlots().Count + 1;
            _nameInput.text = $"灰港第 {nextIndex} 号档案";
            ApplyPreset(DifficultyPreset.Standard);
        }

        private void ApplyPreset(DifficultyPreset preset)
        {
            if (preset == DifficultyPreset.Custom)
            {
                _profile.Preset = DifficultyPreset.Custom;
                RefreshSummary();
                return;
            }

            if (_gateway?.ActiveEngine?.Configs?.Tables?.DifficultyPresets != null &&
                _gateway.ActiveEngine.Configs.Tables.DifficultyPresets.TryGetValue(preset, out var cfg))
            {
                _profile = cfg.ToDifficultyProfile();
            }
            else
            {
                _profile = preset switch
                {
                    DifficultyPreset.Story => new DifficultyProfile { Preset = DifficultyPreset.Story, AmbientTempOffsetCelsius = 4f, ThermalLossMultiplier = 0.7f, HungerDrainMultiplier = 0.75f, SanityDrainMultiplier = 0.65f, LootRichnessMultiplier = 1.35f, ShopPriceMultiplier = 0.85f, IllnessChanceMultiplier = 0.5f, EnemyAggroMultiplier = 0.7f, SavePolicy = SavePolicy.FreeManualAndAuto, AllowDeathRewindToMorning = true },
                    DifficultyPreset.HardcoreIronman => new DifficultyProfile { Preset = DifficultyPreset.HardcoreIronman, AmbientTempOffsetCelsius = -4f, ThermalLossMultiplier = 1.3f, HungerDrainMultiplier = 1.25f, SanityDrainMultiplier = 1.35f, LootRichnessMultiplier = 0.75f, ShopPriceMultiplier = 1.2f, IllnessChanceMultiplier = 1.4f, EnemyAggroMultiplier = 1.3f, SavePolicy = SavePolicy.IronmanPermadeath, AllowDeathRewindToMorning = false },
                    _ => new DifficultyProfile()
                };
            }

            SyncSlidersFromProfile();
            RefreshSummary();
        }

        private void AddSliderRow(string title, float min, float max, Func<float> getter, Action<float> setter, Func<float, string> fmt)
        {
            var row = new GameObject("SliderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(_customSlidersContainer.transform, false);
            row.AddComponent<LayoutElement>().preferredHeight = 28f;
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            var titleTxt = UiStyleFactory.CreateText(row.transform, title, 13, UiStyleFactory.TextPrimary);
            titleTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 170f;

            var valTxt = UiStyleFactory.CreateText(row.transform, fmt(getter()), 13, UiStyleFactory.WarmAmber, TextAnchor.MiddleRight);
            valTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 72f;

            Slider s = null;
            s = UiStyleFactory.CreateSlider(row.transform, min, max, getter(), v =>
            {
                setter(v);
                valTxt.text = fmt(v);
                RefreshSummary();
            });
            var sle = s.GetComponent<LayoutElement>() ?? s.gameObject.AddComponent<LayoutElement>();
            sle.flexibleWidth = 1f;
            _sliderRows.Add((s, valTxt, fmt));
        }

        private void SyncSlidersFromProfile()
        {
            if (_sliderRows.Count < 8) return;
            float[] vals =
            {
                _profile.AmbientTempOffsetCelsius,
                _profile.ThermalLossMultiplier,
                _profile.HungerDrainMultiplier,
                _profile.SanityDrainMultiplier,
                _profile.LootRichnessMultiplier,
                _profile.ShopPriceMultiplier,
                _profile.IllnessChanceMultiplier,
                _profile.EnemyAggroMultiplier
            };
            for (int i = 0; i < 8; i++)
            {
                _sliderRows[i].Slider.SetValueWithoutNotify(vals[i]);
                _sliderRows[i].Label.text = _sliderRows[i].Format(vals[i]);
            }
        }

        private void RefreshSummary()
        {
            if (_summaryText == null) return;
            string policyName = _profile.SavePolicy switch
            {
                SavePolicy.FreeManualAndAuto => "自由随时存档（允许死亡回清晨）",
                SavePolicy.IronmanPermadeath => "<color=#E05555>硬核铁人锁（死亡封存墓碑 + 跨周目遗骸）</color>",
                _ => "庇护所手动 + 清晨3备份"
            };
            bool ironBadge = _profile.SavePolicy == SavePolicy.IronmanPermadeath && _profile.ThermalLossMultiplier >= 1.0f;
            string badge = ironBadge ? "  <color=#FF9933>★ 硬核铁人认证</color>" : "";
            _modeText.text = $"模式：{(_selectedMode == GameMode.EndlessSandbox ? "无尽冬夜（自第 46 天起的循环凛冬）" : "灰港四十五日（完整故事与三大结局）")}";
            _summaryText.text = $"当前策略：{policyName}{badge}";
        }
    }
}

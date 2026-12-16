using System;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Persistence;
using ConcreteWinter.Core.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Minimalist, diegetic In-Game HUD leaving >90% screen unobstructed:
    /// top compact weather/time strip, fading zone banner, bottom-left graphical bars (with Alt drawer),
    /// and bottom-right 4-slot pixel icon hotbar + 3 compact bag/build/journal buttons.
    /// </summary>
    public sealed class InGameHudView : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private SimulationEngine _engine;

        private Text _topInfoText;
        private Text _cashText;
        private Text _speedBtnText;

        private GameObject _zoneBannerGo;
        private Image _zoneBannerImg;
        private Text _zoneBannerText;
        private float _zoneBannerTimer;
        private ZoneId _lastZone = (ZoneId)(-1);

        private UiStyleFactory.StatBarHandle _barTemp;
        private UiStyleFactory.StatBarHandle _barHp;
        private UiStyleFactory.StatBarHandle _barHunger;
        private UiStyleFactory.StatBarHandle _barSanity;

        private GameObject _altDetailsPanel;
        private Text _altDetailsText;
        private bool _altExpanded;

        private Text _hotbarDurability1;
        private Image _hotbarBg2;
        private Text _hotbarCount3;
        private Image _hotbarIcon4;
        private Image _hotbarBg4;

        private Image _maskVignette;
        private Image _coldVignette;

        private Action _openInv;
        private Action _openJournal;
        private Action _openBuild;
        private Action _openPause;

        public void Build(Transform canvasRoot, IGameSessionGateway gateway, Action openInv, Action openJournal, Action openBuild, Action openPause)
        {
            _gateway = gateway;
            _openInv = openInv;
            _openJournal = openJournal;
            _openBuild = openBuild;
            _openPause = openPause;

            var hud = UiStyleFactory.CreatePanel(canvasRoot, "InGameHudRoot", Color.clear,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hud.GetComponent<Image>().raycastTarget = false;

            // Vignettes (non-blocking)
            _coldVignette = UiStyleFactory.CreatePanel(hud.transform, "ColdVignette", new Color(0.28f, 0.56f, 0.85f, 0f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
            _coldVignette.raycastTarget = false;

            _maskVignette = UiStyleFactory.CreatePanel(hud.transform, "MaskVignette", new Color(0.02f, 0.02f, 0.03f, 0f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
            _maskVignette.raycastTarget = false;

            // Top-left compact bar
            var topLeft = UiStyleFactory.CreatePanel(hud.transform, "TopCompactBar", new Color(0.07f, 0.09f, 0.12f, 0.78f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -44f), new Vector2(610f, -10f));
            topLeft.AddComponent<Outline>().effectColor = new Color(0.30f, 0.36f, 0.44f, 0.65f);

            _topInfoText = UiStyleFactory.CreateAnchoredText(topLeft.transform, "第 1 天 · 06:30 · -4℃", 14, UiStyleFactory.TextPrimary,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 0f), new Vector2(-150f, 0f), TextAnchor.MiddleLeft);
            _topInfoText.raycastTarget = false;

            var cashIco = UiStyleFactory.CreateIconImage(topLeft.transform, "CashIcon", UiIconRegistry.GetUiIcon("ui_cash"), new Vector2(18f, 18f));
            cashIco.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            cashIco.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            cashIco.rectTransform.anchoredPosition = new Vector2(-132f, 0f);

            _cashText = UiStyleFactory.CreateAnchoredText(topLeft.transform, "¥0", 14, UiStyleFactory.WarmAmber,
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-120f, 0f), new Vector2(-58f, 0f), TextAnchor.MiddleLeft, FontStyle.Bold);
            _cashText.raycastTarget = false;

            var speedBtn = UiStyleFactory.CreateButton(topLeft.transform, "1x", new Color(0.16f, 0.21f, 0.27f, 0.95f),
                UiStyleFactory.ColdCyan, 13, ToggleTimeSpeed, 26f);
            var sRt = speedBtn.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(1f, 0.5f);
            sRt.anchorMax = new Vector2(1f, 0.5f);
            sRt.pivot = new Vector2(1f, 0.5f);
            sRt.sizeDelta = new Vector2(46f, 24f);
            sRt.anchoredPosition = new Vector2(-6f, 0f);
            _speedBtnText = speedBtn.GetComponentInChildren<Text>();

            // Top-right Esc pause button
            var menuBtn = UiStyleFactory.CreateButton(hud.transform, "暂停 [Esc]", new Color(0.08f, 0.10f, 0.14f, 0.80f),
                UiStyleFactory.TextPrimary, 13, () => _openPause?.Invoke(), 32f);
            var mRt = menuBtn.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(1f, 1f);
            mRt.anchorMax = new Vector2(1f, 1f);
            mRt.pivot = new Vector2(1f, 1f);
            mRt.sizeDelta = new Vector2(104f, 32f);
            mRt.anchoredPosition = new Vector2(-14f, -10f);

            // Fading zone arrival banner
            _zoneBannerGo = UiStyleFactory.CreatePanel(hud.transform, "ZoneBanner", new Color(0.06f, 0.08f, 0.11f, 0.82f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-160f, -94f), new Vector2(160f, -54f));
            _zoneBannerImg = _zoneBannerGo.GetComponent<Image>();
            _zoneBannerImg.raycastTarget = false;
            _zoneBannerGo.AddComponent<Outline>().effectColor = UiStyleFactory.BorderSteel;
            _zoneBannerText = UiStyleFactory.CreateAnchoredText(_zoneBannerGo.transform, string.Empty, 17, UiStyleFactory.TextPrimary,
                Vector2.zero, Vector2.one, new Vector2(12f, 2f), new Vector2(-12f, -2f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _zoneBannerText.raycastTarget = false;
            _zoneBannerGo.SetActive(false);

            // Bottom-left compact graphical vital bars
            var vitalsRoot = UiStyleFactory.CreatePanel(hud.transform, "BottomLeftVitals", new Color(0.07f, 0.09f, 0.12f, 0.80f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 14f), new Vector2(310f, 128f));
            vitalsRoot.AddComponent<Outline>().effectColor = new Color(0.28f, 0.34f, 0.42f, 0.65f);

            var portraitBg = UiStyleFactory.CreatePanel(vitalsRoot.transform, "PortraitSlot", new Color(0.11f, 0.14f, 0.19f, 0.95f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, -44f), new Vector2(76f, 44f));
            portraitBg.AddComponent<Outline>().effectColor = UiStyleFactory.BorderSteel;
            var portImg = UiStyleFactory.CreateIconImage(portraitBg.transform, "HeroPort", UiIconRegistry.GetPortrait(), new Vector2(62f, 62f));
            portImg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            portImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            var barsCol = new GameObject("BarsCol", typeof(RectTransform), typeof(VerticalLayoutGroup));
            barsCol.transform.SetParent(vitalsRoot.transform, false);
            var bcRt = barsCol.GetComponent<RectTransform>();
            bcRt.anchorMin = Vector2.zero;
            bcRt.anchorMax = Vector2.one;
            bcRt.offsetMin = new Vector2(84f, 8f);
            bcRt.offsetMax = new Vector2(-8f, -8f);
            var bVlg = barsCol.GetComponent<VerticalLayoutGroup>();
            bVlg.spacing = 4f;
            bVlg.childControlWidth = true;
            bVlg.childControlHeight = true;
            bVlg.childForceExpandWidth = true;
            bVlg.childForceExpandHeight = false;

            _barTemp = UiStyleFactory.CreateStatBar(barsCol.transform, "Bar_Temp", UiIconRegistry.GetUiIcon("ui_temp"), UiStyleFactory.WarmAmber, 22f);
            _barHp = UiStyleFactory.CreateStatBar(barsCol.transform, "Bar_Hp", UiIconRegistry.GetUiIcon("ui_health"), UiStyleFactory.SafeGreen, 22f);
            _barHunger = UiStyleFactory.CreateStatBar(barsCol.transform, "Bar_Hunger", UiIconRegistry.GetUiIcon("ui_hunger"), new Color(0.86f, 0.66f, 0.28f, 1f), 22f);
            _barSanity = UiStyleFactory.CreateStatBar(barsCol.transform, "Bar_Sanity", UiIconRegistry.GetUiIcon("ui_sanity"), UiStyleFactory.ColdCyan, 22f);

            // Alt toggle drawer (collapsed by default)
            _altDetailsPanel = UiStyleFactory.CreatePanel(hud.transform, "AltDrawer", new Color(0.07f, 0.09f, 0.12f, 0.88f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 134f), new Vector2(310f, 204f));
            _altDetailsPanel.AddComponent<Outline>().effectColor = UiStyleFactory.BorderSteel;
            _altDetailsText = UiStyleFactory.CreateAnchoredText(_altDetailsPanel.transform, string.Empty, 12, UiStyleFactory.TextPrimary,
                Vector2.zero, Vector2.one, new Vector2(10f, 6f), new Vector2(-10f, -6f), TextAnchor.MiddleLeft);
            _altDetailsPanel.SetActive(false);

            // Bottom-right 4-slot hotbar + 3 compact menu buttons
            var brRoot = UiStyleFactory.CreatePanel(hud.transform, "BottomRightHotbar", new Color(0.07f, 0.09f, 0.12f, 0.80f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-364f, 14f), new Vector2(-14f, 120f));
            brRoot.AddComponent<Outline>().effectColor = new Color(0.28f, 0.34f, 0.42f, 0.65f);

            // Row 1: 4 hotbar slots
            var hotRow = new GameObject("HotSlots", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            hotRow.transform.SetParent(brRoot.transform, false);
            var hRt = hotRow.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 0.44f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.offsetMin = new Vector2(8f, 4f);
            hRt.offsetMax = new Vector2(-8f, -6f);
            var hlg = hotRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            (_, _, _hotbarDurability1) = CreateHotbarSlot(hotRow.transform, "1", UiIconRegistry.GetUiIcon("ui_axe"), () =>
            {
                _engine?.Commands.Dispatch(new SwingAxeCombatCommand(true));
            });
            (_hotbarBg2, _, _) = CreateHotbarSlot(hotRow.transform, "2 F", UiIconRegistry.GetUiIcon("ui_light"), () =>
            {
                _engine?.Commands.Dispatch(new ToggleLightCommand());
            });
            (_, _, _hotbarCount3) = CreateHotbarSlot(hotRow.transform, "3", UiIconRegistry.GetItemIcon("food_bakery_bread"), QuickUseConsumable);
            (_hotbarBg4, _hotbarIcon4, _) = CreateHotbarSlot(hotRow.transform, "4 M", UiIconRegistry.GetUiIcon("ui_mask_on"), () =>
            {
                _engine?.Commands.Dispatch(new ToggleMaskCommand());
            });

            // Row 2: 3 compact modal buttons
            var btnRow = new GameObject("PanelBtns", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            btnRow.transform.SetParent(brRoot.transform, false);
            var pRt = btnRow.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 0f);
            pRt.anchorMax = new Vector2(1f, 0.44f);
            pRt.offsetMin = new Vector2(8f, 6f);
            pRt.offsetMax = new Vector2(-8f, -2f);
            var pHlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            pHlg.spacing = 6f;
            pHlg.childControlWidth = true;
            pHlg.childControlHeight = true;
            pHlg.childForceExpandWidth = true;
            pHlg.childForceExpandHeight = true;

            UiStyleFactory.CreateButton(btnRow.transform, "背包 [Tab]", UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 13, () => _openInv?.Invoke(), 32f);
            UiStyleFactory.CreateButton(btnRow.transform, "搭建 [G]", UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 13, () => _openBuild?.Invoke(), 32f);
            UiStyleFactory.CreateButton(btnRow.transform, "手记 [J]", UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 13, () => _openJournal?.Invoke(), 32f);
        }

        private (Image Bg, Image Icon, Text Badge) CreateHotbarSlot(Transform parent, string keyHint, Sprite icon, Action onClick)
        {
            var go = new GameObject("Slot_" + keyHint, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<Image>();
            bg.color = new Color(0.12f, 0.16f, 0.22f, 0.94f);
            go.AddComponent<Outline>().effectColor = UiStyleFactory.BorderSteel;

            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            var icoImg = UiStyleFactory.CreateIconImage(go.transform, "Icon", icon, new Vector2(34f, 34f));
            icoImg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            icoImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            var keyTxt = UiStyleFactory.CreateAnchoredText(go.transform, keyHint, 10, UiStyleFactory.TextMuted,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -15f), new Vector2(-4f, -2f), TextAnchor.UpperLeft);
            keyTxt.raycastTarget = false;

            var badgeTxt = UiStyleFactory.CreateAnchoredText(go.transform, string.Empty, 11, UiStyleFactory.WarmAmber,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(4f, 2f), new Vector2(-4f, 16f), TextAnchor.LowerRight, FontStyle.Bold);
            badgeTxt.raycastTarget = false;

            return (bg, icoImg, badgeTxt);
        }

        public void BindEngine(SimulationEngine engine)
        {
            _engine = engine;
            _lastZone = (ZoneId)(-1);
            Refresh();
        }

        private void Update()
        {
            if (_engine == null || !_gateway.HasActiveSession) return;

            var kb = Keyboard.current;
            if (kb != null && (kb.leftAltKey.wasPressedThisFrame || kb.rightAltKey.wasPressedThisFrame))
            {
                _altExpanded = !_altExpanded;
                if (_altDetailsPanel != null) _altDetailsPanel.SetActive(_altExpanded);
            }

            if (_zoneBannerTimer > 0f && _zoneBannerGo != null)
            {
                _zoneBannerTimer -= Time.deltaTime;
                if (_zoneBannerTimer <= 0f)
                {
                    _zoneBannerGo.SetActive(false);
                }
                else if (_zoneBannerTimer < 0.7f)
                {
                    float a = _zoneBannerTimer / 0.7f;
                    _zoneBannerImg.color = new Color(0.06f, 0.08f, 0.11f, 0.82f * a);
                    _zoneBannerText.color = new Color(0.92f, 0.94f, 0.97f, a);
                }
            }

            Refresh();
        }

        private void ToggleTimeSpeed()
        {
            if (_engine == null) return;
            float next = _engine.Clock.TimeScale > 2f ? 1f : 6f;
            _engine.Commands.Dispatch(new SetTimeScaleCommand(next));
        }

        private void QuickUseConsumable()
        {
            if (_engine == null) return;
            int bestSlot = -1;
            int bestPrio = -1;
            var list = _engine.Inventory.Entries;
            for (int i = 0; i < list.Count; i++)
            {
                if (!_engine.Configs.Tables.Items.TryGetValue(list[i].ItemId, out var cfg)) continue;
                int p = cfg.Category == ItemCategory.Med ? 3 : cfg.Category == ItemCategory.Food ? 2 : -1;
                if (p > bestPrio) { bestPrio = p; bestSlot = i; }
            }
            if (bestSlot >= 0) _engine.Commands.Dispatch(new ConsumeItemCommand(bestSlot));
        }

        private void Refresh()
        {
            if (_engine == null) return;

            var t = _engine.Clock.CurrentTime;
            var w = _engine.Weather.Current;
            var th = _engine.Thermal.Current;
            var sv = _engine.Survival;

            string zoneName = UiStyleFactory.GetZoneDisplayName(sv.CurrentZone, sv.CurrentFloor);
            if (sv.CurrentZone != _lastZone)
            {
                _lastZone = sv.CurrentZone;
                if (_zoneBannerGo != null)
                {
                    _zoneBannerGo.SetActive(true);
                    _zoneBannerText.text = zoneName;
                    _zoneBannerImg.color = new Color(0.06f, 0.08f, 0.11f, 0.84f);
                    _zoneBannerText.color = UiStyleFactory.TextPrimary;
                    _zoneBannerTimer = 2.6f;
                }
            }

            if (_topInfoText != null)
            {
                string timeTxt = $"{t.MinuteOfDay / 60:00}:{t.MinuteOfDay % 60:00}";
                string dayLimit = sv.IsEndlessMode ? $"无尽第{t.Day}天" : $"第{t.Day}/45天";
                _topInfoText.text = $"{dayLimit} · {timeTxt} · {w.AmbientTempC:F0}℃ · {zoneName}";
            }
            if (_cashText != null) _cashText.text = $"¥{sv.CashYuan:F0}";
            if (_speedBtnText != null) _speedBtnText.text = _engine.Clock.TimeScale > 2f ? "6x" : "1x";

            // 4 graphical stat bars
            Color tempColor = th.Stage switch
            {
                HypothermiaStage.Normal => UiStyleFactory.SafeGreen,
                HypothermiaStage.Chilled => UiStyleFactory.WarmAmber,
                _ => UiStyleFactory.DangerRed
            };
            _barTemp.Set(Mathf.InverseLerp(32f, 37.5f, th.BodyTempC), $"{th.BodyTempC:F1}℃", tempColor);
            _barHp.Set(sv.Health / 150f, $"{sv.Health:F0}/150", sv.Health < 55f ? UiStyleFactory.DangerRed : UiStyleFactory.SafeGreen);
            _barHunger.Set(sv.Hunger / 150f, $"{sv.Hunger:F0}", new Color(0.86f, 0.66f, 0.28f, 1f));
            _barSanity.Set(sv.Sanity / 100f, $"{sv.Sanity:F0}%", sv.Sanity < 35f ? UiStyleFactory.DangerRed : UiStyleFactory.ColdCyan);

            // Alt drawer details
            if (_altExpanded && _altDetailsText != null)
            {
                string wetColor = th.CoatWetness > 0.6f ? "#E06C65" : "#89C4E1";
                _altDetailsText.text =
                    $"体面 {sv.Decency:F0}  ·  良心 {sv.Humanity:F0}  ·  体力 {sv.Stamina:F0}\n" +
                    $"大衣湿透 <color={wetColor}>{th.CoatWetness * 100f:F0}%</color>  ·  体感 {th.EffectiveTempC:F1}℃  ·  负重 {_engine.Inventory.GetTotalWeightKg():F1}/35kg";
            }

            // Hotbar status
            if (_hotbarDurability1 != null)
            {
                _hotbarDurability1.text = sv.HasFireAxe ? $"{sv.AxeDurability:F0}%" : "--";
            }
            if (_hotbarBg2 != null)
            {
                _hotbarBg2.color = sv.LightActive ? new Color(0.45f, 0.34f, 0.14f, 0.96f) : new Color(0.12f, 0.16f, 0.22f, 0.94f);
            }
            if (_hotbarCount3 != null)
            {
                int count = 0;
                foreach (var entry in _engine.Inventory.Entries)
                {
                    if (_engine.Configs.Tables.Items.TryGetValue(entry.ItemId, out var c) &&
                        (c.Category == ItemCategory.Food || c.Category == ItemCategory.Med))
                    {
                        count += entry.Count;
                    }
                }
                _hotbarCount3.text = count > 0 ? $"x{count}" : "空";
            }
            if (_hotbarIcon4 != null && _hotbarBg4 != null)
            {
                bool on = _engine.Player.IsWearingMask;
                UiIconRegistry.ApplyToImage(_hotbarIcon4, UiIconRegistry.GetUiIcon(on ? "ui_mask_on" : "ui_mask_off"));
                _hotbarBg4.color = on ? new Color(0.24f, 0.30f, 0.38f, 0.98f) : new Color(0.12f, 0.16f, 0.22f, 0.94f);
            }

            // Subtle vignettes
            if (_maskVignette != null)
            {
                float alpha = (_gateway.MaskVignetteEnabled && _engine.Player.IsWearingMask) ? 0.14f : 0f;
                _maskVignette.color = new Color(0.02f, 0.02f, 0.03f, alpha);
            }
            if (_coldVignette != null)
            {
                float coldAlpha = Mathf.Clamp01((35.8f - th.BodyTempC) * 0.16f) * 0.35f;
                _coldVignette.color = new Color(0.28f, 0.56f, 0.85f, coldAlpha);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Iso.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// Hand-built pixel UI layer. The visual language is a worn field ledger over cold
    /// steel: 9-slice pixel frames, a Chinese pixel font, a minimal contextual HUD and
    /// full-screen pause / map / inventory surfaces. Screen content lives in
    /// IsoUi.Screens.cs; this part owns layers, HUD, ambience, toasts and context menu.
    /// </summary>
    public sealed partial class IsoUi : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(0x2A, 0x21, 0x18, 255);
        private static readonly Color Bone = new Color32(0xE8, 0xE0, 0xCF, 255);
        private static readonly Color Amber = new Color32(0xF0, 0xA4, 0x46, 255);
        private static readonly Color AmberBright = new Color32(0xFF, 0xC5, 0x63, 255);
        private static readonly Color Muted = new Color32(0x9C, 0xA7, 0xA8, 255);
        private static readonly Color PaperInk = new Color32(0x36, 0x2C, 0x20, 255);
        private static readonly Color PaperMuted = new Color32(0x6B, 0x5D, 0x49, 255);
        private static readonly Color Red = new Color32(0xC2, 0x4A, 0x38, 255);
        private static readonly Color Green = new Color32(0x7F, 0x99, 0x6D, 255);

        private const float ReferenceWidth = 960f;
        private const float ReferenceHeight = 540f;

        private IsoGame _game;
        private IsoAssetLibrary _lib;
        private Font _font;
        private Canvas _canvas;
        private RectTransform _canvasRect;

        private RectTransform _hudRoot;
        private RectTransform _overlayRoot;
        private RectTransform _overlayContent;
        private Image _overlayDim;
        private RectTransform _contextRoot;
        private RectTransform _toastRoot;
        private Image _fadeImage;
        private Image _tintImage;
        private RectTransform _glowRoot;
        private RectTransform _snowRoot;

        // HUD widgets
        private Text _hudDayTime;
        private Text _hudWeather;
        private Text _hudVitals;
        private Text _hudLocation;
        private Text _hudObjective;
        private Text _hudPrompt;
        private GameObject _hudPromptRoot;
        private RectTransform _hudMoodleRoot;
        private readonly List<MoodleRow> _moodleRows = new List<MoodleRow>();
        private Text _hudControlHints;
        private GameObject _hudControlHintsRoot;
        private float _controlHintsTimer;
        private GameObject _hudButtonsRoot;

        // HUD moodles
        private sealed class MoodleRow
        {
            public GameObject Root;
            public Image Icon;
            public Text Text;
        }

        // Toast queue
        private sealed class ToastEntry
        {
            public GameObject Root;
            public CanvasGroup Group;
            public float Age;
            public const float Life = 3.4f;
        }
        private readonly List<ToastEntry> _toasts = new List<ToastEntry>();
        private const int MaxToasts = 2;

        // Ambient light sources
        private sealed class GlowSource
        {
            public RectTransform Rect;
            public Image Image;
            public IsoEntity Entity; // null for fixed lights
            public Vector2 WorldPosition;
            public float Height;
            public float Size;
            public Color Color;
            public float BaseAlpha;
            public bool HandLight;
        }
        private readonly List<GlowSource> _glowSources = new List<GlowSource>();
        private GlowSource _handGlow;

        // Snow
        private sealed class SnowFlake
        {
            public RectTransform Rect;
            public Image Image;
            public float X;
            public float Y;
            public float Speed;
            public float Drift;
            public float Phase;
        }
        private readonly List<SnowFlake> _snowFlakes = new List<SnowFlake>();

        // Context menu
        private GameObject _contextBackdrop;
        private RectTransform _contextPanel;
        private IsoEntity _contextEntity;

        private float _darkness;
        private IsoEntity _promptEntity;
        private IsoActionOption _promptAction;

        public bool ContextMenuOpen => _contextEntity != null;

        public void Initialize(IsoGame game, IsoAssetLibrary library)
        {
            _game = game;
            _lib = library;
            _font = Resources.Load<Font>("Fonts/ark-pixel-12px-proportional-zh_hans");
            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                Debug.LogWarning("[IsoUi] Ark Pixel font was not found; falling back to the built-in font.");
            }
            else if (_font.material != null && _font.material.mainTexture != null)
            {
                _font.material.mainTexture.filterMode = FilterMode.Point;
            }

            _canvas = gameObject.GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            if (gameObject.GetComponent<CanvasScaler>() == null) gameObject.AddComponent<CanvasScaler>();
            if (gameObject.GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = false;
            _canvasRect = gameObject.GetComponent<RectTransform>();
            if (_canvasRect == null) _canvasRect = gameObject.AddComponent<RectTransform>();

            var scaler = gameObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            // Sprites are imported at 1 pixel per unit for the UI; reference pixels per
            // unit must match so a 16px 9-slice border is 16 logical UI pixels, not 16 * 100.
            scaler.referencePixelsPerUnit = 1f;

            BuildLayers();
        }

        private void BuildLayers()
        {
            // 0. world tint
            var tintGo = new GameObject("WorldTint", typeof(RectTransform), typeof(Image));
            tintGo.transform.SetParent(transform, false);
            _tintImage = tintGo.GetComponent<Image>();
            _tintImage.color = new Color(0.01f, 0.025f, 0.06f, 0f);
            _tintImage.raycastTarget = false;
            Stretch(_tintImage.rectTransform);

            // 1. warm lights
            _glowRoot = CreateStretch("GlowLayer");

            // 2. snowfall
            _snowRoot = CreateStretch("SnowLayer");
            BuildSnow();

            // 3. HUD
            _hudRoot = CreateStretch("HudLayer");
            BuildHud();

            // 4. modal overlay
            _overlayRoot = CreateStretch("OverlayLayer");
            _overlayRoot.gameObject.SetActive(false);

            var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(Image));
            dimGo.transform.SetParent(_overlayRoot, false);
            _overlayDim = dimGo.GetComponent<Image>();
            _overlayDim.color = new Color(0.015f, 0.022f, 0.035f, 0.58f);
            _overlayDim.raycastTarget = true;
            Stretch(_overlayDim.rectTransform);

            _overlayContent = CreateStretch("OverlayContent", _overlayRoot);

            // 5. context menu (transient)
            _contextRoot = CreateStretch("ContextLayer");
            _contextRoot.gameObject.SetActive(false);

            // 6. toasts above overlays, below fades
            _toastRoot = CreateStretch("ToastLayer");

            // 7. sleep / transition fade
            var fadeGo = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            fadeGo.transform.SetParent(transform, false);
            _fadeImage = fadeGo.GetComponent<Image>();
            _fadeImage.color = Color.black;
            _fadeImage.raycastTarget = false;
            Stretch(_fadeImage.rectTransform);
            _fadeImage.transform.SetAsLastSibling();
        }

        private RectTransform CreateStretch(string name, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent != null ? parent : transform, false);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt);
            return rt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------ HUD

        private void BuildHud()
        {
            // Top-left time / weather / location plate.
            var topLeft = Img(_hudRoot, "TimePlate", "ui_hud_plate", sliced: true, raycast: false);
            Place(topLeft.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f), new Vector2(360f, 76f));
            var clk = Img(topLeft.transform, "ClockIcon", "icon_clock");
            Place(clk.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(20f, 20f));
            _hudDayTime = Txt(topLeft.transform, "DayTime", "第 1 天 · 06:30", 24, Bone, TextAnchor.MiddleLeft, shadow: true);
            Place(_hudDayTime.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(38f, -2f), new Vector2(300f, 28f));

            _hudVitals = Txt(topLeft.transform, "Vitals", "", 12, Amber, TextAnchor.MiddleLeft, shadow: true);
            Place(_hudVitals.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -32f), new Vector2(336f, 18f));

            var tempIco = Img(topLeft.transform, "TempIcon", "icon_temp");
            Place(tempIco.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 6f), new Vector2(18f, 18f));
            _hudWeather = Txt(topLeft.transform, "Weather", "", 12, Muted, TextAnchor.MiddleLeft, shadow: true);
            Place(_hudWeather.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(34f, 5f), new Vector2(314f, 18f));

            // Objective strip on paper, top centre.
            var objectivePaper = Img(_hudRoot, "ObjectivePaper", "ui_panel_paper", sliced: true, raycast: false);
            Place(objectivePaper.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(380f, 36f));
            var pin = Img(objectivePaper.transform, "Pin", "icon_journal");
            Place(pin.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(20f, 20f));
            _hudObjective = Txt(objectivePaper.transform, "Objective", "", 12, PaperInk, TextAnchor.MiddleLeft);
            PlaceStretch(_hudObjective.rectTransform, new Vector2(38f, 0f), new Vector2(-44f, 0f));

            // Top-right icon buttons.
            var buttons = new GameObject("HudButtons", typeof(RectTransform));
            buttons.transform.SetParent(_hudRoot, false);
            _hudButtonsRoot = buttons;
            var brt = buttons.GetComponent<RectTransform>();
            Place(brt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -12f), new Vector2(158f, 48f));
            AddIconButton(brt, "Bag", "icon_bag", 0f, 0f, () => _game.OpenInventory());
            AddIconButton(brt, "Map", "icon_map", 54f, 0f, () => _game.OpenMap());
            AddIconButton(brt, "Pause", "icon_gear", 108f, 0f, () => _game.OpenPauseFromPlaying());

            // Contextual condition "moodles" down the left edge.
            var moodleGo = new GameObject("Moodles", typeof(RectTransform));
            moodleGo.transform.SetParent(_hudRoot, false);
            _hudMoodleRoot = moodleGo.GetComponent<RectTransform>();
            Place(_hudMoodleRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -94f), new Vector2(200f, 220f));
            for (int i = 0; i < 6; i++)
            {
                var rowGo = new GameObject("Moodle_" + i, typeof(RectTransform));
                rowGo.transform.SetParent(_hudMoodleRoot, false);
                var rowRt = rowGo.GetComponent<RectTransform>();
                Place(rowRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -i * 36f), new Vector2(190f, 30f));
                var bg = Img(rowRt, "Bg", "ui_panel_inset", sliced: true, raycast: false);
                Stretch(bg.rectTransform);
                var icon = Img(rowRt, "Icon", "icon_cold");
                Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(20f, 20f));
                var text = Txt(rowRt, "Text", "", 12, Bone, TextAnchor.MiddleLeft);
                PlaceStretch(text.rectTransform, new Vector2(34f, 0f), new Vector2(-38f, 0f));
                _moodleRows.Add(new MoodleRow { Root = rowGo, Icon = icon, Text = text });
            }

            // Interaction prompt, bottom centre.
            _hudPromptRoot = new GameObject("Prompt", typeof(RectTransform), typeof(Image));
            _hudPromptRoot.transform.SetParent(_hudRoot, false);
            var prt = _hudPromptRoot.GetComponent<RectTransform>();
            Place(prt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(420f, 32f));
            var pimg = _hudPromptRoot.GetComponent<Image>();
            pimg.sprite = _lib.Ui("ui_panel_dark");
            pimg.type = Image.Type.Sliced;
            pimg.raycastTarget = false;
            _hudPrompt = Txt(_hudPromptRoot.transform, "Text", "", 12, Bone, TextAnchor.MiddleCenter, shadow: false);
            Stretch(_hudPrompt.rectTransform);
            _hudPromptRoot.SetActive(false);

            // First-run control hints, lower left; fade away on their own.
            _hudControlHintsRoot = new GameObject("ControlHints", typeof(RectTransform), typeof(Image));
            _hudControlHintsRoot.transform.SetParent(_hudRoot, false);
            var hrt = _hudControlHintsRoot.GetComponent<RectTransform>();
            Place(hrt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 12f), new Vector2(760f, 46f));
            var himg = _hudControlHintsRoot.GetComponent<Image>();
            himg.sprite = _lib.Ui("ui_panel_inset");
            himg.type = Image.Type.Sliced;
            himg.raycastTarget = false;
            _hudControlHints = Txt(_hudControlHintsRoot.transform, "Text",
                "WASD 移动 · 左键 点地/交互 · 右键 更多 · E 交互 · Shift 跑 · C 蹲 · X 挥斧\nTab 行囊 · M 地图 · J 手记 · B 制作 · Q 面具 · F 照明 · G 乞讨 · Esc 暂停",
                12, Muted, TextAnchor.MiddleLeft);
            Stretch(_hudControlHints.rectTransform);
            _hudControlHints.rectTransform.offsetMin = new Vector2(10f, 4f);
            _hudControlHints.rectTransform.offsetMax = new Vector2(-10f, -4f);
            _hudControlHintsRoot.SetActive(false);
        }

        private void AddIconButton(RectTransform parent, string name, string iconKey, float x, float y, Action onClick)
        {
            var bg = Img(parent, name, "ui_slot_idle", sliced: false, raycast: true);
            Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, y), new Vector2(48f, 48f));
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = _lib.Ui("ui_slot_hover"),
                pressedSprite = _lib.Ui("ui_slot_hover"),
                selectedSprite = _lib.Ui("ui_slot_selected"),
                disabledSprite = _lib.Ui("ui_slot_idle")
            };
            btn.onClick.AddListener(() => { _game.PlayUi("ui_click"); onClick?.Invoke(); });
            var icon = Img(bg.transform, "Icon", iconKey);
            Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
        }

        private void UpdateHud()
        {
            var session = _game.Session;
            if (session == null || _hudRoot == null || !_hudRoot.gameObject.activeSelf) return;

            var now = session.Clock.CurrentTime;
            _hudDayTime.text = $"第 {now.Day} 天 · {now.Hour:00}:{now.Minute:00}";

            var stage = session.Configs.GetWeatherStageForDay(now.Day);
            string weatherName = stage != null ? stage.DisplayName : "寒冬";
            _hudWeather.text = $"{session.Weather.Current.AmbientTempC:F0}℃ · {weatherName} · {session.World.GetLocationName(session.PlayerGridX, session.PlayerGridY)}";

            var thermal = session.Thermal.Current;
            var survival = session.Survival;
            _hudVitals.text = $"血{survival.Health:F0} 饥{survival.Hunger:F0} 温{thermal.BodyTempC:F1}℃ 志{survival.Sanity:F0} 力{survival.Stamina:F0} ¥{survival.CashYuan:F1}";
            _hudVitals.color = thermal.BodyTempC < 35f || survival.Health < survival.EffectiveMaxHealth * 0.35f || survival.Hunger < 25f ? Red : Amber;
            _hudObjective.text = session.GetObjectiveText();

            // Moodles only appear when something is actually wrong; the most dangerous
            // state is always near the top so the player can read the run without opening
            // the inventory.
            var items = new List<(string icon, string text, Color color)>();
            if (thermal.BodyTempC < 36.3f)
                items.Add(("icon_cold", $"{(thermal.Stage >= HypothermiaStage.HypothermiaI ? "失温" : "发冷")} · 体温 {thermal.BodyTempC:F1}℃", thermal.BodyTempC < 35f ? Red : Amber));
            if (thermal.CoatWetness > 0.55f)
                items.Add(("icon_weather_rain", $"大衣湿透 · {thermal.CoatWetness * 100f:F0}%", thermal.CoatWetness > 0.75f ? Red : Amber));
            if (survival.Hunger < 85f)
                items.Add(("icon_hunger", $"饥饿 · {survival.Hunger:F0}", survival.Hunger < 35f ? Red : Amber));
            if (survival.Stamina < 32f)
                items.Add(("icon_stamina", $"脱力 · {survival.Stamina:F0}", Amber));
            if (survival.Health < survival.EffectiveMaxHealth * 0.6f)
                items.Add(("icon_health", $"受伤 · {survival.Health:F0}/{survival.EffectiveMaxHealth:F0}", Red));
            if (survival.Sanity < 40f)
                items.Add(("icon_sanity", $"恍惚 · {survival.Sanity:F0}%", Amber));
            for (int i = 0; i < survival.Illnesses.Count; i++)
            {
                var ill = survival.Illnesses[i];
                string name = ill.Type switch
                {
                    IllnessType.Frostbite => "冻疮",
                    IllnessType.Gastroenteritis => "急性肠胃炎",
                    IllnessType.Laceration => "裂伤",
                    IllnessType.Fever => "高烧",
                    _ => "病痛"
                };
                items.Add(("icon_health", $"{name} · 需对症用药", Red));
            }
            if (session.IsOverweight)
                items.Add(("icon_bag", $"超重 · {session.Inventory.GetTotalWeightKg():F1}/{session.Inventory.MaxCarryWeightKg:F0}kg", Red));
            if (survival.IsIndoorsDarkness && !survival.LightActive)
                items.Add(("icon_light", "黑暗 · 精神流失", Amber));
            if (survival.LightActive)
                items.Add(("icon_light", $"照明 {session.GetLightSourceName()} · {survival.LightFuelMinutes:F0}分", survival.LightFuelMinutes < 10f ? Red : Amber));
            if (survival.IsBegging)
                items.Add(("icon_sanity", $"乞讨中 · {survival.ContinuousBeggingMinutes}分", Amber));
            if (thermal.IsWearingMask)
                items.Add(("icon_mask", "面具：戴着", Muted));

            for (int i = 0; i < _moodleRows.Count; i++)
            {
                var row = _moodleRows[i];
                bool show = i < items.Count && i < 6;
                row.Root.SetActive(show);
                if (!show) continue;
                row.Icon.sprite = _lib.Ui(items[i].icon);
                row.Icon.color = items[i].color;
                row.Text.text = items[i].text;
                row.Text.color = items[i].color;
            }

            // Prompt for the hovered world target. It's deliberately hidden while any
            // overlay or context menu owns the pointer.
            bool canPrompt = _game.Screen == IsoScreen.Playing && _game.PlayerController != null;
            IsoEntity hovered = canPrompt ? _game.PlayerController.HoveredEntity : null;
            if (hovered != null)
            {
                var action = _game.Session.GetDefaultAction(hovered);
                if (action != null)
                {
                    string actionText = action.Enabled ? action.Label : $"{action.Label}（{action.DisabledReason}）";
                    _hudPrompt.text = $"左键  {actionText}     右键  更多";
                    _hudPrompt.color = action.Enabled ? Bone : Muted;
                    _hudPromptRoot.SetActive(true);
                }
                else
                {
                    _hudPromptRoot.SetActive(false);
                }
            }
            else
            {
                _hudPromptRoot.SetActive(false);
            }

            if (_hudControlHintsRoot.activeSelf)
            {
                _controlHintsTimer -= Time.unscaledDeltaTime;
                if (_controlHintsTimer <= 0f)
                {
                    _hudControlHintsRoot.SetActive(false);
                }
            }
        }

        // ------------------------------------------------------------------ ambient light / snow

        public void OnSessionBound(IsoGameSession session, bool title)
        {
            ClearToasts();
            BuildGlowSources(session);
            _darkness = 0f;
            _hudControlHintsRoot.SetActive(false);
            _hudPromptRoot.SetActive(false);
            UpdateAmbient(0f);
        }

        private void ClearToasts()
        {
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                if (_toasts[i].Root != null) Destroy(_toasts[i].Root);
            }
            _toasts.Clear();
        }

        private void BuildGlowSources(IsoGameSession session)
        {
            if (_glowRoot == null) return;
            for (int i = _glowRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(_glowRoot.GetChild(i).gameObject);
            }
            _glowSources.Clear();
            _handGlow = null;
            if (session == null) return;

            // Stoves, streetlamps and store signage emit dynamic warm light pools.
            foreach (var entity in session.World.Entities)
            {
                if (entity.Removed) continue;
                if (entity.Stove != null)
                {
                    AddGlow(session, entity, null, 0.95f, 180f, new Color(1f, 0.61f, 0.28f, 1f), 0.7f);
                }
                else if (entity.ArtKey == "prop_streetlamp")
                {
                    AddGlow(session, null, new Vector2(entity.X, entity.Y), 1.8f, 150f, new Color(1f, 0.72f, 0.40f, 1f), 0.36f);
                }
                else if (entity.Id == "store_sign")
                {
                    AddGlow(session, null, new Vector2(entity.X, entity.Y + 0.5f), 0.35f, 200f, new Color(1f, 0.70f, 0.36f, 1f), 0.45f);
                }
            }

            // The hand light is a small, always-available pool around the player.
            _handGlow = AddGlow(session, null, Vector2.zero, 0.7f, 260f, new Color(1f, 0.83f, 0.58f, 1f), 0.45f, handLight: true);
        }

        private GlowSource AddGlow(IsoGameSession session, IsoEntity entity, Vector2? fixedWorld, float height, float size, Color color, float baseAlpha, bool handLight = false)
        {
            var go = new GameObject("Glow", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_glowRoot, false);
            var img = go.GetComponent<Image>();
            img.sprite = _lib.World("fx_glow");
            img.raycastTarget = false;
            img.color = new Color(color.r, color.g, color.b, 0f);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            var src = new GlowSource
            {
                Rect = rt,
                Image = img,
                Entity = entity,
                WorldPosition = fixedWorld ?? Vector2.zero,
                Height = height,
                Size = size,
                Color = color,
                BaseAlpha = baseAlpha,
                HandLight = handLight
            };
            _glowSources.Add(src);
            return src;
        }

        private void BuildSnow()
        {
            var sprite = _lib.World("fx_snowflake");
            for (int i = 0; i < 74; i++)
            {
                var go = new GameObject("Snow_" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_snowRoot, false);
                var img = go.GetComponent<Image>();
                img.sprite = sprite;
                img.raycastTarget = false;
                img.color = new Color(0.92f, 0.96f, 1f, 0.75f);
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(4f, 4f);
                var flake = new SnowFlake
                {
                    Rect = rt,
                    Image = img,
                    X = UnityEngine.Random.Range(0f, ReferenceWidth),
                    Y = UnityEngine.Random.Range(0f, ReferenceHeight),
                    Speed = UnityEngine.Random.Range(26f, 58f),
                    Drift = UnityEngine.Random.Range(-16f, -6f),
                    Phase = UnityEngine.Random.Range(0f, 6.28f)
                };
                _snowFlakes.Add(flake);
            }
        }

        private void UpdateAmbient(float dt)
        {
            var session = _game?.Session;
            if (session == null) return;

            var stage = session.Configs.GetWeatherStageForDay(session.Clock.Day);
            int minute = session.Clock.MinuteOfDay;
            float darkness;
            if (stage == null)
            {
                darkness = session.Weather.Current.IsDaylight ? 0f : 0.52f;
            }
            else
            {
                float sunrise = stage.SunriseMinutes;
                float sunset = stage.SunsetMinutes;
                if (minute < sunrise - 25f || minute > sunset + 35f) darkness = 0.52f;
                else if (minute < sunrise) darkness = Mathf.Lerp(0.52f, 0f, Mathf.InverseLerp(sunrise - 25f, sunrise, minute));
                else if (minute > sunset) darkness = Mathf.Lerp(0f, 0.52f, Mathf.InverseLerp(sunset, sunset + 35f, minute));
                else darkness = 0f;
            }
            _darkness = darkness;
            _tintImage.color = new Color(0.012f, 0.03f, 0.07f, darkness);

            var cam = _game.MainCamera;
            if (cam == null) return;
            var building = session.World.GetBuildingAt(session.PlayerGridX, session.PlayerGridY);
            var area = session.World.GetAreaAt(session.PlayerGridX, session.PlayerGridY);
            bool sheltered = building != null || (area != null && area.IsUnderpass);

            Vector3 camPos = cam.transform.position;
            float cullX = cam.orthographicSize * cam.aspect + 10f;
            float cullY = cam.orthographicSize + 10f;
            for (int i = 0; i < _glowSources.Count; i++)
            {
                var src = _glowSources[i];
                Vector2 world;
                float alpha;
                if (src.HandLight)
                {
                    world = IsoMath.GridToWorld(session.PlayerGridX, session.PlayerGridY) + new Vector2(0f, src.Height);
                    alpha = _game.HandLightOn ? src.BaseAlpha * 0.9f : 0f;
                }
                else if (src.Entity != null)
                {
                    if (src.Entity.Removed) { src.Image.color = new Color(1f, 1f, 1f, 0f); continue; }
                    world = IsoMath.GridToWorld(src.Entity.X, src.Entity.Y) + new Vector2(0f, src.Height);
                    bool lit = src.Entity.Stove != null && src.Entity.Stove.IsLit;
                    alpha = lit ? src.BaseAlpha * (0.45f + darkness * 0.85f) : 0f;
                }
                else
                {
                    world = IsoMath.GridToWorld(src.WorldPosition.x, src.WorldPosition.y) + new Vector2(0f, src.Height);
                    alpha = src.BaseAlpha * (0.12f + darkness * 0.95f);
                }

                if (alpha <= 0.005f || Mathf.Abs(world.x - camPos.x) > cullX || Mathf.Abs(world.y - camPos.y) > cullY)
                {
                    if (src.Image.gameObject.activeSelf) src.Image.gameObject.SetActive(false);
                    continue;
                }
                if (!src.Image.gameObject.activeSelf) src.Image.gameObject.SetActive(true);

                Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, new Vector3(world.x, world.y, 0f));
                Vector2 local;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_glowRoot, screen, null, out local))
                {
                    src.Rect.anchoredPosition = local;
                }
                float flicker = 1f;
                if (src.Entity != null || src.HandLight)
                {
                    flicker = 0.9f + 0.1f * Mathf.Sin(Time.unscaledTime * 8.5f + i * 1.7f);
                }
                src.Image.color = new Color(src.Color.r, src.Color.g, src.Color.b, Mathf.Clamp01(alpha * flicker));
            }

            // Snow: fewer flakes indoors. The flakes live in UI space so the overlay tint
            // cannot swallow them.
            float snow = session.Weather.Current.SnowAmount;
            float indoorFactor = building != null ? 0.15f : (area != null && area.IsUnderpass ? 0.35f : 1f);
            int visible = Mathf.Clamp(Mathf.RoundToInt(10f + snow * 64f), 8, _snowFlakes.Count);
            float alphaSnow = (0.35f + snow * 0.5f) * (0.4f + 0.6f * indoorFactor);
            for (int i = 0; i < _snowFlakes.Count; i++)
            {
                var f = _snowFlakes[i];
                bool show = i < visible;
                f.Image.gameObject.SetActive(show);
                if (!show) continue;
                f.Y -= f.Speed * dt * (0.55f + snow * 0.55f);
                f.X += (f.Drift + Mathf.Sin(Time.unscaledTime * 1.3f + f.Phase) * 8f) * dt;
                if (f.Y < -8f)
                {
                    f.Y = ReferenceHeight + 8f;
                    f.X = UnityEngine.Random.Range(0f, ReferenceWidth);
                }
                if (f.X < -8f) f.X = ReferenceWidth + 8f;
                if (f.X > ReferenceWidth + 8f) f.X = -8f;
                f.Rect.anchoredPosition = new Vector2(f.X, f.Y);
                var c = f.Image.color;
                c.a = alphaSnow;
                f.Image.color = c;
            }
        }

        // ------------------------------------------------------------------ toasts

        public void PushToast(string message, bool warning)
        {
            if (string.IsNullOrEmpty(message) || _toastRoot == null) return;
            bool overlay = _overlayRoot != null && _overlayRoot.gameObject.activeSelf;
            int maxVisible = overlay ? 1 : MaxToasts;
            while (_toasts.Count >= maxVisible)
            {
                RemoveToast(_toasts[0]);
            }

            var go = new GameObject("Toast", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(_toastRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(460f, 24f);
            rt.anchoredPosition = new Vector2(0f, CurrentToastTop() - _toasts.Count * 26f);
            var img = go.GetComponent<Image>();
            img.sprite = _lib.Ui("ui_panel_inset");
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            var text = Txt(go.transform, "Text", message, 12, warning ? new Color(1f, 0.72f, 0.62f, 1f) : Bone, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(12f, 0f);
            text.rectTransform.offsetMax = new Vector2(-12f, 0f);
            _toasts.Add(new ToastEntry { Root = go, Group = go.GetComponent<CanvasGroup>(), Age = 0f });
            RepositionToasts();
        }

        private void RemoveToast(ToastEntry entry)
        {
            _toasts.Remove(entry);
            if (entry.Root != null) Destroy(entry.Root);
        }

        private float CurrentToastTop()
        {
            // While playing, keep toasts beneath the paper objective strip; while a
            // full-screen overlay is open, keep a clean gap above the >=38px top border.
            bool overlay = _overlayRoot != null && _overlayRoot.gameObject.activeSelf;
            return overlay ? -6f : -50f;
        }

        private void RepositionToasts()
        {
            bool overlay = _overlayRoot != null && _overlayRoot.gameObject.activeSelf;
            if (overlay)
            {
                while (_toasts.Count > 1) RemoveToast(_toasts[0]);
            }
            float top = CurrentToastTop();
            for (int i = 0; i < _toasts.Count; i++)
            {
                if (_toasts[i].Root != null)
                {
                    _toasts[i].Root.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, top - i * 26f);
                }
            }
        }

        private void UpdateToasts(float dt)
        {
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                var t = _toasts[i];
                t.Age += dt;
                if (t.Age >= ToastEntry.Life)
                {
                    RemoveToast(t);
                    continue;
                }
                float fade = t.Age > ToastEntry.Life - 0.65f ? (ToastEntry.Life - t.Age) / 0.65f : 1f;
                t.Group.alpha = Mathf.Clamp01(fade);
            }
        }

        // ------------------------------------------------------------------ context menu

        public void ShowContextMenu(IsoEntity entity)
        {
            if (entity == null || entity.Removed) return;
            CloseContextMenu();
            _contextEntity = entity;
            _contextRoot.gameObject.SetActive(true);

            for (int i = _contextRoot.childCount - 1; i >= 0; i--) Destroy(_contextRoot.GetChild(i).gameObject);

            var backdropGo = new GameObject("Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            backdropGo.transform.SetParent(_contextRoot, false);
            Stretch(backdropGo.GetComponent<RectTransform>());
            var backdrop = backdropGo.GetComponent<Image>();
            backdrop.color = new Color(0f, 0f, 0f, 0f);
            backdrop.raycastTarget = true;
            var b = backdropGo.GetComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { _game.PlayUi("ui_close"); CloseContextMenu(); });
            _contextBackdrop = backdropGo;

            var actions = _game.Session.GetActions(entity);
            float height = 16f + 24f + actions.Count * 28f + 10f;
            var panel = Img(_contextRoot, "ContextPanel", "ui_panel_dark", sliced: true, raycast: true);
            _contextPanel = panel.rectTransform;
            _contextPanel.anchorMin = _contextPanel.anchorMax = new Vector2(0.5f, 0.5f);
            _contextPanel.pivot = new Vector2(0f, 0f);
            _contextPanel.sizeDelta = new Vector2(210f, height);
            _contextPanel.SetAsLastSibling();

            var title = Txt(_contextPanel, "Title", entity.DisplayName, 12, AmberBright, TextAnchor.MiddleLeft, shadow: true);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -6f), new Vector2(186f, 22f));

            for (int i = 0; i < actions.Count; i++)
            {
                var action = actions[i];
                var rowImg = Img(_contextPanel, "Action_" + action.Id, "ui_button_idle", sliced: true, raycast: true);
                Place(rowImg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -32f - i * 28f), new Vector2(194f, 26f));
                var rowBtn = rowImg.gameObject.AddComponent<Button>();
                rowBtn.targetGraphic = rowImg;
                rowBtn.transition = Selectable.Transition.SpriteSwap;
                rowBtn.spriteState = new SpriteState
                {
                    highlightedSprite = _lib.Ui("ui_button_hover"),
                    pressedSprite = _lib.Ui("ui_button_pressed"),
                    selectedSprite = _lib.Ui("ui_button_idle"),
                    disabledSprite = _lib.Ui("ui_button_disabled")
                };
                rowBtn.interactable = action.Enabled;
                var captured = action;
                rowBtn.onClick.AddListener(() =>
                {
                    _game.PlayUi("ui_click");
                    CloseContextMenu();
                    _game.PlayerController?.RequestAction(entity, captured);
                });
                string label = (action.IsDefault ? "· " : "  ") + action.Label;
                var rowText = Txt(rowImg.transform, "Label", label, 12, action.Enabled ? Bone : new Color(0.55f, 0.58f, 0.60f, 0.75f), TextAnchor.MiddleLeft);
                Stretch(rowText.rectTransform);
                rowText.rectTransform.offsetMin = new Vector2(10f, 0f);
                rowText.rectTransform.offsetMax = new Vector2(-8f, 0f);
            }

            var hint = Txt(_contextPanel, "Hint", "Esc 关闭", 12, Muted, TextAnchor.MiddleRight);
            Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(8f, 6f), new Vector2(194f, 16f));

            // Position at the pointer, clamped inside the logical canvas.
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, Mouse.current.position.ReadValue(), null, out local))
            {
                float halfW = ReferenceWidth * 0.5f;
                float halfH = ReferenceHeight * 0.5f;
                float x = Mathf.Clamp(local.x + 8f, -halfW + 6f, halfW - 216f);
                float y = Mathf.Clamp(local.y - 8f, -halfH + 6f, halfH - height - 6f);
                _contextPanel.anchoredPosition = new Vector2(x, y);
            }
        }

        public void CloseContextMenu()
        {
            _contextEntity = null;
            if (_contextRoot != null) _contextRoot.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ frame tick

        public void Tick(float dt)
        {
            if (_game == null) return;
            UpdateAmbient(Time.unscaledDeltaTime);
            UpdateToasts(Time.unscaledDeltaTime);
            UpdateHud();
        }

        public void SetFade(float alpha)
        {
            if (_fadeImage == null) return;
            var c = _fadeImage.color;
            c.a = Mathf.Clamp01(alpha);
            _fadeImage.color = c;
            _fadeImage.raycastTarget = alpha > 0.01f;
        }

        public void SetHudVisible(bool visible)
        {
            if (_hudRoot != null) _hudRoot.gameObject.SetActive(visible);
        }

        public void ShowControlHints(float seconds)
        {
            _controlHintsTimer = seconds;
            if (_hudControlHintsRoot != null) _hudControlHintsRoot.SetActive(seconds > 0f);
        }
    }
}

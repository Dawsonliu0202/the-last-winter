using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Simulation;
using ConcreteWinter.Iso.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Iso.Presentation
{
    public sealed partial class IsoUi
    {
        private enum OverlayKind
        {
            None,
            Title,
            Pause,
            Settings,
            Inventory,
            Container,
            Map,
            RestPicker,
            ItemPicker,
            Dialogue,
            Death
        }

        private OverlayKind _overlayKind;
        private IsoEntity _inventoryContainer;
        private bool _selectedInContainer;
        private int _inventorySelectedIndex = -1;
        private Texture2D _mapTexture;
        private IsoEntity _dialogueNpc;
        private int _dialogueIndex;
        private List<string> _dialogueLines = new List<string>();

        // ------------------------------------------------------------------ shared widgets

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;
        }

        private static void PlaceStretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private Image Img(Transform parent, string name, string spriteKey, bool sliced = false, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _lib.Ui(spriteKey);
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = raycast;
            if (spriteKey != null && (spriteKey.StartsWith("icon_", StringComparison.Ordinal) || spriteKey.StartsWith("portrait_", StringComparison.Ordinal)))
            {
                img.preserveAspect = true;
            }
            return img;
        }

        private Image Panel(Transform parent, string name, string spriteKey, float x, float y, float w, float h, bool raycast = false)
        {
            var img = Img(parent, name, spriteKey, sliced: true, raycast: raycast);
            Place(img.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h));
            return img;
        }

        private Text Txt(Transform parent, string name, string content, int size, Color color, TextAnchor align, bool shadow = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font;
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f;
            if (shadow)
            {
                var s = go.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.8f);
                s.effectDistance = new Vector2(1f, -1f);
                s.useGraphicAlpha = true;
            }
            return t;
        }

        private Text TxtAt(Transform parent, string name, string content, int size, Color color, TextAnchor align, float x, float y, float w, float h, bool shadow = false)
        {
            var t = Txt(parent, name, content, size, color, align, shadow);
            Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h));
            return t;
        }

        private Button Btn(Transform parent, string name, string label, float x, float y, float w, float h, Action onClick,
            int fontSize = 12, bool enabled = true, Color? labelColor = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var bg = Img(parent, name, "ui_button_idle", sliced: true, raycast: true);
            Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h));
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = _lib.Ui("ui_button_hover"),
                pressedSprite = _lib.Ui("ui_button_pressed"),
                selectedSprite = _lib.Ui("ui_button_idle"),
                disabledSprite = _lib.Ui("ui_button_disabled")
            };
            btn.interactable = enabled;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null)
            {
                btn.onClick.AddListener(() =>
                {
                    _game.PlayUi("ui_click");
                    onClick();
                });
            }

            var txt = Txt(bg.transform, "Label", label, fontSize, labelColor ?? (enabled ? Bone : new Color(0.55f, 0.58f, 0.60f, 0.72f)), align);
            Stretch(txt.rectTransform);
            txt.rectTransform.offsetMin = new Vector2(8f, 2f);
            txt.rectTransform.offsetMax = new Vector2(-8f, -2f);
            return btn;
        }

        private Button RowButton(Transform parent, string name, float x, float y, float w, float h, Action onClick, bool enabled = true)
        {
            var bg = Img(parent, name, "ui_button_idle", sliced: true, raycast: true);
            Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h));
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = _lib.Ui("ui_button_hover"),
                pressedSprite = _lib.Ui("ui_button_pressed"),
                selectedSprite = _lib.Ui("ui_button_idle"),
                disabledSprite = _lib.Ui("ui_button_disabled")
            };
            btn.interactable = enabled;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null)
            {
                btn.onClick.AddListener(() =>
                {
                    _game.PlayUi("ui_click");
                    onClick();
                });
            }
            return btn;
        }

        private void BeginOverlay(float dimAlpha, bool showHud)
        {
            CloseContextMenu();
            _overlayRoot.gameObject.SetActive(true);
            _overlayDim.color = new Color(0.015f, 0.022f, 0.035f, dimAlpha);
            SetHudVisible(showHud);
            ClearOverlay();
            RepositionToasts();
        }

        private void ClearOverlay()
        {
            if (_overlayContent == null) return;
            for (int i = _overlayContent.childCount - 1; i >= 0; i--)
            {
                Destroy(_overlayContent.GetChild(i).gameObject);
            }
        }

        private void CloseOverlay()
        {
            _overlayKind = OverlayKind.None;
            if (_overlayRoot != null) _overlayRoot.gameObject.SetActive(false);
            ClearOverlay();
            RepositionToasts();
        }

        // ------------------------------------------------------------------ show methods

        public void ShowTitle()
        {
            _overlayKind = OverlayKind.Title;
            BeginOverlay(0.2f, false);
            BuildTitle();
        }

        public void ShowGameplay(bool showHints)
        {
            CloseOverlay();
            SetHudVisible(true);
            _hudPromptRoot.SetActive(false);
            if (showHints) ShowControlHints(15f);
            else if (_hudControlHintsRoot != null) _hudControlHintsRoot.SetActive(false);
        }

        public void ShowPause()
        {
            _overlayKind = OverlayKind.Pause;
            BeginOverlay(0.58f, false);
            BuildPause();
        }

        public void ShowSettings(bool fromTitle)
        {
            _overlayKind = OverlayKind.Settings;
            BeginOverlay(0.64f, false);
            BuildSettings();
        }

        public void ShowInventory(IsoEntity container)
        {
            _inventoryContainer = container;
            _selectedInContainer = false;
            _inventorySelectedIndex = -1;
            _overlayKind = container != null ? OverlayKind.Container : OverlayKind.Inventory;
            BeginOverlay(0.66f, false);
            BuildInventoryScreen();
        }

        public void RefreshInventoryScreen()
        {
            if (_overlayKind != OverlayKind.Inventory && _overlayKind != OverlayKind.Container) return;
            ClearOverlay();
            BuildInventoryScreen();
        }

        public void ShowMap()
        {
            _overlayKind = OverlayKind.Map;
            BeginOverlay(0.62f, false);
            BuildMapScreen();
        }

        public void ShowRestPicker(IsoEntity bed)
        {
            _overlayKind = OverlayKind.RestPicker;
            BeginOverlay(0.62f, false);
            BuildRestPicker(bed);
        }

        public void ShowItemPicker(IsoEntity source, IsoGame.PickerMode mode)
        {
            _overlayKind = OverlayKind.ItemPicker;
            BeginOverlay(0.58f, false);
            BuildItemPicker(source, mode);
        }

        public void ShowDialogue(IsoEntity npc)
        {
            _overlayKind = OverlayKind.Dialogue;
            _dialogueNpc = npc;
            _dialogueIndex = 0;
            _dialogueLines = new List<string>();
            if (npc?.Npc?.Lines != null) _dialogueLines.AddRange(npc.Npc.Lines);
            if (npc?.Dog?.Lines != null) _dialogueLines.AddRange(npc.Dog.Lines);
            if (_dialogueLines.Count == 0) _dialogueLines.Add("……");
            BeginOverlay(0.32f, false);
            BuildDialogue();
        }

        public void AdvanceDialogue()
        {
            if (_overlayKind != OverlayKind.Dialogue) return;
            _dialogueIndex++;
            if (_dialogueIndex >= _dialogueLines.Count)
            {
                _game.ResumeGame();
                return;
            }
            ClearOverlay();
            BuildDialogue();
        }

        public void ShowDeath()
        {
            _overlayKind = OverlayKind.Death;
            BeginOverlay(0.82f, false);
            BuildDeath();
        }

        public void RefreshAfterItemsChanged()
        {
            if (_overlayKind == OverlayKind.Inventory || _overlayKind == OverlayKind.Container) RefreshInventoryScreen();
        }

        public void ResetInventorySelection()
        {
            _inventorySelectedIndex = -1;
            _selectedInContainer = false;
        }

        // ------------------------------------------------------------------ title screen

        private void BuildTitle()
        {
            var panel = Panel(_overlayContent, "TitlePanel", "ui_panel_dark", 26f, 24f, 430f, 492f);
            panel.color = new Color(1f, 1f, 1f, 0.96f);

            var logo = Img(panel.transform, "Logo", "logo_concrete_winter", false, false);
            Place(logo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -12f), new Vector2(394f, 148f));
            TxtAt(panel.transform, "Tagline", "第一夜 · 桥洞街", 12, Amber, TextAnchor.MiddleLeft, 28f, 162f, 360f, 20f);
            TxtAt(panel.transform, "Quote", "“风雪落下来之前，先点着火。”", 12, Muted, TextAnchor.MiddleLeft, 28f, 184f, 370f, 20f);

            Btn(panel.transform, "StartNew", "开始新的夜晚", 28f, 230f, 374f, 44f, () => _game.StartNewGame(), 24, true, AmberBright);
            Btn(panel.transform, "Settings", "设置", 28f, 286f, 374f, 40f, () => _game.OpenSettingsFromTitle(), 24);
            Btn(panel.transform, "Quit", "离开灰港", 28f, 338f, 374f, 40f, () => _game.QuitGame(), 24, true, Muted);

            TxtAt(panel.transform, "Controls", "WASD 移动  ·  左键 点地 / 交互  ·  右键 更多动作", 12, Muted, TextAnchor.MiddleLeft, 28f, 414f, 380f, 18f);
            TxtAt(panel.transform, "Controls2", "Tab 行囊  ·  M 地图  ·  F 照明  ·  Esc 暂停", 12, Muted, TextAnchor.MiddleLeft, 28f, 434f, 380f, 18f);
            TxtAt(panel.transform, "Footer", "桥洞街 · 垂直切片", 12, new Color(0.66f, 0.72f, 0.74f, 0.8f), TextAnchor.MiddleLeft, 28f, 462f, 380f, 18f);
        }

        // ------------------------------------------------------------------ pause & settings

        private void BuildPause()
        {
            var session = _game.Session;
            var panel = Panel(_overlayContent, "PausePanel", "ui_panel_dark", 250f, 92f, 460f, 348f);
            TxtAt(panel.transform, "Title", "停火", 24, AmberBright, TextAnchor.MiddleLeft, 28f, 16f, 360f, 34f);
            string where = session != null ? $"{session.World.GetLocationName(session.PlayerGridX, session.PlayerGridY)} · 第 {session.Clock.Day} 天 {session.Clock.CurrentTime.Hour:00}:{session.Clock.CurrentTime.Minute:00}" : "";
            TxtAt(panel.transform, "Where", where, 12, Muted, TextAnchor.MiddleLeft, 28f, 50f, 404f, 20f);
            TxtAt(panel.transform, "Paused", "时间停在这里。", 12, Muted, TextAnchor.MiddleRight, 250f, 50f, 180f, 20f);

            Btn(panel.transform, "Resume", "继续求生", 28f, 78f, 404f, 42f, () => _game.ResumeGame(), 24, true, AmberBright);
            Btn(panel.transform, "Settings", "设置", 28f, 128f, 404f, 40f, () => _game.OpenSettingsFromPause(), 24);
            Btn(panel.transform, "Title", "返回标题（不保存）", 28f, 176f, 404f, 40f, () => _game.ReturnToTitle(), 24);
            Btn(panel.transform, "Quit", "离开灰港", 28f, 224f, 404f, 40f, () => _game.QuitGame(), 24, true, Muted);
            TxtAt(panel.transform, "Hint", "Esc 继续  ·  Tab 行囊  ·  M 地图", 12, new Color(0.66f, 0.72f, 0.74f, 0.8f), TextAnchor.MiddleLeft, 28f, 286f, 380f, 20f);
        }

        private void BuildSettings()
        {
            var panel = Panel(_overlayContent, "SettingsPanel", "ui_panel_dark", 180f, 88f, 600f, 412f);
            TxtAt(panel.transform, "Title", "设置", 24, AmberBright, TextAnchor.MiddleLeft, 28f, 14f, 300f, 34f);
            Btn(panel.transform, "Close", "关闭", 482f, 16f, 90f, 30f, () => _game.CloseSettings(), 12);

            TxtAt(panel.transform, "AudioLabel", "主音量", 12, Bone, TextAnchor.MiddleLeft, 32f, 64f, 100f, 20f);
            Text valueText = null;
            var slider = MakeSlider(panel.transform, 140f, 66f, 300f, _game.Audio.MasterVolume, v =>
            {
                _game.Audio.MasterVolume = v;
                if (valueText != null) valueText.text = $"{Mathf.RoundToInt(v * 100f)}%";
            });
            valueText = TxtAt(panel.transform, "AudioValue", $"{Mathf.RoundToInt(_game.Audio.MasterVolume * 100f)}%", 12, Amber, TextAnchor.MiddleRight, 452f, 66f, 100f, 20f);

            TxtAt(panel.transform, "DisplayLabel", "显示模式", 12, Bone, TextAnchor.MiddleLeft, 32f, 104f, 100f, 20f);
            Text displayText = null;
            var displayBtn = Btn(panel.transform, "Fullscreen", Screen.fullScreen ? "全屏 · 点击切换为窗口" : "窗口 · 点击切换为全屏", 140f, 100f, 300f, 30f, () =>
            {
                Screen.fullScreen = !Screen.fullScreen;
                if (displayText != null) displayText.text = Screen.fullScreen ? "全屏 · 点击切换为窗口" : "窗口 · 点击切换为全屏";
            }, 12);
            displayText = displayBtn.GetComponentInChildren<Text>();

            Panel(panel.transform, "Divider", "ui_divider", 28f, 148f, 544f, 8f);

            TxtAt(panel.transform, "ControlsTitle", "操作", 24, AmberBright, TextAnchor.MiddleLeft, 28f, 168f, 300f, 34f);
            string controls =
                "移动  WASD / 方向键          点地移动  鼠标左键\n" +
                "交互  鼠标左键 / E             更多动作  鼠标右键\n" +
                "行囊  Tab                      地图  M\n" +
                "照明  F                        暂停  Esc";
            TxtAt(panel.transform, "Controls", controls, 12, Bone, TextAnchor.UpperLeft, 32f, 210f, 540f, 120f);

            Btn(panel.transform, "Back", "返回", 220f, 354f, 160f, 38f, () => _game.CloseSettings(), 24, true, AmberBright);
        }

        private Slider MakeSlider(Transform parent, float x, float y, float width, float value, Action<float> onChanged)
        {
            var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Place(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -(y - 4f)), new Vector2(width, 20f));

            var bg = Img(go.transform, "Track", "ui_bar_track", true);
            bg.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.65f);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            var fillAreaGo = new GameObject("FillArea", typeof(RectTransform), typeof(Image));
            fillAreaGo.transform.SetParent(go.transform, false);
            var fillArea = fillAreaGo.GetComponent<RectTransform>();
            fillArea.anchorMin = new Vector2(0f, 0.35f);
            fillArea.anchorMax = new Vector2(1f, 0.65f);
            fillArea.offsetMin = new Vector2(4f, 0f);
            fillArea.offsetMax = new Vector2(-4f, 0f);
            fillAreaGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var fill = Img(fillAreaGo.transform, "Fill", "ui_bar_fill", true);
            fill.color = Amber;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            var handleAreaGo = new GameObject("HandleArea", typeof(RectTransform));
            handleAreaGo.transform.SetParent(go.transform, false);
            var handleArea = handleAreaGo.GetComponent<RectTransform>();
            handleArea.anchorMin = new Vector2(0f, 0f);
            handleArea.anchorMax = new Vector2(1f, 1f);
            handleArea.offsetMin = new Vector2(8f, 0f);
            handleArea.offsetMax = new Vector2(-8f, 0f);
            var handle = Img(handleAreaGo.transform, "Handle", "ui_keycap", true);
            handle.color = AmberBright;
            handle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            handle.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            handle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            handle.rectTransform.sizeDelta = new Vector2(18f, 24f);
            handle.rectTransform.anchoredPosition = Vector2.zero;

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = Mathf.Clamp01(value);
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));
            return slider;
        }

        // ------------------------------------------------------------------ inventory / container

        private void BuildInventoryScreen()
        {
            var session = _game.Session;
            bool hasContainer = _inventoryContainer != null;
            var panel = Panel(_overlayContent, "InventoryPanel", "ui_panel_dark", 30f, 72f, 900f, 458f);
            TxtAt(panel.transform, "Title", hasContainer ? "翻找与行囊" : "行囊与状态", 24, AmberBright, TextAnchor.MiddleLeft, 22f, 12f, 400f, 34f);
            Btn(panel.transform, "Close", "关闭 Tab", 800f, 14f, 82f, 30f, () => _game.ResumeGame(), 12);

            // LEFT COLUMN
            if (hasContainer)
            {
                string name = _inventoryContainer.DisplayName;
                TxtAt(panel.transform, "ContainerTitle", $"容器 · {name}", 12, Amber, TextAnchor.MiddleLeft, 26f, 58f, 240f, 20f);
                BuildSlotGrid(panel.transform, 24f, 84f, ToStacks(_inventoryContainer.Container.Items), _inventoryContainer.Container.Capacity, true);
                Btn(panel.transform, "TakeAll", "全部拿取", 24f, 314f, 112f, 32f, () => _game.UiTakeFromContainer(_inventoryContainer, -1, true), 12);
                TxtAt(panel.transform, "ContainerHint", "点选物品后，可在右侧拿取。", 12, Muted, TextAnchor.MiddleLeft, 24f, 358f, 226f, 36f);
            }
            else
            {
                BuildCharacterPanel(panel.transform);
            }

            // CENTER COLUMN
            TxtAt(panel.transform, "BagTitle", "行囊", 12, Amber, TextAnchor.MiddleLeft, 272f, 58f, 100f, 20f);
            TxtAt(panel.transform, "BagWeight", $"负重 {session.Inventory.GetTotalWeightKg():F1} / {session.Inventory.BaseMaxCarryWeightKg:F0} kg", 12, Muted, TextAnchor.MiddleRight, 330f, 58f, 170f, 20f);
            BuildSlotGrid(panel.transform, 270f, 84f, ToStacks(session.Inventory.Entries), session.Inventory.SlotCapacity, false);

            // RIGHT COLUMN
            TxtAt(panel.transform, "DetailTitle", "物品", 12, Amber, TextAnchor.MiddleLeft, 520f, 58f, 100f, 20f);
            ItemConfig cfg = null;
            int selectedIndex = _inventorySelectedIndex;
            bool validSelection = selectedIndex >= 0;
            if (validSelection)
            {
                if (_selectedInContainer)
                {
                    if (_inventoryContainer == null || selectedIndex >= _inventoryContainer.Container.Items.Count) validSelection = false;
                    else cfg = session.GetItemConfig(_inventoryContainer.Container.Items[selectedIndex].ItemId);
                }
                else
                {
                    var entries = session.Inventory.Entries;
                    if (selectedIndex >= entries.Count) validSelection = false;
                    else cfg = session.GetItemConfig(entries[selectedIndex].ItemId);
                }
            }

            if (validSelection && cfg != null)
            {
                var icon = Img(panel.transform, "DetailIcon", "ico_" + cfg.Id);
                Place(icon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(520f, -86f), new Vector2(48f, 48f));
                TxtAt(panel.transform, "DetailName", cfg.Name, 24, Bone, TextAnchor.UpperLeft, 578f, 86f, 288f, 60f);
                TxtAt(panel.transform, "DetailBody", DescribeItem(cfg), 12, Muted, TextAnchor.UpperLeft, 520f, 154f, 348f, 170f);

                if (_selectedInContainer)
                {
                    Btn(panel.transform, "Take", "拿取", 520f, 350f, 150f, 34f, () =>
                    {
                        int idx = _inventorySelectedIndex;
                        _inventorySelectedIndex = -1;
                        _game.UiTakeFromContainer(_inventoryContainer, idx, false);
                    }, 12, true, AmberBright);
                }
                else if (hasContainer)
                {
                    Btn(panel.transform, "Store", "存入", 520f, 350f, 150f, 34f, () =>
                    {
                        int idx = _inventorySelectedIndex;
                        _inventorySelectedIndex = -1;
                        _game.UiStoreToContainer(_inventoryContainer, idx);
                    }, 12, true, AmberBright);
                    Btn(panel.transform, "Drop", "丢弃", 686f, 350f, 150f, 34f, () =>
                    {
                        int idx = _inventorySelectedIndex;
                        _inventorySelectedIndex = -1;
                        _game.UiDropSlot(idx);
                    }, 12);
                }
                else
                {
                    bool canUse = cfg.Category == ItemCategory.Food || cfg.Category == ItemCategory.Med;
                    Btn(panel.transform, "Use", cfg.Category == ItemCategory.Food ? "吃掉" : "使用", 520f, 350f, 150f, 34f, () =>
                    {
                        int idx = _inventorySelectedIndex;
                        _inventorySelectedIndex = -1;
                        _game.UiConsumeSlot(idx);
                    }, 12, canUse, AmberBright);
                    Btn(panel.transform, "Drop", "丢弃", 686f, 350f, 150f, 34f, () =>
                    {
                        int idx = _inventorySelectedIndex;
                        _inventorySelectedIndex = -1;
                        _game.UiDropSlot(idx);
                    }, 12);
                }
            }
            else
            {
                TxtAt(panel.transform, "DetailEmpty", hasContainer
                    ? "翻翻看。\n\n左侧是容器，\n中间是你的行囊。\n\n点选一件物品，\n再决定拿取或存入。"
                    : "点选行囊或容器里的一件物品，\n查看它的状态与用途。", 12, Muted, TextAnchor.UpperLeft, 520f, 98f, 348f, 180f);
                if (hasContainer)
                {
                    Btn(panel.transform, "DropNothing", "拿走全部", 520f, 350f, 150f, 34f, () => _game.UiTakeFromContainer(_inventoryContainer, -1, true), 12, true, AmberBright);
                }
            }

            TxtAt(panel.transform, "Footer", "左键点选 · 右键更多动作  ·  Tab 关闭", 12, new Color(0.66f, 0.72f, 0.74f, 0.8f), TextAnchor.MiddleLeft, 24f, 420f, 500f, 20f);
        }

        private void BuildCharacterPanel(Transform panel)
        {
            var session = _game.Session;
            var portraitBg = Panel(panel, "PortraitBg", "ui_panel_inset", 24f, 84f, 116f, 116f);
            var portrait = Img(portraitBg.transform, "Portrait", "portrait_hero", false, false);
            Place(portrait.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f));
            TxtAt(panel, "HeroName", "无名旅人", 24, Bone, TextAnchor.MiddleLeft, 152f, 88f, 110f, 30f);
            TxtAt(panel, "HeroMeta", "192cm · 100kg\n旧军大衣 · 小丑面具", 12, Muted, TextAnchor.UpperLeft, 152f, 124f, 110f, 50f);

            float y = 202f;
            AddCharacterBar(panel, "生命", $"{session.Survival.Health:F0}/{session.Survival.EffectiveMaxHealth:F0}", session.Survival.Health / session.Survival.EffectiveMaxHealth, Green, 24f, y);
            AddCharacterBar(panel, "饱腹", $"{session.Survival.Hunger:F0}/{session.Survival.MaxHunger:F0}", session.Survival.Hunger / session.Survival.MaxHunger, new Color(0.86f, 0.66f, 0.28f, 1f), 24f, y + 30f);
            AddCharacterBar(panel, "体温", $"{session.Thermal.Current.BodyTempC:F1}℃", Mathf.InverseLerp(32f, 37.5f, session.Thermal.Current.BodyTempC), session.Thermal.Current.Stage == HypothermiaStage.Normal ? Green : (session.Thermal.Current.Stage == HypothermiaStage.Chilled ? new Color(0.95f, 0.68f, 0.3f, 1f) : Red), 24f, y + 60f);
            AddCharacterBar(panel, "精神", $"{session.Survival.Sanity:F0}%", session.Survival.Sanity / session.Survival.MaxSanity, new Color(0.54f, 0.78f, 0.92f, 1f), 24f, y + 90f);
            AddCharacterBar(panel, "体力", $"{session.Survival.Stamina:F0}/{session.Survival.MaxStamina:F0}", session.Survival.Stamina / session.Survival.MaxStamina, new Color(0.72f, 0.78f, 0.45f, 1f), 24f, y + 120f);

            TxtAt(panel, "Wet", $"大衣潮湿 {session.Thermal.Current.CoatWetness * 100f:F0}%  ·  体感 {session.Thermal.Current.EffectiveTempC:F1}℃", 12, Muted, TextAnchor.MiddleLeft, 24f, 344f, 240f, 20f);
            TxtAt(panel, "Hints2", session.Thermal.Current.IsIndoors ? "室内，风被墙挡住了。" : (session.World.IsUnderpassAt((int)session.PlayerGridX, (int)session.PlayerGridY) ? "桥洞挡住了大半的风。" : "街上很冷。"), 12, new Color(0.66f, 0.72f, 0.74f, 0.85f), TextAnchor.MiddleLeft, 24f, 366f, 240f, 20f);
        }

        private void AddCharacterBar(Transform parent, string label, string value, float ratio, Color color, float x, float y)
        {
            TxtAt(parent, "Label_" + label, label, 12, Bone, TextAnchor.MiddleLeft, x, y, 48f, 18f);
            TxtAt(parent, "Value_" + label, value, 12, Muted, TextAnchor.MiddleLeft, x + 52f, y, 80f, 18f);
            var track = Img(parent, "Bar_" + label, "ui_bar_track", true);
            Place(track.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x + 126f, -(y + 5f)), new Vector2(96f, 10f));
            var fill = Img(track.transform, "Fill", "ui_bar_fill", true);
            fill.color = color;
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            fill.rectTransform.offsetMin = new Vector2(2f, 2f);
            fill.rectTransform.offsetMax = new Vector2(-2f, -2f);
        }

        private readonly struct UiStack
        {
            public readonly string ItemId;
            public readonly int Count;

            public UiStack(string itemId, int count)
            {
                ItemId = itemId;
                Count = count;
            }
        }

        private static List<UiStack> ToStacks(IReadOnlyList<InventoryItemEntry> entries)
        {
            var result = new List<UiStack>();
            if (entries == null) return result;
            for (int i = 0; i < entries.Count; i++) result.Add(new UiStack(entries[i].ItemId, entries[i].Count));
            return result;
        }

        private static List<UiStack> ToStacks(IReadOnlyList<IsoItemStack> entries)
        {
            var result = new List<UiStack>();
            if (entries == null) return result;
            for (int i = 0; i < entries.Count; i++) result.Add(new UiStack(entries[i].ItemId, entries[i].Count));
            return result;
        }

        private void BuildSlotGrid(Transform parent, float x, float y, IList<UiStack> entries, int capacity, bool containerSource)
        {
            const float cell = 48f;
            const float gap = 6f;
            int cols = 4;
            for (int i = 0; i < capacity; i++)
            {
                int cx = i % cols;
                int cy = i / cols;
                float px = x + cx * (cell + gap);
                float py = y + cy * (cell + gap);
                bool hasItem = entries != null && i < entries.Count;
                bool selected = hasItem && _selectedInContainer == containerSource && _inventorySelectedIndex == i;
                var bg = Img(parent, $"Slot_{containerSource}_{i}", selected ? "ui_slot_selected" : "ui_slot_idle", false, raycast: hasItem);
                Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(px, -py), new Vector2(cell, cell));
                if (!hasItem) continue;

                var entry = entries[i];
                var btn = bg.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.transition = Selectable.Transition.SpriteSwap;
                btn.spriteState = new SpriteState
                {
                    highlightedSprite = _lib.Ui("ui_slot_hover"),
                    pressedSprite = _lib.Ui("ui_slot_selected"),
                    selectedSprite = _lib.Ui("ui_slot_selected"),
                    disabledSprite = _lib.Ui("ui_slot_idle")
                };
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                int captured = i;
                bool capturedSource = containerSource;
                btn.onClick.AddListener(() =>
                {
                    _game.PlayUi("ui_click");
                    SelectSlot(capturedSource, captured);
                });

                var icon = Img(bg.transform, "Icon", "ico_" + entry.ItemId, false, false);
                Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(32f, 32f));
                if (entry.Count > 1)
                {
                    var count = Txt(bg.transform, "Count", entry.Count.ToString(), 12, Bone, TextAnchor.LowerRight, true);
                    Place(count.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-4f, 3f), new Vector2(34f, 16f));
                }
            }
        }

        private void SelectSlot(bool containerSource, int index)
        {
            _selectedInContainer = containerSource;
            _inventorySelectedIndex = index;
            RefreshInventoryScreen();
        }

        private string DescribeItem(ItemConfig cfg)
        {
            var sb = new System.Text.StringBuilder();
            string cat = cfg.Category switch
            {
                ItemCategory.Fuel => "燃料",
                ItemCategory.Food => "食物",
                ItemCategory.Med => "药品",
                ItemCategory.Scrap => "废料",
                ItemCategory.Tool => "工具",
                ItemCategory.Gear => "装备",
                ItemCategory.Quest => "纪念物",
                _ => "物品"
            };
            sb.AppendLine($"类别：{cat}    重量：{cfg.WeightKg:F1} kg    堆叠：{cfg.StackSizeText()}");
            if (cfg.Category == ItemCategory.Fuel)
            {
                sb.AppendLine($"可燃 {cfg.FuelBurnMinutes:F0} 分钟，热度 +{cfg.FuelHeatBonus:F0}℃。");
                sb.AppendLine("可以添进火桶，也可以留着夜里用。");
            }
            else if (cfg.Category == ItemCategory.Food)
            {
                sb.AppendLine($"饱腹 +{cfg.HungerRestore:F0}  体温 {cfg.TempDelta:+0.0;-0.0;0.0}  精神 {cfg.SanityDelta:+0;-0;0}");
                sb.AppendLine(SessionCookHint(cfg.Id));
            }
            else if (cfg.Category == ItemCategory.Med)
            {
                sb.AppendLine(cfg.Id == "med_gauze" ? "干净纱布，可以处理轻微外伤。" : "凡士林，可以缓解冻裂和寒意。");
                sb.AppendLine("在行囊中选中后使用。");
            }
            else if (cfg.Category == ItemCategory.Tool)
            {
                sb.AppendLine("随身工具。");
            }
            else
            {
                sb.AppendLine("旧日子留下的东西，也许还能换点钱。");
            }
            return sb.ToString();
        }

        private string SessionCookHint(string itemId)
        {
            switch (itemId)
            {
                case "food_bakery_bread": return "可以在火边加热成烤热面包。";
                case "food_canned_spam": return "可以在火边加热成热煎午餐肉罐头。";
                case "food_water": return "可以在火边烧开。";
                case "food_raw_noodles": return "可以在火边煮成热泡面。";
                default: return "可以直接吃。";
            }
        }

        // ------------------------------------------------------------------ map

        private void BuildMapScreen()
        {
            var session = _game.Session;
            // The authored map sheet already carries its title, red seal, scale bar and
            // compass; keep the gameplay map inside its clean centre area.
            var paper = Panel(_overlayContent, "MapPaper", "ui_map_paper", 160f, 72f, 640f, 400f);
            TxtAt(paper.transform, "PlaceLine", $"桥洞街 · 第 {session.Clock.Day} 天 {session.Clock.CurrentTime.Hour:00}:{session.Clock.CurrentTime.Minute:00}", 12, PaperInk, TextAnchor.MiddleLeft, 124f, 18f, 330f, 18f);

            const float mapX = 140f;
            const float mapY = 84f;
            const float cell = 4.5f;
            var tex = BuildMapTexture(session);
            var mapGo = new GameObject("MapImage", typeof(RectTransform), typeof(RawImage));
            mapGo.transform.SetParent(paper.transform, false);
            var raw = mapGo.GetComponent<RawImage>();
            raw.texture = tex;
            raw.raycastTarget = false;
            Place(raw.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(mapX, -mapY), new Vector2(session.World.Width * cell, session.World.Height * cell));

            // Player marker.
            var marker = Img(paper.transform, "Marker", "icon_location", false, false);
            marker.color = new Color(0.78f, 0.22f, 0.15f, 1f);
            float markX = mapX + session.PlayerGridX * cell - 7f;
            float markY = mapY + session.PlayerGridY * cell - 7f;
            Place(marker.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(markX, -markY), new Vector2(15f, 15f));

            // Landmark labels appear only once the player has walked near them.
            AddMapLabel(paper.transform, session, "桥洞", 9, 10, mapX, mapY, cell);
            AddMapLabel(paper.transform, session, "废品站", 17, 9, mapX, mapY, cell);
            AddMapLabel(paper.transform, session, "便利店", 36, 11, mapX, mapY, cell);
            AddMapLabel(paper.transform, session, "门卫室", 7, 29, mapX, mapY, cell);
            AddMapLabel(paper.transform, session, "面包店", 36, 31, mapX, mapY, cell);
            AddMapLabel(paper.transform, session, "药房", 60, 10, mapX, mapY, cell);
            AddMapLabel(paper.transform, session, "修理铺", 59, 30, mapX, mapY, cell);
            AddMapLabel(paper.transform, session, "公交棚", 12, 47, mapX, mapY, cell);
            AddMapLabel(paper.transform, session, "家属楼", 38, 47, mapX, mapY, cell);
            AddMapLabel(paper.transform, session, "后巷", 34, 3, mapX, mapY, cell);

            // Legend / notes in the right margin, clear of the printed compass.
            float lx = 466f;
            TxtAt(paper.transform, "LegendTitle", "图例", 12, PaperInk, TextAnchor.MiddleLeft, lx, 70f, 150f, 18f);
            AddLegend(paper.transform, lx, 92f, new Color32(0xD9, 0xCF, 0xBA, 255), "已探索的雪地");
            AddLegend(paper.transform, lx, 112f, new Color32(0x9A, 0x8D, 0x76, 255), "尚未走到（轮廓）");
            AddLegend(paper.transform, lx, 132f, new Color32(0x58, 0x5B, 0x5E, 255), "道路");
            AddLegend(paper.transform, lx, 152f, new Color32(0x2C, 0x27, 0x23, 255), "建筑 / 墙");
            AddLegend(paper.transform, lx, 172f, new Color32(0xD0, 0xB5, 0x86, 255), "室内");
            TxtAt(paper.transform, "Notes", "桥洞里有你捡来的火桶。\n便利店和药房在东边，\n老周的废品站在桥洞旁。\n南街的修理铺和公交棚\n夜里会亮灯，也可能\n已经被人搜过。", 12, PaperMuted, TextAnchor.UpperLeft, lx, 200f, 160f, 130f);

            Btn(paper.transform, "Close", "收起地图  M", 430f, 348f, 130f, 30f, () => _game.ResumeGame(), 12);
        }

        private Texture2D BuildMapTexture(IsoGameSession session)
        {
            int w = session.World.Width;
            int h = session.World.Height;
            if (_mapTexture == null || _mapTexture.width != w || _mapTexture.height != h)
            {
                _mapTexture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    name = "IsoMapTexture"
                };
            }
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var tile = session.World.GetTile(x, y);
                    pixels[(h - 1 - y) * w + x] = MapColor(tile, session.IsDiscovered(x, y));
                }
            }
            _mapTexture.SetPixels32(pixels);
            _mapTexture.Apply(false, false);
            return _mapTexture;
        }

        private static Color32 MapColor(IsoTile tile, bool discovered)
        {
            // The whole district is sketched in sepia ("known outline") so the map is a
            // usable navigation sheet from the first minute; walking there brightens the
            // survey colours and reveals labels. Without this the 68x52 map would look like
            // a tiny brown patch and hide its own scale.
            if (!discovered)
            {
                if (tile.IsWall) return new Color32(0x57, 0x4B, 0x3A, 255);
                switch (tile.Kind)
                {
                    case IsoTileKind.Road: return new Color32(0x7D, 0x77, 0x68, 255);
                    case IsoTileKind.Sidewalk: return new Color32(0x98, 0x8E, 0x7B, 255);
                    case IsoTileKind.UnderConcrete: return new Color32(0x86, 0x7B, 0x68, 255);
                    case IsoTileKind.StoreFloor: return new Color32(0xB5, 0x9C, 0x72, 255);
                    case IsoTileKind.HomeFloor: return new Color32(0x9C, 0x80, 0x5D, 255);
                    case IsoTileKind.SnowDirt: return new Color32(0xC9, 0xBC, 0xA5, 255);
                    case IsoTileKind.Ice: return new Color32(0xA8, 0xBA, 0xB8, 255);
                    default: return new Color32(0xDC, 0xD0, 0xB9, 255);
                }
            }
            if (tile.IsWall) return new Color32(0x2C, 0x27, 0x23, 255);
            switch (tile.Kind)
            {
                case IsoTileKind.Road: return new Color32(0x58, 0x5B, 0x5E, 255);
                case IsoTileKind.Sidewalk: return new Color32(0xA2, 0x99, 0x88, 255);
                case IsoTileKind.UnderConcrete: return new Color32(0x6E, 0x65, 0x59, 255);
                case IsoTileKind.StoreFloor: return new Color32(0xD0, 0xB5, 0x86, 255);
                case IsoTileKind.HomeFloor: return new Color32(0x9B, 0x74, 0x51, 255);
                case IsoTileKind.SnowDirt: return new Color32(0xC2, 0xB6, 0xA0, 255);
                case IsoTileKind.Ice: return new Color32(0x8E, 0xAD, 0xB2, 255);
                default: return new Color32(0xD9, 0xCF, 0xBA, 255);
            }
        }

        private void AddMapLabel(Transform parent, IsoGameSession session, string label, int tx, int ty, float mapX, float mapY, float cell)
        {
            if (!session.IsDiscovered(tx, ty)) return;
            var t = TxtAt(parent, "Label_" + label, label, 12, PaperInk, TextAnchor.MiddleCenter, mapX + tx * cell - 26f, mapY + ty * cell - 15f, 52f, 16f);
            t.fontStyle = FontStyle.Normal;
        }

        private void AddLegend(Transform parent, float x, float y, Color32 color, string label)
        {
            var sw = new GameObject("Swatch", typeof(RectTransform), typeof(Image));
            sw.transform.SetParent(parent, false);
            var img = sw.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            Place(img.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(12f, 12f));
            TxtAt(parent, "Legend", label, 12, PaperMuted, TextAnchor.MiddleLeft, x + 18f, y - 2f, 160f, 18f);
        }

        // ------------------------------------------------------------------ rest picker

        private void BuildRestPicker(IsoEntity bed)
        {
            var session = _game.Session;
            var panel = Panel(_overlayContent, "RestPanel", "ui_panel_dark", 230f, 96f, 500f, 344f);
            TxtAt(panel.transform, "Title", "躺下休息", 24, AmberBright, TextAnchor.MiddleLeft, 28f, 16f, 400f, 34f);
            TxtAt(panel.transform, "Prompt", $"{bed.DisplayName}。选一段休息时间，火和体温会继续变化。", 12, Muted, TextAnchor.UpperLeft, 28f, 52f, 430f, 36f);

            // Find the closest stove (lit or not) for a useful warmth hint.
            IsoEntity nearestStove = null;
            float best = 999f;
            foreach (var e in session.World.Entities)
            {
                if (e.Stove == null || e.Removed) continue;
                float d = Vector2.Distance(new Vector2(e.X, e.Y), new Vector2(bed.X, bed.Y));
                if (d < best) { best = d; nearestStove = e; }
            }
            string fireInfo;
            bool dangerous = false;
            if (nearestStove != null && best <= 5f && nearestStove.Stove.IsLit && nearestStove.Stove.FuelMinutes > 0f)
            {
                fireInfo = $"{nearestStove.DisplayName}还能烧约 {Mathf.CeilToInt(nearestStove.Stove.FuelMinutes / 60f)} 小时。";
            }
            else
            {
                fireInfo = "附近没有点着的火。睡久了会被冻醒。";
                dangerous = true;
            }
            TxtAt(panel.transform, "FireInfo", fireInfo, 12, dangerous ? Red : Amber, TextAnchor.MiddleLeft, 28f, 96f, 430f, 20f);

            int[] hours = { 2, 4, 6, 8 };
            for (int i = 0; i < hours.Length; i++)
            {
                int h = hours[i];
                int wake = session.EstimateRestWakeMinute(h);
                int dayOffset = session.EstimateRestWakeDayOffset(h);
                string suffix = dayOffset > 0 ? "次日 " : "";
                Btn(panel.transform, "Rest_" + h, $"歇 {h} 小时  ·  {suffix}{wake / 60:00}:{wake % 60:00}", 28f, 124f + i * 42f, 430f, 36f, () => _game.ConfirmRest(h), 12, true, i == 0 ? AmberBright : Bone);
            }
            Btn(panel.transform, "Cancel", "再等等", 28f, 300f, 160f, 32f, () => _game.ResumeGame(), 12, true, Muted);
        }

        // ------------------------------------------------------------------ item picker

        private void BuildItemPicker(IsoEntity source, IsoGame.PickerMode mode)
        {
            var session = _game.Session;
            string title;
            string subtitle;
            List<int> slots;
            switch (mode)
            {
                case IsoGame.PickerMode.Fuel:
                    title = "添柴";
                    subtitle = $"{source.DisplayName}。选一样能烧的东西。";
                    slots = session.GetFuelSlots();
                    break;
                case IsoGame.PickerMode.Cook:
                    title = "热点吃的";
                    subtitle = "把食物放在火边加热，会恢复更多体温。";
                    slots = session.GetCookableSlots();
                    break;
                default:
                    title = "喂它点吃的";
                    subtitle = "它盯着你手里的东西，不敢靠太近。";
                    slots = session.GetFoodSlots();
                    break;
            }

            float rowHeight = 36f;
            float panelHeight = 128f + Mathf.Max(1, slots.Count) * 42f + 52f;
            var panel = Panel(_overlayContent, "PickerPanel", "ui_panel_dark", 220f, 100f, 520f, panelHeight);
            TxtAt(panel.transform, "Title", title, 24, AmberBright, TextAnchor.MiddleLeft, 28f, 16f, 420f, 34f);
            TxtAt(panel.transform, "Subtitle", subtitle, 12, Muted, TextAnchor.UpperLeft, 28f, 52f, 464f, 34f);

            if (slots.Count == 0)
            {
                TxtAt(panel.transform, "Empty", "行囊里没有合适的东西。", 12, Muted, TextAnchor.MiddleLeft, 28f, 102f, 460f, 24f);
            }
            else
            {
                for (int i = 0; i < slots.Count; i++)
                {
                    int slotIndex = slots[i];
                    var entry = session.Inventory.GetSlot(slotIndex);
                    if (entry == null) continue;
                    var cfg = session.GetItemConfig(entry.ItemId);
                    string label = cfg != null ? cfg.Name : entry.ItemId;
                    string hint = mode switch
                    {
                        IsoGame.PickerMode.Fuel => $"{cfg?.FuelBurnMinutes:F0} 分钟 · +{cfg?.FuelHeatBonus:F0}℃",
                        IsoGame.PickerMode.Cook => "→ " + CookResultName(entry.ItemId),
                        _ => entry.ItemId == "food_trash_leftovers" ? "它大概不会挑" : "投喂"
                    };
                    var row = RowButton(panel.transform, "Pick_" + i, 24f, 94f + i * 42f, 470f, 36f, () =>
                    {
                        _game.ChoosePickerItem(slotIndex);
                    });
                    var icon = Img(row.transform, "Icon", "ico_" + entry.ItemId, false, false);
                    Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(7f, 0f), new Vector2(24f, 24f));
                    var name = Txt(row.transform, "Name", $"{label} ×{entry.Count}", 12, Bone, TextAnchor.MiddleLeft);
                    PlaceStretch(name.rectTransform, new Vector2(38f, 0f), new Vector2(-100f, 0f));
                    var hintTxt = Txt(row.transform, "Hint", hint, 12, Amber, TextAnchor.MiddleRight);
                    Place(hintTxt.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-10f, 0f), new Vector2(90f, 0f));
                }
            }

            Btn(panel.transform, "Cancel", "取消", 24f, panelHeight - 40f, 130f, 30f, () => _game.ResumeGame(), 12, true, Muted);
        }

        private string CookResultName(string itemId)
        {
            return itemId switch
            {
                "food_bakery_bread" => "烤热面包",
                "food_canned_spam" => "热煎午餐肉罐头",
                "food_water" => "铁盆烧开雪水",
                "food_raw_noodles" => "热泡面",
                _ => "热的食物"
            };
        }

        // ------------------------------------------------------------------ dialogue

        private void BuildDialogue()
        {
            var panel = Panel(_overlayContent, "DialoguePanel", "ui_panel_dark", 96f, 388f, 768f, 126f);
            string portraitKey = !string.IsNullOrEmpty(_dialogueNpc?.Npc?.PortraitKey) ? _dialogueNpc.Npc.PortraitKey : "portrait_laozhou";
            var portraitBg = Panel(panel.transform, "PortraitBg", "ui_panel_inset", 10f, 12f, 96f, 96f);
            var portrait = Img(portraitBg.transform, "Portrait", portraitKey, false, false);
            Place(portrait.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));
            TxtAt(panel.transform, "Speaker", _dialogueNpc?.DisplayName ?? "", 24, AmberBright, TextAnchor.MiddleLeft, 122f, 12f, 400f, 30f);
            string line = _dialogueIndex >= 0 && _dialogueIndex < _dialogueLines.Count ? _dialogueLines[_dialogueIndex] : "";
            TxtAt(panel.transform, "Line", line, 12, Bone, TextAnchor.UpperLeft, 122f, 48f, 520f, 64f);
            TxtAt(panel.transform, "Progress", $"{_dialogueIndex + 1}/{_dialogueLines.Count}", 12, Muted, TextAnchor.MiddleRight, 650f, 14f, 96f, 18f);
            string buttonLabel = _dialogueIndex >= _dialogueLines.Count - 1 ? "结束" : "继续 ▸";
            Btn(panel.transform, "Next", buttonLabel, 640f, 78f, 100f, 32f, () => AdvanceDialogue(), 12, true, AmberBright);
            TxtAt(panel.transform, "Hint", "Esc 结束交谈", 12, Muted, TextAnchor.MiddleLeft, 122f, 100f, 380f, 16f);
        }

        // ------------------------------------------------------------------ death

        private void BuildDeath()
        {
            var panel = Panel(_overlayContent, "DeathPanel", "ui_panel_dark", 200f, 140f, 560f, 250f);
            TxtAt(panel.transform, "Title", "寒夜没有放过你", 24, Red, TextAnchor.MiddleCenter, 20f, 28f, 520f, 36f);
            string reason = _game.Session?.Survival.DeathReason;
            if (string.IsNullOrEmpty(reason)) reason = "风带走了最后一点体温。";
            TxtAt(panel.transform, "Reason", reason, 12, Bone, TextAnchor.UpperCenter, 40f, 82f, 480f, 90f);
            Btn(panel.transform, "Retry", "再试一次", 58f, 184f, 200f, 38f, () => _game.StartNewGame(), 12, true, AmberBright);
            Btn(panel.transform, "Title", "回到标题", 302f, 184f, 200f, 38f, () => _game.ReturnToTitle(), 12);
        }
    }

    internal static class ItemConfigTextExtensions
    {
        public static string StackSizeText(this ItemConfig cfg)
        {
            return cfg.MaxStack.ToString();
        }
    }
}



using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Screen-projected diegetic overlay for hover interaction tags, hold/breach progress bars,
    /// rising loot popups, and NPC overhead badges/barks. Completely non-blocking (raycastTarget=false).
    /// </summary>
    public sealed class WorldFeedbackOverlayView : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private RectTransform _rootRt;
        private Canvas _parentCanvas;

        private GameObject _hoverPill;
        private Text _hoverMainText;
        private Text _hoverSubText;

        private GameObject _progressRoot;
        private Image _progressFill;

        private readonly List<(GameObject Root, Text Label, Image Bg)> _noticePool = new List<(GameObject, Text, Image)>();
        private readonly List<(GameObject Root, Text BadgeText, Image BadgeBg, GameObject BarkPill, Text BarkText)> _badgePool =
            new List<(GameObject, Text, Image, GameObject, Text)>();

        public void Build(Transform canvasRoot, IGameSessionGateway gateway)
        {
            _gateway = gateway;
            _parentCanvas = canvasRoot.GetComponentInParent<Canvas>();

            var rootGo = new GameObject("WorldFeedbackOverlay", typeof(RectTransform));
            rootGo.transform.SetParent(canvasRoot, false);
            _rootRt = rootGo.GetComponent<RectTransform>();
            _rootRt.anchorMin = Vector2.zero;
            _rootRt.anchorMax = Vector2.one;
            _rootRt.offsetMin = Vector2.zero;
            _rootRt.offsetMax = Vector2.zero;

            // Hover pill
            _hoverPill = UiStyleFactory.CreatePanel(_rootRt, "HoverPill", new Color(0.06f, 0.08f, 0.11f, 0.86f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-115f, -22f), new Vector2(115f, 22f));
            _hoverPill.GetComponent<Image>().raycastTarget = false;
            _hoverPill.AddComponent<Outline>().effectColor = new Color(0.95f, 0.60f, 0.20f, 0.65f);

            _hoverMainText = UiStyleFactory.CreateAnchoredText(_hoverPill.transform, string.Empty, 14, UiStyleFactory.TextPrimary,
                new Vector2(0f, 0.40f), new Vector2(1f, 1f), new Vector2(8f, 0f), new Vector2(-8f, -2f), TextAnchor.MiddleCenter);
            _hoverMainText.raycastTarget = false;

            _hoverSubText = UiStyleFactory.CreateAnchoredText(_hoverPill.transform, string.Empty, 11, UiStyleFactory.WarmAmber,
                new Vector2(0f, 0f), new Vector2(1f, 0.44f), new Vector2(8f, 2f), new Vector2(-8f, 0f), TextAnchor.MiddleCenter);
            _hoverSubText.raycastTarget = false;
            _hoverPill.SetActive(false);

            // Action charge bar
            _progressRoot = UiStyleFactory.CreatePanel(_rootRt, "ActionProgress", new Color(0.04f, 0.05f, 0.07f, 0.90f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-56f, -7f), new Vector2(56f, 7f));
            _progressRoot.GetComponent<Image>().raycastTarget = false;
            _progressRoot.AddComponent<Outline>().effectColor = UiStyleFactory.WarmAmber;
            var fillGo = UiStyleFactory.CreatePanel(_progressRoot.transform, "Fill", UiStyleFactory.WarmAmber,
                Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            _progressFill = fillGo.GetComponent<Image>();
            _progressFill.raycastTarget = false;
            _progressRoot.SetActive(false);

            for (int i = 0; i < 6; i++)
            {
                var ngo = UiStyleFactory.CreatePanel(_rootRt, $"Notice_{i}", new Color(0.05f, 0.07f, 0.10f, 0.84f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-180f, -15f), new Vector2(180f, 15f));
                var bg = ngo.GetComponent<Image>();
                bg.raycastTarget = false;
                var txt = UiStyleFactory.CreateAnchoredText(ngo.transform, string.Empty, 12, UiStyleFactory.SafeGreen,
                    Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-8f, 0f), TextAnchor.MiddleCenter, FontStyle.Bold);
                txt.raycastTarget = false;
                ngo.SetActive(false);
                _noticePool.Add((ngo, txt, bg));
            }

            for (int i = 0; i < 10; i++)
            {
                var bgo = new GameObject($"NpcBadge_{i}", typeof(RectTransform));
                bgo.transform.SetParent(_rootRt, false);
                var brt = bgo.GetComponent<RectTransform>();
                brt.sizeDelta = new Vector2(180f, 52f);

                var badgeBox = UiStyleFactory.CreatePanel(bgo.transform, "SymbolBox", new Color(0.10f, 0.12f, 0.16f, 0.88f),
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-13f, 0f), new Vector2(13f, 24f));
                var badgeBg = badgeBox.GetComponent<Image>();
                badgeBg.raycastTarget = false;
                var badgeTxt = UiStyleFactory.CreateAnchoredText(badgeBox.transform, string.Empty, 14, UiStyleFactory.WarmAmber,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
                badgeTxt.raycastTarget = false;

                var barkBox = UiStyleFactory.CreatePanel(bgo.transform, "BarkBox", new Color(0.06f, 0.08f, 0.11f, 0.85f),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-78f, -24f), new Vector2(78f, 0f));
                barkBox.GetComponent<Image>().raycastTarget = false;
                var barkTxt = UiStyleFactory.CreateAnchoredText(barkBox.transform, string.Empty, 12, UiStyleFactory.TextPrimary,
                    Vector2.zero, Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, 0f), TextAnchor.MiddleCenter);
                barkTxt.raycastTarget = false;

                bgo.SetActive(false);
                _badgePool.Add((bgo, badgeTxt, badgeBg, barkBox, barkTxt));
            }
        }

        private void LateUpdate()
        {
            if (_rootRt == null || _gateway == null || !_gateway.HasActiveSession)
            {
                HideAll();
                return;
            }

            var cam = Camera.main;
            var src = _gateway.WorldFeedback;
            if (cam == null || src == null)
            {
                HideAll();
                return;
            }

            // 1. Hover Pill
            var hover = src.HoverInfo;
            if (hover.Active && TryProject(cam, hover.WorldPosition, hover.HeightOffset, out var hoverLocal))
            {
                _hoverPill.SetActive(true);
                _hoverPill.GetComponent<RectTransform>().anchoredPosition = hoverLocal + new Vector2(0f, 18f);
                _hoverMainText.text = hover.Label;
                _hoverSubText.text = hover.SubLabel;
            }
            else
            {
                _hoverPill.SetActive(false);
            }

            // 2. Action Hold Progress
            var prog = src.ActionProgress;
            if (prog.Active && TryProject(cam, prog.WorldPosition, prog.HeightOffset, out var progLocal))
            {
                _progressRoot.SetActive(true);
                _progressRoot.GetComponent<RectTransform>().anchoredPosition = progLocal + new Vector2(0f, 44f);
                _progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(prog.Progress01), 1f);
            }
            else
            {
                _progressRoot.SetActive(false);
            }

            // 3. Floating Notices
            var notices = src.FloatingNotices;
            int nCount = notices != null ? notices.Count : 0;
            for (int i = 0; i < _noticePool.Count; i++)
            {
                var item = _noticePool[i];
                if (i < nCount && TryProject(cam, notices[i].WorldPosition, notices[i].HeightOffset, out var nPos))
                {
                    float alpha = 1f - Mathf.Clamp01(notices[i].AgeSeconds / Mathf.Max(0.2f, notices[i].LifetimeSeconds));
                    item.Root.SetActive(true);
                    item.Root.GetComponent<RectTransform>().anchoredPosition = nPos + new Vector2(0f, 12f);
                    Color c = notices[i].IsPositive ? UiStyleFactory.SafeGreen : UiStyleFactory.WarmAmber;
                    c.a = alpha;
                    item.Label.color = c;
                    item.Label.text = notices[i].Text;
                    item.Bg.color = new Color(0.05f, 0.07f, 0.10f, 0.78f * alpha);
                }
                else
                {
                    item.Root.SetActive(false);
                }
            }

            // 4. NPC Badges & Barks
            var badges = src.NpcBadges;
            int bCount = badges != null ? badges.Count : 0;
            for (int i = 0; i < _badgePool.Count; i++)
            {
                var slot = _badgePool[i];
                if (i < bCount && TryProject(cam, badges[i].WorldPosition, badges[i].HeightOffset, out var bPos))
                {
                    slot.Root.SetActive(true);
                    slot.Root.GetComponent<RectTransform>().anchoredPosition = bPos;

                    bool hasSym = !string.IsNullOrEmpty(badges[i].BadgeSymbol);
                    slot.BadgeBg.gameObject.SetActive(hasSym);
                    if (hasSym)
                    {
                        slot.BadgeText.text = badges[i].BadgeSymbol;
                        slot.BadgeText.color = badges[i].IsAlert ? UiStyleFactory.DangerRed : UiStyleFactory.WarmAmber;
                    }

                    bool hasBark = !string.IsNullOrEmpty(badges[i].BarkText);
                    slot.BarkPill.SetActive(hasBark);
                    if (hasBark) slot.BarkText.text = badges[i].BarkText;
                }
                else
                {
                    slot.Root.SetActive(false);
                }
            }
        }

        private bool TryProject(Camera cam, Vector2D worldPos, float heightOffset, out Vector2 localPt)
        {
            Vector3 screen = cam.WorldToScreenPoint(new Vector3(worldPos.X, heightOffset, worldPos.Z));
            if (screen.z <= 0.1f)
            {
                localPt = Vector2.zero;
                return false;
            }
            Camera uiCam = (_parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _parentCanvas.worldCamera
                : null;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_rootRt, screen, uiCam, out localPt);
        }

        private void HideAll()
        {
            if (_hoverPill != null) _hoverPill.SetActive(false);
            if (_progressRoot != null) _progressRoot.SetActive(false);
            for (int i = 0; i < _noticePool.Count; i++) _noticePool[i].Root.SetActive(false);
            for (int i = 0; i < _badgePool.Count; i++) _badgePool[i].Root.SetActive(false);
        }
    }
}

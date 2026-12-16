using System;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Shelter fortification modal with localized part names, tier status, and material checks.
    /// </summary>
    public sealed class ShelterBuildModalView : MonoBehaviour
    {
        private IGameSessionGateway _gateway;
        private Action _onClose;
        private Text _headerInfo;
        private RectTransform _partsContent;
        private string _shelterId;

        public void Build(Transform canvasRoot, IGameSessionGateway gateway, Action onClose)
        {
            _gateway = gateway;
            _onClose = onClose;

            var modal = UiStyleFactory.CreateCenteredModal(canvasRoot, "ShelterBuildModal", 760f, 560f, UiStyleFactory.PanelBg);
            var card = modal.transform.Find("Card");

            UiStyleFactory.CreateAnchoredText(card, "庇护所搭建与加固", 22, UiStyleFactory.WarmAmber,
                new Vector2(0f, 1f), new Vector2(0.75f, 1f), new Vector2(24f, -48f), new Vector2(0f, -12f),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var closeBtn = UiStyleFactory.CreateButton(card, "关闭 [G]", UiStyleFactory.CardBg, UiStyleFactory.TextPrimary, 14, () => _onClose?.Invoke(), 32f);
            var crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.offsetMin = new Vector2(-120f, -46f);
            crt.offsetMax = new Vector2(-20f, -14f);

            _headerInfo = UiStyleFactory.CreateAnchoredText(card, "", 14, UiStyleFactory.TextPrimary,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -88f), new Vector2(-24f, -54f), TextAnchor.MiddleLeft);

            var scroll = UiStyleFactory.CreateScrollList(card, out _partsContent);
            var srt = scroll.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(24f, 20f);
            srt.offsetMax = new Vector2(-24f, -94f);
        }

        public void Refresh()
        {
            var eng = _gateway?.ActiveEngine;
            if (eng == null) return;

            var shelter = eng.FindNearestShelter(10f);
            if (shelter == null)
            {
                foreach (var s in eng.World.Shelters.Values)
                {
                    if (s.Zone == eng.Survival.CurrentZone) { shelter = s; break; }
                }
            }
            if (shelter == null)
            {
                _headerInfo.text = "附近没有可搭建的落脚点。可前往桥洞、废弃平房、门卫室、楼梯间或商场员工间。";
                for (int i = _partsContent.childCount - 1; i >= 0; i--) Destroy(_partsContent.GetChild(i).gameObject);
                return;
            }

            _shelterId = shelter.ShelterId;
            _headerInfo.text = $"据点：<b>{shelter.DisplayName}</b>  ·  防风 {shelter.WindbreakTier}级 / 睡垫 {shelter.SleepingTier}级 / 炉灶 {shelter.StoveTier}级";

            for (int i = _partsContent.childCount - 1; i >= 0; i--) Destroy(_partsContent.GetChild(i).gameObject);

            ShelterPartType[] parts =
            {
                ShelterPartType.WindbreakWall,
                ShelterPartType.SleepingLayer,
                ShelterPartType.HeatStove,
                ShelterPartType.AlertBell,
                ShelterPartType.StorageBox,
                ShelterPartType.RepairBench
            };

            foreach (var part in parts)
            {
                string partDisplay = part switch
                {
                    ShelterPartType.WindbreakWall => "防风挡墙",
                    ShelterPartType.SleepingLayer => "地面隔潮睡垫",
                    ShelterPartType.HeatStove => "取暖炉灶",
                    ShelterPartType.AlertBell => "警戒铜铃",
                    ShelterPartType.StorageBox => "储物木箱",
                    ShelterPartType.RepairBench => "简易修整台",
                    _ => part.ToString()
                };

                int currentTier = part switch
                {
                    ShelterPartType.WindbreakWall => shelter.WindbreakTier,
                    ShelterPartType.SleepingLayer => shelter.SleepingTier,
                    ShelterPartType.HeatStove => shelter.StoveTier,
                    ShelterPartType.AlertBell => shelter.HasAlertBell ? 1 : 0,
                    ShelterPartType.StorageBox => shelter.HasStorageBox ? 1 : 0,
                    ShelterPartType.RepairBench => shelter.HasRepairBench ? 1 : 0,
                    _ => 0
                };
                var nextUpgrade = eng.Configs.Tables.GetShelterUpgrade(part, currentTier + 1);
                var row = UiStyleFactory.CreatePanel(_partsContent, $"Part_{part}", UiStyleFactory.CardBg,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                row.AddComponent<Outline>().effectColor = UiStyleFactory.BorderSteel;
                row.AddComponent<LayoutElement>().preferredHeight = 64f;

                if (nextUpgrade == null)
                {
                    UiStyleFactory.CreateAnchoredText(row.transform, $"<b>{partDisplay}</b>  ·  已完备（{currentTier} 级）",
                        14, UiStyleFactory.SafeGreen, Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f));
                }
                else
                {
                    string mats = "";
                    bool canBuild = true;
                    foreach (var ing in nextUpgrade.Ingredients)
                    {
                        string n = eng.Configs.Tables.Items.TryGetValue(ing.Id, out var c) ? c.Name : ing.Id;
                        int have = eng.Inventory.GetItemCount(ing.Id);
                        if (have < ing.Count) canBuild = false;
                        string col = have >= ing.Count ? "#66CC88" : "#E06666";
                        mats += $"<color={col}>{n} {have}/{ing.Count}</color>  ";
                    }
                    UiStyleFactory.CreateAnchoredText(row.transform,
                        $"<b>{nextUpgrade.Name}</b>\n{mats}", 13, UiStyleFactory.TextPrimary,
                        new Vector2(0f, 0f), new Vector2(0.75f, 1f), new Vector2(14f, 4f), new Vector2(0f, -4f));

                    var capturedPart = part;
                    var btn = UiStyleFactory.CreateButton(row.transform, "就地搭建",
                        canBuild ? new Color(0.46f, 0.30f, 0.14f, 1f) : new Color(0.16f, 0.19f, 0.23f, 0.9f),
                        UiStyleFactory.TextPrimary, 14, () =>
                        {
                            eng.Commands.Dispatch(new UpgradeShelterCommand(_shelterId, capturedPart));
                            _gateway.RefreshShelterNavMesh();
                            Refresh();
                        }, 38f);
                    var brt = btn.GetComponent<RectTransform>();
                    brt.anchorMin = new Vector2(0.77f, 0.5f);
                    brt.anchorMax = new Vector2(0.98f, 0.5f);
                    brt.offsetMin = new Vector2(0f, -19f);
                    brt.offsetMax = new Vector2(0f, 19f);
                }
            }
        }
    }
}

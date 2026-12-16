using ConcreteWinter.Core.Simulation;
using UnityEngine;

namespace ConcreteWinter.Presentation.UI
{
    /// <summary>
    /// Minimal M0 runtime telemetry overlay for verifying simulation clock, thermal balance,
    /// clown mask toggle, and barrel stove "一米温暖" heat falloff.
    /// Replaced in M1 by formal MVVM InGameHudView.
    /// </summary>
    public sealed class M0DebugOverlay : MonoBehaviour
    {
        private SimulationEngine _simulation;
        private GUIStyle _boxStyle;
        private GUIStyle _labelStyle;

        public void Bind(SimulationEngine simulation)
        {
            _simulation = simulation;
        }

        private void OnGUI()
        {
            if (_simulation == null) return;

            if (_boxStyle == null)
            {
                _boxStyle = new GUIStyle(GUI.skin.box)
                {
                    padding = new RectOffset(10, 10, 8, 8)
                };
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    richText = true
                };
                _labelStyle.normal.textColor = new Color(0.86f, 0.90f, 0.94f, 1f);
            }

            var time = _simulation.Clock.CurrentTime;
            var weather = _simulation.Weather.Current;
            var thermal = _simulation.Thermal.Current;

            string maskText = thermal.IsWearingMask ? "<color=#E2B86B>戴小丑面具</color>" : "<color=#89A3B8>已摘面具</color>";
            string fireText = thermal.FireHeatBonusC > 0.5f
                ? $"<color=#FF9933>+{thermal.FireHeatBonusC:F1}°C (一米温暖)</color>"
                : "<color=#7E8A97>0.0°C (无火源)</color>";

            string bodyText =
                $"<b>水泥寒冬 · M0 视效与核心模拟样板</b>\n" +
                $"时间: {time.FormatClock()} [{time.Period}]  倍率: {_simulation.Clock.TimeScale:F0}x\n" +
                $"气候: {weather.StageId} | 气温: {weather.AmbientTempC:F1}°C | 风力: {weather.WindLevel}级\n" +
                $"核心体温: <b>{thermal.BodyTempC:F2}°C</b> ({thermal.Stage}) | 体感: {thermal.EffectiveTempC:F1}°C\n" +
                $"火源辐射: {fireText} | 大衣湿度: {thermal.CoatWetness * 100f:F0}% | {maskText}\n" +
                $"<color=#9AA6B2>[WASD] 移动  [Q/E] 旋转45°视角  [M] 戴/摘面具  [1/6] 1x/6x加速</color>";

            GUILayout.BeginArea(new Rect(14f, 14f, 470f, 140f), _boxStyle);
            GUILayout.Label(bodyText, _labelStyle);
            GUILayout.EndArea();
        }
    }
}

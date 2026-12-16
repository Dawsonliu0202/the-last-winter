using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class IllnessResolver
    {
        private readonly IReadOnlyDifficultyProvider _difficulty;
        private readonly Random _rng;

        public IllnessResolver(IReadOnlyDifficultyProvider difficulty, int seed = 2026)
        {
            _difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            _rng = new Random(seed);
        }

        public void StepOneMinute(PlayerSurvivalState survival, ThermalSnapshot thermal, IEventBus eventBus)
        {
            if (!survival.IsAlive) return;

            // Frostbite: > 240 min cumulative exposure while damp & chilled (< 35.8C and coat wetness > 35%)
            if (thermal.BodyTempC < 35.8f && thermal.CoatWetness > 0.35f && thermal.FireHeatBonusC < 4f)
            {
                survival.ColdWetExposureMinutes++;
                if (survival.ColdWetExposureMinutes >= 240 && !survival.HasIllness(IllnessType.Frostbite))
                {
                    float chance = 0.08f * _difficulty.Current.IllnessChanceMultiplier;
                    if (_rng.NextDouble() < chance)
                    {
                        AddIllness(survival, IllnessType.Frostbite, eventBus, "手脚生出紫红冻疮：搜刮与挥斧变慢！");
                    }
                }
            }
            else if (thermal.FireHeatBonusC >= 8f)
            {
                survival.ColdWetExposureMinutes = Math.Max(0, survival.ColdWetExposureMinutes - 3);
            }

            // Fever from severe hypothermia or untreated laceration infection
            if (thermal.Stage >= HypothermiaStage.HypothermiaII && !survival.HasIllness(IllnessType.Fever))
            {
                float chance = 0.008f * _difficulty.Current.IllnessChanceMultiplier;
                if (_rng.NextDouble() < chance)
                {
                    AddIllness(survival, IllnessType.Fever, eventBus, "严寒诱发高烧：体温失控且意志急剧下滑！");
                }
            }

            for (int i = survival.Illnesses.Count - 1; i >= 0; i--)
            {
                var ill = survival.Illnesses[i];
                ill.MinutesActive++;

                switch (ill.Type)
                {
                    case IllnessType.Frostbite:
                        if (thermal.FireHeatBonusC >= 10f && thermal.CoatWetness < 0.2f && ill.MinutesActive > 180)
                        {
                            // Slow natural recovery only if kept warm and dry
                            if (ill.TreatedPartial)
                            {
                                survival.Illnesses.RemoveAt(i);
                                eventBus?.Publish(new ToastNotificationEvent("冻疮已在暖火旁消退。"));
                            }
                        }
                        break;

                    case IllnessType.Gastroenteritis:
                        survival.Hunger = Math.Max(0f, survival.Hunger - (8.0f / 60f));
                        survival.Health = Math.Max(0f, survival.Health - (3.0f / 60f));
                        if (ill.MinutesActive > 720)
                        {
                            survival.Illnesses.RemoveAt(i);
                            eventBus?.Publish(new ToastNotificationEvent("急性肠胃炎症状勉强缓过来了。"));
                        }
                        break;

                    case IllnessType.Laceration:
                        if (!ill.TreatedPartial)
                        {
                            survival.Health = Math.Max(0f, survival.Health - (4.0f / 60f));
                            if (ill.MinutesActive == 120 && !survival.HasIllness(IllnessType.Fever))
                            {
                                double infectRoll = _rng.NextDouble();
                                if (infectRoll < 0.45 * _difficulty.Current.IllnessChanceMultiplier)
                                {
                                    AddIllness(survival, IllnessType.Fever, eventBus, "未消毒伤口化脓感染，引发高烧！");
                                }
                            }
                        }
                        else if (ill.MinutesActive > 360)
                        {
                            survival.Illnesses.RemoveAt(i);
                            eventBus?.Publish(new ToastNotificationEvent("外伤已结痂愈合。"));
                        }
                        break;

                    case IllnessType.Fever:
                        survival.Health = Math.Max(0f, survival.Health - (1.8f / 60f));
                        survival.Sanity = Math.Max(0f, survival.Sanity - (3.5f / 60f) * _difficulty.Current.SanityDrainMultiplier);
                        if (ill.TreatedPartial && thermal.FireHeatBonusC >= 8f && ill.MinutesActive > 180)
                        {
                            survival.Illnesses.RemoveAt(i);
                            eventBus?.Publish(new ToastNotificationEvent("退烧药见效，高烧已经退去。"));
                        }
                        break;
                }
            }
        }

        public void TryTriggerGastroenteritis(PlayerSurvivalState survival, float spoilage, IEventBus eventBus)
        {
            if (survival.HasIllness(IllnessType.Gastroenteritis)) return;
            float baseProb = spoilage > 0.6f ? 0.70f : 0.35f;
            float prob = baseProb * _difficulty.Current.IllnessChanceMultiplier;
            if (_rng.NextDouble() < prob)
            {
                AddIllness(survival, IllnessType.Gastroenteritis, eventBus, "吃下变质食物，突发急性肠胃炎！");
            }
        }

        public void TriggerLaceration(PlayerSurvivalState survival, string sourceReason, IEventBus eventBus)
        {
            if (!survival.HasIllness(IllnessType.Laceration))
            {
                AddIllness(survival, IllnessType.Laceration, eventBus, $"{sourceReason}导致外伤流血，需要酒精与纱布！");
            }
            else
            {
                survival.Health = Math.Max(0f, survival.Health - 6f);
            }
        }

        public bool ApplyMedicine(PlayerSurvivalState survival, string itemId, IEventBus eventBus, out string message)
        {
            switch (itemId)
            {
                case "med_antipyretic":
                    var fever = survival.GetIllness(IllnessType.Fever);
                    if (fever != null)
                    {
                        survival.Illnesses.Remove(fever);
                        message = "服下退烧药，高烧迅速退去。";
                        eventBus?.Publish(new ToastNotificationEvent(message));
                        return true;
                    }
                    message = "当前没有发烧，无需服用退烧药。";
                    return false;

                case "med_antidiarrheal":
                    var gastro = survival.GetIllness(IllnessType.Gastroenteritis);
                    if (gastro != null)
                    {
                        survival.Illnesses.Remove(gastro);
                        message = "服下止泻药，腹痛与脱水止住了。";
                        eventBus?.Publish(new ToastNotificationEvent(message));
                        return true;
                    }
                    message = "当前没有肠胃炎症状。";
                    return false;

                case "med_alcohol":
                    var lac = survival.GetIllness(IllnessType.Laceration);
                    if (lac != null)
                    {
                        lac.TreatedPartial = true;
                        message = "用医用酒精彻底消毒了伤口，感染风险大幅降低。";
                        eventBus?.Publish(new ToastNotificationEvent(message));
                        return true;
                    }
                    message = "当前没有开放性外伤。";
                    return false;

                case "med_gauze":
                    var wound = survival.GetIllness(IllnessType.Laceration);
                    if (wound != null)
                    {
                        if (wound.TreatedPartial)
                        {
                            survival.Illnesses.Remove(wound);
                            message = "消毒后缠上干净纱布，止血包扎完毕。";
                        }
                        else
                        {
                            wound.TreatedPartial = true;
                            message = "直接用纱布压迫止血（未酒精消毒仍有感染隐患）。";
                            if (_rng.NextDouble() < 0.45 * _difficulty.Current.IllnessChanceMultiplier && !survival.HasIllness(IllnessType.Fever))
                            {
                                AddIllness(survival, IllnessType.Fever, eventBus, "未经消毒包扎引发伤口低烧！");
                            }
                        }
                        eventBus?.Publish(new ToastNotificationEvent(message));
                        return true;
                    }
                    message = "当前没有外伤需要包扎。";
                    return false;

                case "med_vaseline":
                    var frost = survival.GetIllness(IllnessType.Frostbite);
                    if (frost != null)
                    {
                        survival.Illnesses.Remove(frost);
                        message = "涂抹冻疮膏并搓暖双手，冻疮消退了。";
                        eventBus?.Publish(new ToastNotificationEvent(message));
                        return true;
                    }
                    survival.Health = Math.Min(survival.EffectiveMaxHealth, survival.Health + 3f);
                    message = "涂了些凡士林护住关节皮肤。";
                    return true;
            }

            message = "该物品无法作为药品使用。";
            return false;
        }

        private static void AddIllness(PlayerSurvivalState survival, IllnessType type, IEventBus bus, string msg)
        {
            survival.Illnesses.Add(new ActiveIllness { Type = type, Severity = 1f, MinutesActive = 0 });
            bus?.Publish(new ToastNotificationEvent(msg, isWarning: true));
        }
    }
}

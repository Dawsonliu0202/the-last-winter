using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class EventDirector
    {
        private readonly HashSet<string> _triggeredEventIds = new HashSet<string>(StringComparer.Ordinal);
        private int _lastDynamicEventDay = -10;
        private int _lastRadioBroadcastDay = -1;
        private int _lastRadioMinute = -1;

        public IReadOnlyCollection<string> TriggeredEventIds => _triggeredEventIds;
        public StoryEventPrompt ActivePrompt { get; private set; }
        public bool HasCookedHotFoodOnce { get; set; }

        public void LoadState(IEnumerable<string> triggeredIds, bool cookedHotFood, int lastDynamicDay)
        {
            _triggeredEventIds.Clear();
            if (triggeredIds != null)
            {
                foreach (string id in triggeredIds) _triggeredEventIds.Add(id);
            }
            HasCookedHotFoodOnce = cookedHotFood;
            _lastDynamicEventDay = lastDynamicDay;
        }

        public int LastDynamicEventDay => _lastDynamicEventDay;

        public void EvaluateOneMinute(
            GameTime time,
            WeatherSnapshot weather,
            PlayerSurvivalState survival,
            PlayerThermalState thermal,
            InventorySystem inventory,
            AiEcosystemSimulator ai,
            JournalSystem journal,
            IEventBus bus)
        {
            if (!survival.IsAlive) return;

            // Day 46 06:00 Story Climax / Ending Evaluation takes precedence over any pending prompt
            if (!survival.IsEndlessMode && time.Day >= 46 && time.MinuteOfDay >= 360 && survival.ReachedEnding == EndingType.None)
            {
                ActivePrompt = null;
                EvaluateDay46Ending(time, survival, bus);
                return;
            }

            if (ActivePrompt != null) return;

            // Radio broadcasts three times a day if the player owns a second-hand radio.
            if (survival.HasRadio && (time.MinuteOfDay == 480 || time.MinuteOfDay == 750 || time.MinuteOfDay == 1200) &&
                (_lastRadioBroadcastDay != time.Day || _lastRadioMinute != time.MinuteOfDay))
            {
                _lastRadioBroadcastDay = time.Day;
                _lastRadioMinute = time.MinuteOfDay;
                string broadcast;
                if (time.MinuteOfDay == 480)
                {
                    broadcast = weather.StageId switch
                    {
                        WeatherStageId.FreezingRain => "【二手收音机·早间】灰港气象台：冻雨持续，路面结冰，桥洞一带夜间气温跌破零下五度。",
                        WeatherStageId.EarlySnow => "【二手收音机·早间】连日降雪，老城区垃圾清运减量；青云国际烂尾楼严禁非法闯入。",
                        WeatherStageId.ExtremeBlizzard => "【二手收音机·早间】极寒红色预警！暴雪封城，能见度不足八米，多数商铺提前歇业。",
                        WeatherStageId.SpringThaw => "【二手收音机·早间】市政通知：主干道铲雪车恢复作业，融雪湿冷谨防流感。",
                        _ => "【二手收音机·早间】失真的老歌在风雪里沙沙响着，提醒你还活着。"
                    };
                }
                else if (time.MinuteOfDay == 750)
                {
                    broadcast = weather.StageId switch
                    {
                        WeatherStageId.FreezingRain => "【二手收音机·午间】回收站行情：雨天废纸压价，铁和铜线仍按秤收。",
                        WeatherStageId.EarlySnow => "【二手收音机·午间】老周废品站照常开门；面包店后门每天 21 点到 22 点清临期面包。",
                        WeatherStageId.ExtremeBlizzard => "【二手收音机·午间】暴雪期间废品收购价打七五折，便利店热食涨价，注意体面度。",
                        WeatherStageId.SpringThaw => "【二手收音机·午间】融雪天垃圾堆里什么都泡烂了，挑东西的时候留意玻璃。",
                        _ => "【二手收音机·午间】地方台插播了一段走调的天气预报。"
                    };
                }
                else
                {
                    broadcast = weather.StageId switch
                    {
                        WeatherStageId.FreezingRain => "【二手收音机·晚间】强冻雨持续，市政提醒切勿在公共隔间留宿。",
                        WeatherStageId.EarlySnow => "【二手收音机·晚间】青云国际烂尾楼又有人被抬下来，说是冻伤。",
                        WeatherStageId.ExtremeBlizzard => "【二手收音机·晚间】极寒红色预警持续，天黑后尽量别在街上停留。",
                        WeatherStageId.SpringThaw => "【二手收音机·晚间】雪化了，河岸的冰面脆得很，别踩上去。",
                        _ => "【二手收音机·晚间】失真的老歌在雪夜沙沙响着，提醒你还活着。"
                    };
                }
                bus?.Publish(new AudioCueEvent(AudioCueId.RadioStatic));
                bus?.Publish(new ToastNotificationEvent(broadcast));
            }

            // Spine 1: Day 1-3 Decency Collapse & Wire Hook Hint
            if (time.Day >= 2 && time.Day <= 3 && time.MinuteOfDay == 1290 && !_triggeredEventIds.Contains("spine_decency_collapse"))
            {
                TriggerPrompt(new StoryEventPrompt
                {
                    EventId = "spine_decency_collapse",
                    Title = "体面的剥落",
                    Body = "冷雨把军大衣浇透。店员隔着玻璃朝你摆手驱赶。后巷餐馆刚拎出黑垃圾袋，肚子里像有把钝刀在刮。",
                    Options =
                    {
                        new StoryEventOption { OptionId = "bend_hook", Label = "捡根粗铁丝弯成钩子翻垃圾桶", Hint = "体面-10，手记解锁自嘲记录，获粗铁丝" },
                        new StoryEventOption { OptionId = "endure_pride", Label = "咬牙忍住饥饿离开", Hint = "体面+5，意志-6" }
                    }
                }, bus);
                return;
            }

            // Spine 2: Day 13-16 Meet Lao Lang in Abandoned Bungalow / BridgeHub
            if (time.Day >= 13 && time.Day <= 17 && survival.CurrentZone == ZoneId.BridgeHub
                && HasCookedHotFoodOnce && !_triggeredEventIds.Contains("spine_meet_laolang"))
            {
                TriggerPrompt(new StoryEventPrompt
                {
                    EventId = "spine_meet_laolang",
                    Title = "雪夜废弃平房里的“老狼”",
                    Body = "初雪落下时，一个穿薄羽绒服的年轻男人缩在墙角发抖——家里被骗背了几百万债，他叫自己老狼。你铁盆里刚好煮好半盆热挂面。",
                    Options =
                    {
                        new StoryEventOption { OptionId = "share_noodles", Label = "把豁口铁盆递过去：凑合吃口热的", Hint = "人性+12，意志+10，老狼结伴同行" },
                        new StoryEventOption { OptionId = "keep_distance", Label = "沉默守住火堆，让他自生自灭", Hint = "人性-8，老狼离开" }
                    }
                }, bus);
                return;
            }

            // Spine 3: Day 27 Blizzard & Lao Lang Departure + Underpass Sweep
            if (time.Day >= 27 && !_triggeredEventIds.Contains("spine_blizzard_departure"))
            {
                if (ai.LaoLangStatus == LaoLangState.Dependent || ai.LaoLangStatus == LaoLangState.Mutual)
                {
                    TriggerPrompt(new StoryEventPrompt
                    {
                        EventId = "spine_blizzard_departure",
                        Title = "暴雪封城与凌晨告别",
                        Body = "极寒暴雪锁死了灰港的街道。天没亮，老狼收拾好口袋，往火堆旁放下两根火柴和一张写着老家地址的纸条：“哥，官司躲不过，我得回去扛了。你自己保重。”",
                        Options =
                        {
                            new StoryEventOption { OptionId = "send_off", Label = "拍拍他肩膀，收下告别纸条", Hint = "获得记忆碎片【老狼告别纸条】，触发空巢孤独" }
                        }
                    }, bus);
                    return;
                }
                else
                {
                    _triggeredEventIds.Add("spine_blizzard_departure");
                    journal.TryAddEntry("blizzard_d27", time, "暴雪封城", "零下二十多度，市政开始清理高架桥洞，废品站也打折歇业。只能往废墟深处找活路。", survival.Sanity, bus);
                }
            }

            // Spine 4: Day 30-36 Abandoned Park Old Zoo Bear Cage Memory
            if (time.Day >= 30 && survival.CurrentZone == ZoneId.AbandonedPark && !_triggeredEventIds.Contains("spine_zoo_memory"))
            {
                TriggerPrompt(new StoryEventPrompt
                {
                    EventId = "spine_zoo_memory",
                    Title = "旧兽舍的铁牌",
                    Body = "铁牌上还认得出“黑熊馆·禁投喂”。你以前在这里偷偷喂过一头病熊，也在这里跟人动过手。铁牌下面挂着一把锈锁。",
                    Options =
                    {
                        new StoryEventOption { OptionId = "remember_bear", Label = "把这件事记进手记", Hint = "人性+10，意志+12" }
                    }
                }, bus);
                return;
            }

            // Dynamic Sandbox Pool (Cooldown >= 4 days)
            if (time.Day - _lastDynamicEventDay >= 4 && time.MinuteOfDay >= 1080)
            {
                if (weather.AmbientTempC <= -4f && !_triggeredEventIds.Contains("dyn_runaway_youth"))
                {
                    _lastDynamicEventDay = time.Day;
                    TriggerPrompt(new StoryEventPrompt
                    {
                        EventId = "dyn_runaway_youth",
                        Title = "盲目学人“浪漫流浪”的蠢青年",
                        Body = "天桥底有个只带了半条薄毯的年轻人冻得嘴唇发紫，说是看了网上的故事跑来体验“自由流浪”。",
                        Options =
                        {
                            new StoryEventOption { OptionId = "scold_and_help", Label = "冷着脸训斥一顿，塞给他一口吃的赶回家", Hint = "人性+12，意志+6，饱腹/食物消耗" },
                            new StoryEventOption { OptionId = "ignore_youth", Label = "一句话不说转身走开", Hint = "无消耗，人性-5" }
                        }
                    }, bus);
                    return;
                }

                if (weather.StageId == WeatherStageId.ExtremeBlizzard && !_triggeredEventIds.Contains("dyn_accountant_box"))
                {
                    _lastDynamicEventDay = time.Day;
                    TriggerPrompt(new StoryEventPrompt
                    {
                        EventId = "dyn_accountant_box",
                        Title = "西装落魄前会计的遗物箱",
                        Body = "那个总在屋檐下擦开裂皮鞋、死活不肯翻垃圾桶的老会计今早没再出现，墙角只留着一只铁丝捆紧的小木箱。",
                        Options =
                        {
                            new StoryEventOption { OptionId = "open_box", Label = "撬开木箱收好遗物", Hint = "获得 蜂窝煤×2、旧退烧药×1、¥15" }
                        }
                    }, bus);
                    return;
                }
            }

        }

        private void TriggerPrompt(StoryEventPrompt prompt, IEventBus bus)
        {
            _triggeredEventIds.Add(prompt.EventId);
            ActivePrompt = prompt;
            bus?.Publish(new StoryEventTriggeredEvent(prompt));
        }

        public GameActionResult ResolveChoice(
            string eventId, string optionId,
            GameTime time,
            PlayerSurvivalState survival,
            InventorySystem inventory,
            AiEcosystemSimulator ai,
            JournalSystem journal,
            IEventBus bus)
        {
            if (ActivePrompt == null || !string.Equals(ActivePrompt.EventId, eventId, StringComparison.Ordinal))
                return new GameActionResult(false, "当前没有对应的剧情事件。");

            ActivePrompt = null;

            switch (eventId)
            {
                case "spine_decency_collapse":
                    if (optionId == "bend_hook")
                    {
                        survival.Decency = Math.Max(0f, survival.Decency - 10f);
                        inventory.AddItem("mat_wire", 1);
                        journal.TryAddEntry("j_decency", time, "先活着", "都活成这模样了，就别整那些虚头巴脑的体面了，先活着。", survival.Sanity, bus);
                    }
                    else
                    {
                        survival.Decency = Math.Min(100f, survival.Decency + 5f);
                        survival.Sanity = Math.Max(0f, survival.Sanity - 6f);
                    }
                    break;

                case "spine_meet_laolang":
                    if (optionId == "share_noodles")
                    {
                        ai.LaoLangStatus = LaoLangState.Mutual;
                        ai.LaoLangTrust = 40;
                        survival.Humanity = Math.Min(100f, survival.Humanity + 12f);
                        survival.Sanity = Math.Min(100f, survival.Sanity + 10f);
                        journal.TryAddEntry("j_laolang", time, "废土满汉全席", "两个大男人在四面透风的破屋里分一盆挂面加醋，姑且叫作豪宅夜宴。", survival.Sanity, bus);
                    }
                    else
                    {
                        ai.LaoLangStatus = LaoLangState.Departed;
                        survival.Humanity = Math.Max(0f, survival.Humanity - 8f);
                    }
                    break;

                case "spine_blizzard_departure":
                    ai.LaoLangStatus = LaoLangState.Departed;
                    survival.EmptyNestLonelyMinutes = 1440;
                    survival.CollectedMemoryIds.Add("quest_memory_wolf_note");
                    inventory.AddItem("quest_memory_wolf_note", 1);
                    inventory.AddItem("tool_lighter", 1);
                    journal.TryAddEntry("j_wolf_gone", time, "散场", "火堆旁重新只剩我一个人。有过短暂的热闹后，回头的冷风比第一天还要刺骨十倍。", survival.Sanity, bus);
                    break;

                case "spine_zoo_memory":
                    survival.Humanity = Math.Min(100f, survival.Humanity + 10f);
                    survival.Sanity = Math.Min(100f, survival.Sanity + 12f);
                    journal.TryAddEntry("j_zoo_bear", time, "0.01 不等于 0", "如果当年没有护着那头病熊，或许不会丢饭碗；但如果再来一次，消防斧还是会攥在手里。", survival.Sanity, bus);
                    break;

                case "dyn_runaway_youth":
                    if (optionId == "scold_and_help")
                    {
                        survival.Humanity = Math.Min(100f, survival.Humanity + 12f);
                        survival.Sanity = Math.Min(100f, survival.Sanity + 6f);
                        survival.Hunger = Math.Max(0f, survival.Hunger - 10f);
                        journal.TryAddEntry("j_youth", time, "流浪一点也不浪漫", "我骂他趁早滚回家去，流浪一点也不浪漫，那是活不下去的无奈。", survival.Sanity, bus);
                    }
                    else
                    {
                        survival.Humanity = Math.Max(0f, survival.Humanity - 5f);
                    }
                    break;

                case "dyn_accountant_box":
                    inventory.AddItem("fuel_coal_cinder", 2);
                    inventory.AddItem("med_antipyretic", 1);
                    survival.CashYuan += 15f;
                    journal.TryAddEntry("j_accountant", time, "擦亮的皮鞋", "他走的时候把箱子留在了风雪里，至少比冻死在路边体面些。", survival.Sanity, bus);
                    break;
            }

            return new GameActionResult(true, "已做出抉择。");
        }

        public static void EvaluateDay46Ending(GameTime time, PlayerSurvivalState survival, IEventBus bus)
        {
            if (!survival.IsAlive)
            {
                survival.ReachedEnding = EndingType.NamelessNight;
                bus?.Publish(new EndingReachedEvent(
                    EndingType.NamelessNight,
                    "结局一：【无名寒夜】",
                    "清晨的铲雪车轰鸣驶过，雪堆旁露出一角褪色的军大衣下摆和裂口小丑面具。那把消防斧安静插在冻土里，手记被冻硬翻开在最后一页。",
                    time.Day));
                return;
            }

            bool goodHumanity = survival.Humanity >= 60f;
            bool enoughMemories = survival.CollectedMemoryIds.Count >= 4;
            bool enoughCash = survival.CashYuan >= 180f;

            if (goodHumanity && enoughMemories && enoughCash)
            {
                survival.ReachedEnding = EndingType.WalkTheRoadAgain;
                bus?.Publish(new EndingReachedEvent(
                    EndingType.WalkTheRoadAgain,
                    "结局三：【重走来时路】",
                    "融雪的阳光照进桥洞时，你在手记末页写下：“既然巅峰留不住，那就重走来时路。”你第一次摘下小丑面具，露出左颊旧伤疤，拎着背包向清晨早点摊的人流走去。",
                    time.Day));
            }
            else
            {
                survival.ReachedEnding = EndingType.ConcreteGhost;
                bus?.Publish(new EndingReachedEvent(
                    EndingType.ConcreteGhost,
                    "结局二：【水泥幽灵】",
                    "靠着“左眼人性，右眼兽性”的生存纪律，你熬过了最冷的 45 天。你磨亮消防斧、修补好大衣，戴着裂口小丑面具消失在灰港水泥森林的阴影里——已解锁【无尽寒冬沙盒】。",
                    time.Day));
            }
        }
    }
}

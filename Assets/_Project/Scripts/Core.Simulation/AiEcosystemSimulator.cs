using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Simulation
{
    public sealed class NpcEntityState
    {
        public string NpcId { get; set; } = string.Empty;
        public NpcKind Kind { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public ZoneId Zone { get; set; }
        public int FloorIndex { get; set; }
        public Vector2D Position { get; set; }
        public Vector2D HomePosition { get; set; }
        public float Health { get; set; } = 100f;
        public GuardState GuardState { get; set; } = GuardState.Patrol;
        public StrayDogState DogState { get; set; } = StrayDogState.Foraging;
        public int DogFeedCount { get; set; }
        public float AlertTimerMinutes { get; set; }
        public bool IsDefeated { get; set; }
        public string BarkLine { get; set; } = string.Empty;
        public int BarkTimer { get; set; }
    }

    public sealed class AiEcosystemSimulator
    {
        private readonly IReadOnlyDifficultyProvider _difficulty;
        private readonly Random _rng;

        public List<NpcEntityState> Actors { get; } = new List<NpcEntityState>();
        public LaoLangState LaoLangStatus { get; set; } = LaoLangState.Dormant;
        public int LaoLangTrust { get; set; } = 0;
        public bool LaoLangFedToday { get; set; }
        public int DistrictAlertCooldownMinutes { get; set; }
        public bool HasTrustedDog => FindTrustedDog() != null;

        public AiEcosystemSimulator(IReadOnlyDifficultyProvider difficulty, int seed = 777)
        {
            _difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            _rng = new Random(seed);
            SeedDefaultActors();
        }

        private void SeedDefaultActors()
        {
            Actors.Clear();

            // Lao Zhou at BridgeHub
            Actors.Add(new NpcEntityState
            {
                NpcId = "npc_laozhou",
                Kind = NpcKind.LaoZhou,
                DisplayName = "废品站老周",
                Zone = ZoneId.BridgeHub,
                Position = new Vector2D(-4.6f, 2.5f),
                HomePosition = new Vector2D(-4.6f, 2.5f)
            });

            // Lao Lang (initially dormant until Day 13-16 event)
            Actors.Add(new NpcEntityState
            {
                NpcId = "npc_laolang",
                Kind = NpcKind.LaoLang,
                DisplayName = "老狼",
                Zone = ZoneId.BridgeHub,
                Position = new Vector2D(7.8f, 4.8f),
                HomePosition = new Vector2D(7.8f, 4.8f)
            });

            // Security Guards
            Actors.Add(new NpcEntityState
            {
                NpcId = "guard_street",
                Kind = NpcKind.SecurityGuard,
                DisplayName = "商业街巡查保安",
                Zone = ZoneId.CommercialStreet,
                Position = new Vector2D(-2.0f, 1.0f),
                HomePosition = new Vector2D(-2.0f, 1.0f)
            });
            Actors.Add(new NpcEntityState
            {
                NpcId = "guard_hub",
                Kind = NpcKind.SecurityGuard,
                DisplayName = "市政清查员",
                Zone = ZoneId.BridgeHub,
                Position = new Vector2D(6.0f, -6.5f),
                HomePosition = new Vector2D(6.0f, -6.5f)
            });

            // Stray Dogs (Ex-Zookeeper dual-track AI)
            Actors.Add(new NpcEntityState
            {
                NpcId = "dog_building",
                Kind = NpcKind.StrayDog,
                DisplayName = "瘦弱流浪黑犬",
                Zone = ZoneId.UnfinishedBuilding,
                FloorIndex = 0,
                Position = new Vector2D(5.5f, 3.5f),
                HomePosition = new Vector2D(5.5f, 3.5f),
                Health = 70f
            });
            Actors.Add(new NpcEntityState
            {
                NpcId = "dog_park",
                Kind = NpcKind.StrayDog,
                DisplayName = "游乐场野狗",
                Zone = ZoneId.AbandonedPark,
                FloorIndex = 0,
                Position = new Vector2D(-2.5f, 2.5f),
                HomePosition = new Vector2D(-2.5f, 2.5f),
                Health = 70f
            });

            // Thugs / Raiders
            Actors.Add(new NpcEntityState
            {
                NpcId = "thug_building",
                Kind = NpcKind.Thug,
                DisplayName = "烂尾楼抢地盘恶霸",
                Zone = ZoneId.UnfinishedBuilding,
                FloorIndex = 1,
                Position = new Vector2D(-1.5f, -3.5f),
                HomePosition = new Vector2D(-1.5f, -3.5f),
                Health = 110f
            });
            Actors.Add(new NpcEntityState
            {
                NpcId = "thug_mall",
                Kind = NpcKind.Thug,
                DisplayName = "商场废墟掠夺者",
                Zone = ZoneId.AbandonedMall,
                FloorIndex = 1,
                Position = new Vector2D(1.5f, -1.5f),
                HomePosition = new Vector2D(1.5f, -1.5f),
                Health = 120f
            });

            // Transparent passersby pool (CommercialStreet & BridgeHub)
            for (int i = 0; i < 10; i++)
            {
                Actors.Add(new NpcEntityState
                {
                    NpcId = $"passerby_st_{i}",
                    Kind = NpcKind.Passerby,
                    DisplayName = "匆忙路人",
                    Zone = ZoneId.CommercialStreet,
                    Position = new Vector2D(-9f + i * 2f, (i % 2 == 0 ? 1.5f : -4.5f)),
                    HomePosition = new Vector2D(-9f + i * 2f, (i % 2 == 0 ? 1.5f : -4.5f))
                });
            }
            for (int i = 0; i < 4; i++)
            {
                Actors.Add(new NpcEntityState
                {
                    NpcId = $"passerby_hub_{i}",
                    Kind = NpcKind.Passerby,
                    DisplayName = "匆忙路人",
                    Zone = ZoneId.BridgeHub,
                    Position = new Vector2D(-7f + i * 4.5f, -7.5f),
                    HomePosition = new Vector2D(-7f + i * 4.5f, -7.5f)
                });
            }
        }

        public NpcEntityState FindTrustedDog()
        {
            for (int i = 0; i < Actors.Count; i++)
            {
                if (Actors[i].Kind == NpcKind.StrayDog && Actors[i].DogState == StrayDogState.Trusted)
                    return Actors[i];
            }
            return null;
        }

        public void OnNoiseEmitted(NoiseEmittedEvent noise, IEventBus bus)
        {
            for (int i = 0; i < Actors.Count; i++)
            {
                var actor = Actors[i];
                if (actor.IsDefeated || actor.Zone != noise.Zone) continue;

                float dist = Vector2D.Distance(actor.Position, noise.Position);
                if (dist <= noise.RadiusMeters)
                {
                    if (actor.Kind == NpcKind.SecurityGuard && actor.GuardState == GuardState.Patrol)
                    {
                        actor.GuardState = GuardState.Alert;
                        actor.AlertTimerMinutes = 8f;
                        actor.BarkLine = "什么动静？！";
                        actor.BarkTimer = 5;
                        bus?.Publish(new AudioCueEvent(AudioCueId.GuardWhistle));
                    }
                    else if (actor.Kind == NpcKind.Thug)
                    {
                        actor.AlertTimerMinutes = 10f;
                        actor.BarkLine = "谁在里面砸门？";
                        actor.BarkTimer = 5;
                    }
                }
            }
        }

        public void OnSmokeEmitted(SmokeEmittedEvent smoke, WorldState world, IEventBus bus)
        {
            if (smoke.SmokeLevel < 3) return;
            for (int i = 0; i < Actors.Count; i++)
            {
                var actor = Actors[i];
                if (actor.Kind != NpcKind.SecurityGuard || actor.Zone != smoke.Zone) continue;
                float dist = Vector2D.Distance(actor.Position, smoke.Position);
                if (dist <= 35f && actor.GuardState == GuardState.Patrol)
                {
                    actor.GuardState = GuardState.Alert;
                    actor.AlertTimerMinutes = 6f;
                    actor.BarkLine = "哪儿冒这么大黑烟！";
                    actor.BarkTimer = 5;
                    bus?.Publish(new AudioCueEvent(AudioCueId.GuardWhistle));
                }
            }
        }

        public void StepOneMinute(
            PlayerSurvivalState survival,
            PlayerThermalState thermalState,
            ThermalSnapshot thermal,
            WeatherSnapshot weather,
            InventorySystem inventory,
            WorldState world,
            GameTime time,
            IEventBus bus)
        {
            if (DistrictAlertCooldownMinutes > 0) DistrictAlertCooldownMinutes--;
            if (time.MinuteOfDay == 360) LaoLangFedToday = false;

            float aggroMult = _difficulty.Current.EnemyAggroMultiplier;

            // Trusted dog stays near player's claimed shelter or follows safely
            var trustedDog = FindTrustedDog();
            if (trustedDog != null && trustedDog.Zone != survival.CurrentZone)
            {
                trustedDog.Zone = survival.CurrentZone;
                trustedDog.FloorIndex = survival.CurrentFloor;
                trustedDog.Position = new Vector2D(thermalState.Position.X + 1.4f, thermalState.Position.Z + 1.0f);
            }

            // Lao Lang Mutual task: occasionally gathers dry cardboard into player's shelter/inventory
            if (LaoLangStatus == LaoLangState.Mutual && time.MinuteOfDay == 780) // 13:00
            {
                if (inventory.CanAddItem("fuel_cardboard", 1))
                {
                    inventory.AddItem("fuel_cardboard", 1);
                    bus?.Publish(new ToastNotificationEvent("老狼白天捡回了一捆干废纸箱塞进背包。"));
                }
            }

            for (int i = 0; i < Actors.Count; i++)
            {
                var actor = Actors[i];
                if (actor.BarkTimer > 0)
                {
                    actor.BarkTimer--;
                    if (actor.BarkTimer == 0) actor.BarkLine = string.Empty;
                }

                if (actor.IsDefeated) continue;

                if (actor.Kind == NpcKind.Passerby)
                {
                    StepPasserby(actor, thermalState, survival, time);
                    continue;
                }

                if (actor.Zone != survival.CurrentZone || actor.FloorIndex != survival.CurrentFloor) continue;

                float dist = Vector2D.Distance(actor.Position, thermalState.Position);

                switch (actor.Kind)
                {
                    case NpcKind.SecurityGuard:
                        StepGuard(actor, dist, survival, thermalState, weather, world, time, aggroMult, bus);
                        break;

                    case NpcKind.StrayDog:
                        StepStrayDog(actor, dist, survival, thermalState, aggroMult, bus);
                        break;

                    case NpcKind.Thug:
                        StepThug(actor, dist, survival, thermalState, thermal, inventory, aggroMult, bus);
                        break;
                }
            }
        }

        private void StepPasserby(NpcEntityState actor, PlayerThermalState player, PlayerSurvivalState survival, GameTime time)
        {
            if (actor.Zone != survival.CurrentZone) return;

            // Simple sidewalk patrol + 1.8m lateral avoidance of the 192cm masked protagonist
            float speed = 0.85f;
            float phase = (time.TotalMinutesElapsed % 24) / 24f * (float)(Math.PI * 2.0);
            float targetX = actor.HomePosition.X + (float)Math.Sin(phase + actor.HomePosition.Z) * 3.5f;
            float targetZ = actor.HomePosition.Z;

            float dx = targetX - actor.Position.X;
            float dz = targetZ - actor.Position.Z;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len > 0.05f)
            {
                actor.Position = new Vector2D(actor.Position.X + (dx / len) * speed, actor.Position.Z + (dz / len) * speed);
            }

            float distToPlayer = Vector2D.Distance(actor.Position, player.Position);
            if (distToPlayer < 1.8f)
            {
                float awayX = actor.Position.X - player.Position.X;
                float awayZ = actor.Position.Z - player.Position.Z;
                float awayLen = Math.Max(0.1f, (float)Math.Sqrt(awayX * awayX + awayZ * awayZ));
                actor.Position = new Vector2D(
                    player.Position.X + (awayX / awayLen) * 1.9f,
                    player.Position.Z + (awayZ / awayLen) * 1.9f);
            }
        }

        private void StepGuard(
            NpcEntityState guard, float dist, PlayerSurvivalState survival, PlayerThermalState player,
            WeatherSnapshot weather, WorldState world, GameTime time, float aggroMult, IEventBus bus)
        {
            // ATM overnight eviction after dawn
            bool sleepingInAtm = thermalSleepingAtm(survival);
            bool smokeActive = false;
            foreach (var s in world.GetSheltersInZone(guard.Zone))
            {
                if (s.IsFireLit && s.CurrentSmokeLevel >= 3) smokeActive = true;
            }

            if (guard.GuardState == GuardState.Patrol)
            {
                // Patrol oscillation
                float offset = (float)Math.Sin(time.TotalMinutesElapsed * 0.25) * 4.0f;
                guard.Position = new Vector2D(guard.HomePosition.X + offset, guard.HomePosition.Z);

                bool beggingNear = survival.IsBegging && dist < 10f;
                bool suspicious = (dist < 6.0f && player.IsWearingMask && survival.CurrentZone == ZoneId.CommercialStreet)
                                  || smokeActive
                                  || sleepingInAtm
                                  || beggingNear;
                if (suspicious && dist < 12f)
                {
                    guard.GuardState = GuardState.Alert;
                    guard.AlertTimerMinutes = Math.Max(2f, 4f / aggroMult);
                    guard.BarkLine = sleepingInAtm ? "ATM里不准过夜！"
                        : (beggingNear ? "喂！这里不准长时间乞讨，赶紧走！" : "喂！戴面具的别鬼鬼祟祟！");
                    guard.BarkTimer = 4;
                    bus?.Publish(new AudioCueEvent(AudioCueId.GuardWhistle));
                }
            }
            else if (guard.GuardState == GuardState.Alert)
            {
                MoveToward(guard, player.Position, 1.3f);
                guard.AlertTimerMinutes -= 1f;

                if (dist > 14f && !smokeActive && !sleepingInAtm)
                {
                    guard.GuardState = GuardState.Patrol;
                    return;
                }

                if (guard.AlertTimerMinutes <= 0f || dist < 2.2f)
                {
                    guard.GuardState = GuardState.Evict;
                    if (smokeActive)
                    {
                        foreach (var s in world.GetSheltersInZone(guard.Zone))
                        {
                            if (s.IsFireLit && s.CurrentSmokeLevel >= 3)
                            {
                                s.RemainingFuelMinutes = 0f;
                                s.CurrentFireHeatBonusC = 0f;
                                s.CurrentSmokeLevel = 0;
                            }
                        }
                        bus?.Publish(new ToastNotificationEvent("巡查保安踢灭了冒浓烟的火堆！", isWarning: true));
                    }
                    else
                    {
                        float sanityHit = player.IsWearingMask ? 4f : 8f;
                        survival.Sanity = Math.Max(0f, survival.Sanity - sanityHit);
                        survival.IsBegging = false;
                        if (thermalSleepingAtm(survival))
                        {
                            survival.SleepRemainingMinutes = 0;
                            player.IsSleeping = false;
                            bus?.Publish(new SleepInterruptedEvent("保安驱离ATM隔间"));
                        }
                        bus?.Publish(new ToastNotificationEvent("被保安强行驱离现场，心理防线受挫。", isWarning: true));
                    }
                    guard.AlertTimerMinutes = 5f;
                }
            }
            else if (guard.GuardState == GuardState.Evict)
            {
                guard.AlertTimerMinutes -= 1f;
                if (guard.AlertTimerMinutes <= 0f)
                {
                    guard.GuardState = GuardState.Patrol;
                    guard.Position = guard.HomePosition;
                }
            }
        }

        private static bool thermalSleepingAtm(PlayerSurvivalState survival) =>
            survival.SleepRemainingMinutes > 0 && survival.ActiveSleepShelterId.Contains("atm");

        private void StepStrayDog(
            NpcEntityState dog, float dist, PlayerSurvivalState survival, PlayerThermalState player, float aggroMult, IEventBus bus)
        {
            if (dog.DogState == StrayDogState.Trusted)
            {
                // Night watch alert against thugs
                for (int i = 0; i < Actors.Count; i++)
                {
                    var other = Actors[i];
                    if (other.Kind == NpcKind.Thug && !other.IsDefeated && other.Zone == survival.CurrentZone
                        && Vector2D.Distance(other.Position, player.Position) < 12f)
                    {
                        dog.BarkLine = "汪！汪！（预警！）";
                        dog.BarkTimer = 4;
                        bus?.Publish(new AudioCueEvent(AudioCueId.DogBark));
                        if (survival.SleepRemainingMinutes > 0)
                        {
                            survival.SleepRemainingMinutes = 0;
                            player.IsSleeping = false;
                            bus?.Publish(new SleepInterruptedEvent("预警犬狂吠惊醒：附近有掠夺者靠近！"));
                        }
                    }
                }
                return;
            }

            if (dog.DogState == StrayDogState.Flee)
            {
                dog.AlertTimerMinutes -= 1f;
                if (dog.AlertTimerMinutes <= 0f)
                {
                    dog.DogState = StrayDogState.Foraging;
                    dog.Position = dog.HomePosition;
                }
                return;
            }

            if (dog.DogState == StrayDogState.Foraging)
            {
                if (dist < 10.0f)
                {
                    dog.DogState = StrayDogState.Watchful;
                    dog.BarkLine = "呜……（低吼警戒）";
                    dog.BarkTimer = 4;
                }
            }
            else if (dog.DogState == StrayDogState.Watchful)
            {
                if (dist > 13.0f)
                {
                    dog.DogState = StrayDogState.Foraging;
                    return;
                }

                // Ex-Zookeeper dual-track: crouching gently calms dog; rushing/standing too close turns hostile
                if (survival.IsCrouching && dist < 7.0f)
                {
                    dog.DogState = StrayDogState.Calm;
                    dog.BarkLine = "（鼻子抽动，不再低吼）";
                    dog.BarkTimer = 4;
                    bus?.Publish(new ToastNotificationEvent("你用前饲养员的经验蹲低身姿避开眼神直视，野狗安静了下来（可尝试投喂）。"));
                }
                else if (dist < 3.6f && !survival.IsCrouching)
                {
                    dog.DogState = StrayDogState.Hostile;
                    dog.BarkLine = "汪！！";
                    dog.BarkTimer = 3;
                    bus?.Publish(new AudioCueEvent(AudioCueId.DogBark));
                }
            }
            else if (dog.DogState == StrayDogState.Calm)
            {
                if (!survival.IsCrouching && dist < 2.5f && dog.DogFeedCount == 0)
                {
                    dog.DogState = StrayDogState.Watchful;
                }
            }
            else if (dog.DogState == StrayDogState.Hostile)
            {
                MoveToward(dog, player.Position, 2.2f);
                if (dist <= 2.2f)
                {
                    float dmg = 9.0f * aggroMult;
                    survival.Health = Math.Max(0f, survival.Health - dmg);
                    dog.BarkLine = "咬！";
                    dog.BarkTimer = 3;
                    bus?.Publish(new AudioCueEvent(AudioCueId.DogBark));
                    bus?.Publish(new ToastNotificationEvent($"被狂躁野狗咬伤！HP -{dmg:F0}", isWarning: true));
                }
                else if (dist > 14f)
                {
                    dog.DogState = StrayDogState.Watchful;
                }
            }
        }

        private void StepThug(
            NpcEntityState thug, float dist, PlayerSurvivalState survival, PlayerThermalState player,
            ThermalSnapshot thermal, InventorySystem inventory, float aggroMult, IEventBus bus)
        {
            if (dist > 9.0f) return;

            // 8m deterrence check (docs/05 Section 1.4)
            bool intimidating = survival.HasFireAxe && thermal.Stage < HypothermiaStage.HypothermiaI && inventory.GetTotalWeightKg() <= inventory.BaseMaxCarryWeightKg;
            if (thug.AlertTimerMinutes <= 0f && intimidating)
            {
                double deterRoll = _rng.NextDouble();
                if (deterRoll < 0.60 / aggroMult)
                {
                    thug.BarkLine = "啧，这大块头拎着消防斧，别惹他！";
                    thug.BarkTimer = 5;
                    thug.AlertTimerMinutes = 20f;
                    // Step back away from player
                    MoveAway(thug, player.Position, 3.0f);
                    return;
                }
            }

            if (thug.AlertTimerMinutes > 0f && intimidating)
            {
                thug.AlertTimerMinutes -= 1f;
                return;
            }

            MoveToward(thug, player.Position, 1.8f);
            if (dist <= 2.1f)
            {
                float dmg = 11.0f * aggroMult;
                survival.Health = Math.Max(0f, survival.Health - dmg);
                thug.BarkLine = "把包里值钱的留下！";
                thug.BarkTimer = 3;
                if (survival.CashYuan >= 2f && _rng.NextDouble() < 0.35)
                {
                    float stolen = Math.Min(survival.CashYuan, 3.0f);
                    survival.CashYuan -= stolen;
                    bus?.Publish(new ToastNotificationEvent($"遭恶霸殴打抢劫！HP -{dmg:F0}，被抢走 ¥{stolen:F1}", isWarning: true));
                }
                else
                {
                    bus?.Publish(new ToastNotificationEvent($"遭废墟掠夺者袭击！HP -{dmg:F0}（按左键挥消防斧反击！）", isWarning: true));
                }
            }
        }

        public GameActionResult FeedStrayDog(string npcId, InventorySystem inventory, PlayerSurvivalState survival, IEventBus bus)
        {
            NpcEntityState dog = null;
            for (int i = 0; i < Actors.Count; i++)
            {
                if (string.Equals(Actors[i].NpcId, npcId, StringComparison.Ordinal) && Actors[i].Kind == NpcKind.StrayDog)
                {
                    dog = Actors[i];
                    break;
                }
            }

            if (dog == null) return new GameActionResult(false, "附近没有可投喂的流浪犬。");
            if (dog.DogState == StrayDogState.Trusted) return new GameActionResult(true, "它已经是你的忠实预警犬了。");
            if (dog.DogState == StrayDogState.Hostile) return new GameActionResult(false, "它正处于攻击状态，请先蹲下安抚或用斧头逼退！");

            string[] acceptedFoods = { "food_hot_spam", "food_canned_spam", "food_trash_leftovers", "food_bakery_bread", "food_steamed_bun" };
            string chosenFood = null;
            foreach (string fid in acceptedFoods)
            {
                if (inventory.HasItem(fid, 1))
                {
                    chosenFood = fid;
                    break;
                }
            }

            if (chosenFood == null)
                return new GameActionResult(false, "背包里没有可喂食的食物（罐头/面包/馒头/剩食）。");

            inventory.RemoveItem(chosenFood, 1);
            dog.DogFeedCount++;
            survival.Humanity = Math.Min(100f, survival.Humanity + 6f);
            survival.Sanity = Math.Min(100f, survival.Sanity + 5f);

            if (dog.DogFeedCount >= 3)
            {
                dog.DogState = StrayDogState.Trusted;
                dog.BarkLine = "呜汪！（亲昵摇尾）";
                dog.BarkTimer = 6;
                bus?.Publish(new ToastNotificationEvent("累计投喂 3 次，瘦弱流浪犬彻底信任了你！它将随行并在夜间为你预警！"));
            }
            else
            {
                dog.DogState = StrayDogState.Calm;
                dog.BarkLine = $"（狼吞虎咽，好感 {dog.DogFeedCount}/3）";
                dog.BarkTimer = 5;
                bus?.Publish(new ToastNotificationEvent($"你蹲下把食物推向流浪犬（驯服进度 {dog.DogFeedCount}/3）。"));
            }

            return new GameActionResult(true, $"投喂成功 ({dog.DogFeedCount}/3)");
        }

        public GameActionResult SwingAxeCombat(PlayerSurvivalState survival, PlayerThermalState player, bool heavySwing, IEventBus bus)
        {
            if (!survival.HasFireAxe || survival.AxeDurability <= 0f)
                return new GameActionResult(false, "消防斧损坏，无法挥砍！");

            float stamCost = heavySwing ? 22f : 12f;
            if (survival.Stamina < stamCost)
                return new GameActionResult(false, "体力不足以挥动消防斧！");

            survival.Stamina -= stamCost;
            survival.Hunger = Math.Max(0f, survival.Hunger - (heavySwing ? 2.0f : 1.0f));
            bus?.Publish(new AudioCueEvent(AudioCueId.AxeChopWood));

            NpcEntityState target = null;
            float bestDist = 3.2f;
            for (int i = 0; i < Actors.Count; i++)
            {
                var a = Actors[i];
                if (a.IsDefeated || a.Zone != survival.CurrentZone || a.FloorIndex != survival.CurrentFloor) continue;
                if (a.Kind != NpcKind.StrayDog && a.Kind != NpcKind.Thug) continue;
                if (a.DogState == StrayDogState.Trusted) continue;

                float d = Vector2D.Distance(a.Position, player.Position);
                if (d < bestDist)
                {
                    bestDist = d;
                    target = a;
                }
            }

            if (target == null)
            {
                return new GameActionResult(true, "消防斧破空劈下，四周无人受伤。");
            }

            float dmg = (heavySwing ? 55f : 32f) * survival.AxeSharpness;
            target.Health -= dmg;
            survival.AxeDurability = Math.Max(0f, survival.AxeDurability - 1.5f);

            if (target.Kind == NpcKind.StrayDog)
            {
                if (target.Health <= 20f)
                {
                    target.DogState = StrayDogState.Flee;
                    target.AlertTimerMinutes = 30f;
                    target.BarkLine = "嗷呜！（夹尾逃窜）";
                    target.BarkTimer = 5;
                    bus?.Publish(new ToastNotificationEvent("一记消防斧重击吓退了狂躁野狗！"));
                }
                else
                {
                    target.DogState = StrayDogState.Hostile;
                }
            }
            else if (target.Kind == NpcKind.Thug)
            {
                if (target.Health <= 0f)
                {
                    target.IsDefeated = true;
                    target.BarkLine = "倒地呻吟……";
                    survival.CashYuan += 5.0f;
                    survival.Humanity = Math.Max(0f, survival.Humanity - 3f);
                    bus?.Publish(new ToastNotificationEvent("击退恶霸，从他掉落的口袋捡到 ¥5.0。"));
                }
                else
                {
                    target.BarkLine = "哎哟！这疯子真砍啊！";
                    target.BarkTimer = 4;
                    MoveAway(target, player.Position, 2.5f);
                }
            }

            return new GameActionResult(true, $"命中 {target.DisplayName}，造成 {dmg:F0} 伤害！");
        }

        private static void MoveToward(NpcEntityState actor, Vector2D target, float step)
        {
            float dx = target.X - actor.Position.X;
            float dz = target.Z - actor.Position.Z;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len > 0.1f)
            {
                float move = Math.Min(step, len);
                actor.Position = new Vector2D(actor.Position.X + (dx / len) * move, actor.Position.Z + (dz / len) * move);
            }
        }

        private static void MoveAway(NpcEntityState actor, Vector2D threat, float step)
        {
            float dx = actor.Position.X - threat.X;
            float dz = actor.Position.Z - threat.Z;
            float len = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dz * dz));
            actor.Position = new Vector2D(actor.Position.X + (dx / len) * step, actor.Position.Z + (dz / len) * step);
        }
    }
}

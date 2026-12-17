using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Simulation;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>
    /// Bridges the reusable AiEcosystemSimulator into the continuous Iso world. Actors keep
    /// their existing patrol/alert/evict, thug, passerby and stray-dog state machines, while
    /// this partial creates visible actors, moves their sprites and exposes axe combat.
    /// </summary>
    public sealed partial class IsoGameSession
    {
        private readonly WorldState _aiWorld = new WorldState();
        private readonly Dictionary<string, string> _aiEntityIdByActor = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _aiLastBark = new Dictionary<string, string>(StringComparer.Ordinal);
        private IsoEntity _laoLangEntity;

        private void ConfigureAiForWorld()
        {
            // Extra actors for the expanded 320x240 Grayport ruins: a second raider and a second wild dog.
            if (FindActor("thug_unfinished") == null)
            {
                AiEcosystem.Actors.Add(new NpcEntityState
                {
                    NpcId = "thug_unfinished",
                    Kind = NpcKind.Thug,
                    DisplayName = "烂尾楼里的掠夺者",
                    Zone = ZoneId.UnfinishedBuilding,
                    Position = new Vector2D(256f, 86f),
                    HomePosition = new Vector2D(256f, 86f)
                });
            }
            if (FindActor("dog_park_2") == null)
            {
                AiEcosystem.Actors.Add(new NpcEntityState
                {
                    NpcId = "dog_park_2",
                    Kind = NpcKind.StrayDog,
                    DisplayName = "野狗群里的黑狗",
                    Zone = ZoneId.AbandonedPark,
                    Position = new Vector2D(264f, 194f),
                    HomePosition = new Vector2D(264f, 194f),
                    Health = 70f
                });
            }

            for (int i = 0; i < AiEcosystem.Actors.Count; i++)
            {
                var actor = AiEcosystem.Actors[i];
                switch (actor.NpcId)
                {
                    case "npc_laozhou":
                        MoveActor(actor, ZoneId.BridgeHub, 47f, 94f);
                        break;
                    case "npc_laolang":
                        MoveActor(actor, ZoneId.BridgeHub, 16f, 130f);
                        break;
                    case "guard_street":
                        actor.DisplayName = "商业街巡查保安";
                        MoveActor(actor, ZoneId.CommercialStreet, 146f, 113f);
                        break;
                    case "guard_hub":
                        actor.DisplayName = "桥洞市政清查员";
                        MoveActor(actor, ZoneId.BridgeHub, 22f, 108f);
                        break;
                    case "dog_building":
                        actor.DisplayName = "面包店后巷的流浪狗";
                        MoveActor(actor, ZoneId.OldResidential, 136f, 147f);
                        break;
                    case "dog_park":
                        actor.DisplayName = "游乐场野狗";
                        MoveActor(actor, ZoneId.AbandonedPark, 258f, 188f);
                        break;
                    case "dog_park_2":
                        actor.DisplayName = "野狗群里的黑狗";
                        MoveActor(actor, ZoneId.AbandonedPark, 264f, 194f);
                        break;
                    case "thug_building":
                        actor.DisplayName = "老居民区的恶霸";
                        MoveActor(actor, ZoneId.OldResidential, 128f, 82f);
                        break;
                    case "thug_mall":
                        actor.DisplayName = "商场废墟掠夺者";
                        MoveActor(actor, ZoneId.AbandonedMall, 272f, 148f);
                        break;
                    case "thug_unfinished":
                        actor.DisplayName = "烂尾楼里的掠夺者";
                        MoveActor(actor, ZoneId.UnfinishedBuilding, 256f, 86f);
                        break;
                    default:
                        if (actor.Kind == NpcKind.Passerby)
                        {
                            bool east = actor.NpcId.Contains("_st_");
                            float x = east ? 110f + (i % 6) * 14f : 32f + (i % 4) * 10f;
                            float y = (i % 2 == 0) ? 113f : 118f;
                            MoveActor(actor, east ? ZoneId.CommercialStreet : ZoneId.BridgeHub, x, y);
                        }
                        break;
                }
            }

            _aiEntityIdByActor["npc_laozhou"] = "laozhou";
            LinkGuard("guard_street", "商业街巡查保安", "prop_guard", "portrait_guard");
            LinkGuard("guard_hub", "桥洞市政清查员", "prop_guard", "portrait_guard");
            LinkThug("thug_building", "老居民区的恶霸", "prop_thug", "portrait_thug");
            LinkThug("thug_mall", "商场废墟掠夺者", "prop_thug", "portrait_thug");
            LinkThug("thug_unfinished", "烂尾楼里的掠夺者", "prop_thug", "portrait_thug");
            LinkPasserby("passerby_st_0", "prop_passerby_a", "portrait_passerby");
            LinkPasserby("passerby_st_1", "prop_passerby_b", "portrait_passerby");
            LinkPasserby("passerby_st_2", "prop_passerby_c", "portrait_passerby");
            LinkPasserby("passerby_hub_0", "prop_passerby_a", "portrait_passerby");
            LinkPasserby("passerby_hub_1", "prop_passerby_b", "portrait_passerby");
            LinkPasserby("passerby_hub_2", "prop_passerby_c", "portrait_passerby");

            var stray = World.FindEntity("stray_dog");
            if (stray?.Dog != null)
            {
                stray.Dog.DogId = "dog_building";
                _aiEntityIdByActor["dog_building"] = stray.Id;
                var actor = FindActor("dog_building");
                if (actor != null)
                {
                    actor.Zone = ZoneId.OldResidential;
                    actor.Position = new Vector2D(stray.X, stray.Y);
                    actor.DogState = StrayDogState.Foraging;
                }
            }

            var dogActor = FindActor("dog_park");
            if (dogActor != null)
            {
                CreateDogEntity(dogActor, "ai_dog_park", "游乐场野狗", new[] { "一条夹着尾巴的野狗，正从旋转木马后盯着你。" });
            }
            var dogActor2 = FindActor("dog_park_2");
            if (dogActor2 != null)
            {
                CreateDogEntity(dogActor2, "ai_dog_park_2", "野狗群里的黑狗", new[] { "黑狗压低身子，喉咙里滚着威胁的低吼。" });
            }
        }

        private void CreateDogEntity(NpcEntityState actor, string id, string name, string[] lines)
        {
            var dog = new IsoEntity
            {
                Id = id,
                DisplayName = name,
                ArtKey = "prop_dog_hostile",
                Kind = IsoEntityKind.Dog,
                X = actor.Position.X,
                Y = actor.Position.Z,
                BlocksMovement = false,
                Dog = new IsoDogState
                {
                    DogId = actor.NpcId,
                    Lines = lines
                }
            };
            dog.Cells.Add(new IsoCell(IsoWorld.RoundToCell(dog.X), IsoWorld.RoundToCell(dog.Y)));
            World.AddEntity(dog);
            _aiEntityIdByActor[actor.NpcId] = dog.Id;
        }

        private static void MoveActor(NpcEntityState actor, ZoneId zone, float x, float z)
        {
            actor.Zone = zone;
            actor.FloorIndex = 0;
            actor.Position = new Vector2D(x, z);
            actor.HomePosition = new Vector2D(x, z);
        }

        private NpcEntityState FindActor(string id)
        {
            for (int i = 0; i < AiEcosystem.Actors.Count; i++)
            {
                if (string.Equals(AiEcosystem.Actors[i].NpcId, id, StringComparison.Ordinal)) return AiEcosystem.Actors[i];
            }
            return null;
        }

        private void LinkGuard(string actorId, string name, string art, string portrait)
        {
            var actor = FindActor(actorId);
            if (actor == null) return;
            CreateNpcEntity(actor, "ai_" + actorId, name, art, portrait, new[]
            {
                "“别在店门口堵着，赶紧走。”",
                "“面具摘了说话。大冷天的，谁也不容易。”",
                "“再闹，我就只能按规矩清场了。”"
            });
        }

        private void LinkThug(string actorId, string name, string art, string portrait)
        {
            var actor = FindActor(actorId);
            if (actor == null) return;
            CreateNpcEntity(actor, "ai_" + actorId, name, art, portrait, new[]
            {
                "“这片地盘是我们先占的。”",
                "“识相点，把值钱的留下。”",
                "“拎着把破斧子吓唬谁呢？”"
            });
        }

        private void LinkPasserby(string actorId, string art, string portrait)
        {
            var actor = FindActor(actorId);
            if (actor == null) return;
            CreateNpcEntity(actor, "ai_" + actorId, "匆忙路人", art, portrait, new[]
            {
                "行人缩着脖子从风雪里走过，没多看你一眼。",
                "“别挡道，这鬼天气……”",
                "他把手插进袖口，加快了脚步。"
            });
        }

        private void CreateNpcEntity(NpcEntityState actor, string id, string name, string art, string portrait, string[] lines)
        {
            if (World.FindEntity(id) != null)
            {
                _aiEntityIdByActor[actor.NpcId] = id;
                return;
            }
            var entity = new IsoEntity
            {
                Id = id,
                DisplayName = name,
                ArtKey = art,
                Kind = IsoEntityKind.Npc,
                X = actor.Position.X,
                Y = actor.Position.Z,
                BlocksMovement = false,
                Npc = new IsoNpcState
                {
                    NpcId = id,
                    PortraitKey = portrait,
                    Lines = lines,
                    CanTrade = false
                }
            };
            entity.Cells.Add(new IsoCell(IsoWorld.RoundToCell(entity.X), IsoWorld.RoundToCell(entity.Y)));
            World.AddEntity(entity);
            _aiEntityIdByActor[actor.NpcId] = id;
        }

        private void StepAiOneMinute(GameTime time)
        {
            float healthBefore = Survival.Health;
            AiEcosystem.StepOneMinute(Survival, Player, Thermal.Current, Weather.Current, Inventory, _aiWorld, time, EventBus);
            if (Survival.Health < healthBefore - 0.5f)
            {
                Illnesses.TriggerLaceration(Survival, "街头冲突", EventBus);
            }
            SyncAiActorVisuals();
        }

        internal void SyncAiActorVisuals()
        {
            var ground = GetFloorWorld(GroundFloorId) ?? World;
            var toRemove = new List<string>();
            foreach (var kv in _aiEntityIdByActor)
            {
                var actor = FindActor(kv.Key);
                var entity = ground.FindEntity(kv.Value);
                if (actor == null || entity == null) continue;
                if (actor.IsDefeated)
                {
                    ground.RemoveEntity(entity.Id);
                    toRemove.Add(kv.Key);
                    continue;
                }

                entity.X = actor.Position.X;
                entity.Y = actor.Position.Z;
                if (entity.Cells.Count == 0) entity.Cells.Add(new IsoCell(0, 0));
                entity.Cells[0] = new IsoCell(IsoWorld.RoundToCell(entity.X), IsoWorld.RoundToCell(entity.Y));

                if (entity.Dog != null)
                {
                    entity.Dog.IsTrusted = actor.DogState == StrayDogState.Trusted;
                    entity.Dog.FeedCount = Math.Max(entity.Dog.FeedCount, actor.DogFeedCount);
                }

                if (!string.IsNullOrEmpty(actor.BarkLine))
                {
                    _aiLastBark.TryGetValue(kv.Key, out string last);
                    if (!string.Equals(last, actor.BarkLine, StringComparison.Ordinal))
                    {
                        _aiLastBark[kv.Key] = actor.BarkLine;
                        bool important = actor.Kind == NpcKind.Thug || actor.Kind == NpcKind.SecurityGuard ||
                                         actor.BarkLine.Contains("汪") || actor.BarkLine.Contains("预警");
                        if (important)
                        {
                            Notify($"{actor.DisplayName}：{actor.BarkLine}", actor.Kind == NpcKind.Thug || actor.Kind == NpcKind.SecurityGuard);
                        }
                    }
                }
                else if (_aiLastBark.ContainsKey(kv.Key))
                {
                    _aiLastBark[kv.Key] = string.Empty;
                }
            }
            for (int i = 0; i < toRemove.Count; i++) _aiEntityIdByActor.Remove(toRemove[i]);
        }

        internal void SyncAiForRestore()
        {
            SyncLaoLangPresence();
            SyncAiActorVisuals();
        }

        private void SyncLaoLangPresence()
        {
            var ground = GetFloorWorld(GroundFloorId) ?? World;
            bool present = AiEcosystem.LaoLangStatus == LaoLangState.Dependent || AiEcosystem.LaoLangStatus == LaoLangState.Mutual;
            if (!present)
            {
                if (_laoLangEntity != null && !_laoLangEntity.Removed)
                {
                    ground.RemoveEntity(_laoLangEntity.Id);
                }
                _laoLangEntity = null;
                _aiEntityIdByActor.Remove("npc_laolang");
                return;
            }

            if (_laoLangEntity == null)
            {
                var actor = FindActor("npc_laolang");
                _laoLangEntity = new IsoEntity
                {
                    Id = "ai_laolang",
                    DisplayName = "老狼",
                    ArtKey = "prop_laolang",
                    Kind = IsoEntityKind.Npc,
                    X = actor != null ? actor.Position.X : 11f,
                    Y = actor != null ? actor.Position.Z : 12f,
                    BlocksMovement = false,
                    Npc = new IsoNpcState
                    {
                        NpcId = "ai_laolang",
                        PortraitKey = "portrait_laolang",
                        CanTrade = false,
                        Lines = new[]
                        {
                            "“哥，火借我烤一下。就一会儿。”",
                            "“我以前在公司做账，几百万的债，说塌就塌了。”",
                            "“等雪停了，我得回老家去扛官司。躲不是个事。”"
                        }
                    }
                };
                _laoLangEntity.Cells.Add(new IsoCell(IsoWorld.RoundToCell(_laoLangEntity.X), IsoWorld.RoundToCell(_laoLangEntity.Y)));
                ground.AddEntity(_laoLangEntity);
                _aiEntityIdByActor["npc_laolang"] = _laoLangEntity.Id;
            }
            else
            {
                var actor = FindActor("npc_laolang");
                if (actor != null)
                {
                    _laoLangEntity.X = actor.Position.X;
                    _laoLangEntity.Y = actor.Position.Z;
                }
            }
        }

        public IsoActionResult SwingAxe(bool heavy = false)
        {
            if (IsDead) return IsoActionResult.Fail("你已经没有力气了。");
            if (!Inventory.HasItem("tool_fire_axe", 1) || Survival.AxeDurability <= 0f)
            {
                return IsoActionResult.Fail("消防斧已经不能用了。");
            }
            var result = AiEcosystem.SwingAxeCombat(Survival, Player, heavy, EventBus);
            if (!result.Success)
            {
                return IsoActionResult.Fail(result.Message);
            }
            EmitNoise(18f, "axe_combat");
            AdvanceMinutesNoNotify(1);
            SyncAiActorVisuals();
            Notify(result.Message, result.Message.Contains("命中") ? true : false);
            NotifyChanged();
            return IsoActionResult.Ok(result.Message, "chop_wood");
        }

        public IsoActionResult FeedDogFromAi(string actorId)
        {
            var result = AiEcosystem.FeedStrayDog(actorId, Inventory, Survival, EventBus);
            if (!result.Success) return IsoActionResult.Fail(result.Message);
            SyncAiActorVisuals();
            NotifyChanged();
            return IsoActionResult.Ok(result.Message, "dog_bark");
        }
    }
}

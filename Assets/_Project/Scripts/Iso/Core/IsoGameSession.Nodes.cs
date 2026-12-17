using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data.Generated;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>
    /// Resource nodes are thin Iso adapters over the shared WorldNodeState rules. Trees,
    /// stumps, furniture, scrap/coal piles, shutters, zoo gates and glass are real world
    /// entities rather than decoration, so they can be chopped, searched, breached and
    /// respawned with persisted state.
    /// </summary>
    public sealed partial class IsoGameSession
    {
        private IsoCell? _lastGlassCell;

        private static bool IsNodeAction(string id)
        {
            return id == IsoActionIds.Chop || id == IsoActionIds.ChopHeavy ||
                   id == IsoActionIds.BreachNode || id == IsoActionIds.BreachNodeHeavy ||
                   id == IsoActionIds.SearchNode || id == IsoActionIds.ReadClue;
        }

        public List<IsoActionOption> GetNodeActions(IsoEntity entity)
        {
            var actions = new List<IsoActionOption>();
            var node = entity?.Node;
            if (node == null) return actions;

            if (node.Kind == WorldNodeKind.GlassShards) return actions;

            if (node.Kind == WorldNodeKind.MemoryClue)
            {
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.ReadClue,
                    Label = string.IsNullOrEmpty(node.MemoryItemId) ? "翻看旧物" : "拾起记忆碎片",
                    ShortVerb = "拾起",
                    IsDefault = true,
                    Enabled = !node.IsDepleted && Inventory.CanAddItem(node.MemoryItemId, 1),
                    DisabledReason = node.IsDepleted ? "这里已经空了。" : "背包已经满了。",
                    Type = IsoActionType.Immediate,
                    SfxKey = "paper_rustle"
                });
                return actions;
            }

            bool chopKind = node.Kind == WorldNodeKind.TreeBranchPile ||
                            node.Kind == WorldNodeKind.TreeStump ||
                            node.Kind == WorldNodeKind.WoodFurniture;
            bool breachKind = node.Kind == WorldNodeKind.RollingShutter ||
                              node.Kind == WorldNodeKind.ZooIronGate ||
                              node.Kind == WorldNodeKind.BrokenStairs;

            if (chopKind)
            {
                bool needsAxe = node.Kind != WorldNodeKind.TreeBranchPile;
                bool axeOk = Inventory.HasItem("tool_fire_axe", 1) && Survival.AxeDurability > 0f;
                bool canChop = !node.IsDepleted && (!needsAxe || axeOk) && Survival.Stamina >= 10f;
                string chainReason = node.IsDepleted ? "已经砍光了。" :
                    (!needsAxe || axeOk ? "体力不足。" : "需要一把没坏的消防斧。");
                bool canHeavy = !node.IsDepleted && (!needsAxe || axeOk) && Survival.Stamina >= 22f;
                string heavyReason = node.IsDepleted ? "已经砍光了。" :
                    (!needsAxe || axeOk ? "体力不足，抡不动重劈。" : "需要一把没坏的消防斧。");
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.Chop,
                    Label = node.Kind == WorldNodeKind.TreeBranchPile ? "扯下枯枝" : "挥斧劈砍",
                    ShortVerb = "劈砍",
                    IsDefault = true,
                    Enabled = canChop,
                    DisabledReason = chainReason,
                    Type = IsoActionType.Immediate,
                    SfxKey = "chop_wood"
                });
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.ChopHeavy,
                    Label = "长按重劈（更响、更费体力）",
                    ShortVerb = "重劈",
                    Enabled = canHeavy,
                    DisabledReason = heavyReason,
                    Type = IsoActionType.Immediate,
                    SfxKey = "chop_wood"
                });
                return actions;
            }

            if (breachKind && node.IsLocked)
            {
                bool axeOk = Inventory.HasItem("tool_fire_axe", 1) && Survival.AxeDurability > 0f;
                string name = node.DisplayName;
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.BreachNode,
                    Label = "用消防斧破拆",
                    ShortVerb = "破拆",
                    IsDefault = true,
                    Enabled = axeOk && Survival.Stamina >= 15f,
                    DisabledReason = !axeOk ? "需要一把没坏的消防斧。" : "体力不足。",
                    Type = IsoActionType.Immediate,
                    SfxKey = node.Kind == WorldNodeKind.RollingShutter ? "chop_metal" : "chop_wood"
                });
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.BreachNodeHeavy,
                    Label = "长按蓄力重劈",
                    ShortVerb = "重劈",
                    Enabled = axeOk && Survival.Stamina >= 25f,
                    DisabledReason = !axeOk ? "需要一把没坏的消防斧。" : "体力不足。",
                    Type = IsoActionType.Immediate,
                    SfxKey = node.Kind == WorldNodeKind.RollingShutter ? "chop_metal" : "chop_wood"
                });
                return actions;
            }

            if (node.IsDepleted) return actions;

            if (node.Kind == WorldNodeKind.TrashBin || node.Kind == WorldNodeKind.BakeryBackdoor ||
                node.Kind == WorldNodeKind.ScrapPile || node.Kind == WorldNodeKind.CoalPile ||
                node.Kind == WorldNodeKind.AccountantBox || node.Kind == WorldNodeKind.RadioProp ||
                node.Kind == WorldNodeKind.LegacyCorpse || node.Kind == WorldNodeKind.RollingShutter ||
                node.Kind == WorldNodeKind.ZooIronGate)
            {
                string label = node.Kind switch
                {
                    WorldNodeKind.TrashBin => "翻找垃圾箱",
                    WorldNodeKind.BakeryBackdoor => "翻找面包店后门",
                    WorldNodeKind.ScrapPile => "翻找废料堆",
                    WorldNodeKind.CoalPile => "拾取煤渣",
                    WorldNodeKind.AccountantBox => "打开木箱",
                    WorldNodeKind.RadioProp => "查看旧收音机",
                    WorldNodeKind.LegacyCorpse => "搜查遗骸",
                    WorldNodeKind.RollingShutter => "搜刮被破开的卷帘门后",
                    WorldNodeKind.ZooIronGate => "搜刮旧兽舍铁门后",
                    _ => "翻找"
                };
                actions.Add(new IsoActionOption
                {
                    Id = IsoActionIds.SearchNode,
                    Label = label,
                    ShortVerb = "翻找",
                    IsDefault = true,
                    Enabled = true,
                    Type = IsoActionType.Immediate,
                    SfxKey = node.Kind == WorldNodeKind.RadioProp ? "ui_tab" : "search_cloth"
                });
            }

            return actions;
        }

        public IsoActionResult ExecuteNodeAction(IsoEntity entity, string actionId)
        {
            var node = entity?.Node;
            if (node == null) return IsoActionResult.Fail("这里没有可采集的东西。");
            if (IsDead) return IsoActionResult.Fail("你已经没有力气了。");

            if (actionId == IsoActionIds.ReadClue)
            {
                if (node.IsDepleted) return IsoActionResult.Fail("这里已经空了。");
                if (string.IsNullOrEmpty(node.MemoryItemId)) return IsoActionResult.Fail("这里没有可拾取的东西。");
                if (!Inventory.CanAddItem(node.MemoryItemId, 1)) return IsoActionResult.Fail("背包已经满了。");
                Inventory.AddItem(node.MemoryItemId, 1);
                Survival.CollectedMemoryIds.Add(node.MemoryItemId);
                node.IsDepleted = true;
                node.LootState = LootState.Searched;
                AddMemoryJournalEntry(node.MemoryItemId);
                AdvanceMinutesNoNotify(3);
                SyncToolFlags();
                Notify($"记忆碎片：{GetItemName(node.MemoryItemId)} 已收进手记。");
                NotifyChanged();
                return IsoActionResult.Ok($"拾起了 {GetItemName(node.MemoryItemId)}。", "paper_rustle");
            }

            if (actionId == IsoActionIds.SearchNode)
            {
                if (node.IsLocked) return IsoActionResult.Fail("还锁着，需要先破拆。");
                if (node.IsDepleted) return IsoActionResult.Fail("这里已经翻空了。");
                var loot = node.Open(Survival.HasWireHook || Inventory.HasItem("tool_wire_hook", 1));
                node.IsDepleted = true;
                node.LootState = LootState.Searched;
                GrantLoot(loot);
                if (node.Kind == WorldNodeKind.TrashBin || node.Kind == WorldNodeKind.ScrapPile ||
                    node.Kind == WorldNodeKind.CoalPile)
                {
                    node.RespawnAtMinute = Clock.CurrentTime.TotalMinutesElapsed + 2880;
                }
                AdvanceMinutesNoNotify(node.Kind == WorldNodeKind.BakeryBackdoor ? 6 : 4);
                SyncToolFlags();
                NotifyChanged();
                return IsoActionResult.Ok($"翻找了 {node.DisplayName}。", "search_cloth");
            }

            if (actionId == IsoActionIds.Chop || actionId == IsoActionIds.ChopHeavy)
            {
                if (node.IsDepleted) return IsoActionResult.Fail("已经砍光了。");
                bool needsAxe = node.Kind != WorldNodeKind.TreeBranchPile;
                if (needsAxe && (!Inventory.HasItem("tool_fire_axe", 1) || Survival.AxeDurability <= 0f))
                {
                    return IsoActionResult.Fail("需要一把没坏的消防斧。");
                }
                bool heavy = actionId == IsoActionIds.ChopHeavy;
                float staminaCost = heavy ? 30f : 18f;
                if (Survival.Stamina < staminaCost) return IsoActionResult.Fail("体力不足，抡不动斧子了。");

                var result = node.ApplyChop(Survival.AxeSharpness, heavy ? 1.5f : 1.0f);
                Survival.Stamina = Math.Max(0f, Survival.Stamina - staminaCost);
                Survival.Hunger = Math.Max(0f, Survival.Hunger - (heavy ? 3.5f : 2f));
                if (needsAxe)
                {
                    Survival.AxeDurability = Math.Max(0f, Survival.AxeDurability - (heavy ? 2.0f : 1.2f));
                    Survival.AxeSharpness = Math.Max(0.6f, Survival.AxeSharpness - 0.004f);
                }

                EmitNoise(heavy ? 26f : 18f, "axe");
                AdvanceMinutesNoNotify(heavy ? 10 : 7);

                if (result.Completed)
                {
                    node.IsDepleted = true;
                    node.RespawnAtMinute = Clock.CurrentTime.TotalMinutesElapsed + 2880;
                    GrantLoot(result.DroppedItems);
                    NotifyChanged();
                    return IsoActionResult.Ok($"劈开了 {node.DisplayName}，燃料散了一地。", "chop_wood");
                }

                NotifyChanged();
                return IsoActionResult.Ok($"{node.DisplayName} 还剩 {result.RemainingHealth:F0} 点耐久。", "chop_wood");
            }

            if (actionId == IsoActionIds.BreachNode || actionId == IsoActionIds.BreachNodeHeavy)
            {
                if (!node.IsLocked) return IsoActionResult.Fail("这里已经没有锁着的东西了。");
                if (!Inventory.HasItem("tool_fire_axe", 1) || Survival.AxeDurability <= 0f)
                {
                    return IsoActionResult.Fail("需要一把没坏的消防斧。");
                }
                bool heavy = actionId == IsoActionIds.BreachNodeHeavy;
                float cost = heavy ? 25f : 15f;
                if (Survival.Stamina < cost) return IsoActionResult.Fail("体力不足，抡不动斧子了。");
                Survival.Stamina = Math.Max(0f, Survival.Stamina - cost);
                Survival.AxeDurability = Math.Max(0f, Survival.AxeDurability - (heavy ? 3.0f : 1.5f));
                Survival.AxeSharpness = Math.Max(0.6f, Survival.AxeSharpness - 0.005f);

                float power = (heavy ? 55f : 32f) * Math.Max(0.6f, Survival.AxeSharpness);
                var progress = node.ApplyBreach(power);
                EmitNoise(progress.NoiseEmittedMeters > 0f ? progress.NoiseEmittedMeters : 22f, "breach");
                AdvanceMinutesNoNotify(heavy ? 8 : 5);

                if (progress.Breached)
                {
                    // A breached door/gate becomes a lootable opening; the entity stays so the
                    // player can walk the same visual path and later search it.
                    node.IsDepleted = false;
                    node.LootState = LootState.Unsearched;
                    NotifyChanged();
                    return IsoActionResult.Ok($"{node.DisplayName}被硬生生劈开了。", "chop_metal");
                }

                NotifyChanged();
                return IsoActionResult.Ok($"{node.DisplayName} 被劈开 {progress.ProgressNormalized * 100f:F0}%。", "chop_metal");
            }

            return IsoActionResult.Fail("现在做不了这件事。");
        }

        private void StepResourceNodesOneMinute()
        {
            int minute = Clock.MinuteOfDay;
            long elapsed = Clock.CurrentTime.TotalMinutesElapsed;
            for (int i = 0; i < World.Entities.Count; i++)
            {
                var entity = World.Entities[i];
                if (entity.Removed || entity.Node == null) continue;
                var node = entity.Node;

                if (node.Kind == WorldNodeKind.BakeryBackdoor && minute == 1260)
                {
                    node.IsDepleted = false;
                    node.LootState = LootState.Unsearched;
                    node.Health = node.MaxHealth;
                    node.RespawnAtMinute = -1;
                    if (DistanceToPlayer(entity.X, entity.Y) <= 10f)
                    {
                        Notify("面包店后门传来塑料袋的窸窣声：今晚的临期面包被拎出来了。");
                    }
                }
                else if (node.IsDepleted && node.RespawnAtMinute > 0 && elapsed >= node.RespawnAtMinute)
                {
                    if (node.Kind == WorldNodeKind.TreeBranchPile || node.Kind == WorldNodeKind.TreeStump ||
                        node.Kind == WorldNodeKind.WoodFurniture || node.Kind == WorldNodeKind.TrashBin ||
                        node.Kind == WorldNodeKind.ScrapPile || node.Kind == WorldNodeKind.CoalPile)
                    {
                        node.IsDepleted = false;
                        node.LootState = LootState.Unsearched;
                        node.Health = node.MaxHealth;
                        node.RespawnAtMinute = -1;
                    }
                }
            }
        }

        private void GrantLoot(IReadOnlyList<ItemStack> items)
        {
            if (items == null) return;
            for (int i = 0; i < items.Count; i++)
            {
                var stack = items[i];
                if (string.IsNullOrEmpty(stack.ItemId) || stack.Count <= 0) continue;
                int added = Inventory.AddItem(stack.ItemId, stack.Count);
                int leftover = stack.Count - added;
                if (leftover > 0)
                {
                    DropItemAsEntity(stack.ItemId, leftover);
                }
                if (added > 0)
                {
                    Notify($"获得 {GetItemName(stack.ItemId)} ×{added}。");
                }
            }
        }

        private void DropItemAsEntity(string itemId, int count)
        {
            var cell = FindDropCell();
            var e = new IsoEntity
            {
                Id = $"lootdrop_{DateTime.UtcNow.Ticks}_{_dropCounter++}",
                DisplayName = GetItemName(itemId),
                ArtKey = "pickup",
                Kind = IsoEntityKind.Pickup,
                X = cell.X,
                Y = cell.Y,
                BlocksMovement = false,
                Pickup = new IsoPickupState { ItemId = itemId, Count = count }
            };
            e.Cells.Add(cell);
            World.AddEntity(e);
        }

        private void EmitNoise(float radius, string sourceTag)
        {
            var noise = new NoiseEmittedEvent(Survival.CurrentZone, new Vector2D(PlayerGridX, PlayerGridY), radius, sourceTag);
            EventBus.Publish(noise);
            if (Survival.CurrentFloor == 0) AiEcosystem.OnNoiseEmitted(noise, EventBus);
        }

        private float DistanceToPlayer(float x, float y)
        {
            float dx = x - PlayerGridX;
            float dy = y - PlayerGridY;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private void AddMemoryJournalEntry(string memoryId)
        {
            string title;
            string text;
            switch (memoryId)
            {
                case "quest_memory_bear":
                    title = "黑熊饲喂本";
                    text = "最后一页写着：今天它把鼻子贴在我手背上。0.01 的营收，换不回一条命。";
                    break;
                case "quest_memory_mask":
                    title = "褪色马戏票根";
                    text = "裂口面具是旧马戏团外捡的。戴着它，别人看不清我的脸。";
                    break;
                case "quest_memory_axe":
                    title = "抢险中队编号牌";
                    text = "编号还认得出来。斧头是抢险中队发的，一直没丢。";
                    break;
                case "quest_memory_lawsuit":
                    title = "破损赔偿判决书";
                    text = "为了赔钱，老破小卖了。判决书一直留着。";
                    break;
                case "quest_memory_wolf_note":
                    title = "老狼告别纸条";
                    text = "“哥，官司躲不过，我得回去扛了。”纸条上有雪水化开的墨迹。";
                    break;
                default:
                    title = GetItemName(memoryId);
                    text = "一件旧物，一段没能丢掉的记忆。";
                    break;
            }
            Journal.TryAddEntry("memory_" + memoryId, Clock.CurrentTime, title, text, Survival.Sanity, EventBus);
        }

        /// <summary>Walking through broken glass cuts exposed skin; it is checked once per tile entry.</summary>
        public void CheckGlassHazard()
        {
            var cell = new IsoCell(IsoWorld.RoundToCell(PlayerGridX), IsoWorld.RoundToCell(PlayerGridY));
            if (_lastGlassCell.HasValue && _lastGlassCell.Value == cell) return;
            _lastGlassCell = cell;

            for (int i = 0; i < World.Entities.Count; i++)
            {
                var entity = World.Entities[i];
                if (entity.Removed || entity.Node == null || entity.Node.Kind != WorldNodeKind.GlassShards) continue;
                for (int c = 0; c < entity.Cells.Count; c++)
                {
                    if (entity.Cells[c] != cell) continue;
                    ApplyDamage(6f, "踩上碎玻璃，失血过多。");
                    Illnesses.TriggerLaceration(Survival, "踩上碎玻璃", EventBus);
                    Notify("靴底被碎玻璃割穿，脚踝裂开一道口子。", warning: true);
                    return;
                }
            }
        }
    }
}

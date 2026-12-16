using System;
using System.Collections.Generic;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Core.Simulation
{
    public static class GrayportWorldGenerator
    {
        public static WorldState Generate(
            int worldSeed,
            IReadOnlyDifficultyProvider difficulty,
            IReadOnlyList<LegacyCorpseSeed> legacyCorpses = null)
        {
            var world = new WorldState { WorldSeed = worldSeed };
            var rng = new Random(worldSeed);
            float lootMult = difficulty?.Current.LootRichnessMultiplier ?? 1.0f;

            // ---- 1. BridgeHub (初始枢纽: 桥洞避风夹角 / 老周废品站 / 地下暖气井 / 待拆平房) ----
            AddShelter(world, "shelter_bridge_underpass", "高架桥洞夹角", ZoneId.BridgeHub, 0,
                ShelterSiteType.BridgeUnderpass, new Vector2D(0.5f, 1.5f), isClaimed: true, isIndoors: false, fireAllowed: true, ambientC: 0f, stoveTier: 2, fuelMin: 45f);
            AddShelter(world, "shelter_bridge_steam", "地下暖气排风井", ZoneId.BridgeHub, 0,
                ShelterSiteType.SteamVent, new Vector2D(-7.5f, -4.5f), isClaimed: false, isIndoors: true, fireAllowed: false, ambientC: 7.0f);
            AddShelter(world, "shelter_bridge_bungalow", "待拆废弃平房", ZoneId.BridgeHub, 0,
                ShelterSiteType.AbandonedBungalow, new Vector2D(8.5f, 5.5f), isClaimed: false, isIndoors: true, fireAllowed: true, ambientC: 2.0f);

            AddNode(world, "hub_laozhou", ZoneId.BridgeHub, 0, WorldNodeKind.LaoZhouShop, "老周废品收购站", new Vector2D(-5.0f, 3.0f));
            AddNode(world, "hub_radio", ZoneId.BridgeHub, 0, WorldNodeKind.RadioProp, "拾荒捡来的二手收音机", new Vector2D(2.2f, 2.2f),
                loot: new[] { new ItemStack("tool_radio", 1) });
            AddTrashBin(world, "hub_trash_1", ZoneId.BridgeHub, new Vector2D(4.0f, -3.5f), rng, lootMult);
            AddNode(world, "hub_cardboard_1", ZoneId.BridgeHub, 0, WorldNodeKind.ScrapPile, "桥墩干废纸箱堆", new Vector2D(-2.0f, 4.5f),
                loot: new[] { new ItemStack("fuel_cardboard", 2), new ItemStack("mat_wire", 1), new ItemStack("mat_cloth", 1) });

            AddPortal(world, "portal_hub_to_street", ZoneId.BridgeHub, 0, "前往【商业主街与地铁口】", new Vector2D(0f, -11.5f), ZoneId.CommercialStreet, 0);
            AddPortal(world, "portal_hub_to_north", ZoneId.BridgeHub, 0, "前往【北部荒地与枯树林】", new Vector2D(0f, 11.5f), ZoneId.NorthWasteland, 0);
            AddPortal(world, "portal_hub_to_park", ZoneId.BridgeHub, 0, "前往【废弃游乐场·星海乐园】", new Vector2D(-11.5f, 0f), ZoneId.AbandonedPark, 0);
            AddPortal(world, "portal_hub_to_res", ZoneId.BridgeHub, 0, "前往【老居民区与河岸】", new Vector2D(11.5f, 0f), ZoneId.OldResidential, 0);

            // ---- 2. CommercialStreet (商业主街: 便利店 / 药店 / ATM / 21:00面包店后门 / 地铁口) ----
            AddShelter(world, "shelter_street_atm", "24h银行ATM隔间", ZoneId.CommercialStreet, 0,
                ShelterSiteType.AtmKiosk, new Vector2D(-4.5f, 3.5f), isClaimed: false, isIndoors: true, fireAllowed: false, ambientC: 4.5f);
            AddNode(world, "street_store", ZoneId.CommercialStreet, 0, WorldNodeKind.ConvenienceStore, "24小时便利店（收银台）", new Vector2D(5.5f, 4.0f));
            AddNode(world, "street_pharmacy", ZoneId.CommercialStreet, 0, WorldNodeKind.Pharmacy, "街角惠民药店", new Vector2D(8.5f, -2.5f));
            AddNode(world, "street_bakery_back", ZoneId.CommercialStreet, 0, WorldNodeKind.BakeryBackdoor, "面包店后门垃圾箱 (21:00刷新)", new Vector2D(6.5f, 8.0f),
                loot: new[] { new ItemStack("food_bakery_bread", 2), new ItemStack("scrap_plastic_bottle", 2) });
            AddTrashBin(world, "street_trash_1", ZoneId.CommercialStreet, new Vector2D(-7.5f, -3.0f), rng, lootMult);
            AddTrashBin(world, "street_trash_2", ZoneId.CommercialStreet, new Vector2D(1.5f, -6.5f), rng, lootMult);
            AddNode(world, "street_lawsuit_clue", ZoneId.CommercialStreet, 0, WorldNodeKind.MemoryClue, "地铁台阶旧文件袋", new Vector2D(-8.0f, 6.5f),
                loot: new[] { new ItemStack("quest_memory_lawsuit", 1) }, memoryId: "quest_memory_lawsuit");

            AddPortal(world, "portal_street_to_hub", ZoneId.CommercialStreet, 0, "返回【高架桥底枢纽】", new Vector2D(0f, 11.5f), ZoneId.BridgeHub, 0);
            AddPortal(world, "portal_street_to_building", ZoneId.CommercialStreet, 0, "前往【烂尾楼·青云国际】", new Vector2D(-11.5f, 0f), ZoneId.UnfinishedBuilding, 0);
            AddPortal(world, "portal_street_to_mall", ZoneId.CommercialStreet, 0, "前往【废弃商场·百货旧馆】", new Vector2D(0f, -11.5f), ZoneId.AbandonedMall, 0);

            // ---- 3. OldResidential (老居民区与河岸: 门卫室 / 锅炉房煤渣 / 废纸箱) ----
            AddShelter(world, "shelter_res_guardbooth", "废弃门卫室", ZoneId.OldResidential, 0,
                ShelterSiteType.GuardBooth, new Vector2D(-3.5f, 3.0f), isClaimed: false, isIndoors: true, fireAllowed: true, ambientC: 1.5f);
            AddNode(world, "res_coal_1", ZoneId.OldResidential, 0, WorldNodeKind.CoalPile, "老锅炉房煤渣堆", new Vector2D(5.5f, 6.0f),
                loot: new[] { new ItemStack("fuel_coal_cinder", 2) });
            AddNode(world, "res_scrap_1", ZoneId.OldResidential, 0, WorldNodeKind.ScrapPile, "拆迁房杂物堆", new Vector2D(-6.0f, -5.0f),
                loot: new[] { new ItemStack("mat_plastic_sheet", 2), new ItemStack("mat_sewing_kit", 1), new ItemStack("mat_cotton", 2) });
            AddNode(world, "res_stump_1", ZoneId.OldResidential, 0, WorldNodeKind.TreeStump, "河岸枯树桩", new Vector2D(7.5f, -4.0f),
                loot: new[] { new ItemStack("fuel_stump_log", 2), new ItemStack("fuel_twig", 2) });
            AddTrashBin(world, "res_trash_1", ZoneId.OldResidential, new Vector2D(1.0f, 5.5f), rng, lootMult);

            AddPortal(world, "portal_res_to_hub", ZoneId.OldResidential, 0, "返回【高架桥底枢纽】", new Vector2D(-11.5f, 0f), ZoneId.BridgeHub, 0);
            AddPortal(world, "portal_res_to_north", ZoneId.OldResidential, 0, "前往【北部荒地与枯树林】", new Vector2D(0f, 11.5f), ZoneId.NorthWasteland, 0);

            // ---- 4. NorthWasteland (北部荒地: 树枝/树桩/铁丝/煤渣) ----
            for (int i = 0; i < 3; i++)
            {
                float angle = (float)(rng.NextDouble() * Math.PI * 2);
                float dist = 3.0f + i * 2.2f;
                AddNode(world, $"north_stump_{i}", ZoneId.NorthWasteland, 0, WorldNodeKind.TreeStump, "冰霜粗树桩（需消防斧劈砍）",
                    new Vector2D((float)Math.Cos(angle) * dist, (float)Math.Sin(angle) * dist),
                    health: 120f,
                    loot: new[] { new ItemStack("fuel_stump_log", 2), new ItemStack("fuel_twig", 2) });
            }
            AddNode(world, "north_twigs_1", ZoneId.NorthWasteland, 0, WorldNodeKind.TreeBranchPile, "干枯灌木枝堆", new Vector2D(-5.0f, 4.0f),
                health: 40f, loot: new[] { new ItemStack("fuel_twig", 4) });
            AddNode(world, "north_coal_1", ZoneId.NorthWasteland, 0, WorldNodeKind.CoalPile, "铁路沿线散落煤渣", new Vector2D(6.5f, -5.5f),
                loot: new[] { new ItemStack("fuel_coal_cinder", 2) });
            AddNode(world, "north_axe_clue", ZoneId.NorthWasteland, 0, WorldNodeKind.MemoryClue, "旧铁盒里的武警编号牌", new Vector2D(8.0f, 6.0f),
                loot: new[] { new ItemStack("quest_memory_axe", 1) }, memoryId: "quest_memory_axe");

            AddPortal(world, "portal_north_to_hub", ZoneId.NorthWasteland, 0, "返回【高架桥底枢纽】", new Vector2D(0f, -11.5f), ZoneId.BridgeHub, 0);
            AddPortal(world, "portal_north_to_res", ZoneId.NorthWasteland, 0, "前往【老居民区与河岸】", new Vector2D(11.5f, 0f), ZoneId.OldResidential, 0);

            // ---- 5. UnfinishedBuilding (烂尾楼·青云国际: 0层与1层切层/家具拆解/铜线/铁门破拆/野狗) ----
            AddShelter(world, "shelter_building_stair", "烂尾楼2层避风楼梯间", ZoneId.UnfinishedBuilding, 1,
                ShelterSiteType.RuinEnclosedRoom, new Vector2D(5.5f, 5.5f), isClaimed: false, isIndoors: true, fireAllowed: true, ambientC: 1.0f);
            AddNode(world, "bld_furniture_1", ZoneId.UnfinishedBuilding, 0, WorldNodeKind.WoodFurniture, "工棚破旧木桌椅（可拆燃料）", new Vector2D(-4.5f, 2.5f),
                health: 90f, loot: new[] { new ItemStack("fuel_furniture_wood", 3), new ItemStack("mat_nails", 2) });
            AddNode(world, "bld_plank_1", ZoneId.UnfinishedBuilding, 0, WorldNodeKind.ScrapPile, "建筑木模板与铁丝堆", new Vector2D(4.0f, -4.0f),
                loot: new[] { new ItemStack("mat_wood_plank", 3), new ItemStack("mat_wire", 2), new ItemStack("mat_plastic_sheet", 1) });
            AddNode(world, "bld_stairs_up", ZoneId.UnfinishedBuilding, 0, WorldNodeKind.ZonePortal, "通往烂尾楼二层框架", new Vector2D(0f, 6.5f),
                portalZone: ZoneId.UnfinishedBuilding, portalFloor: 1);

            // Floor 1
            AddNode(world, "bld_stairs_down", ZoneId.UnfinishedBuilding, 1, WorldNodeKind.ZonePortal, "下至烂尾楼一层大厅", new Vector2D(0f, 6.5f),
                portalZone: ZoneId.UnfinishedBuilding, portalFloor: 0);
            AddNode(world, "bld_door_1", ZoneId.UnfinishedBuilding, 1, WorldNodeKind.RollingShutter, "锁闭工长室铁门（需消防斧破拆）", new Vector2D(-5.0f, -2.0f),
                health: 100f, locked: true,
                loot: new[] { new ItemStack("scrap_copper_wire", 2), new ItemStack("mat_oil_barrel", 1), new ItemStack("food_canned_spam", 1) });
            AddNode(world, "bld_furniture_2", ZoneId.UnfinishedBuilding, 1, WorldNodeKind.WoodFurniture, "二层废弃木柜（可拆）", new Vector2D(4.5f, -3.5f),
                health: 90f, loot: new[] { new ItemStack("fuel_furniture_wood", 3), new ItemStack("mat_iron_pot", 1) });

            AddPortal(world, "portal_bld_to_street", ZoneId.UnfinishedBuilding, 0, "返回【商业主街与地铁口】", new Vector2D(11.5f, 0f), ZoneId.CommercialStreet, 0);

            // ---- 6. AbandonedPark (废弃游乐场·星海乐园与旧兽舍: 意志高压/锈门/记忆碎片) ----
            AddNode(world, "park_zoo_gate", ZoneId.AbandonedPark, 0, WorldNodeKind.ZooIronGate, "旧兽舍锈死铁门（需消防斧强撬）", new Vector2D(-6.5f, 6.5f),
                health: 110f, locked: true,
                loot: new[] { new ItemStack("quest_memory_bear", 1), new ItemStack("food_canned_spam", 2), new ItemStack("med_antipyretic", 1) },
                memoryId: "quest_memory_bear");
            AddNode(world, "park_circus_clue", ZoneId.AbandonedPark, 0, WorldNodeKind.MemoryClue, "坍塌马戏棚下的褪色票根", new Vector2D(5.0f, 3.5f),
                loot: new[] { new ItemStack("quest_memory_mask", 1) }, memoryId: "quest_memory_mask");
            AddNode(world, "park_bench_1", ZoneId.AbandonedPark, 0, WorldNodeKind.WoodFurniture, "游乐场破旧木长椅（可拆）", new Vector2D(4.5f, -4.5f),
                health: 80f, loot: new[] { new ItemStack("fuel_furniture_wood", 2), new ItemStack("mat_whetstone", 1) });
            AddNode(world, "park_kiosk_1", ZoneId.AbandonedPark, 0, WorldNodeKind.ScrapPile, "废弃售货亭储物箱", new Vector2D(-4.0f, -5.0f),
                loot: new[] { new ItemStack("food_bakery_bread", 1), new ItemStack("mat_foam_pad", 2), new ItemStack("mat_chimney_pipe", 1) });

            AddPortal(world, "portal_park_to_hub", ZoneId.AbandonedPark, 0, "返回【高架桥底枢纽】", new Vector2D(11.5f, 0f), ZoneId.BridgeHub, 0);

            // ---- 7. AbandonedMall (废弃商场·百货旧馆: 绝对黑暗/碎玻璃/卷帘门破拆/罐头/棉被/铜线) ----
            AddShelter(world, "shelter_mall_staff", "商场二层员工更衣室", ZoneId.AbandonedMall, 1,
                ShelterSiteType.RuinEnclosedRoom, new Vector2D(6.5f, 5.5f), isClaimed: false, isIndoors: true, fireAllowed: true, ambientC: 2.0f);
            AddNode(world, "mall_shutter_1", ZoneId.AbandonedMall, 0, WorldNodeKind.RollingShutter, "锁闭超市卷帘门（消防斧破拆·28m巨响）", new Vector2D(-5.5f, 2.0f),
                health: 120f, locked: true,
                loot: new[] { new ItemStack("food_canned_spam", 2), new ItemStack("food_raw_noodles", 2), new ItemStack("mat_old_quilt", 1) });
            AddNode(world, "mall_glass_1", ZoneId.AbandonedMall, 0, WorldNodeKind.GlassShards, "碎玻璃堆（无照明易割伤）", new Vector2D(-1.5f, -2.5f));
            AddNode(world, "mall_counter_1", ZoneId.AbandonedMall, 0, WorldNodeKind.WoodFurniture, "倒塌实木柜台（可拆燃料）", new Vector2D(4.5f, -3.5f),
                health: 85f, loot: new[] { new ItemStack("fuel_furniture_wood", 4), new ItemStack("mat_lock", 1) });
            AddNode(world, "mall_stairs_up", ZoneId.AbandonedMall, 0, WorldNodeKind.ZonePortal, "踏上停转扶梯前往二层仓库", new Vector2D(0f, 6.5f),
                portalZone: ZoneId.AbandonedMall, portalFloor: 1);

            // Mall Floor 1
            AddNode(world, "mall_stairs_down", ZoneId.AbandonedMall, 1, WorldNodeKind.ZonePortal, "下至废弃商场一层大厅", new Vector2D(0f, 6.5f),
                portalZone: ZoneId.AbandonedMall, portalFloor: 0);
            AddNode(world, "mall_shutter_2", ZoneId.AbandonedMall, 1, WorldNodeKind.RollingShutter, "配电室与药柜铁链门（需破拆）", new Vector2D(-5.5f, -3.5f),
                health: 130f, locked: true,
                loot: new[] { new ItemStack("scrap_copper_wire", 2), new ItemStack("scrap_appliance", 1), new ItemStack("med_antipyretic", 1), new ItemStack("med_alcohol", 1), new ItemStack("med_gauze", 1) });
            AddNode(world, "mall_warehouse_crates", ZoneId.AbandonedMall, 1, WorldNodeKind.ScrapPile, "滞销百货货架", new Vector2D(4.0f, -4.0f),
                loot: new[] { new ItemStack("mat_cotton", 2), new ItemStack("mat_chimney_pipe", 2), new ItemStack("tool_flashlight", 1) });

            AddPortal(world, "portal_mall_to_street", ZoneId.AbandonedMall, 0, "返回【商业主街与地铁口】", new Vector2D(0f, 11.5f), ZoneId.CommercialStreet, 0);

            // ---- Legacy Corpse Sites from previous failed runs ----
            if (legacyCorpses != null)
            {
                for (int i = 0; i < legacyCorpses.Count; i++)
                {
                    var seed = legacyCorpses[i];
                    var items = new List<ItemStack>();
                    foreach (string id in seed.RelicItemIds)
                    {
                        if (!string.IsNullOrWhiteSpace(id)) items.Add(new ItemStack(id, 1));
                    }
                    if (items.Count == 0) items.Add(new ItemStack("fuel_coal_cinder", 1));
                    AddNode(world, $"legacy_corpse_{i}", seed.Zone, 0, WorldNodeKind.LegacyCorpse,
                        $"前世旅人遗骸（{seed.Epitaph}）", new Vector2D(seed.X, seed.Z), loot: items.ToArray());
                }
            }

            return world;
        }

        private static void AddShelter(WorldState world, string id, string name, ZoneId zone, int floor, ShelterSiteType type,
            Vector2D pos, bool isClaimed, bool isIndoors, bool fireAllowed, float ambientC, int stoveTier = 0, float fuelMin = 0f)
        {
            world.Shelters[id] = new ShelterState
            {
                ShelterId = id,
                DisplayName = name,
                Zone = zone,
                FloorIndex = floor,
                SiteType = type,
                Position = pos,
                IsClaimed = isClaimed,
                IsIndoors = isIndoors,
                FireAllowed = fireAllowed,
                AmbientWarmthBonusC = ambientC,
                StoveTier = stoveTier,
                RemainingFuelMinutes = fuelMin,
                CurrentFireHeatBonusC = fuelMin > 0f ? 20f : 0f,
                CurrentSmokeLevel = fuelMin > 0f ? 1 : 0
            };
        }

        private static void AddNode(WorldState world, string id, ZoneId zone, int floor, WorldNodeKind kind, string name,
            Vector2D pos, float health = 100f, bool locked = false, ItemStack[] loot = null,
            ZoneId portalZone = ZoneId.BridgeHub, int portalFloor = 0, string memoryId = "")
        {
            var node = new WorldNodeState
            {
                NodeId = id,
                Zone = zone,
                FloorIndex = floor,
                Kind = kind,
                DisplayName = name,
                Position = pos,
                Health = health,
                MaxHealth = health,
                IsLocked = locked,
                LootState = locked ? LootState.Locked : LootState.Unsearched,
                PortalTargetZone = portalZone,
                PortalTargetFloor = portalFloor,
                MemoryItemId = memoryId ?? string.Empty
            };
            if (loot != null) node.LootItems.AddRange(loot);
            world.Nodes[id] = node;
        }

        private static void AddTrashBin(WorldState world, string id, ZoneId zone, Vector2D pos, Random rng, float lootMult)
        {
            var list = new List<ItemStack>
            {
                new ItemStack("scrap_plastic_bottle", Math.Max(1, (int)Math.Round(3 * lootMult))),
                new ItemStack("scrap_tin_can", Math.Max(1, (int)Math.Round(2 * lootMult))),
            };
            if (rng.NextDouble() < 0.7)
            {
                list.Add(new ItemStack("food_trash_leftovers", 1));
            }
            if (rng.NextDouble() < 0.45)
            {
                list.Add(new ItemStack("mat_newspaper", 2));
            }
            AddNode(world, id, zone, 0, WorldNodeKind.TrashBin, "街角垃圾桶", pos, loot: list.ToArray());
        }

        private static void AddPortal(WorldState world, string id, ZoneId zone, int floor, string label, Vector2D pos, ZoneId targetZone, int targetFloor)
        {
            AddNode(world, id, zone, floor, WorldNodeKind.ZonePortal, label, pos, portalZone: targetZone, portalFloor: targetFloor);
        }
    }
}

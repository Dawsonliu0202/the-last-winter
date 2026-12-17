using System.Linq;
using ConcreteWinter.Core.Contracts;
using ConcreteWinter.Core.Data;
using ConcreteWinter.Core.Data.Generated;
using ConcreteWinter.Core.Simulation;
using ConcreteWinter.Iso.Core;
using NUnit.Framework;

namespace ConcreteWinter.Tests.EditMode
{
    /// <summary>
    /// Guards the P0 systems wired into the Iso session: day-one start, crafting and
    /// disassembly, medicine, mask and light switches, trade and resource nodes.
    /// </summary>
    public sealed class IsoSystemsTests
    {
        private JsonConfigLoader _configs;
        private IsoGameSession _session;

        [SetUp]
        public void SetUp()
        {
            _configs = JsonConfigLoader.LoadFromDirectory(WorkspacePaths.ConfigDataDir);
            _session = new IsoGameSession(_configs.Tables);
        }

        [TearDown]
        public void TearDown()
        {
            _session?.Dispose();
            _session = null;
        }

        [Test]
        public void StoryRunStartsWithDayOne_AndLoadsAllTenRecipes()
        {
            Assert.AreEqual(1, _session.Clock.Day);
            Assert.AreEqual(6, _session.Clock.CurrentTime.Hour);
            Assert.AreEqual(10, _session.GetRecipes().Count);
            Assert.IsTrue(_session.Configs.Recipes.ContainsKey("craft_wire_hook"));
            Assert.IsTrue(_session.Configs.Recipes.ContainsKey("cook_toast_bread"));
        }

        [Test]
        public void WorldContainsChoppableAndSearchableResourceNodes_AndMemoryClues()
        {
            var nodes = _session.World.Entities.Where(e => e.Node != null).ToList();
            Assert.That(nodes.Count, Is.GreaterThanOrEqualTo(20));
            Assert.IsTrue(nodes.Any(e => e.Node.Kind == WorldNodeKind.TreeBranchPile));
            Assert.IsTrue(nodes.Any(e => e.Node.Kind == WorldNodeKind.GlassShards));
            Assert.IsTrue(nodes.Any(e => e.Node.Kind == WorldNodeKind.TrashBin));
            Assert.That(nodes.Count(e => e.Node.Kind == WorldNodeKind.MemoryClue), Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void WireHookRecipeConsumesMaterials_AndUnlocksHookAbility()
        {
            _session.Inventory.AddItem("mat_wire", 1);
            _session.Inventory.AddItem("mat_cloth", 1);
            Assert.IsTrue(_session.CanCraft(_session.Configs.Recipes["craft_wire_hook"], out _));

            var result = _session.CraftRecipe("craft_wire_hook");
            Assert.IsTrue(result.Success, result.Message);
            Assert.IsTrue(_session.Inventory.HasItem("tool_wire_hook", 1));
            Assert.IsFalse(_session.Inventory.HasItem("mat_wire", 1));
            Assert.IsFalse(_session.Inventory.HasItem("mat_cloth", 1));
            Assert.IsTrue(_session.Survival.HasWireHook);
        }

        [Test]
        public void CoatLiningRecipeChangesWindproofAndBackpackExpansionAddsSlotsAndWeight()
        {
            _session.Inventory.AddItem("mat_newspaper", 6);
            _session.Inventory.AddItem("mat_sewing_kit", 1);
            float beforeWind = _session.Player.CoatWindproof;
            Assert.IsTrue(_session.CraftRecipe("craft_coat_newspaper_lining").Success);
            Assert.IsTrue(_session.Survival.CoatLiningInstalled);
            Assert.IsTrue(_session.Survival.CoatLiningIsNewspaper);
            Assert.Greater(_session.Player.CoatWindproof, beforeWind);

            _session.Inventory.AddItem("mat_plastic_sheet", 2);
            _session.Inventory.AddItem("mat_wire", 1);
            _session.Inventory.AddItem("mat_string", 1);
            Assert.IsTrue(_session.CraftRecipe("craft_backpack_expand").Success);
            Assert.AreEqual(16, _session.Inventory.SlotCapacity);
            Assert.Greater(_session.Inventory.MaxCarryWeightKg, _session.Inventory.BaseMaxCarryWeightKg);
        }

        [Test]
        public void DisassembleTurnsApplianceBackIntoParts()
        {
            _session.Inventory.AddItem("scrap_appliance", 1);
            int slot = _session.Inventory.FindFirstSlotIndex("scrap_appliance");
            var result = _session.DisassembleItem(slot);
            Assert.IsTrue(result.Success, result.Message);
            Assert.IsTrue(_session.Inventory.HasItem("scrap_copper_wire", 1));
            Assert.IsTrue(_session.Inventory.HasItem("mat_wire", 1));
            Assert.IsFalse(_session.Inventory.HasItem("scrap_appliance", 1));
        }

        [Test]
        public void MedicineTreatsTheMatchingIllness_AndIsNotConsumedWithoutIt()
        {
            _session.Inventory.AddItem("med_alcohol", 1);
            int alcoholSlot = _session.Inventory.FindFirstSlotIndex("med_alcohol");
            var useless = _session.ConsumeInventoryItem(alcoholSlot);
            Assert.IsFalse(useless.Success);
            Assert.IsTrue(_session.Inventory.HasItem("med_alcohol", 1));

            _session.Illnesses.TriggerLaceration(_session.Survival, "测试玻璃", _session.EventBus);
            Assert.IsTrue(_session.Survival.HasIllness(IllnessType.Laceration));
            var use = _session.ConsumeInventoryItem(alcoholSlot);
            Assert.IsTrue(use.Success, use.Message);
            Assert.IsNotNull(_session.Survival.GetIllness(IllnessType.Laceration));
            Assert.IsTrue(_session.Survival.GetIllness(IllnessType.Laceration).TreatedPartial);

            _session.Inventory.AddItem("med_gauze", 1);
            var gauze = _session.ConsumeInventoryItem(_session.Inventory.FindFirstSlotIndex("med_gauze"));
            Assert.IsTrue(gauze.Success, gauze.Message);
            Assert.IsFalse(_session.Survival.HasIllness(IllnessType.Laceration));
        }

        [Test]
        public void MaskCanBeToggled_AndStartsOn()
        {
            Assert.IsTrue(_session.Player.IsWearingMask);
            Assert.IsTrue(_session.ToggleMask().Success);
            Assert.IsFalse(_session.Player.IsWearingMask);
            Assert.IsTrue(_session.ToggleMask().Success);
            Assert.IsTrue(_session.Player.IsWearingMask);
        }

        [Test]
        public void LightingPrefersLongerLastingSource_AndFuelIsPerSource()
        {
            Assert.IsTrue(_session.ToggleLight().Success);
            Assert.IsTrue(_session.Survival.LightActive);
            Assert.AreEqual("tool_lighter", _session.ActiveLightSourceId);
            Assert.AreEqual(60f, _session.Survival.LightFuelMinutes);

            Assert.IsTrue(_session.ToggleLight().Success);
            _session.Inventory.AddItem("tool_flashlight", 1);
            Assert.IsTrue(_session.ToggleLight().Success);
            Assert.AreEqual("tool_flashlight", _session.ActiveLightSourceId);
            Assert.AreEqual(180f, _session.Survival.LightFuelMinutes);
        }

        [Test]
        public void ShopPurchaseChargesCash_AndDecencyCanBlockFormalShops()
        {
            float before = _session.Survival.CashYuan;
            var buy = _session.BuyFromShop("store", "food_steamed_bun", 1);
            Assert.IsTrue(buy.Success, buy.Message);
            Assert.Less(_session.Survival.CashYuan, before);
            Assert.IsTrue(_session.Inventory.HasItem("food_steamed_bun", 3));

            _session.Survival.CashYuan = 100f;
            _session.Survival.Decency = 10f;
            Assert.IsFalse(_session.BuyFromShop("store", "food_steamed_bun", 1).Success);
            Assert.IsTrue(_session.BuyFromShop("hub_laozhou", "tool_lighter", 1).Success);
        }

        [Test]
        public void SellingScrapPaysCash_AndLeavesInventory()
        {
            _session.Inventory.AddItem("scrap_copper_wire", 1);
            float before = _session.Survival.CashYuan;
            var sell = _session.SellScrapSlot(_session.Inventory.FindFirstSlotIndex("scrap_copper_wire"), 1);
            Assert.IsTrue(sell.Success, sell.Message);
            Assert.Greater(_session.Survival.CashYuan, before);
            Assert.IsFalse(_session.Inventory.HasItem("scrap_copper_wire", 1));
        }

        [Test]
        public void ChoppingABranchPileDepletesIt_AndYieldsFuel()
        {
            var entity = _session.World.Entities.First(e => e.Node != null && e.Node.Kind == WorldNodeKind.TreeBranchPile);
            _session.Survival.Stamina = 100f;
            IsoActionResult result = null;
            for (int i = 0; i < 4 && !entity.Node.IsDepleted; i++)
            {
                result = _session.ExecuteNodeAction(entity, IsoActionIds.Chop);
                Assert.IsTrue(result.Success, result.Message);
            }
            Assert.IsNotNull(result);
            Assert.IsTrue(entity.Node.IsDepleted);
            Assert.IsTrue(_session.Inventory.HasItem("fuel_twig", 1));
        }

        [Test]
        public void ShelterUpgradesChangeBeddingStorageAndClaimState()
        {
            var bed = _session.World.FindEntity("home_bedroll");
            var site = _session.GetShelterForBed(bed);
            Assert.IsNotNull(site);
            Assert.IsFalse(site.State.IsClaimed);
            Assert.IsTrue(_session.ClaimShelter(bed).Success);
            Assert.IsTrue(site.State.IsClaimed);

            _session.Inventory.AddItem("fuel_cardboard", 4);
            Assert.IsTrue(_session.UpgradeShelter(bed, ShelterPartType.SleepingLayer).Success);
            Assert.AreEqual(1, site.State.SleepingTier);
            _session.Inventory.AddItem("mat_foam_pad", 3);
            Assert.IsTrue(_session.UpgradeShelter(bed, ShelterPartType.SleepingLayer).Success);
            Assert.AreEqual(2, site.State.SleepingTier);
            Assert.AreEqual(BeddingTier.Tier2FoamPad, _session.ResolveBeddingTier(bed));

            _session.Inventory.AddItem("fuel_furniture_wood", 5);
            _session.Inventory.AddItem("mat_lock", 1);
            Assert.IsTrue(_session.UpgradeShelter(bed, ShelterPartType.StorageBox).Success);
            Assert.IsTrue(site.State.HasStorageBox);
            Assert.IsNotNull(_session.World.FindEntity(site.StorageEntityId));
            Assert.IsNotNull(_session.World.FindEntity(site.StorageEntityId).Container);
        }

        [Test]
        public void AlertBellCanBeBuiltOnUnderpass()
        {
            var bed = _session.World.FindEntity("home_bedroll");
            var site = _session.GetShelterForBed(bed);
            _session.ClaimShelter(bed);
            _session.Inventory.AddItem("scrap_tin_can", 3);
            _session.Inventory.AddItem("mat_string", 1);
            Assert.IsTrue(_session.UpgradeShelter(bed, ShelterPartType.AlertBell).Success);
            Assert.IsTrue(site.State.HasAlertBell);
            Assert.IsFalse(_session.CheckShelterAlertBell());
        }

        [Test]
        public void PharmacySecondFloorCanBeEnteredAndLeftByStairs()
        {
            var stairs = _session.World.FindEntity("pharmacy_stairs_up");
            Assert.IsNotNull(stairs?.Stairs);
            _session.UpdatePlayerPosition(stairs.X, stairs.Y);
            var up = _session.ExecuteAction(stairs, IsoActionIds.UseStairs);
            Assert.IsTrue(up.Success, up.Message);
            Assert.AreEqual(1, _session.Survival.CurrentFloor);
            Assert.AreEqual(20, _session.World.Width);
            Assert.AreEqual(4f, _session.PlayerGridX);

            var down = _session.World.FindEntity("pharmacy_stairs_down");
            Assert.IsNotNull(down?.Stairs);
            var back = _session.ExecuteAction(down, IsoActionIds.UseStairs);
            Assert.IsTrue(back.Success, back.Message);
            Assert.AreEqual(0, _session.Survival.CurrentFloor);
            Assert.AreEqual(136f, _session.PlayerGridX);
            Assert.AreEqual(97f, _session.PlayerGridY);
        }

        [Test]
        public void ThreeRuinsAreReachableOnFootFromTheUnderpass()
        {
            var world = _session.World;
            var start = new IsoCell(IsoWorld.RoundToCell(IsoSliceWorldBuilder.StartGridX), IsoWorld.RoundToCell(IsoSliceWorldBuilder.StartGridY));
            var targets = new[]
            {
                new IsoCell(257, 99),   // 青云国际烂尾楼门口
                new IsoCell(233, 143),  // 新世纪旧商场西门口
                new IsoCell(249, 199)   // 废弃游乐场旧兽舍门口
            };
            foreach (var target in targets)
            {
                var path = IsoPathfinder.FindPath(world, start, target, includeStart: false, maxExpandedNodes: 90000);
                Assert.IsNotNull(path, "no walkable route to " + target);
                Assert.Greater(path.Count, 0);
            }
        }

        [Test]
        public void GuardAlertsAndEvictsAfterProlongedBegging()
        {
            Assert.IsTrue(_session.ToggleBegging().Success);
            Assert.IsTrue(_session.Survival.IsBegging);
            _session.AdvanceMinutes(40);
            Assert.IsFalse(_session.Survival.IsBegging);
        }

        [Test]
        public void DogNeedsThreeFeedingsBeforeItBecomesTrusted()
        {
            var dog = _session.World.FindEntity("stray_dog");
            Assert.IsNotNull(dog?.Dog);
            _session.Inventory.AddItem("food_steamed_bun", 3);
            for (int i = 0; i < 3; i++)
            {
                int slot = _session.Inventory.FindFirstSlotIndex("food_steamed_bun");
                var result = _session.FeedDog(dog, slot);
                Assert.IsTrue(result.Success, result.Message);
            }
            Assert.IsTrue(dog.Dog.IsTrusted);
            Assert.AreEqual(3, dog.Dog.FeedCount);
        }

        [Test]
        public void SteppingOnGlassTriggersLaceration()
        {
            var glass = _session.World.Entities.First(e => e.Node != null && e.Node.Kind == WorldNodeKind.GlassShards);
            _session.UpdatePlayerPosition(glass.X, glass.Y);
            Assert.IsTrue(_session.Survival.HasIllness(IllnessType.Laceration));
        }
    }
}

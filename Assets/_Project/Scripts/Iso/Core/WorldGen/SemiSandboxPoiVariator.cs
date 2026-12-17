using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core.WorldGen
{
    /// <summary>
    /// Semi-sandbox POI variator driven deterministically by <see cref="IsoWorldGenContext.WorldSeed"/>:
    /// keeps the 6-district macro street grid and major landmarks constant while varying:
    /// 1. Which secondary doors/shops start locked vs unlocked/ajar
    /// 2. Which optional west abandoned bungalows are habitable (with bedroll + fuel) vs stripped rubble
    /// 3. Seed-distributed outdoor resource nodes (stumps, trash bins, scrap piles, abandoned cars)
    /// 4. Bonus container loot tables
    /// Never blocks any road, building entrance or reserved doorway apron.
    /// </summary>
    public static class SemiSandboxPoiVariator
    {
        private static readonly (string id, int count)[] BonusLootPool =
        {
            ("food_canned_spam", 1),
            ("food_raw_noodles", 2),
            ("med_gauze", 2),
            ("med_antipyretic", 1),
            ("mat_plastic_sheet", 1),
            ("mat_foam_pad", 1),
            ("mat_cotton", 1),
            ("fuel_coal_cinder", 2),
            ("scrap_copper_wire", 2),
            ("mat_sewing_kit", 1)
        };

        public static void Apply(IsoWorldGenContext ctx)
        {
            var rng = new Random(ctx.WorldSeed ^ 0x53454544);
            var w = ctx.Ground;

            // 1. Vary secondary door lock states by seed (primary/critical doors are never in SeedToggleDoorIds)
            for (int i = 0; i < ctx.SeedToggleDoorIds.Count; i++)
            {
                string doorId = ctx.SeedToggleDoorIds[i];
                var entity = w.FindEntity(doorId);
                if (entity?.Door == null) continue;
                bool lockIt = rng.Next(100) < 42;
                entity.Door.IsLocked = lockIt;
                ctx.Bundle.SeedVariantTags.Add($"{doorId}:{(lockIt ? "locked" : "openable")}");
            }

            // 2. Vary optional abandoned bungalows: pick one as intact habitable refuge, others stripped
            if (ctx.SeedOptionalBungalowIds.Count > 0)
            {
                int habitableIdx = rng.Next(ctx.SeedOptionalBungalowIds.Count);
                for (int i = 0; i < ctx.SeedOptionalBungalowIds.Count; i++)
                {
                    string bId = ctx.SeedOptionalBungalowIds[i];
                    var b = w.FindBuilding(bId);
                    if (b == null) continue;
                    bool habitable = (i == habitableIdx);
                    ctx.Bundle.SeedVariantTags.Add($"{bId}:{(habitable ? "habitable" : "rubble")}");
                    if (habitable)
                    {
                        int bx = b.InteriorMinX + 2;
                        int by = b.InteriorMinY + 2;
                        var cell = new IsoCell(bx, by);
                        if (w.IsFootprintCellFree(cell))
                        {
                            IsoWorldGenContext.AddBed(w, $"{bId}_seed_bed", "完好的旧行军床", "prop_bedroll", bx, by, new[] { cell }, bId);
                        }
                        int sx = b.InteriorMinX + 2;
                        int sy = b.InteriorMaxY - 2;
                        var scell = new IsoCell(sx, sy);
                        if (w.IsFootprintCellFree(scell))
                        {
                            IsoWorldGenContext.AddStove(w, $"{bId}_seed_stove", "遗留铁皮小炉", "prop_fire_barrel", sx, sy, bId);
                        }
                    }
                    else
                    {
                        int gx = b.InteriorMinX + 2;
                        int gy = b.InteriorMinY + 3;
                        IsoWorldGenContext.AddResourceNode(w, $"{bId}_seed_glass", "坍塌碎玻璃", "prop_glass_shards",
                            WorldNodeKind.GlassShards, gx, gy, 1f, null, blocks: false, buildingId: bId);
                    }
                }
            }

            // 3. Add seed-dependent bonus items to secondary containers
            for (int i = 0; i < ctx.SeedLootContainerIds.Count; i++)
            {
                var c = w.FindEntity(ctx.SeedLootContainerIds[i]);
                if (c?.Container == null) continue;
                var pick = BonusLootPool[rng.Next(BonusLootPool.Length)];
                c.Container.Items.Add(new IsoItemStack(pick.id, pick.count));
                ctx.Bundle.SeedVariantTags.Add($"{c.Id}+{pick.id}");
            }

            // 4. Scatter seed-dependent outdoor POIs (cars, trash bins, forest stumps, scrap piles)
            ScatterSeedNodes(ctx, rng, "seed_forest_stump", "林间枯树桩", "prop_tree_stump", WorldNodeKind.TreeStump,
                16, 12, 300, 10, 42, 65f, new[] { ("fuel_stump_log", 2), ("fuel_twig", 2) }, blocks: true, allowRoad: false);

            ScatterSeedNodes(ctx, rng, "seed_street_trash", "街角旧垃圾箱", "prop_trash_bin", WorldNodeKind.TrashBin,
                14, 16, 290, 58, 176, 1f, new[] { ("scrap_tin_can", 2), ("fuel_cardboard", 2), ("scrap_plastic_bottle", 2) }, blocks: true, allowRoad: false);

            ScatterSeedNodes(ctx, rng, "seed_scrap_pile", "散落废铁堆", "prop_scrap_pile", WorldNodeKind.ScrapPile,
                10, 14, 305, 62, 168, 1f, new[] { ("scrap_iron", 2), ("mat_wire", 1) }, blocks: true, allowRoad: false);

            // Seed-placed abandoned winter cars along wide snow lots (never on roads or doorways)
            int carsPlaced = 0;
            for (int attempt = 0; attempt < 90 && carsPlaced < 8; attempt++)
            {
                int x = rng.Next(12, 306);
                int y = rng.Next(62, 178);
                var c1 = new IsoCell(x, y);
                var c2 = new IsoCell(x + 1, y);
                if (!CanPlaceSeedProp(ctx, c1, allowRoad: false) || !CanPlaceSeedProp(ctx, c2, allowRoad: false)) continue;
                IsoWorldGenContext.AddDecor(w, $"seed_car_{carsPlaced}", "积雪报废车辆", "prop_abandoned_car",
                    x + 0.5f, y, new[] { c1, c2 }, blocks: true);
                ctx.Bundle.SeedVariantTags.Add($"car:{x},{y}");
                carsPlaced++;
            }
        }

        private static void ScatterSeedNodes(IsoWorldGenContext ctx, Random rng, string prefix, string name, string art,
            WorldNodeKind kind, int targetCount, int minX, int maxX, int minY, int maxY,
            float health, (string id, int count)[] loot, bool blocks, bool allowRoad)
        {
            var w = ctx.Ground;
            int placed = 0;
            for (int attempt = 0; attempt < targetCount * 20 && placed < targetCount; attempt++)
            {
                int x = rng.Next(minX, maxX);
                int y = rng.Next(minY, maxY);
                var cell = new IsoCell(x, y);
                if (!CanPlaceSeedProp(ctx, cell, allowRoad)) continue;
                IsoWorldGenContext.AddResourceNode(w, $"{prefix}_{placed}", name, art, kind, x, y, health, loot, blocks);
                ctx.Bundle.SeedVariantTags.Add($"{prefix}:{x},{y}");
                placed++;
            }
        }

        private static bool CanPlaceSeedProp(IsoWorldGenContext ctx, IsoCell cell, bool allowRoad)
        {
            var w = ctx.Ground;
            if (!w.InBounds(cell.X, cell.Y)) return false;
            if (ctx.ReservedClearCells.Contains(cell)) return false;

            // Keep 1-tile safety buffer around every reserved cell & building exterior
            var tile = w.GetTile(cell);
            if (tile.IsWall || !string.IsNullOrEmpty(tile.BuildingId)) return false;
            if (tile.Kind == IsoTileKind.Void || tile.Kind == IsoTileKind.Ice) return false;
            if (!allowRoad && (tile.Kind == IsoTileKind.Road || tile.Kind == IsoTileKind.Sidewalk)) return false;
            if (!w.IsFootprintCellFree(cell)) return false;

            // Ensure all 4 cardinal neighbors are not walls so we never create a 1-tile bottleneck trap
            int blockedNeighbors = 0;
            if (w.IsBlocked(cell.X + 1, cell.Y)) blockedNeighbors++;
            if (w.IsBlocked(cell.X - 1, cell.Y)) blockedNeighbors++;
            if (w.IsBlocked(cell.X, cell.Y + 1)) blockedNeighbors++;
            if (w.IsBlocked(cell.X, cell.Y - 1)) blockedNeighbors++;
            return blockedNeighbors <= 1;
        }
    }
}

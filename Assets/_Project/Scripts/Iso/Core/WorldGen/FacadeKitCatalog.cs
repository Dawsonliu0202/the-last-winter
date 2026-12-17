using System;
using System.Collections.Generic;

namespace ConcreteWinter.Iso.Core.WorldGen
{
    /// <summary>
    /// Building identity kit: a building's *purpose* is readable from (a) the fascia sign
    /// placed on the wall cells beside its entrance, (b) the awning over the door and
    /// (c) the themed props just outside.  That avoids authoring a full unique facade for
    /// every one of the 38 buildings while still making a pharmacy, bank, mall, apartment
    /// block and fairground instantly distinguishable.
    ///
    /// Program ids: store, pharmacy, bank, mall, residence, repair, bakery, park, zoo,
    /// industrial, ruin, shelter (empty = generic building without a kit).
    /// </summary>
    public static class FacadeKitCatalog
    {
        public sealed class Kit
        {
            public string SignDetail = string.Empty;
            public string Awning = string.Empty;
            public string[] Props = Array.Empty<string>();
        }

        // ------------------------------------------------------------------ program inference

        /// <summary>
        /// Resolves a building program from an explicit spec value first, then from the
        /// building id prefix.  Keyword inference keeps the six district builders untouched:
        /// adding an explicit Program is optional and only needed for unusual cases.
        /// </summary>
        public static string ResolveProgram(string explicitProgram, string buildingId, string displayName)
        {
            if (!string.IsNullOrEmpty(explicitProgram)) return explicitProgram.ToLowerInvariant();

            string id = (buildingId ?? string.Empty).ToLowerInvariant();
            string name = displayName ?? string.Empty;

            if (id.StartsWith("atm", StringComparison.Ordinal)) return "bank";
            if (id.StartsWith("pharmacy", StringComparison.Ordinal)) return "pharmacy";
            if (id.StartsWith("bakery", StringComparison.Ordinal)) return "bakery";
            if (id.StartsWith("repair", StringComparison.Ordinal)) return "repair";
            if (id.StartsWith("mall", StringComparison.Ordinal) ||
                id.StartsWith("abandoned_mall", StringComparison.Ordinal)) return "mall";
            if (id.StartsWith("unfinished", StringComparison.Ordinal)) return "ruin";
            if (id.StartsWith("zoo", StringComparison.Ordinal) ||
                id.StartsWith("old_zoo", StringComparison.Ordinal)) return "zoo";
            if (id.StartsWith("park_", StringComparison.Ordinal)) return "park";
            if (id.StartsWith("store", StringComparison.Ordinal) ||
                id.StartsWith("sundry", StringComparison.Ordinal)) return "store";
            if (id.StartsWith("scrapyard", StringComparison.Ordinal) ||
                id.StartsWith("hardware", StringComparison.Ordinal) ||
                id.StartsWith("bus_garage", StringComparison.Ordinal) ||
                id.StartsWith("west_heating", StringComparison.Ordinal) ||
                id.StartsWith("west_rail", StringComparison.Ordinal)) return "industrial";
            if (id.StartsWith("railway", StringComparison.Ordinal) ||
                id.StartsWith("res_block", StringComparison.Ordinal) ||
                id.StartsWith("res_", StringComparison.Ordinal) ||
                id.StartsWith("gatehouse", StringComparison.Ordinal) ||
                id.StartsWith("forest_", StringComparison.Ordinal) ||
                id.StartsWith("river_watch", StringComparison.Ordinal)) return "residence";

            if (name.Contains("药房")) return "pharmacy";
            if (name.Contains("银行") || name.Contains("ATM")) return "bank";
            if (name.Contains("商场")) return "mall";
            if (name.Contains("游乐")) return "park";
            if (name.Contains("兽舍") || name.Contains("动物园")) return "zoo";
            if (name.Contains("修理")) return "repair";
            if (name.Contains("面包")) return "bakery";
            if (name.Contains("便利店") || name.Contains("商铺") || name.Contains("商店")) return "store";
            if (name.Contains("家属") || name.Contains("居民") || name.Contains("住宅")) return "residence";
            if (name.Contains("仓库") || name.Contains("货站") || name.Contains("工棚")) return "industrial";
            return string.Empty;
        }

        // ------------------------------------------------------------------ kit table

        public static Kit Get(string program)
        {
            switch ((program ?? string.Empty).ToLowerInvariant())
            {
                case "store":
                    return new Kit
                    {
                        SignDetail = "wall_det_sign_store",
                        Awning = "prop_awning_green",
                        Props = new[] { "prop_store_sign", "prop_crate_a" }
                    };
                case "pharmacy":
                    return new Kit
                    {
                        SignDetail = "wall_det_sign_pharmacy",
                        Awning = "prop_awning",
                        Props = new[] { "sign_pharmacy", "prop_bench" }
                    };
                case "bank":
                    return new Kit
                    {
                        SignDetail = "wall_det_sign_bank",
                        Awning = string.Empty,
                        Props = new[] { "prop_atm_kiosk", "prop_trash_bin" }
                    };
                case "mall":
                    return new Kit
                    {
                        SignDetail = "wall_det_sign_mall",
                        Awning = string.Empty,
                        Props = new[] { "prop_store_sign", "prop_trash_bin" }
                    };
                case "residence":
                case "shelter":
                    return new Kit
                    {
                        SignDetail = "wall_det_sign_residence",
                        Awning = "prop_awning",
                        Props = new[] { "prop_coal_pile", "prop_trash_can" }
                    };
                case "repair":
                    return new Kit
                    {
                        SignDetail = "wall_det_sign_repair",
                        Awning = "prop_awning",
                        Props = new[] { "sign_repair", "prop_scrap_pile" }
                    };
                case "bakery":
                    return new Kit
                    {
                        SignDetail = "wall_det_sign_bakery",
                        Awning = "prop_awning",
                        Props = new[] { "sign_bakery", "prop_crate_a" }
                    };
                case "park":
                    return new Kit
                    {
                        SignDetail = "wall_det_sign_park",
                        Awning = string.Empty,
                        Props = new[] { "prop_bench", "prop_trash_bin" }
                    };
                case "zoo":
                    return new Kit
                    {
                        SignDetail = "wall_det_sign_zoo",
                        Awning = string.Empty,
                        Props = new[] { "prop_bear_sign", "prop_bench" }
                    };
                case "industrial":
                    return new Kit
                    {
                        SignDetail = string.Empty,
                        Awning = string.Empty,
                        Props = new[] { "prop_crate_a", "prop_scrap_pile" }
                    };
                default:
                    return null;
            }
        }

        // ------------------------------------------------------------------ application

        /// <summary>
        /// Applies the kit for one building: fascia on the two wall cells flanking the
        /// primary entrance, an awning above the door, and up to two themed props just
        /// outside.  All placements are checked so they can never block the doorway or
        /// land on a reserved approach cell.
        /// </summary>
        public static void Apply(IsoWorldGenContext ctx, IsoWorld world, IsoBuilding building,
            CompositeBuildingSpec spec, int seedOffset = 0)
        {
            if (ctx == null || world == null || building == null || spec == null) return;
            if (spec.ExteriorDoors.Count == 0) return;

            var kit = Get(building.FacadeProgram);
            if (kit == null) return;

            DoorSpec door = null;
            for (int i = 0; i < spec.ExteriorDoors.Count; i++)
            {
                if (spec.ExteriorDoors[i].IsPrimaryEntrance) { door = spec.ExteriorDoors[i]; break; }
            }
            if (door == null) door = spec.ExteriorDoors[0];

            int outX = 0, outY = 0;
            if (door.Y == spec.MaxY) outY = 1;
            else if (door.Y == spec.MinY) outY = -1;
            else if (door.X == spec.MaxX) outX = 1;
            else if (door.X == spec.MinX) outX = -1;
            else return; // door is not on a wall (should not happen for an exterior door)

            // ---- fascia sign on the 1-2 wall cells beside the door, same wall run
            if (!string.IsNullOrEmpty(kit.SignDetail))
            {
                int lateralX = outY != 0 ? 1 : 0;
                int lateralY = outX != 0 ? 1 : 0;
                int placedSigns = 0;
                for (int step = 1; step <= 6 && placedSigns < 2; step++)
                {
                    for (int dir = -1; dir <= 1; dir += 2)
                    {
                        int sx = door.X + lateralX * step * dir;
                        int sy = door.Y + lateralY * step * dir;
                        if (!world.InBounds(sx, sy)) continue;
                        var tile = world.GetTile(sx, sy);
                        if (!tile.IsWall) continue;
                        if (!string.Equals(tile.BuildingId, building.Id, StringComparison.Ordinal)) continue;
                        tile.WallDetailArtKey = kit.SignDetail;
                        placedSigns++;
                        if (placedSigns >= 2) break;
                    }
                }

                // Corner annexes and double-door entries leave no free wall cell next to the
                // door. Fall back to the closest perimeter wall so the building still reads
                // as its program instead of silently losing its identity.
                if (placedSigns == 0)
                {
                    int bestX = -1, bestY = -1, bestDist = int.MaxValue;
                    for (int y = building.MinY; y <= building.MaxY; y++)
                    {
                        for (int x = building.MinX; x <= building.MaxX; x++)
                        {
                            bool perimeter = x == building.MinX || x == building.MaxX ||
                                             y == building.MinY || y == building.MaxY;
                            if (!perimeter) continue;
                            var tile = world.GetTile(x, y);
                            if (!tile.IsWall) continue;
                            if (!string.Equals(tile.BuildingId, building.Id, StringComparison.Ordinal)) continue;
                            if (tile.WallDetailArtKey.StartsWith(FacadeSurfacePlanner.SignPrefix, StringComparison.Ordinal)) continue;
                            int dist = Math.Abs(x - door.X) + Math.Abs(y - door.Y);
                            if (dist < bestDist)
                            {
                                bestDist = dist;
                                bestX = x;
                                bestY = y;
                            }
                        }
                    }
                    if (bestX >= 0)
                    {
                        world.GetTile(bestX, bestY).WallDetailArtKey = kit.SignDetail;
                        placedSigns = 1;
                    }
                }
            }

            // ---- awning above the door (overhead, non-blocking, cut away with the building)
            if (!string.IsNullOrEmpty(kit.Awning))
            {
                float ax = door.X + outX * 0.15f;
                float ay = door.Y + outY * 0.15f;
                IsoWorldGenContext.AddDecor(world, $"{building.Id}_kit_awning", "门头雨棚", kit.Awning,
                    ax, ay, Array.Empty<IsoCell>(), building.Id, blocks: false, sortBias: -6, cutaway: true);
            }

            // ---- themed props outside the entrance (never on the approach cell itself)
            int kitSeed = IsoWorldGenContext.Hash(building.MinX, building.MinY, 4451 + seedOffset);
            int placedProps = 0;
            int[][] offsets = outY != 0
                ? new[] { new[] { -2, outY * 2 }, new[] { 2, outY * 2 }, new[] { -3, outY * 1 }, new[] { 3, outY * 1 } }
                : new[] { new[] { outX * 2, -2 }, new[] { outX * 2, 2 }, new[] { outX * 1, -3 }, new[] { outX * 1, 3 } };

            for (int i = 0; i < offsets.Length && placedProps < kit.Props.Length && placedProps < 2; i++)
            {
                int px = door.X + offsets[i][0];
                int py = door.Y + offsets[i][1];
                var cell = new IsoCell(px, py);
                if (!world.InBounds(px, py)) continue;
                if (ctx.ReservedClearCells.Contains(cell)) continue;
                if (!world.IsFootprintCellFree(cell)) continue;
                var tile = world.GetTile(px, py);
                if (tile.IsWall || !string.IsNullOrEmpty(tile.BuildingId)) continue;
                if (tile.Kind == IsoTileKind.Void || tile.Kind == IsoTileKind.Ice) continue;

                string art = kit.Props[placedProps];
                IsoWorldGenContext.AddDecor(world, $"{building.Id}_kit_prop_{placedProps}", "门口外摆", art,
                    px, py, new[] { cell }, building.Id, blocks: true, sortBias: 0, cutaway: false);
                placedProps++;
            }

            // remember the kit so map/UI and tests can assert identity coverage
            ctx.Bundle.SeedVariantTags.Add($"kit:{building.Id}:{building.FacadeProgram}:{kit.SignDetail}");
            _ = kitSeed;
        }
    }
}

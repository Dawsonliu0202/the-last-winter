using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core.WorldGen.DistrictBuilders
{
    /// <summary>
    /// East Industrial Strip (x = 320..444, y = 52..180): the land added by the 448x320 map
    /// expansion. It is deliberately laid out as *blocks with a shared identity* instead of
    /// loose buildings: a row of narrow street-front workshops facing the north ring road,
    /// two long-span warehouses inside one fenced compound with a manned checkpoint, and a
    /// diagonal freight spur with derelict wagons.
    /// </summary>
    public static class EastIndustrialDistrictBuilder
    {
        public static void Build(IsoWorldGenContext ctx)
        {
            var w = ctx.Ground;

            ctx.AddArea(w, "east_industrial", "东郊工业区·老货场", 322, 52, w.Width - 4, 180);

            // ---------------------------------------------------------------- street-front row
            // Three narrow workshops shoulder to shoulder along the north ring road. Same
            // material family + same depth = a row, not three unrelated boxes.
            BuildWorkshopRow(ctx, w, "east_row_metal", "东郊修车铺", 328, 62, 340, 84, "repair", "prop_store_sign");
            BuildWorkshopRow(ctx, w, "east_row_gear", "齿轮零件铺", 342, 62, 354, 84, "industrial", "prop_crate_a");
            BuildWorkshopRow(ctx, w, "east_row_wire", "电缆回收点", 356, 62, 368, 84, "industrial", "prop_scrap_pile");

            // ---------------------------------------------------------------- fenced compound
            int gateX = 380;
            for (int y = 92; y <= 178; y += 2)
            {
                if (y == 120) continue; // checkpoint gate cell only
                BuildFence(ctx, w, gateX, y);
            }
            for (int x = gateX; x <= 440; x += 2)
            {
                BuildFence(ctx, w, x, 90);
                BuildFence(ctx, w, x, 180);
            }

            // manned checkpoint: an axe-barred sliding gate across the only compound entrance
            IsoWorldGenContext.AddDoor(w, "east_checkpoint_gate", "货场检查站闸门", "door_metal",
                gateX, 120, string.Empty, locked: true, soundKey: "door_metal",
                requiredItemId: "tool_fire_axe",
                noToolMessage: "闸门被链条和挂锁绞住，得拿消防斧劈开。");

            var warehouseA = new CompositeBuildingSpec
            {
                Id = "east_warehouse_a",
                DisplayName = "东郊货运大库",
                MinX = 390, MinY = 96, MaxX = 424, MaxY = 128,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_concrete_a", FrontWallArt = "wall_concrete_b",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            warehouseA.Program = "industrial";
            warehouseA.ExteriorDoors.Add(new DoorSpec
            {
                Id = "east_warehouse_a_door", DisplayName = "货运大库卷帘", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 398, Y = 128, Locked = false, IsPrimaryEntrance = true
            });
            warehouseA.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = 407, StartCoord = 97, EndCoord = 127,
                WallArtKey = "wall_concrete_a", OpenArchCoords = { 112, 113 }
            });
            warehouseA.CarveOuts.Add((418, 96, 424, 106)); // collapsed loading bay corner
            BuildingBlueprintBuilder.Build(ctx, w, warehouseA);
            IsoWorldGenContext.AddContainer(w, "east_warehouse_a_crate1", "封条货箱", "prop_crate_b", 396f, 104f,
                new[] { new IsoCell(396, 104) }, warehouseA.Id,
                new[] { ("scrap_iron", 3), ("mat_wire", 2), ("mat_wood_plank", 2) }, blocks: true);
            IsoWorldGenContext.AddContainer(w, "east_warehouse_a_crate2", "散件托盘", "prop_storage_crate", 414f, 120f,
                new[] { new IsoCell(414, 120) }, warehouseA.Id,
                new[] { ("mat_plastic_sheet", 2), ("mat_cotton", 2), ("fuel_coal_cinder", 2) }, blocks: true);

            var warehouseB = new CompositeBuildingSpec
            {
                Id = "east_warehouse_b",
                DisplayName = "旧机车检修库",
                MinX = 390, MinY = 138, MaxX = 430, MaxY = 172,
                WallTiers = 2,
                FloorKind = IsoTileKind.UnderConcrete,
                FloorArtA = "tile_under_a", FloorArtB = "tile_under_b",
                RearWallArt = "wall_brick_b", FrontWallArt = "wall_concrete_a",
                RoofArtKey = "tile_roof_rust",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2
            };
            warehouseB.Program = "industrial";
            warehouseB.ExteriorDoors.Add(new DoorSpec
            {
                Id = "east_warehouse_b_door", DisplayName = "检修库大门", ArtKey = "door_metal", SoundKey = "door_metal",
                X = 410, Y = 172, Locked = false, IsPrimaryEntrance = true
            });
            warehouseB.Partitions.Add(new PartitionWallSpec
            {
                Vertical = false, FixedCoord = 154, StartCoord = 391, EndCoord = 429,
                WallArtKey = "wall_concrete_b", OpenArchCoords = { 405, 406 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, warehouseB);
            IsoWorldGenContext.AddStove(w, "east_warehouse_b_stove", "检修库废铁炉", "prop_chimney_stove", 396f, 148f, warehouseB.Id,
                fuelMinutes: 30f, initiallyLit: false);
            IsoWorldGenContext.AddBed(w, "east_warehouse_b_cot", "检修工旧折叠床", "prop_cot", 424f, 164f,
                new[] { new IsoCell(424, 164), new IsoCell(425, 164) }, warehouseB.Id);

            // ---------------------------------------------------------------- freight spur
            for (int i = 0; i <= 120; i++)
            {
                int x = 320 + i;
                int y = 292 - (int)Math.Round(i * 0.24);
                for (int k = 0; k < 2; k++)
                {
                    int yy = y + k;
                    if (!w.InBounds(x, yy)) continue;
                    var tile = w.GetTile(x, yy);
                    if (tile.IsWall || tile.Kind == IsoTileKind.Void) continue;
                    w.SetGround(x, yy, IsoTileKind.SnowDirt, "tile_rail_track");
                }
            }
            IsoWorldGenContext.AddDecor(w, "east_spur_car_1", "废货车厢", "prop_rail_car", 344f, 286f,
                new[] { new IsoCell(343, 286), new IsoCell(344, 286), new IsoCell(345, 286) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, "east_spur_car_2", "废货车厢", "prop_rail_car", 396f, 274f,
                new[] { new IsoCell(395, 274), new IsoCell(396, 274), new IsoCell(397, 274) }, blocks: true);
            IsoWorldGenContext.AddResourceNode(w, "east_coke_pile", "货场焦渣堆", "prop_coal_pile", WorldNodeKind.CoalPile,
                420f, 284f, 1f, new[] { ("fuel_coal_cinder", 4), ("scrap_iron", 1) }, blocks: true);

            ctx.AddLandmark("lm_east_industrial", "东郊工业区·老货场", 392f, 130f, IsoLandmarkKind.District, 0);
            ctx.AddLandmark("lm_east_checkpoint", "货场检查站", gateX, 120f, IsoLandmarkKind.Building, 1);
        }

        private static void BuildWorkshopRow(IsoWorldGenContext ctx, IsoWorld w, string id, string name,
            int minX, int minY, int maxX, int maxY, string program, string kitProp)
        {
            var spec = new CompositeBuildingSpec
            {
                Id = id,
                DisplayName = name,
                MinX = minX, MinY = minY, MaxX = maxX, MaxY = maxY,
                FloorKind = IsoTileKind.HomeFloor,
                RearWallArt = "wall_brick_c", FrontWallArt = "wall_store_b",
                RoofArtKey = "tile_roof_tar",
                LandmarkKind = IsoLandmarkKind.Building,
                LandmarkZoomTier = 2,
                RegisterLandmark = false
            };
            spec.Program = program;
            int doorX = minX + (maxX - minX) / 2;
            spec.ExteriorDoors.Add(new DoorSpec
            {
                Id = id + "_door", DisplayName = name + "卷帘", ArtKey = "door_store", SoundKey = "door_store",
                X = doorX, Y = maxY, Locked = false, IsPrimaryEntrance = true
            });
            // narrow workshop: one dividing partition, no extra rooms
            spec.Partitions.Add(new PartitionWallSpec
            {
                Vertical = true, FixedCoord = doorX + 3, StartCoord = minY + 1, EndCoord = maxY - 1,
                WallArtKey = "wall_plaster_b", OpenArchCoords = { minY + 3 }
            });
            BuildingBlueprintBuilder.Build(ctx, w, spec);

            IsoWorldGenContext.AddContainer(w, id + "_bench", name + "工作台", "prop_shop_counter", minX + 2, minY + 2,
                new[] { new IsoCell(minX + 2, minY + 2) }, id,
                new[] { ("scrap_iron", 2), ("mat_wire", 1), ("mat_whetstone", 1) }, blocks: true);
            IsoWorldGenContext.AddDecor(w, id + "_sign", "门口招牌", kitProp, doorX + 2.5f, maxY + 1.5f,
                Array.Empty<IsoCell>(), id, blocks: false);
        }

        private static void BuildFence(IsoWorldGenContext ctx, IsoWorld w, int x, int y)
        {
            if (!w.InBounds(x, y)) return;
            var cell = new IsoCell(x, y);
            if (ctx.ReservedClearCells.Contains(cell)) return;
            if (!w.IsFootprintCellFree(cell)) return;
            IsoWorldGenContext.AddDecor(w, ctx.NextId("east_fence"), "货场铁网围栏", "prop_chain_fence",
                x, y, new[] { cell }, blocks: true);
        }
    }
}

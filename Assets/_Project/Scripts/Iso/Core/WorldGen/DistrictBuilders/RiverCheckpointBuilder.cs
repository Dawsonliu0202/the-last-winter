using System;
using ConcreteWinter.Core.Contracts;

namespace ConcreteWinter.Iso.Core.WorldGen.DistrictBuilders
{
    /// <summary>
    /// Municipal river cordon: a chain-fence line along the whole frozen-river shore plus a
    /// single wire-locked service gate at the old pier. This is the first *area-scale* soft
    /// lock in the project: the whole south bank / ice field / ferry landing becomes
    /// unreachable until the player finds the wire hook, instead of only sealing one room.
    /// </summary>
    public static class RiverCheckpointBuilder
    {
        public const int GateX = 138;
        public const string GateDoorId = "river_checkpoint_gate";

        public static void Build(IsoWorldGenContext ctx)
        {
            var w = ctx.Ground;
            int width = w.Width;
            int fenced = 0;

            // The fence sits on the last land row before the ice. The map border walls close
            // both ends, so the only way onto the ice is the gate.
            for (int x = 2; x <= width - 3; x++)
            {
                if (x == GateX) continue; // single service gate cell
                int shore = WorldTerrainGenerator.GetRiverShoreY(x);
                int y = shore - 1;
                if (!w.InBounds(x, y)) continue;

                var cell = new IsoCell(x, y);
                if (ctx.ReservedClearCells.Contains(cell)) continue;
                var tile = w.GetTile(x, y);
                if (tile.IsWall || tile.Kind == IsoTileKind.Void || tile.Kind == IsoTileKind.Ice) continue;
                if (!w.IsFootprintCellFree(cell)) continue;

                IsoWorldGenContext.AddDecor(w, $"river_cordon_{x}", "河堤警戒围栏", "prop_chain_fence",
                    x, y, new[] { cell }, blocks: true);
                fenced++;
            }

            int gateY = WorldTerrainGenerator.GetRiverShoreY(GateX) - 1;
            IsoWorldGenContext.AddDecor(w, "river_cordon_sign", "封河告示牌", "prop_zone_signpost",
                GateX - 4, gateY, new[] { new IsoCell(GateX - 4, gateY) }, blocks: true);
            IsoWorldGenContext.AddDoor(w, GateDoorId, "河堤铁闸", "door_metal", GateX, gateY,
                string.Empty, locked: true, soundKey: "door_metal",
                requiredItemId: "tool_wire_hook",
                noToolMessage: "铁闸被一圈圈铁丝绞死，斧头砸不开，得弄个铁丝钩。");

            // keep the gate approach clear on both sides
            ctx.ReserveClearArea(GateX, gateY, 2);

            ctx.Bundle.GatedWaypoints.Add("south_ferry");
            ctx.AddLandmark("lm_river_cordon", "封河警戒线", GateX, gateY, IsoLandmarkKind.Building, 1);
            ctx.Bundle.SeedVariantTags.Add($"river_cordon:fenced={fenced}");
        }
    }
}

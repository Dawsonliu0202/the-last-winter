using ConcreteWinter.Iso.Core.WorldGen;
using ConcreteWinter.Iso.Core.WorldGen.DistrictBuilders;

namespace ConcreteWinter.Iso.Core
{
    /// <summary>
    /// Facade for the Stage 2 modular 320x240 Grayport sandbox world generator.
    /// Composes natural terrain, macro road network, 6 composite districts (35+ enterable
    /// buildings, 5 upper floors, north forest and curving frozen river) and WorldSeed-driven
    /// semi-sandbox POI variation.
    /// </summary>
    public static class IsoSliceWorldBuilder
    {
        public const int Width = IsoWorldGenContext.WorldWidth;
        public const int Height = IsoWorldGenContext.WorldHeight;
        public const int StartDay = 1;
        public const int StartMinuteOfDay = 6 * 60 + 30;
        public const float StartGridX = WestHubDistrictBuilder.StartGridX;
        public const float StartGridY = WestHubDistrictBuilder.StartGridY;
        public const int TitleMinuteOfDay = 17 * 60 + 35;

        public static IsoWorldBundle BuildSandbox(int worldSeed = 20261215)
        {
            var ctx = new IsoWorldGenContext(worldSeed);

            WorldTerrainGenerator.Generate(ctx);
            RoadNetworkBuilder.Build(ctx);
            RiverCheckpointBuilder.Build(ctx);

            WestHubDistrictBuilder.Build(ctx);
            NorthWestResidentialDistrictBuilder.Build(ctx);
            CentralCommercialDistrictBuilder.Build(ctx);
            EastRuinsDistrictBuilder.Build(ctx);
            SouthEastParkDistrictBuilder.Build(ctx);
            NorthForestAndRiverDistrictBuilder.Build(ctx);
            EastIndustrialDistrictBuilder.Build(ctx);
            SouthBankFerryBuilder.Build(ctx);

            ctx.Ground.RefreshBlocking();
            SemiSandboxPoiVariator.Apply(ctx);
            ctx.Ground.RefreshBlocking();

            return ctx.Bundle;
        }

        public static IsoWorld Build(int worldSeed = 20261215)
        {
            return BuildSandbox(worldSeed).GroundWorld;
        }

        public static IsoWorld BuildPharmacyUpstairs(int worldSeed = 20261215)
        {
            var bundle = BuildSandbox(worldSeed);
            for (int i = 0; i < bundle.Floors.Count; i++)
            {
                if (bundle.Floors[i].FloorId == IsoGameSession.PharmacyFloor2Id)
                {
                    return bundle.Floors[i].World;
                }
            }
            return bundle.GroundWorld;
        }
    }
}

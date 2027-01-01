using EvilExpansionMod.Content.Corruption;
using EvilExpansionMod.Utilities;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Crimson;

public class CrimsonAshGrass : ModTile {
    public override string Texture => Assets.Images.Crimson.Tiles.CrimsonAshGrassTile.KEY;

    public override void SetStaticDefaults() {
        Main.tileSolid[Type] = true;
        Main.tileBlockLight[Type] = true;
        Main.tileBlendAll[Type] = true;
        Main.tileLighted[Type] = true;

        this.Merge(ModContent.TileType<CrimsonAsh>(), TileID.Grass);
        //TileID.Sets.Grass[Type] = true;
        TileID.Sets.CanBeDugByShovel[Type] = true;
        TileID.Sets.NeedsGrassFramingDirt[Type] = ModContent.TileType<CrimsonAsh>();
        TileID.Sets.NeedsGrassFraming[Type] = true;

        Main.tileMerge[Type][TileID.Ash] = true;
        Main.tileMerge[TileID.Ash][Type] = true;
        Main.tileMerge[Type][ModContent.TileType<CrimsonAsh>()] = true;
        Main.tileMerge[ModContent.TileType<CrimsonAsh>()][Type] = true;
        Main.tileMerge[Type][ModContent.TileType<CorruptAshGrass>()] = true;
        Main.tileMerge[ModContent.TileType<CorruptAshGrass>()][Type] = true;
        Main.tileMerge[Type][TileID.ObsidianBrick] = true;
        Main.tileMerge[TileID.ObsidianBrick][Type] = true;
        Main.tileMerge[Type][TileID.HellstoneBrick] = true;
        Main.tileMerge[TileID.HellstoneBrick][Type] = true;
        Main.tileMerge[Type][TileID.Hellstone] = true;
        Main.tileMerge[TileID.Hellstone][Type] = true;
        Main.tileMerge[Type][ModContent.TileType<PolypOreTile>()] = true;
        Main.tileMerge[ModContent.TileType<PolypOreTile>()][Type] = true;
        Main.tileMerge[Type][ModContent.TileType<CartilageOreTile>()] = true;
        Main.tileMerge[ModContent.TileType<CartilageOreTile>()][Type] = true;

        Main.tileMerge[Type][ModContent.TileType<CrimsonAsh>()] = true;

        DustType = DustID.Crimson;

        AddMapEntry(new Color(170, 64, 63));

        TileLoader.RegisterConversion(TileID.AshGrass, BiomeConversionID.Crimson, ConvertToCrimson);
        RegisterItemDrop(ModContent.ItemType<CrimsonAshItem>());

        TileID.Sets.Crimson[Type] = true;
    }

    public bool ConvertToCrimson(int i, int j, int type, int conversionType) {
        WorldGen.ConvertTile(i, j, Type);
        return false;
    }

    public override void Convert(int i, int j, int conversionType) {
        switch(conversionType) {
            case BiomeConversionID.Chlorophyte:
            case BiomeConversionID.Purity:
                WorldGen.ConvertTile(i, j, TileID.AshGrass);
                return;
            case BiomeConversionID.Sand:
            case BiomeConversionID.Crimson:
                WorldGen.ConvertTile(i, j, ModContent.TileType<CrimsonAshGrass>());
                return;
            case BiomeConversionID.Corruption:
                WorldGen.ConvertTile(i, j, ModContent.TileType<CorruptAshGrass>());
                return;
        }
    }
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
        r = 0.4f;
        g = 0.1f;
        b = 0.1f;
    }
    public override void RandomUpdate(int i, int j) {
        WorldGen.SpreadInfectionToNearbyTile(i, j, BiomeConversionID.Crimson);

        if(Helper.Spread(i, j, Type, 2, ModContent.TileType<CrimsonAsh>()))
            NetMessage.SendTileSquare(-1, i, j, 3); // try spread grass

        GrowTiles(i, j);
    }

    public override void ModifyFrameMerge(int i, int j, ref int up, ref int down, ref int left, ref int right, ref int upLeft, ref int upRight, ref int downLeft, ref int downRight) {
        WorldGen.TileMergeAttempt(-2, TileID.Ash, ref up, ref down, ref left, ref right, ref upLeft, ref upRight, ref downLeft, ref downRight);
    }

    public override bool IsTileBiomeSightable(int i, int j, ref Color sightColor) {
        sightColor = Color.Yellow;
        return true;
    }
    public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem) {
        if(fail && !effectOnly) {
            Main.tile[i, j].TileType = (ushort)ModContent.TileType<CrimsonAsh>();
            WorldGen.SquareTileFrame(i, j);
        }
    }
    protected virtual void GrowTiles(int i, int j) {
        var tile = Framing.GetTileSafely(i, j);
        var tileAbove = Framing.GetTileSafely(i, j - 1);

        //try place foliage
        if(WorldGen.genRand.NextBool(10) && !tileAbove.HasTile && tileAbove.LiquidAmount < 80) {
            if(!tile.BottomSlope && !tile.TopSlope && !tile.IsHalfBlock && !tile.TopSlope) {
                tileAbove.TileType = (ushort)ModContent.TileType<CrimsonAshFoliage>();
                tileAbove.HasTile = true;
                tileAbove.TileFrameY = 0;
                tileAbove.TileFrameX = (short)(WorldGen.genRand.Next(8) * 18);
                WorldGen.SquareTileFrame(i, j + 1, true);
                if(Main.netMode == NetmodeID.Server)
                    NetMessage.SendTileSquare(-1, i, j - 1, 3, TileChangeType.None);
            }
        }
    }
}
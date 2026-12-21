using EvilExpansionMod.Common.Graphics;
using EvilExpansionMod.Content.Crimson;
using EvilExpansionMod.Content.Misc.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using EvilExpansionMod.Content.Corruption;

namespace EvilExpansionMod.Content.Crimson;

[AutoloadEquip(EquipType.Face)]
public class CrimsonRoseItem : ModItem {
    public static int FaceSlotId { get; private set; }
    public override string Texture => Assets.Images.Crimson.Items.CrimsonRose.CrimsonRose_Item.KEY;
    public override void SetStaticDefaults() {
        // Vanilla hair-flower layer (same as Jungle Rose / Nature's Gift), which draws on top of both hair and helmets
        ArmorIDs.Face.Sets.DrawInFaceFlowerLayer[Item.faceSlot] = true;
    }
    public override void SetDefaults() {
        Item.width = 30;
        Item.height = 30;
        Item.accessory = true;
        Item.rare = ItemRarityID.LightRed;
        Item.value = Item.sellPrice(silver: 40);
    }
    public override void UpdateAccessory(Player player, bool hideVisual) {
        var modPlayer = player.GetModPlayer<CrimsonRosePlayer>();
        modPlayer.hasCrimsonRoseAccessory = true;
    }
    public override void AddRecipes() {
        CreateRecipe()
            .AddIngredient(ItemID.Fireblossom, 1)
            .AddIngredient(ItemID.Fertilizer, 1)
            .AddIngredient(ItemID.SoulofNight, 20)
            .AddIngredient<BoneSlicesItem>(5)
            .AddTile(TileID.Bottles)
            .Register();
    }
}
// Note that the glowmask code is in the CorruptRoseItem.cs file
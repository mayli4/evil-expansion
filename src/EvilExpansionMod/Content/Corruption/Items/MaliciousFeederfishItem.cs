using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EvilExpansionMod.Content.Corruption;
// Note that the catch conditions and logic is defined in ExampleMod/Common/Players/ExampleFishingPlayer.
public class MaliciousFeederfishItem : ModItem {
    public override string Texture => Assets.Images.Corruption.Items.MaliciousFeederfish.KEY;

    public override void SetStaticDefaults() {
        ItemID.Sets.CanBePlacedOnWeaponRacks[Type] = true; // All vanilla fish can be placed in a weapon rack.
        //ItemID.Sets.IsBasicFish[Type] = true; // Denotes this item as a fish for inventory sorting. Use IsQuestFish instead for quest fish.
        Item.ResearchUnlockCount = 3;
    }

    public override void SetDefaults() {
        Item.width = 34;
        Item.height = 34;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(silver: 75);
    }
}
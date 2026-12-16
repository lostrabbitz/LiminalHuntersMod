using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using LiminalHuntersMod.Content.Items.Mounts;

namespace LiminalHuntersMod.Content.Items.Mounts
{
    public class AcridSaddle : ModItem
    {
        // Temporary placeholder sprite so it doesn't error without a custom .png
        public override string Texture => $"Terraria/Images/Item_{ItemID.SlimySaddle}";

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.value = Item.sellPrice(gold: 5);
            Item.rare = ItemRarityID.Lime;
            Item.noMelee = true;
            Item.mountType = ModContent.MountType<AcridMount>();
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.Stinger, 10)
                .AddIngredient(ItemID.JungleSpores, 15)
                .AddIngredient(ItemID.Leather, 5)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}
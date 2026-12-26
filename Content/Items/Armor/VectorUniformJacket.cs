using LiminalHuntersMod.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Content.Items.Armor
{
	// Textures: VectorUniformJacket.png (icon) + VectorUniformJacket_Body.png + VectorUniformJacket_Arms.png
	[AutoloadEquip(EquipType.Body)]
	public class VectorUniformJacket : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 30;
			Item.height = 20;
			Item.value = Item.sellPrice(silver: 60);
			Item.rare = ItemRarityID.Green;
			Item.defense = 6;
		}

		public override void UpdateEquip(Player player)
		{
			player.GetDamage<VectorDamageClass>() += 0.08f;
		}

		public override void AddRecipes()
		{
			CreateRecipe().AddIngredient(ItemID.IronBar, 20).AddTile(TileID.Anvils).Register(); // placeholder recipe
		}
	}
}

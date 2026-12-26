using LiminalHuntersMod.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Content.Items.Armor
{
	// Textures: VectorUniformTrousers.png (icon) + VectorUniformTrousers_Legs.png
	[AutoloadEquip(EquipType.Legs)]
	public class VectorUniformTrousers : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 22;
			Item.height = 18;
			Item.value = Item.sellPrice(silver: 50);
			Item.rare = ItemRarityID.Green;
			Item.defense = 4;
		}

		public override void UpdateEquip(Player player)
		{
			player.GetAttackSpeed<VectorDamageClass>() += 0.06f;
			player.moveSpeed += 0.08f;
		}

		public override void AddRecipes()
		{
			CreateRecipe().AddIngredient(ItemID.IronBar, 15).AddTile(TileID.Anvils).Register(); // placeholder recipe
		}
	}
}

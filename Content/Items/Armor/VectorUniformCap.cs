using LiminalHuntersMod.Common;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Content.Items.Armor
{
	// Textures: VectorUniformCap.png (inventory icon) + VectorUniformCap_Head.png (worn sheet)
	[AutoloadEquip(EquipType.Head)]
	public class VectorUniformCap : ModItem
	{
		public static LocalizedText SetBonusText { get; private set; }

		public override void SetStaticDefaults()
		{
			SetBonusText = this.GetLocalization("SetBonus");
		}

		public override void SetDefaults()
		{
			Item.width = 24;
			Item.height = 24;
			Item.value = Item.sellPrice(silver: 40);
			Item.rare = ItemRarityID.Green;
			Item.defense = 4;
		}

		public override void UpdateEquip(Player player)
		{
			player.GetDamage<VectorDamageClass>() += 0.08f;
			player.GetCritChance<VectorDamageClass>() += 5;
		}

		public override bool IsArmorSet(Item head, Item body, Item legs)
			=> body.type == ModContent.ItemType<VectorUniformJacket>() && legs.type == ModContent.ItemType<VectorUniformTrousers>();

		public override void UpdateArmorSet(Player player)
		{
			// Only the tooltip lives here. The abilities themselves are in VectorUniformPlayer.
			player.setBonus = SetBonusText.Value;
		}

		public override void AddRecipes()
		{
			CreateRecipe().AddIngredient(ItemID.IronBar, 10).AddTile(TileID.Anvils).Register(); // placeholder recipe
		}
	}
}

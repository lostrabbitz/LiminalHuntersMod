using LiminalHuntersMod.Common;
using LiminalHuntersMod.Common.GlobalNPCs;
using LiminalHuntersMod.Common.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Content.Items.Weapons
{
	// Texture:      Content/Items/Weapons/VectorSaber.png        (69x69, handle bottom-left, blade top-right)
	// Glow texture: Content/Items/Weapons/VectorSaber_Glow.png   (OPTIONAL, same 69x69; only the parts that should glow, e.g. the blade)
	//               If the glow file doesn't exist, the normal sprite is drawn fullbright instead.
	public class VectorSaber : ModItem
	{
		public const int SwingTicks = 12;     // 0.20 s swing
		public const int RecoveryTicks = 12;  // 0.20 s pause => 0.40 s per attack cycle (set to 6 for 0.30 s)

		public const string TexturePath = "LiminalHuntersMod/Content/Items/Weapons/VectorSaber";
		public const string GlowPath = TexturePath + "_Glow";

		/// <summary>Blade color used for light + dust. Change to taste (this is cyan).</summary>
		public static readonly Color GlowColor = new Color(60, 200, 255);

		private static Asset<Texture2D> glow;
		public static Texture2D GlowTexture => glow?.Value;

		public override void SetStaticDefaults()
		{
			if (!Main.dedServ)
				glow = ModContent.Request<Texture2D>(ModContent.HasAsset(GlowPath) ? GlowPath : TexturePath);
		}

		public override void Unload()
		{
			glow = null;
		}

		public override void SetDefaults()
		{
			Item.width = 69;
			Item.height = 69;

			Item.damage = 15;
			Item.DamageType = ModContent.GetInstance<VectorDamageClass>();
			Item.knockBack = 4f;
			Item.crit = 4;

			Item.useStyle = ItemUseStyleID.Swing;
			Item.useTime = SwingTicks;
			Item.useAnimation = SwingTicks;
			Item.autoReuse = true;
			Item.UseSound = SoundID.Item1;

			Item.value = Item.sellPrice(silver: 50);
			Item.rare = ItemRarityID.Blue;
		}

		// ---------- GLOW ----------
		// Dropped on the ground: fullbright overlay
		public override void PostDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, float rotation, float scale, int whoAmI)
		{
			Texture2D tex = GlowTexture;
			if (tex == null) return;
			spriteBatch.Draw(tex, Item.Center - Main.screenPosition, null, Color.White, rotation, tex.Size() / 2f, scale, SpriteEffects.None, 0f);
		}

		// While held: the saber lights up the area around you
		public override void HoldItem(Player player)
		{
			Lighting.AddLight(player.Center, GlowColor.ToVector3() * 0.6f);
		}

		// While swinging: light + sparkles along the blade's hitbox
		public override void MeleeEffects(Player player, Rectangle hitbox)
		{
			Lighting.AddLight(hitbox.Center.ToVector2(), GlowColor.ToVector3() * 0.9f);
			if (Main.rand.NextBool(2))
			{
				Dust d = Dust.NewDustDirect(hitbox.TopLeft(), hitbox.Width, hitbox.Height, DustID.Electric, 0f, 0f, 100, default, 1.1f);
				d.noGravity = true;
				d.velocity *= 0.3f;
			}
		}
		// ---------- /GLOW ----------

		public override bool CanUseItem(Player player)
		{
			var vp = player.GetModPlayer<VectorPlayer>();
			return !vp.IsParrying && vp.SwingLock <= 0;
		}

		public override bool? UseItem(Player player)
		{
			player.GetModPlayer<VectorPlayer>().SwingLock = SwingTicks + RecoveryTicks;
			return true;
		}

		public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.GetGlobalNPC<VectorNPC>().AddCharge(target, player, Item);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.IronBar, 12)
				.AddTile(TileID.Anvils)
				.Register();
		}
	}
}

using LiminalHuntersMod.Common.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Content.Projectiles
{
	// Texture: Content/Projectiles/ParryEffect.png  -> 800x100 sheet, 8 frames of 100x100 laid out horizontally
	public class ParryEffect : ModProjectile
	{
		public const int FrameCount = 8;
		public const int FrameSize = 100;
		public const float EffectScale = 1.5f; // tweak to match your art / parry radius

		public override void SetDefaults()
		{
			Projectile.width = FrameSize;
			Projectile.height = FrameSize;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.damage = 0;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = VectorPlayer.ParryDurationTicks; // 36 ticks = 0.6 s
		}

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead)
			{
				Projectile.Kill();
				return;
			}
			Projectile.Center = owner.Center; // follows the player
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D tex = TextureAssets.Projectile[Type].Value;

			int elapsed = VectorPlayer.ParryDurationTicks - Projectile.timeLeft;
			int frame = Utils.Clamp(elapsed * FrameCount / VectorPlayer.ParryDurationTicks, 0, FrameCount - 1);
			Rectangle src = new Rectangle(frame * FrameSize, 0, FrameSize, FrameSize);

			Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, src, Color.White, 0f,
				new Vector2(FrameSize / 2f), EffectScale, SpriteEffects.None, 0);
			return false;
		}
	}
}

using LiminalHuntersMod.Content.Items.Weapons;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Common.Players
{
	/// <summary>Draws the saber (and its glow) during the parry pose, held by the handle with the blade pointing down.</summary>
	public class ParrySaberDrawLayer : PlayerDrawLayer
	{
		public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.HeldItem);

		public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
		{
			Player p = drawInfo.drawPlayer;
			return drawInfo.shadow == 0f && !p.dead
				&& p.GetModPlayer<VectorPlayer>().IsParrying
				&& p.HeldItem.type == ModContent.ItemType<VectorSaber>();
		}

		protected override void Draw(ref PlayerDrawSet drawInfo)
		{
			Player p = drawInfo.drawPlayer;
			var vp = p.GetModPlayer<VectorPlayer>();
			Texture2D tex = TextureAssets.Item[ModContent.ItemType<VectorSaber>()].Value;

			int dir = vp.ParryDirection;

			Vector2 origin = dir == 1
				? new Vector2(VectorPlayer.HandleInset.X, tex.Height - VectorPlayer.HandleInset.Y)
				: new Vector2(tex.Width - VectorPlayer.HandleInset.X, tex.Height - VectorPlayer.HandleInset.Y);

			float rotation = dir * MathHelper.PiOver2;
			SpriteEffects fx = dir == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
			Vector2 pos = (vp.GetHandPosition() - Main.screenPosition).Floor();

			drawInfo.DrawDataCache.Add(new DrawData(tex, pos, null, drawInfo.itemColor, rotation, origin, 1f, fx, 0));

			// Glow on top, fullbright
			Texture2D glow = VectorSaber.GlowTexture;
			if (glow != null)
				drawInfo.DrawDataCache.Add(new DrawData(glow, pos, null, Color.White, rotation, origin, 1f, fx, 0));

			Lighting.AddLight(p.Center, VectorSaber.GlowColor.ToVector3() * 0.8f);
		}
	}
}

using LiminalHuntersMod.Content.Items.Weapons;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Common.Players
{
	/// <summary>Draws the fullbright glow on top of the saber while it is being swung (same transform vanilla uses for swing items).</summary>
	public class SaberSwingGlowLayer : PlayerDrawLayer
	{
		public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.HeldItem);

		public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
		{
			Player p = drawInfo.drawPlayer;
			return drawInfo.shadow == 0f && !p.dead && p.itemAnimation > 0
				&& p.HeldItem.type == ModContent.ItemType<VectorSaber>()
				&& !p.GetModPlayer<VectorPlayer>().IsParrying
				&& VectorSaber.GlowTexture != null;
		}

		protected override void Draw(ref PlayerDrawSet drawInfo)
		{
			Player p = drawInfo.drawPlayer;
			Texture2D tex = VectorSaber.GlowTexture;

			Vector2 origin = new Vector2(p.direction == -1 ? tex.Width : 0f, p.gravDir == 1f ? tex.Height : 0f);
			Vector2 pos = (p.itemLocation - Main.screenPosition).Floor();

			drawInfo.DrawDataCache.Add(new DrawData(tex, pos, null, Color.White, p.itemRotation, origin,
				p.GetAdjustedItemScale(p.HeldItem), drawInfo.itemEffect, 0));
		}
	}
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Common.Players
{
    public class AcridDrawLayer : PlayerDrawLayer
    {
        private Asset<Texture2D> acridTexture;
        private Asset<Texture2D> acridPrimary1Texture;
        private Asset<Texture2D> acridPrimary2Texture;
        private Asset<Texture2D> acridSpitTexture;
        private Asset<Texture2D> acridSpecialTexture;

        private Asset<Texture2D> acridJumpTexture;
        private Asset<Texture2D> acridJumpPeakTexture;
        private Asset<Texture2D> acridFallTexture;

        public override void Load()
        {
            acridTexture = ModContent.Request<Texture2D>("LiminalHuntersMod/Assets/Resources/Transformations/AcridSprite");
            acridPrimary1Texture = ModContent.Request<Texture2D>("LiminalHuntersMod/Assets/Resources/Transformations/AcridPrimary1");
            acridPrimary2Texture = ModContent.Request<Texture2D>("LiminalHuntersMod/Assets/Resources/Transformations/AcridPrimary2");
            acridSpitTexture = ModContent.Request<Texture2D>("LiminalHuntersMod/Assets/Resources/Transformations/AcridSpit");
            acridSpecialTexture = ModContent.Request<Texture2D>("LiminalHuntersMod/Assets/Resources/Transformations/AcridSpecial");

            acridJumpTexture = ModContent.Request<Texture2D>("LiminalHuntersMod/Assets/Resources/Transformations/sacridjump");
            acridJumpPeakTexture = ModContent.Request<Texture2D>("LiminalHuntersMod/Assets/Resources/Transformations/sacridjumppeak");
            acridFallTexture = ModContent.Request<Texture2D>("LiminalHuntersMod/Assets/Resources/Transformations/sacridfall");
        }

        public override Position GetDefaultPosition() => PlayerDrawLayers.AfterLastVanillaLayer;

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
        {
            return drawInfo.drawPlayer.GetModPlayer<AcridPlayer>().IsAcrid;
        }

        private Texture2D GetJumpTexture(int jumpFrame)
        {
            return jumpFrame switch
            {
                0 => acridJumpTexture.Value,
                1 => acridJumpPeakTexture.Value,
                _ => acridFallTexture.Value
            };
        }

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            if (drawInfo.shadow != 0f)
                return;

            Player drawPlayer = drawInfo.drawPlayer;
            AcridPlayer modPlayer = drawPlayer.GetModPlayer<AcridPlayer>();

            Color drawColor = Lighting.GetColor((int)(drawPlayer.Center.X / 16f), (int)(drawPlayer.Center.Y / 16f));
            float scale = 2f;

            // --- 0. CAUSTIC LEAP AFTERIMAGES (drawn behind Acrid) ---
            for (int i = 0; i < modPlayer.LeapAfterimages.Count; i++)
            {
                AcridPlayer.LeapAfterimage ghost = modPlayer.LeapAfterimages[i];
                Texture2D ghostTex = GetJumpTexture(ghost.JumpFrame);
                Rectangle ghostRect = new Rectangle(0, 0, ghostTex.Width, ghostTex.Height);
                Vector2 ghostOrigin = new Vector2(ghostTex.Width / 2f, ghostTex.Height);
                SpriteEffects ghostEffects = ghost.Direction == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

                Vector2 ghostPos = ghost.WorldPosition - Main.screenPosition;
                ghostPos.X = (int)ghostPos.X;
                ghostPos.Y = (int)ghostPos.Y;

                float lifeRatio = ghost.TimeLeft / (float)ghost.MaxTime;
                // Subtle toxic-green Shield of Cthulhu-style tint that fades smoothly
                Color ghostTint = Color.Lerp(drawColor, new Color(150, 255, 110), 0.45f);
                Color ghostColor = ghostTint * (lifeRatio * 0.55f);

                drawInfo.DrawDataCache.Add(new DrawData(
                    ghostTex,
                    ghostPos,
                    ghostRect,
                    ghostColor,
                    0f,
                    ghostOrigin,
                    scale,
                    ghostEffects,
                    0
                ));
            }

            // --- 1. CHOOSE TEXTURE & CURRENT FRAME ---
            Texture2D texture;
            int totalFrames;
            int currentFrame;

            if (modPlayer.IsUsingSpecial)
            {
                texture = acridSpecialTexture.Value;
                totalFrames = 11;
                currentFrame = modPlayer.acridSpecialFrame;
            }
            else if (modPlayer.IsSpitting)
            {
                texture = acridSpitTexture.Value;
                totalFrames = 9;
                currentFrame = modPlayer.acridSpitFrame;
            }
            else if (modPlayer.IsSlashing)
            {
                texture = modPlayer.primaryVariant == 1 ? acridPrimary1Texture.Value : acridPrimary2Texture.Value;
                totalFrames = 6;
                currentFrame = modPlayer.acridPrimaryFrame;
            }
            else if (modPlayer.IsAirborne || modPlayer.IsLeaping)
            {
                texture = GetJumpTexture(modPlayer.acridJumpFrame);
                totalFrames = 1;
                currentFrame = 0;
            }
            else
            {
                texture = acridTexture.Value;
                totalFrames = 10;
                currentFrame = modPlayer.acridFrame;
            }

            int frameHeight = texture.Height / totalFrames;
            Rectangle frameRect = new Rectangle(0, currentFrame * frameHeight, texture.Width, frameHeight);

            Vector2 position = drawInfo.Position - Main.screenPosition + new Vector2(drawPlayer.width / 2f, drawPlayer.height);
            position.X = (int)position.X;
            position.Y = (int)position.Y;

            // --- 2. VERTICAL OFFSET ADJUSTMENTS ---
            if (modPlayer.IsUsingSpecial)
            {
                position.Y += 4;
            }
            else if (modPlayer.IsSpitting)
            {
                position.Y += 34;
            }
            else if (modPlayer.IsSlashing)
            {
                position.Y += 4;
            }

            // --- 3. HORIZONTAL OFFSET ADJUSTMENTS ---
            float originX;

            if (modPlayer.IsUsingSpecial)
            {
                originX = texture.Width * 0.13f;
                if (drawPlayer.direction == -1)
                    originX = texture.Width - originX;
            }
            else if (modPlayer.IsSpitting)
            {
                originX = texture.Width * 0.13f;
                if (drawPlayer.direction == -1)
                    originX = texture.Width - originX;
            }
            else if (modPlayer.IsSlashing)
            {
                originX = texture.Width * 0.35f;
                if (drawPlayer.direction == -1)
                    originX = texture.Width - originX;
            }
            else
            {
                originX = texture.Width / 2f;
            }

            Vector2 origin = new Vector2(originX, frameHeight);
            SpriteEffects effects = drawPlayer.direction == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            DrawData drawData = new DrawData(
                texture,
                position,
                frameRect,
                drawColor,
                0f,
                origin,
                scale,
                effects,
                0
            );

            drawInfo.DrawDataCache.Add(drawData);
        }
    }
}
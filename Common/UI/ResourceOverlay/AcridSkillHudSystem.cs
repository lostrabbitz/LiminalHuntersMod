using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using LiminalHuntersMod.Common.Players;
using LiminalHuntersMod.Common.Systems;

namespace AcridMod.UI
{
    public class AcridSkillHudSystem : ModSystem
    {
        private Asset<Texture2D> iconPrimary;
        private Asset<Texture2D> iconSecondary;
        private Asset<Texture2D> iconUtility;
        private Asset<Texture2D> iconSpecial;

        public override void PostSetupContent()
        {
            if (Main.dedServ)
                return;

            // Safely loads your custom icons if present in AcridMod/UI/
            // If missing, DrawSkillSlot falls back to vanilla item icons so the mod never crashes
            iconPrimary = TryLoadIcon("LiminalHuntersMod/Assets/UI/IconPrimary");
            iconSecondary = TryLoadIcon("LiminalHuntersMod/Assets/UI/IconSecondary");
            iconUtility = TryLoadIcon("LiminalHuntersMod/Assets/UI/IconUtility");
            iconSpecial = TryLoadIcon("LiminalHuntersMod/Assets/UI/IconSpecial");
        }

        private static Asset<Texture2D> TryLoadIcon(string assetPath)
        {
            return ModContent.HasAsset(assetPath) ? ModContent.Request<Texture2D>(assetPath) : null;
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int resourceBarIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Resource Bars"));
            if (resourceBarIndex != -1)
            {
                layers.Insert(resourceBarIndex, new LegacyGameInterfaceLayer(
                    "AcridMod: Skill HUD",
                    delegate
                    {
                        DrawSkillHud(Main.spriteBatch);
                        return true;
                    },
                    InterfaceScaleType.UI
                ));
            }
        }

        private void DrawSkillHud(SpriteBatch spriteBatch)
        {
            if (Main.gameMenu || Main.hideUI)
                return;

            Player player = Main.LocalPlayer;
            if (player == null || !player.active || player.dead)
                return;

            AcridPlayer acrid = player.GetModPlayer<AcridPlayer>();
            if (!acrid.IsAcrid)
                return;

            const int slotSize = 54;
            const int spacing = 10;
            const int marginRight = 28;
            const int marginBottom = 34;

            int totalWidth = (slotSize * 4) + (spacing * 3);
            int startX = Main.screenWidth - totalWidth - marginRight;
            int startY = Main.screenHeight - slotSize - marginBottom;

            string utilityKey = GetKeybindLabel(AcridKeybinds.UtilityKey, "SHIFT");
            string specialKey = GetKeybindLabel(AcridKeybinds.SpecialKey, "Q");

            DrawSkillSlot(
                spriteBatch,
                new Rectangle(startX, startY, slotSize, slotSize),
                iconPrimary,
                ItemID.FeralClaws,
                "Festering Wounds",
                "M1",
                acrid.PrimaryCooldown,
                AcridPlayer.PrimaryMaxCooldown,
                charges: -1, // -1 = unlimited (shows ∞)
                maxCharges: 1,
                activeProgress: acrid.PrimaryActiveProgress
            );

            DrawSkillSlot(
                spriteBatch,
                new Rectangle(startX + (slotSize + spacing) * 1, startY, slotSize, slotSize),
                iconSecondary,
                ItemID.ToxicFlask,
                "Corrosive Spit",
                "M2",
                acrid.SecondaryCooldown,
                AcridPlayer.SecondaryMaxCooldown,
                charges: acrid.SecondaryCharges,
                maxCharges: AcridPlayer.SecondaryMaxCharges,
                activeProgress: acrid.SecondaryActiveProgress
            );

            DrawSkillSlot(
                spriteBatch,
                new Rectangle(startX + (slotSize + spacing) * 2, startY, slotSize, slotSize),
                iconUtility,
                ItemID.FrogLeg,
                "Caustic Leap",
                utilityKey,
                acrid.UtilityCooldown,
                AcridPlayer.UtilityMaxCooldown,
                charges: acrid.UtilityCharges,
                maxCharges: AcridPlayer.UtilityMaxCharges,
                activeProgress: acrid.UtilityActiveProgress
            );

            DrawSkillSlot(
                spriteBatch,
                new Rectangle(startX + (slotSize + spacing) * 3, startY, slotSize, slotSize),
                iconSpecial,
                ItemID.CursedFlame,
                "Epidemic",
                specialKey,
                acrid.SpecialCooldown,
                AcridPlayer.SpecialMaxCooldown,
                charges: acrid.SpecialCharges,
                maxCharges: AcridPlayer.SpecialMaxCharges,
                activeProgress: acrid.SpecialActiveProgress
            );
        }

        private static void DrawSkillSlot(
            SpriteBatch spriteBatch,
            Rectangle box,
            Asset<Texture2D> customIcon,
            int fallbackItemId,
            string skillName,
            string keyLabel,
            int cooldownTicks,
            int maxCooldownTicks,
            int charges,
            int maxCharges,
            float activeProgress)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            bool isOnCooldown = cooldownTicks > 0;
            bool hasUseAvailable = charges < 0 || charges > 0;
            bool isActive = activeProgress > 0f;

            // 1. Background
            spriteBatch.Draw(pixel, box, new Color(18, 22, 26, 215));

            // 2. Icon
            Texture2D iconTex;
            if (customIcon != null && customIcon.IsLoaded)
            {
                iconTex = customIcon.Value;
            }
            else
            {
                Main.instance.LoadItem(fallbackItemId);
                iconTex = TextureAssets.Item[fallbackItemId].Value;
            }

            float maxIconDim = box.Width - 14f;
            float iconScale = Math.Min(maxIconDim / iconTex.Width, maxIconDim / iconTex.Height);
            Vector2 iconCenter = new Vector2(box.X + box.Width / 2f, box.Y + box.Height / 2f);
            Vector2 iconOrigin = new Vector2(iconTex.Width / 2f, iconTex.Height / 2f);
            Color iconColor = hasUseAvailable ? Color.White : new Color(110, 110, 110, 220);

            spriteBatch.Draw(iconTex, iconCenter, null, iconColor, 0f, iconOrigin, iconScale, SpriteEffects.None, 0f);

            // 3. Cooldown Curtain Wipe (RoR-style top-to-bottom fill)
            if (isOnCooldown && maxCooldownTicks > 0)
            {
                float ratio = Math.Clamp(cooldownTicks / (float)maxCooldownTicks, 0f, 1f);
                int wipeHeight = (int)Math.Ceiling((box.Height - 4) * ratio);
                Rectangle wipeRect = new Rectangle(box.X + 2, box.Y + 2, box.Width - 4, wipeHeight);
                spriteBatch.Draw(pixel, wipeRect, new Color(0, 0, 0, 155));
            }

            // 4. Active Skill Duration Bar (bottom edge while casting/leaping)
            if (isActive)
            {
                int barMaxWidth = box.Width - 4;
                int barWidth = (int)(barMaxWidth * Math.Clamp(activeProgress, 0f, 1f));
                Rectangle durationBar = new Rectangle(box.X + 2, box.Bottom - 6, barWidth, 4);
                spriteBatch.Draw(pixel, durationBar, new Color(155, 255, 90));
            }

            // 5. Border
            Color borderColor = isActive
                ? new Color(165, 255, 95)
                : (hasUseAvailable ? new Color(105, 130, 115) : new Color(65, 65, 70));

            DrawBorder(spriteBatch, pixel, box, 2, borderColor);

            // 6. Exact Cooldown Timer (in seconds)
            if (isOnCooldown)
            {
                string cdText = (cooldownTicks / 60f).ToString("0.0");
                Color cdColor = hasUseAvailable ? new Color(220, 240, 220) : Color.White;
                Utils.DrawBorderString(spriteBatch, cdText, iconCenter, cdColor, 0.85f, 0.5f, 0.5f);
            }

            // 7. Uses / Charges Count (top-right corner)
            string chargeText = charges < 0 ? "∞" : charges.ToString();
            Color chargeColor = charges == 0 ? new Color(255, 110, 110) : new Color(220, 255, 175);
            Vector2 chargePos = new Vector2(box.Right - 4, box.Top + 3);
            Utils.DrawBorderString(spriteBatch, chargeText, chargePos, chargeColor, 0.7f, 1f, 0f);

            // 8. Keybind Pill (centered below the box)
            Vector2 keyPos = new Vector2(box.Center.X, box.Bottom + 11);
            Utils.DrawBorderString(spriteBatch, keyLabel, keyPos, new Color(230, 230, 230), 0.72f, 0.5f, 0.5f);

            // 9. Hover Tooltip
            if (box.Contains(Main.MouseScreen.ToPoint()))
            {
                string status = charges < 0
                    ? (isOnCooldown ? $"Cooldown: {cooldownTicks / 60f:0.0}s" : "Ready")
                    : $"Uses: {charges}/{maxCharges}" + (isOnCooldown ? $" | Next: {cooldownTicks / 60f:0.0}s" : " | Ready");

                Main.hoverItemName = $"{skillName} [{keyLabel}]\n{status}";
            }
        }

        private static void DrawBorder(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rect, int thickness, Color color)
        {
            spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
            spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), color);
            spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
            spriteBatch.Draw(pixel, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), color);
        }

        private static string GetKeybindLabel(ModKeybind keybind, string fallback)
        {
            List<string> keys = keybind.GetAssignedKeys();
            if (keys == null || keys.Count == 0)
                return fallback;

            return keys[0] switch
            {
                "LeftShift" => "L-SHIFT",
                "RightShift" => "R-SHIFT",
                "LeftControl" => "L-CTRL",
                "RightControl" => "R-CTRL",
                "LeftAlt" => "L-ALT",
                "RightAlt" => "R-ALT",
                "Space" => "SPACE",
                var other => other.ToUpperInvariant()
            };
        }
    }
}
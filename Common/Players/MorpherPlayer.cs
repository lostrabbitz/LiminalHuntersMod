using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Common.Players
{
    public class MorpherPlayer : ModPlayer
    {
        public bool IsTransformed;

        public float CooldownMultiplier;
        public int BonusMorphDefense;
        public float BonusMorphMoveSpeed;
        public int BonusSecondaryCharges;
        public int BonusUtilityCharges;
        public int BonusSpecialCharges; // <-- Make sure this line is here!

        public override void ResetEffects()
        {
            IsTransformed = false;
            CooldownMultiplier = 1f;
            BonusMorphDefense = 0;
            BonusMorphMoveSpeed = 0f;
            BonusSecondaryCharges = 0;
            BonusUtilityCharges = 0;
            BonusSpecialCharges = 0; // <-- And reset it here!
        }

        public override void PostUpdateEquips()
        {
            if (IsTransformed)
            {
                Player.statDefense += BonusMorphDefense;
                Player.moveSpeed += BonusMorphMoveSpeed;
            }
        }

        public int ScaleCooldown(int baseTicks)
        {
            float mult = MathHelper.Clamp(CooldownMultiplier, 0.2f, 2f);
            return (int)MathHelper.Max(1, baseTicks * mult);
        }
    }
}
using Terraria;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Content.DamageClasses
{
    public class MorpherDamageClass : DamageClass
    {
        public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
        {
            // Universal bonuses (e.g., Avenger Emblem, Wrath Potion) boost Morpher damage
            if (damageClass == DamageClass.Generic)
                return StatInheritanceData.Full;

            return StatInheritanceData.None;
        }

        public override bool GetEffectInheritance(DamageClass damageClass)
        {
            // Set to true for DamageClass.Melee if you want Flasks/Fire Gauntlet etc. to apply
            return false;
        }

        public override bool UseStandardCritCalcs => true;
    }
}
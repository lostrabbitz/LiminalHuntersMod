using Terraria;
using Terraria.ModLoader;

namespace LiminalHuntersMod.Common
{
	/// <summary>The "Vector Class": all Vector Damage weapons use this DamageClass.</summary>
	public class VectorDamageClass : DamageClass
	{
		// Benefit from generic (all-class) damage/crit/etc. bonuses.
		// If you also want melee accessories to buff it, add:  if (damageClass == Melee) return StatInheritanceData.Full;
		public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
		{
			if (damageClass == Generic)
				return StatInheritanceData.Full;
			return StatInheritanceData.None;
		}

		public override bool UseStandardCritCalcs => true;
		public override bool ShowStatTooltipLine(Player player, string lineName) => true;
	}
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RimWorld;
using UnityEngine;
using Verse;
using VSE.Passions;

namespace RandomPlus
{
    /// <summary>
    /// The ONLY file in RandomPlus allowed to reference Vanilla Skills Expanded (VSE) types.
    ///
    /// JIT discipline: method bodies containing VSE types only JIT when actually called, so
    /// every call site must check <see cref="Active"/> first and keep the vanilla path when it
    /// is false. The static constructor deliberately touches no VSE types; the first VSE touch
    /// happens inside <see cref="TouchVse"/>, reached through <see cref="VerifyVse"/>'s
    /// try/catch, so a missing or incompatible VSE (type load failure, MissingMethodException,
    /// ...) degrades to vanilla behavior with a warning instead of crashing rerolling.
    ///
    /// VSE passion indices are dynamic def order - never hardcode them; always resolve through
    /// PassionManager / PassionUtilities.
    /// </summary>
    public static class VseCompat
    {
        private const string VsePackageId = "vanillaexpanded.skills";

        private static readonly bool enabledByModList;
        private static bool verified;
        private static bool vseUsable;

        public static bool Active
        {
            get
            {
                if (!enabledByModList)
                    return false;
                if (!verified)
                    VerifyVse();
                return vseUsable;
            }
        }

        static VseCompat()
        {
            // No VSE types may be touched here (JIT discipline - see class comment).
            enabledByModList = ModsConfig.IsActive(VsePackageId);
        }

        /// <summary>VSE's PassionDef icon for any passion, including exotic ones.</summary>
        public static Texture2D GetPassionIcon(Passion passion)
        {
            return PassionManager.PassionToDef(passion).Icon;
        }

        /// <summary>
        /// Next passion in VSE's ladder (None - interested - burning - Natural - Critical -
        /// Apathy - wrap), using VSE's own ordering.
        /// </summary>
        public static Passion NextPassion(Passion passion)
        {
            return passion.ChangePassion(1);
        }

        /// <summary>Previous passion in VSE's ladder (see <see cref="NextPassion"/>).</summary>
        public static Passion PreviousPassion(Passion passion)
        {
            return passion.ChangePassion(-1);
        }

        /// <summary>
        /// Minimum-passion filter check by learn rate, mirroring VSE's ComparePassions
        /// semantics: vanilla's "&lt;" passes on equality, so the pawn passes iff its learn
        /// rate is at least the filter's.
        /// </summary>
        public static bool PawnPassionSatisfies(Passion pawnPassion, Passion filterPassion)
        {
            return PassionManager.PassionToDef(pawnPassion).learnRateFactor >=
                   PassionManager.PassionToDef(filterPassion).learnRateFactor;
        }

        /// <summary>
        /// False for passions that must not count toward passion aggregates (Apathy; also
        /// VSE's None def, which has commonality 0 and is never randomly assigned).
        /// </summary>
        public static bool CountsAsPassionate(Passion passion)
        {
            return !PassionManager.PassionToDef(passion).isBad;
        }

        /// <summary>The skills whose passion counts toward passion aggregates.</summary>
        public static IEnumerable<SkillRecord> PassionateSkills(IEnumerable<SkillRecord> skills)
        {
            return skills.Where(skill => CountsAsPassionate(skill.passion));
        }

        private static void VerifyVse()
        {
            verified = true;
            try
            {
                TouchVse();
                vseUsable = true;
            }
            catch (Exception ex)
            {
                vseUsable = false;
                Log.Warning($"[RandomPlus] VSE compat unavailable: {ex.Message}");
            }
        }

        /// <summary>
        /// First VSE touch, run once inside <see cref="VerifyVse"/>'s try/catch: if the VSE
        /// assembly or any member referenced below cannot be resolved, the JIT failure surfaces
        /// at this call site and degrades to vanilla behavior. References the full member
        /// surface used by the helpers above so all of it is validated up front.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TouchVse()
        {
            PassionDef def = PassionManager.PassionToDef(Passion.Minor);
            if (def == null)
                throw new InvalidOperationException("PassionManager has no Minor passion def");
            _ = def.learnRateFactor;
            _ = def.isBad;
            _ = def.Icon;
            _ = PassionUtilities.ChangePassion(Passion.None, 1);
        }
    }
}

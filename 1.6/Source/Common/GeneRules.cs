namespace RJW_Genes
{
    /// <summary>
    /// Rules without game types, so Tests/GeneRulesTests.csproj can run them outside RimWorld.
    /// </summary>
    public static class GeneRules
    {
        /// <summary>
        /// Is this parent also a parent of the other pawn? Both slots are checked,
        /// because with same-sex parents one man can be the father of one child and the mother of the other.
        /// </summary>
        public static bool IsParentOf(object parent, object otherFather, object otherMother)
        {
            return parent != null && (parent == otherFather || parent == otherMother);
        }

        /// <summary>
        /// Births after the first baby: twins = 1, triplets = 2, quadruplets = 3.
        /// </summary>
        public static int ExtraBirths(bool hasAgitator, bool tripletsRoll, bool quadrupletsRoll)
        {
            if (!hasAgitator || !tripletsRoll) return 1;
            return quadrupletsRoll ? 3 : 2;
        }

        public static float FertilinGain(float totalFluid, float multiplier, bool donorIsAnimal, float animalFactor)
        {
            return totalFluid * multiplier * (donorIsAnimal ? animalFactor : 1f);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace RJW_Genes
{
    public class MapUtility
    {
        /// <summary>
        /// Checks if the pawn is on one of the players home maps (colony, ship or space base). 
        /// 
        /// Reason is that drones should only be punished for absence of queen if they are on the map and there is no queen.
        /// If they are on a mission, transport-pod etc. they should not get boni or mali. 
        /// </summary>
        /// <param name="pawn">The pawn for which to check map-presence.</param>
        /// <returns>True if the pawn is on a home-map, False otherwise.</returns>
        public static bool PawnIsOnHomeMap(Pawn pawn)
        {
            return pawn != null && pawn.Spawned && pawn.Map.IsPlayerHome;
        }

    }
}

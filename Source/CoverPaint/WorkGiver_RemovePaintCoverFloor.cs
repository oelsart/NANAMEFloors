using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace NanameFloors;

public class WorkGiver_RemovePaintCoverFloor : WorkGiver_Scanner
{
	public override PathEndMode PathEndMode => PathEndMode.Touch;

	public override bool ShouldSkip(Pawn pawn, bool forced = false)
	{
		return !pawn.Map.designationManager.AnySpawnedDesignationOfDef(NAF_DefOf.NAF_RemovePaintCoverFloor);
	}

	public override IEnumerable<IntVec3> PotentialWorkCellsGlobal(Pawn pawn)
	{
		return pawn.Map.designationManager.SpawnedDesignationsOfDef(NAF_DefOf.NAF_RemovePaintCoverFloor)
			.Select(static d => d.target.Cell);
	}

	public override bool HasJobOnCell(Pawn pawn, IntVec3 c, bool forced = false)
	{
		if (pawn.Map.terrainGrid.TerrainAt(c) is not BlendedTerrainDef { CoverTerrain.isPaintable: true } ||
		    pawn.Map.designationManager.DesignationAt(c, NAF_DefOf.NAF_RemovePaintCoverFloor) is null ||
		    pawn.Map.designationManager.DesignationAt(c, NAF_DefOf.NAF_PaintCoverFloor) is not null ||
		    pawn.Map.designationManager.DesignationAt(c, DesignationDefOf.RemoveFloor) is not null)
		{
			return false;
		}
		var firstBuilding = c.GetFirstBuilding(pawn.Map);
		var terrainDef = pawn.Map.terrainGrid.UnderTerrainAt(c);
		if (firstBuilding?.def.terrainAffordanceNeeded != null && terrainDef != null && !terrainDef.affordances.Contains(firstBuilding.def.terrainAffordanceNeeded))
		{
			return false;
		}
		return pawn.CanReserve(c, layer: ReservationLayerDefOf.Floor, ignoreOtherReservations: forced);
	}

	public override Job JobOnCell(Pawn pawn, IntVec3 cell, bool forced = false)
	{
		var job = JobMaker.MakeJob(NAF_DefOf.Job_RemovePaintCoverFloor);
		job.AddQueuedTarget(TargetIndex.A, cell);
		for (var i = 0; i < 100; i++)
		{
			var intVec = cell + GenRadial.RadialPattern[i];
			if (intVec.InBounds(pawn.Map) && !intVec.Fogged(pawn.Map) && pawn.CanReach(intVec, PathEndMode.Touch, Danger.Deadly) && !job.targetQueueA.Contains(intVec))
			{
				job.AddQueuedTarget(TargetIndex.A, intVec);
				if (job.GetTargetQueue(TargetIndex.A).Count >= 10)
				{
					break;
				}
			}
		}
		if (job.targetQueueA is { Count: >= 5 })
		{
			job.targetQueueA.SortBy(targ => targ.Cell.DistanceToSquared(pawn.Position));
		}
		return job;
	}
}
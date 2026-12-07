using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace NanameFloors;

public class WorkGiver_PaintCoverFloor : WorkGiver_Scanner
{
	private static List<Thing> tmpDye = [];

	public override PathEndMode PathEndMode => PathEndMode.Touch;

	public override bool ShouldSkip(Pawn pawn, bool forced = false)
	{
		return !pawn.Map.designationManager.AnySpawnedDesignationOfDef(NAF_DefOf.NAF_PaintCoverFloor);
	}

	public override IEnumerable<IntVec3> PotentialWorkCellsGlobal(Pawn pawn)
	{
		return pawn.Map.designationManager
			.SpawnedDesignationsOfDef(NAF_DefOf.NAF_PaintCoverFloor).Select(static d => d.target.Cell);
	}

	public override bool HasJobOnCell(Pawn pawn, IntVec3 c, bool forced = false)
	{
		var acceptanceReport = ShouldPaintCell(pawn, c, forced, true);
		if (!acceptanceReport)
		{
			if (!acceptanceReport.Reason.NullOrEmpty())
			{
				JobFailReason.Is(acceptanceReport.Reason);
			}
			return false;
		}
		return true;
	}

	public override Job JobOnCell(Pawn pawn, IntVec3 cell, bool forced = false)
	{
		tmpDye.Clear();
		tmpDye = PaintUtility.FindNearbyDyes(pawn, forced);
		var stackCountFromThingList = ThingUtility.GetStackCountFromThingList(tmpDye);
		if (!tmpDye.Any())
		{
			return null;
		}
		tmpDye.SortBy(x => x.Position.DistanceToSquared(cell));
		var num = 0;
		var job = JobMaker.MakeJob(NAF_DefOf.Job_PaintCoverFloor);
		job.AddQueuedTarget(TargetIndex.A, cell);
		job.AddQueuedTarget(TargetIndex.B, tmpDye[num]);
		job.countQueue = [1];
		var num2 = Mathf.Min(10, stackCountFromThingList);
		for (var num3 = 0; num3 < 100; num3++)
		{
			var intVec = cell + GenRadial.RadialPattern[num3];
			if (!intVec.InBounds(pawn.Map) || intVec.Fogged(pawn.Map) || !pawn.CanReach(intVec, PathEndMode.Touch, Danger.Deadly))
			{
				continue;
			}
			if (ShouldPaintCell(pawn, intVec, forced, false))
			{
				if (job.targetQueueA.Contains(intVec))
				{
					continue;
				}
				job.AddQueuedTarget(TargetIndex.A, intVec);
				job.countQueue[0]++;
				if (job.countQueue[0] >= tmpDye[num].stackCount)
				{
					num++;
					if (num >= tmpDye.Count)
					{
						break;
					}
					job.AddQueuedTarget(TargetIndex.B, tmpDye[num]);
				}
			}
			if (job.GetTargetQueue(TargetIndex.A).Count >= num2)
			{
				break;
			}
		}
		if (job.targetQueueA is { Count: >= 5 })
		{
			job.targetQueueA.SortBy(targ => targ.Cell.DistanceToSquared(pawn.Position));
		}
		return job;
	}

	private static AcceptanceReport ShouldPaintCell(Pawn pawn, IntVec3 c, bool forced, bool checkDye)
	{
		if (pawn.Map.terrainGrid.TerrainAt(c) is not BlendedTerrainDef { CoverTerrain.isPaintable: true })
		{
			return false;
		}
		var designation = pawn.Map.designationManager.DesignationAt(c, NAF_DefOf.NAF_PaintCoverFloor);
		if (designation?.colorDef is null || pawn.Map.terrainGrid.CoverColorAt(pawn.Map, c) == designation.colorDef ||
		    pawn.Map.designationManager.DesignationAt(c, NAF_DefOf.NAF_PaintCoverFloor) is null ||
		    pawn.Map.designationManager.DesignationAt(c, DesignationDefOf.RemoveFloor) is not null ||
		    pawn.Map.designationManager.DesignationAt(c, NAF_DefOf.NAF_RemovePaintCoverFloor) is not null ||
		    !pawn.CanReserve(c, layer: ReservationLayerDefOf.Floor, ignoreOtherReservations: forced))
		{
			return false;
		}
		if (checkDye)
		{
			var list = pawn.Map.listerThings.ThingsOfDef(ThingDefOf.Dye);
			for (var i = 0; i < list.Count; i++)
			{
				if (!list[i].IsForbidden(pawn) &&
				    pawn.CanReserveAndReach(list[i], PathEndMode.ClosestTouch, Danger.Deadly, ignoreOtherReservations: forced))
				{
					return true;
				}
			}
			return "NoIngredient".Translate(ThingDefOf.Dye);
		}
		return true;
	}
}
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace NanameFloors;

public class JobDriver_RemovePaintCoverFloor : JobDriver
{
	private float removalTime;
	
	private const TargetIndex PaintTargetIndex = TargetIndex.A;
	private const float RemoveTimeSecondsBase = 1f;

	private IntVec3 PaintTarget => job.GetTarget(TargetIndex.A).Cell;

	public override bool TryMakePreToilReservations(bool errorOnFailed)
	{
		pawn.ReserveAsManyAsPossible(job.GetTargetQueue(TargetIndex.A), job);
		return true;
	}

	protected override IEnumerable<Toil> MakeNewToils()
	{
		var checkFinished = Toils_JobTransforms.SucceedOnNoTargetInQueue(TargetIndex.A);
		yield return checkFinished;
		yield return Toils_JobTransforms.ExtractNextTargetFromQueue(TargetIndex.A);
		yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.Touch).JumpIf(
			() => Map.designationManager.DesignationAt(TargetLocA, NAF_DefOf.NAF_RemovePaintCoverFloor) is null,
			checkFinished);
		var toil = ToilMaker.MakeToil();
		toil.initAction = () =>
		{
			removalTime = 0f;
		};
		toil.tickIntervalAction = delta =>
		{
			pawn.rotationTracker.FaceTarget(PaintTarget);
			removalTime += pawn.GetStatValue(StatDefOf.WorkSpeedGlobal) / 60f * delta;
			if (removalTime >= 1f)
			{
				Map.terrainGrid.SetCoverTerrainColor(Map, PaintTarget, null);
				Map.designationManager.TryRemoveDesignation(PaintTarget, NAF_DefOf.NAF_RemovePaintCoverFloor);
				ReadyForNextToil();
				GenPlace.TryPlaceThing(ThingMaker.MakeThing(ThingDefOf.Dye), pawn.Position, pawn.Map, ThingPlaceMode.Near);
			}
		};
		toil.defaultCompleteMode = ToilCompleteMode.Never;
		toil.PlaySustainerOrSound(SoundDefOf.Interact_RemovePaint);
		toil.WithProgressBar(TargetIndex.A, () => removalTime / 1f, interpolateBetweenActorAndTarget: true);
		toil.JumpIf(() =>
			Map.designationManager.DesignationAt(TargetLocA, NAF_DefOf.NAF_RemovePaintCoverFloor) is null, checkFinished);
		toil.handlingFacing = true;
		yield return toil;
		yield return Toils_Jump.Jump(checkFinished);
	}
}
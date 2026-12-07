using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace NanameFloors;

public class JobDriver_PaintCoverFloor : JobDriver
{
	private float paintingTime;
	
	private const TargetIndex PaintTargetIndex = TargetIndex.A;
	private const TargetIndex DyeIndex = TargetIndex.B;
	private const float PaintTimeSecondsBase = 1f;

	private IntVec3 PaintTarget => job.GetTarget(TargetIndex.A).Cell;

	public override bool TryMakePreToilReservations(bool errorOnFailed)
	{
		pawn.ReserveAsManyAsPossible(job.GetTargetQueue(TargetIndex.A), job, layer: ReservationLayerDefOf.Floor);
		pawn.ReserveAsManyAsPossible(job.GetTargetQueue(TargetIndex.B), job);
		return true;
	}

	protected override IEnumerable<Toil> MakeNewToils()
	{
		var extractFromQueue = Toils_JobTransforms.ExtractNextTargetFromQueue(TargetIndex.A);
		var checkFinished = Toils_JobTransforms.SucceedOnNoTargetInQueue(TargetIndex.A);
		yield return Toils_Jump.JumpIf(extractFromQueue, () => job.GetTargetQueue(TargetIndex.B).NullOrEmpty());
		foreach (var item in CollectDyeToils())
		{
			yield return item;
		}
		yield return checkFinished;
		yield return extractFromQueue;
		yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.Touch).JumpIf(
			() => Map.designationManager.DesignationAt(TargetLocA, NAF_DefOf.NAF_PaintCoverFloor) is null, checkFinished);
		var toil = ToilMaker.MakeToil();
		toil.initAction = () =>
		{
			paintingTime = 0f;
		};
		toil.tickIntervalAction = delta =>
		{
			pawn.rotationTracker.FaceTarget(PaintTarget);
			paintingTime += pawn.GetStatValue(StatDefOf.WorkSpeedGlobal) / 60f * delta;
			pawn.skills?.Learn(SkillDefOf.Artistic, 0.1f * delta);
			if (paintingTime >= 1f)
			{
				pawn.carryTracker.CarriedThing?.SplitOff(1)?.Destroy();
				var designation = Map.designationManager.DesignationAt(PaintTarget, NAF_DefOf.NAF_PaintCoverFloor);
				if (designation is not null)
				{
					Map.terrainGrid.SetCoverTerrainColor(Map, PaintTarget, designation.colorDef);
					Map.designationManager.RemoveDesignation(designation);
				}
				ReadyForNextToil();
			}
		};
		toil.defaultCompleteMode = ToilCompleteMode.Never;
		toil.WithEffect(EffecterDefOf.Paint, TargetIndex.A);
		toil.WithProgressBar(TargetIndex.A, () => paintingTime / 1f, interpolateBetweenActorAndTarget: true);
		toil.JumpIf(() => Map.designationManager.DesignationAt(TargetLocA, NAF_DefOf.NAF_PaintCoverFloor) == null, checkFinished);
		toil.activeSkill = () => SkillDefOf.Artistic;
		toil.handlingFacing = true;
		yield return toil;
		yield return Toils_Jump.Jump(checkFinished);
	}

	private static IEnumerable<Toil> CollectDyeToils()
	{
		var extract = Toils_JobTransforms.ExtractNextTargetFromQueue(TargetIndex.B, failIfCountFromQueueTooBig: false);
		yield return extract;
		var jumpIfHaveTargetInQueue = Toils_Jump.JumpIfHaveTargetInQueue(TargetIndex.B, extract);
		yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(TargetIndex.B).FailOnSomeonePhysicallyInteracting(TargetIndex.B);
		yield return Toils_Haul.StartCarryThing(TargetIndex.B, putRemainderInQueue: true);
		yield return jumpIfHaveTargetInQueue;
	}

	public override void ExposeData()
	{
		base.ExposeData();
		Scribe_Values.Look(ref paintingTime, nameof(paintingTime));
	}
}
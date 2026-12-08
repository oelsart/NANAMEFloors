using RimWorld;
using Verse;
using Waylith.Injection;

namespace NanameFloors;

public static class CoverColorGridUtil
{
	extension (TerrainGrid grid)
	{
		private extern ref ColorDef[] CoverColorGrid { [InjectedField] get; }

		public ColorDef CoverColorAt(Map map, IntVec3 c)
		{
			var ind = map.cellIndices.CellToIndex(c);
			return grid.TempTerrainAt(ind) is not null ? null : grid.CoverColorGrid?[ind];
		}
		
		public void SetCoverTerrainColor(Map map, IntVec3 c, ColorDef color)
		{
			var ind = map.cellIndices.CellToIndex(c);
			grid.CoverColorGrid ??= new ColorDef[map.cellIndices.NumGridCells];
			grid.CoverColorGrid[ind] = color;
			if (Scribe.mode is LoadSaveMode.LoadingVars)
				return;
			grid.SetTerrainColor(c, grid.ColorAt(ind)); // Calling DoTerrainChangedEffects
		}
	}
}
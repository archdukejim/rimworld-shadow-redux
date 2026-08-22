using RimWorld;
using UnityEngine;
using Verse;

namespace ShadowRedux
{
    /// <summary>
    /// Roof-edge border LINES — a crisp line along every roof→open boundary. Primarily a tuning tool for the
    /// vertical offset; the shipped visual is the roof overlay. The line sits ON the boundary tile edge, then
    /// the whole thing is shifted up by the shared vertical offset. Drawn above the wall (MoteOverhead) so it is
    /// never occluded. Gated by the "roof-edge border lines" dev toggle.
    ///
    /// Auto-discovered like every SectionLayer subclass, so no Harmony patch. Rebuilds on Roofs|Buildings changes.
    /// </summary>
    public class SectionLayer_RoofShadow : SectionLayer
    {
        private static float Thickness => ShadowReduxMod.Settings?.rsDepth ?? 0.2f;
        private static float VertOffset => ShadowReduxMod.Settings?.rsVertOffset ?? 0.20f;

        private static Color32 ShadowCol
        {
            get { byte g = (byte)Mathf.Clamp(ShadowReduxMod.Settings?.rsDark ?? 150f, 0f, 255f); return new Color32(g, g, g, byte.MaxValue); }
        }

        public SectionLayer_RoofShadow(Section section)
            : base(section)
        {
            relevantChangeTypes = (ulong)MapMeshFlagDefOf.Roofs | (ulong)MapMeshFlagDefOf.Buildings;
        }

        public override bool Visible => ShadowReduxMod.CustomRoofShadows;

        public override void Regenerate()
        {
            LayerSubMesh sm = GetSubMesh(MatBases.EdgeShadow);
            sm.Clear(MeshParts.All);

            Map map = base.Map;
            CellRect rect = new CellRect(section.botLeft.x, section.botLeft.z, 17, 17);
            rect.ClipInsideMap(map);

            for (int x = rect.minX; x <= rect.maxX; x++)
            {
                for (int z = rect.minZ; z <= rect.maxZ; z++)
                {
                    if (!map.roofGrid.Roofed(new IntVec3(x, 0, z))) continue;

                    Edge(map, sm, x, z, 0, 1, z + 1);  // north neighbour
                    Edge(map, sm, x, z, 0, -1, z);     // south neighbour
                    Edge(map, sm, x, z, 1, 0, x + 1);  // east neighbour
                    Edge(map, sm, x, z, -1, 0, x);     // west neighbour
                }
            }

            if (sm.verts.Count > 0)
                sm.FinalizeMesh(MeshParts.Verts | MeshParts.Tris | MeshParts.Colors);
        }

        private void Edge(Map map, LayerSubMesh sm, int x, int z, int dx, int dz, float edge)
        {
            int nx = x + dx, nz = z + dz;
            if (nx < 0 || nz < 0 || nx >= map.Size.x || nz >= map.Size.z) return;
            if (map.roofGrid.Roofed(new IntVec3(nx, 0, nz))) return; // neighbour also roofed: no boundary

            float y = AltitudeLayer.MoteOverhead.AltitudeFor();
            float half = Mathf.Max(0.01f, Thickness) * 0.5f;
            float vo = VertOffset;
            Color32 col = ShadowCol;

            if (dz != 0)   // north/south edge: horizontal line at z = edge
                AddQuad(sm, y, x, edge - half + vo, x + 1, edge + half + vo, col);
            else           // east/west edge: vertical line at x = edge
                AddQuad(sm, y, edge - half, z + vo, edge + half, z + 1 + vo, col);
        }

        private static void AddQuad(LayerSubMesh sm, float y, float x0, float z0, float x1, float z1, Color32 col)
        {
            int baseIdx = sm.verts.Count;
            sm.verts.Add(new Vector3(x0, y, z0));
            sm.verts.Add(new Vector3(x0, y, z1));
            sm.verts.Add(new Vector3(x1, y, z1));
            sm.verts.Add(new Vector3(x1, y, z0));
            sm.colors.Add(col);
            sm.colors.Add(col);
            sm.colors.Add(col);
            sm.colors.Add(col);
            sm.tris.Add(baseIdx);
            sm.tris.Add(baseIdx + 1);
            sm.tris.Add(baseIdx + 2);
            sm.tris.Add(baseIdx);
            sm.tris.Add(baseIdx + 2);
            sm.tris.Add(baseIdx + 3);
        }
    }
}

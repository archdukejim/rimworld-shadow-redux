using RimWorld;
using UnityEngine;
using Verse;

namespace ShadowRedux
{
    /// <summary>
    /// Visual roof overlay: a soft ~20% black tint drawn over roofed cells so the player can read roofs at a
    /// glance during normal play. The whole overlay is shifted up by the shared vertical offset so it sits on
    /// the wall-top in RimWorld's perspective.
    ///
    /// Modes (<see cref="RoofOverlayMode"/>):
    ///  • Vanilla   — layer hidden, no overlay.
    ///  • LitAware  — (default) roofs over walls/doors are ALWAYS tinted; interior floor is tinted only where it
    ///                is dark, so lit rooms show through like vanilla. Reacts to lighting via the GroundGlow flag.
    ///  • AlwaysOn  — every roofed cell is tinted.
    ///
    /// Auto-discovered like every SectionLayer subclass, so no Harmony patch. Uses the EdgeShadow multiply
    /// material (grey 204 ≈ 20% darkening).
    /// </summary>
    public class SectionLayer_RoofOverlay : SectionLayer
    {
        /// <summary>Below this ground glow a LitAware interior cell counts as "dark" and gets tinted.</summary>
        private const float LitThreshold = 0.3f;

        private static float VertOffset => ShadowReduxMod.Settings?.rsVertOffset ?? 0.20f;

        private static Color32 TintCol
        {
            get { byte g = (byte)Mathf.Clamp(ShadowReduxMod.Settings?.roofOverlayDark ?? 204f, 0f, 255f); return new Color32(g, g, g, byte.MaxValue); }
        }

        public SectionLayer_RoofOverlay(Section section)
            : base(section)
        {
            relevantChangeTypes = (ulong)MapMeshFlagDefOf.Roofs | (ulong)MapMeshFlagDefOf.Buildings | (ulong)MapMeshFlagDefOf.GroundGlow;
        }

        public override bool Visible => ShadowReduxMod.RoofOverlay != RoofOverlayMode.Vanilla;

        public override void Regenerate()
        {
            LayerSubMesh sm = GetSubMesh(MatBases.EdgeShadow);
            sm.Clear(MeshParts.All);

            RoofOverlayMode mode = ShadowReduxMod.RoofOverlay;
            if (mode == RoofOverlayMode.Vanilla)
                return;

            Map map = base.Map;
            float y = AltitudeLayer.MoteOverhead.AltitudeFor();
            float vo = VertOffset;
            Color32 col = TintCol;
            GlowGrid glow = map.glowGrid;
            CellRect rect = new CellRect(section.botLeft.x, section.botLeft.z, 17, 17);
            rect.ClipInsideMap(map);

            for (int x = rect.minX; x <= rect.maxX; x++)
            {
                for (int z = rect.minZ; z <= rect.maxZ; z++)
                {
                    IntVec3 c = new IntVec3(x, 0, z);
                    if (!map.roofGrid.Roofed(c)) continue;

                    bool tint;
                    if (mode == RoofOverlayMode.AlwaysOn)
                    {
                        tint = true;
                    }
                    else // LitAware
                    {
                        Building ed = c.GetEdifice(map);
                        bool wallOrDoor = ed != null && (ed.def.holdsRoof || ed.def.IsDoor);
                        tint = wallOrDoor || glow.GroundGlowAt(c) < LitThreshold;
                    }

                    if (tint)
                        AddQuad(sm, y, x, z + vo, x + 1, z + 1 + vo, col);
                }
            }

            if (sm.verts.Count > 0)
                sm.FinalizeMesh(MeshParts.Verts | MeshParts.Tris | MeshParts.Colors);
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

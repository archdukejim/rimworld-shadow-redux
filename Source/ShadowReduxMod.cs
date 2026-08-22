using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ShadowRedux
{
    /// <summary>Applies the Harmony patches on game start.</summary>
    [StaticConstructorOnStartup]
    public static class ShadowReduxStartup
    {
        static ShadowReduxStartup()
        {
            new Harmony("archdukejim.shadowredux").PatchAll();
        }
    }

    /// <summary>When the visual roof overlay (a soft dark tint over roofed cells) is drawn.</summary>
    public enum RoofOverlayMode
    {
        /// <summary>No overlay — vanilla roof rendering only.</summary>
        Vanilla = 0,
        /// <summary>Interior tint appears only where the roof is dark (lit cells show through, like vanilla);
        /// roofs over walls/doors are always shadowed. The default.</summary>
        LitAware = 1,
        /// <summary>Tint every roofed cell always.</summary>
        AlwaysOn = 2,
    }

    /// <summary>Player-tunable settings for Shadow Redux.</summary>
    public class ShadowReduxSettings : ModSettings
    {
        /// <summary>Visual roof overlay: a soft ~20% black tint over roofed cells. Default LitAware.</summary>
        public RoofOverlayMode roofOverlayMode = RoofOverlayMode.LitAware;
        /// <summary>Overlay tint strength as an EdgeShadow multiply grey (0=black, 255=none). 204 ≈ 20% black.</summary>
        public float roofOverlayDark = 204f;

        /// <summary>Draw the roof-edge border LINES — primarily a tuning tool. Default off.</summary>
        public bool customRoofShadows = false;
        /// <summary>Border-line thickness (tiles).</summary>
        public float rsDepth = 0.2f;
        /// <summary>Border-line darkness as an EdgeShadow multiply grey (lower = darker).</summary>
        public float rsDark = 150f;

        /// <summary>Uniform up-shift (+z / north) of the whole roof shadow/overlay, to sit on the wall-top in
        /// RimWorld's perspective. Shared by the border lines and the overlay.</summary>
        public float rsVertOffset = 0.20f;

        /// <summary>Dev-only: tint every cell by its computed elevation (taller = darker) to verify the height field.</summary>
        public bool showElevationDebug = false;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref roofOverlayMode, "roofOverlayMode", RoofOverlayMode.LitAware);
            Scribe_Values.Look(ref roofOverlayDark, "roofOverlayDark", 204f);
            Scribe_Values.Look(ref customRoofShadows, "customRoofShadows", false);
            Scribe_Values.Look(ref rsDepth, "rsDepth", 0.2f);
            Scribe_Values.Look(ref rsDark, "rsDark", 150f);
            Scribe_Values.Look(ref rsVertOffset, "rsVertOffset", 0.20f);
            Scribe_Values.Look(ref showElevationDebug, "showElevationDebug", false);
            base.ExposeData();
        }
    }

    /// <summary>Mod entry: holds <see cref="ShadowReduxSettings"/> and draws the settings window.</summary>
    public class ShadowReduxMod : Mod
    {
        public static ShadowReduxSettings Settings;

        public ShadowReduxMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<ShadowReduxSettings>();
        }

        public static RoofOverlayMode RoofOverlay => Settings?.roofOverlayMode ?? RoofOverlayMode.LitAware;
        public static bool CustomRoofShadows => Settings?.customRoofShadows ?? false;
        public static bool ShowElevationDebug => Settings?.showElevationDebug ?? false;

        public override string SettingsCategory() => "Shadow Redux";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard list = new Listing_Standard();
            list.Begin(inRect);

            // Roof overlay.
            list.Label("ShadowRedux_RoofOverlay".Translate());
            list.Gap(2f);
            if (list.RadioButton("ShadowRedux_RoofOverlay_LitAware".Translate(), Settings.roofOverlayMode == RoofOverlayMode.LitAware))
                Settings.roofOverlayMode = RoofOverlayMode.LitAware;
            if (list.RadioButton("ShadowRedux_RoofOverlay_AlwaysOn".Translate(), Settings.roofOverlayMode == RoofOverlayMode.AlwaysOn))
                Settings.roofOverlayMode = RoofOverlayMode.AlwaysOn;
            if (list.RadioButton("ShadowRedux_RoofOverlay_Vanilla".Translate(), Settings.roofOverlayMode == RoofOverlayMode.Vanilla))
                Settings.roofOverlayMode = RoofOverlayMode.Vanilla;
            list.Gap(4f);
            list.Label("ShadowRedux_RoofOverlayDesc".Translate());
            if (Settings.roofOverlayMode != RoofOverlayMode.Vanilla)
                Settings.roofOverlayDark = Mathf.Round(TuneSlider(list, "Overlay tint (lower=darker)", Settings.roofOverlayDark, 120f, 255f));

            list.GapLine(12f);

            // Shared vertical offset.
            Settings.rsVertOffset = TuneSlider(list, "Vertical offset (up)", Settings.rsVertOffset, 0f, 1f);

            list.GapLine(12f);

            // Dev tools.
            list.CheckboxLabeled("Dev: show elevation (height debug tint)", ref Settings.showElevationDebug);
            list.CheckboxLabeled("Dev: roof-edge border lines", ref Settings.customRoofShadows);
            if (Settings.customRoofShadows)
            {
                Settings.rsDepth = TuneSlider(list, "Line thickness", Settings.rsDepth, 0.02f, 1f);
                Settings.rsDark = Mathf.Round(TuneSlider(list, "Line darkness (lower=darker)", Settings.rsDark, 60f, 255f));
            }

            list.End();
        }

        private static float TuneSlider(Listing_Standard list, string label, float value, float min, float max)
        {
            list.Label($"{label}: {value:0.00}");
            return list.Slider(value, min, max);
        }

        public override void WriteSettings()
        {
            base.WriteSettings();
            RepaintAllMaps();
        }

        /// <summary>Rebuild every loaded map's roof/shadow meshes so a settings change shows immediately.</summary>
        public static void RepaintAllMaps()
        {
            if (Current.Game?.Maps == null) return;
            foreach (Map map in Current.Game.Maps)
                map.mapDrawer?.WholeMapChanged(
                    (ulong)MapMeshFlagDefOf.Roofs | (ulong)MapMeshFlagDefOf.GroundGlow | (ulong)MapMeshFlagDefOf.Buildings);
        }
    }
}

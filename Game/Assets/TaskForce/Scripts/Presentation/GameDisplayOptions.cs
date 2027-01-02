using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    [Flags]
    internal enum HudDisplay
    {
        Roster = 1 << 0, Names = 1 << 1, Health = 1 << 2, Levels = 1 << 3, Identity = 1 << 4,
        Injuries = 1 << 5, Placement = 1 << 6, CameraHelp = 1 << 7, Radio = 1 << 8,
        MapObjectives = 1 << 9, MapWeather = 1 << 10, MapSquad = 1 << 11, Contrast = 1 << 12, WaveRadio = 1 << 13,
        Dialogue = 1 << 14, ImportantDialogue = 1 << 15, ContextHelp = 1 << 16, Minimap = 1 << 17, Memorial = 1 << 18, MapNotes = 1 << 19,
        MapSupplies = 1 << 20, MapFacilities = 1 << 21, MapSurveyAreas = 1 << 22, TerrainContamination = 1 << 23
    }

    [Flags]
    internal enum SelectionEmphasis { None = 0, Ring = 1, Status = 2, Minimap = 4, All = Ring | Status | Minimap }

    internal enum GameResolution { Current, HD, FHD, QHD }
    internal enum GameWindow { Current, Windowed, Borderless }
    internal enum ColorVisionMode { Off, Protan, Deutan, Tritan }

    internal readonly struct ColorVisionPalette
    {
        internal readonly Color Friend, Enemy, Selected, Range, Effect;
        internal static readonly Color Outline = new(.06f, .07f, .11f);

        private ColorVisionPalette(Color friend, Color enemy, Color selected)
        {
            Friend = friend;
            Enemy = enemy;
            Selected = selected;
            Range = friend;
            Effect = enemy;
        }

        internal static ColorVisionPalette For(ColorVisionMode mode) => mode switch
        {
            ColorVisionMode.Protan => new(new Color32(105, 204, 255, 255), new Color32(255, 201, 97, 255), Color.white),
            ColorVisionMode.Deutan => new(new Color32(119, 190, 255, 255), new Color32(255, 184, 100, 255), Color.white),
            ColorVisionMode.Tritan => new(new Color32(110, 242, 221, 255), new Color32(255, 134, 166, 255), Color.white),
            _ => default
        };
    }

    [Serializable]
    internal struct AutomaticPickupPreference
    {
        public bool configured, enabled;
        public uint items;

        internal bool Valid => (items & ~AutomaticPickupOptions.ValidMask) == 0 &&
            (configured || (!enabled && items == 0));

        internal static AutomaticPickupPreference Create(bool enabled, uint items) => new()
        {
            configured = true, enabled = enabled, items = items & AutomaticPickupOptions.ValidMask
        };

        internal uint Allowed => enabled ? items : 0;
    }

    internal static class AutomaticPickupOptions
    {
        // Saved bit positions are stable. Append new approved options at the end.
        internal static readonly (string Id, string Label)[] Items =
        {
            ("treatment", "ItemTreatment"), ("infection-cure", "ItemCure"), ("energy", "ItemEnergy"),
            ("stamina", "ItemStamina"), ("health-up", "ItemHealthUp"), ("mobility-up", "ItemMobilityUp"),
            ("gear.medical", "ItemMedical"), ("rest-site", "InstallationRestSite"),
            ("field-infirmary", "InstallationFieldInfirmary"), ("supply-storage", "InstallationSupplyStorage"),
            ("campfire", "InstallationCampfire"), ("placed-light", "InstallationLight")
        };

        internal static uint ValidMask => (1u << Items.Length) - 1;

        internal static bool Includes(uint allowed, string id)
        {
            for (int index = 0; index < Items.Length; index++)
                if ((allowed & (1u << index)) != 0 && Items[index].Id == id) return true;
            return false;
        }
    }

    internal sealed class GameDisplayOptions
    {
        internal const string PreferenceKey = "taskforce.display-options";
        internal const string IsolatedShortcutsKey = "taskforce.map01-roster-test.shortcuts";
        internal const string LegacyRosterKey = "taskforce.hud.roster-visible";
        internal const string IsolatedHudKey = "taskforce.map01-roster-test.hud";
        private const int Version = 13;
        internal static IReadOnlyList<int> MatchSpeeds { get; } = Array.AsReadOnly(new[] { 10, 13, 15, 17, 20, 30 });
        private const HudDisplay All = (HudDisplay)((1 << 24) - 1);
        private const HudDisplay NewMinimapLayers = HudDisplay.MapSupplies | HudDisplay.MapFacilities | HudDisplay.MapSurveyAreas;

        [Serializable]
        private sealed class HudPreferences
        {
            public int scale, matchSpeedTenths;
            public ColorVisionMode colorVision;
            public HudDisplay visible;
            public CameraSceneOptions cameraScene;
        }

        [Serializable]
        private sealed class Settings
        {
            public int version, scale, matchSpeedTenths;
            public ColorVisionMode colorVision;
            public HudDisplay visible;
            public GameResolution resolution;
            public GameWindow window;
            public ShortcutSaveData shortcuts;
            public HelpTopic seenHelp;
            public GameGraphicsOptions graphics;
            public CameraSceneOptions cameraScene;
            public SelectionEmphasis selectionEmphasis;
            public bool automaticPickupEnabled;
            public uint automaticPickupItems;
        }

        private Settings settings;
        private string preference, isolatedHudPreference;
        private Action<GameGraphicsOptions> applyGraphics;
        internal GameGraphicsOptions Graphics => settings.graphics;
        internal CameraSceneOptions CameraScene => settings.cameraScene;
        internal ShortcutBindings Shortcuts { get; private set; }
        internal HelpTopic SeenHelp => settings.seenHelp;
        internal int HelpResetRevision { get; private set; }
        internal SelectionEmphasis Emphasis => settings.selectionEmphasis;
        internal bool AutomaticPickupEnabled => settings.automaticPickupEnabled;
        internal uint AutomaticPickupItems => settings.automaticPickupItems;
        internal int Scale => settings.scale;
        internal ColorVisionMode ColorVision => settings.colorVision;
        internal bool UsesColorVisionCues => ColorVision != ColorVisionMode.Off;

        internal void SetColorVision(ColorVisionMode mode)
        {
            if (!Enum.IsDefined(typeof(ColorVisionMode), mode) || ColorVision == mode) return;
            settings.colorVision = mode;
            SaveHud();
        }

        private static ColorVisionMode ReadColorVision(ColorVisionMode mode) =>
            Enum.IsDefined(typeof(ColorVisionMode), mode) ? mode : ColorVisionMode.Off;
        internal int MatchSpeedTenths => MatchSpeeds.Contains(settings.matchSpeedTenths) ? settings.matchSpeedTenths : 10;
        internal float MatchSpeed => MatchSpeedTenths / 10f;

        internal void SetMatchSpeed(int tenths)
        {
            if (!MatchSpeeds.Contains(tenths) || MatchSpeedTenths == tenths) return;
            settings.matchSpeedTenths = tenths;
            SaveHud();
        }
        internal GameResolution Resolution => settings.resolution;
        internal GameWindow Window => settings.window;
        internal HudDisplay VisibleLayers => settings.visible;
        internal bool Shows(HudDisplay layer) => (VisibleLayers & layer) != 0;

        internal GameDisplayOptions(bool showRoster = true)
        {
            settings = new Settings
            {
                version = Version, scale = 100, cameraScene = CameraSceneOptions.Defaults,
                visible = (All & ~(HudDisplay.Contrast | HudDisplay.Names | HudDisplay.Levels | HudDisplay.TerrainContamination)) & (showRoster ? All : ~HudDisplay.Roster)
            };
            Shortcuts = new ShortcutBindings(save: Save);
        }

        internal static GameDisplayOptions Open(string key, bool persist, bool migrateRoster)
        {
            var display = new GameDisplayOptions(!migrateRoster || PlayerPrefs.GetInt(LegacyRosterKey, 1) != 0);
            if (!persist) return display;
            if (PlayerPrefs.HasKey(key) && !display.TryRead(PlayerPrefs.GetString(key))) return display;
            display.preference = key;
            return display;
        }

        internal void UseShortcutPreferences(string key)
        {
            ShortcutSaveData saved = null;
            if (PlayerPrefs.HasKey(key))
            {
                try { saved = JsonUtility.FromJson<ShortcutSaveData>(PlayerPrefs.GetString(key)); }
                catch (ArgumentException) { }
            }
            Shortcuts = new ShortcutBindings(saved, () =>
            {
                PlayerPrefs.SetString(key, JsonUtility.ToJson(Shortcuts.Capture()));
                PlayerPrefs.Save();
            });
        }

        internal void UseIsolatedHudPreferences(string key)
        {
            isolatedHudPreference = key;
            if (!PlayerPrefs.HasKey(key)) return;
            try
            {
                var saved = JsonUtility.FromJson<HudPreferences>(PlayerPrefs.GetString(key));
                if (saved == null || saved.scale is < 80 or > 120 || (saved.visible & ~All) != 0) return;
                settings.scale = saved.scale;
                settings.visible = saved.visible;
                settings.cameraScene = saved.cameraScene.Normalized();
                settings.matchSpeedTenths = saved.matchSpeedTenths;
                settings.colorVision = ReadColorVision(saved.colorVision);
            }
            catch (ArgumentException) { }
        }

        private bool TryRead(string json)
        {
            try
            {
                var value = JsonUtility.FromJson<Settings>(json);
                if (value == null || (value.version is < 1 or > Version) || value.scale is < 80 or > 120 || (value.visible & ~All) != 0 ||
                    !Enum.IsDefined(typeof(GameResolution), value.resolution) || !Enum.IsDefined(typeof(GameWindow), value.window))
                    return false;
                // Earlier preferences did not contain a wave-radio bit; enable it on upgrade.
                if (value.version == 1) value.visible |= HudDisplay.WaveRadio;
                if (value.version < 3) value.visible |= HudDisplay.Dialogue | HudDisplay.ImportantDialogue;
                if (value.version < 5) value.visible |= HudDisplay.ContextHelp;
                if (value.version < 6 || !value.graphics.Valid) value.graphics = default;
                value.cameraScene = value.version < 7 ? CameraSceneOptions.Defaults : value.cameraScene.Normalized();
                if (value.version < 8) value.visible |= HudDisplay.Minimap;
                if (value.version < 9) value.visible |= HudDisplay.Memorial;
                if (value.version < 10) value.visible |= HudDisplay.MapNotes;
                if (value.version < 11) value.visible |= NewMinimapLayers;
                value.selectionEmphasis &= SelectionEmphasis.All;
                value.automaticPickupItems &= AutomaticPickupOptions.ValidMask;
                value.colorVision = ReadColorVision(value.colorVision);
                value.version = Version;
                settings = value;
                Shortcuts = new ShortcutBindings(settings.shortcuts, Save);
                return true;
            }
            catch (ArgumentException) { return false; }
        }

        internal void Toggle(HudDisplay layer)
        {
            settings.visible ^= layer & All;
            SaveHud();
        }

        internal void SetSelectionEmphasis(SelectionEmphasis emphasis)
        {
            settings.selectionEmphasis = emphasis & SelectionEmphasis.All;
            Save();
        }

        internal void SetAutomaticPickup(bool enabled, uint items)
        {
            settings.automaticPickupEnabled = enabled;
            settings.automaticPickupItems = items & AutomaticPickupOptions.ValidMask;
            Save();
        }

        internal void RememberHelp(HelpTopic topic)
        {
            settings.seenHelp |= topic;
            Save();
        }

        internal void ResetHelp()
        {
            settings.seenHelp = HelpTopic.None;
            HelpResetRevision++;
            Save();
        }

        internal void ChangeScale(int step)
        {
            settings.scale = Mathf.Clamp(settings.scale + step, 80, 120);
            SaveHud();
        }

        internal void SetWindow(GameResolution resolution, GameWindow window)
        {
            settings.resolution = resolution;
            settings.window = window;
            Save();
            ApplyWindow();
        }

        internal void BindGraphics(Action<GameGraphicsOptions> apply)
        {
            applyGraphics = apply;
            applyGraphics?.Invoke(Graphics);
        }

        internal void SetGraphics(GameGraphicsOptions graphics)
        {
            if (!graphics.Valid || settings.graphics.Equals(graphics)) return;
            settings.graphics = graphics;
            applyGraphics?.Invoke(graphics);
            Save();
        }

        internal void SetCameraScene(CameraSceneOptions options)
        {
            options = options.Normalized();
            if (settings.cameraScene.Equals(options)) return;
            settings.cameraScene = options;
            SaveHud();
        }

        private void SaveHud()
        {
            if (isolatedHudPreference == null)
            {
                Save();
                return;
            }
            var saved = new HudPreferences
            {
                scale = settings.scale, visible = settings.visible, cameraScene = settings.cameraScene,
                matchSpeedTenths = MatchSpeedTenths, colorVision = ColorVision
            };
            PlayerPrefs.SetString(isolatedHudPreference, JsonUtility.ToJson(saved));
            PlayerPrefs.Save();
        }

        private void Save()
        {
            if (preference == null) return;
            settings.shortcuts = Shortcuts.Capture();
            PlayerPrefs.SetString(preference, JsonUtility.ToJson(settings));
            PlayerPrefs.Save();
        }

        internal static Vector2Int Size(GameResolution resolution) => resolution switch
        {
            GameResolution.HD => new Vector2Int(1280, 720),
            GameResolution.FHD => new Vector2Int(1920, 1080),
            GameResolution.QHD => new Vector2Int(2560, 1440),
            _ => Vector2Int.zero
        };

        internal void ApplyWindow()
        {
            if (Application.isBatchMode || Application.platform != RuntimePlatform.WindowsPlayer ||
                !TraitProfile.RegularProfileAllowed || (Resolution == GameResolution.Current && Window == GameWindow.Current)) return;
            var size = Size(Resolution);
            if (size == Vector2Int.zero) size = new Vector2Int(Screen.width, Screen.height);
            // The borderless mode renders at the selected size without exclusive display-mode changes.
            var mode = Window == GameWindow.Windowed ||
                (Window == GameWindow.Current && Screen.fullScreenMode == FullScreenMode.Windowed)
                ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
            Screen.SetResolution(size.x, size.y, mode);
        }

        internal static float CanvasFactor(int percent, Vector2 view, Vector2 reference, float match, Vector2 minimum)
        {
            if (view.x <= 1 || view.y <= 1) return percent / 100f;
            float nativeScale = Mathf.Pow(view.x / reference.x, 1 - match) * Mathf.Pow(view.y / reference.y, match);
            return Mathf.Min(percent / 100f, Mathf.Min(view.x / minimum.x, view.y / minimum.y) / nativeScale);
        }
    }

    internal sealed class DisplayCanvasScale
    {
        private readonly CanvasScaler scaler;
        private readonly Vector2 reference, minimum;
        private (int Width, int Height, int Scale) last;

        internal DisplayCanvasScale(CanvasScaler scaler, Vector2 minimum)
        {
            this.scaler = scaler;
            reference = scaler.referenceResolution;
            this.minimum = minimum;
        }

        internal void Refresh(int scale)
        {
            var key = (Screen.width, Screen.height, scale);
            if (last == key) return;
            last = key;
            scaler.referenceResolution = reference / GameDisplayOptions.CanvasFactor(scale,
                new Vector2(key.Item1, key.Item2), reference, scaler.matchWidthOrHeight, minimum);
        }
    }
}

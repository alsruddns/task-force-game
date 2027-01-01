using System;
using UnityEngine.InputSystem;

namespace TaskForce.Rts
{
    internal enum ShortcutAction
    {
        PanUp, PanDown, PanLeft, PanRight, ZoomIn, ZoomOut, CycleUnit, WorldCommand, QueueModifier,
        Pause, Inventory, Pickup, Group1, Group2, Group3, Group4, Group5, Group6, Group7, Group8, Group9, Group0, TiltUp, TiltDown, YawLeft, YawRight, SkillInvestment,
        CameraFollow, CameraReset, CycleAndFocus, PitchIncrease, PitchDecrease, Cancel, Jump,
        SkillQ, SkillW, SkillE, SkillR, SkillTraining, Prone, Sprint, Stop, Hold,
        Inventory1, Inventory2, Inventory3, Inventory4, Inventory5, Inventory6, Inventory7, Inventory8,
        TargetCommand, AuxiliaryRepair, GroupAssignModifier, AttributeInvestment
    }

    internal enum ShortcutBindResult { Applied, Unsupported, Reserved, Conflict }

    [Serializable]
    internal sealed class ShortcutSaveData
    {
        public Key[] active;
        public Key[] preset;
    }

    internal sealed class ShortcutBindings
    {
        private static readonly Key[] Defaults =
        {
            Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.None, Key.None, Key.Space, Key.None,
            Key.LeftShift, Key.F10, Key.None, Key.None, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0, Key.Home, Key.End, Key.Delete, Key.PageDown, Key.O,
            Key.Insert, Key.PageUp, Key.Tab, Key.Equals, Key.Minus, Key.Escape, Key.F,
            Key.Q, Key.W, Key.E, Key.R, Key.B, Key.C, Key.T, Key.S, Key.H,
            Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7, Key.F8,
            Key.A, Key.X, Key.LeftCtrl, Key.P
        };
        internal const int GroupCount = 10;
        private const int LegacyCount = (int)ShortcutAction.TiltUp;

        private Key[] active;
        private Key[] preset;
        private readonly Action save;
        internal int Revision { get; private set; }
        internal bool HasPreset => preset != null;
        internal bool UsesKey(Key key) => Array.IndexOf(active, key) >= 0;

        internal ShortcutBindings(ShortcutSaveData data = null, Action save = null)
        {
            active = Read(data?.active) ?? (Key[])Defaults.Clone();
            preset = Read(data?.preset);
            this.save = save;
        }

        internal Key this[ShortcutAction action] => active[(int)action];
        internal bool IsDefault(ShortcutAction action) => this[action] == Defaults[(int)action];
        internal static ShortcutAction Group(int index) => (ShortcutAction)((int)ShortcutAction.Group1 + index);
        internal static ShortcutAction InventorySlot(int index) => (ShortcutAction)((int)ShortcutAction.Inventory1 + index);

        internal ShortcutBindResult Bind(ShortcutAction action, Key key, out ShortcutAction conflict)
        {
            var result = Check(active, action, key, out conflict);
            if (result != ShortcutBindResult.Applied || this[action] == key) return result;
            active[(int)action] = key;
            Changed();
            return result;
        }

        internal void RestoreDefaults()
        {
            active = (Key[])Defaults.Clone();
            Changed();
        }

        internal void SavePreset()
        {
            preset = (Key[])active.Clone();
            save?.Invoke();
        }

        internal void LoadPreset()
        {
            if (preset == null) return;
            active = (Key[])preset.Clone();
            Changed();
        }

        internal ShortcutSaveData Capture() =>
            new() { active = (Key[])active.Clone(), preset = preset == null ? null : (Key[])preset.Clone() };

        private void Changed()
        {
            Revision++;
            save?.Invoke();
        }

        private static Key[] Read(Key[] saved)
        {
            if (saved == null || (saved.Length != LegacyCount && saved.Length != (int)ShortcutAction.SkillInvestment &&
                saved.Length != (int)ShortcutAction.CameraFollow && saved.Length != (int)ShortcutAction.PitchIncrease &&
                saved.Length != (int)ShortcutAction.TargetCommand && saved.Length != (int)ShortcutAction.AttributeInvestment &&
                saved.Length != Defaults.Length)) return null;
            var migrated = (Key[])saved.Clone();
            int pause = (int)ShortcutAction.Pause;
            for (int i = 0; i < migrated.Length; i++)
            {
                if (i == pause || migrated[i] != Key.F10) continue;
                Key fallback = Defaults[i];
                migrated[i] = Key.None;
                if (Check(migrated, (ShortcutAction)i, fallback, out _) == ShortcutBindResult.Applied)
                    migrated[i] = fallback;
            }
            if (migrated.Length <= (int)ShortcutAction.PitchIncrease)
            {
                if (migrated[pause] == Key.Escape) migrated[pause] = Key.F10;
                int cycle = (int)ShortcutAction.CycleUnit;
                int focus = (int)ShortcutAction.CycleAndFocus;
                if (migrated[cycle] == Key.Tab)
                {
                    if (focus < migrated.Length && migrated[focus] == Key.Space)
                    {
                        migrated[cycle] = Key.Space;
                        migrated[focus] = Key.Tab;
                    }
                    else if (focus >= migrated.Length && Array.IndexOf(migrated, Key.Space) < 0)
                        migrated[cycle] = Key.Space;
                }
                if (migrated[(int)ShortcutAction.ZoomIn] == Key.Equals)
                    migrated[(int)ShortcutAction.ZoomIn] = Key.None;
                if (migrated[(int)ShortcutAction.ZoomOut] == Key.Minus)
                    migrated[(int)ShortcutAction.ZoomOut] = Key.None;
            }
            for (int i = 0; i < migrated.Length; i++)
                if (Check(migrated, (ShortcutAction)i, migrated[i], out _,
                    allowMigratedUnbound: true) != ShortcutBindResult.Applied)
                    return null;
            if (migrated.Length == Defaults.Length) return migrated;

            var upgraded = new Key[Defaults.Length];
            Array.Copy(migrated, upgraded, migrated.Length);
            for (int i = migrated.Length; i < upgraded.Length; i++)
                if (Check(upgraded, (ShortcutAction)i, Defaults[i], out _) == ShortcutBindResult.Applied)
                    upgraded[i] = Defaults[i];
            return upgraded;
        }


        private static ShortcutBindResult Check(Key[] current, ShortcutAction action, Key key,
            out ShortcutAction conflict, bool allowMigratedUnbound = false)
        {
            conflict = default;
            if (key == Key.None)
                return (allowMigratedUnbound && action is not (ShortcutAction.Pause or ShortcutAction.QueueModifier)) ||
                    CanClear(action) ? ShortcutBindResult.Applied : ShortcutBindResult.Unsupported;
            if (key is Key.LeftShift or Key.RightShift)
                return action == ShortcutAction.QueueModifier ? ShortcutBindResult.Applied : ShortcutBindResult.Reserved;
            if (key == Key.Escape && action != ShortcutAction.Cancel) return ShortcutBindResult.Reserved;
            if (key == Key.F10 && action != ShortcutAction.Pause)
            {
                conflict = ShortcutAction.Pause;
                return ShortcutBindResult.Conflict;
            }
            if (key is Key.LeftCtrl or Key.RightCtrl)
                return action == ShortcutAction.GroupAssignModifier ? ShortcutBindResult.Applied : ShortcutBindResult.Reserved;
            if (key is Key.LeftAlt or Key.RightAlt or Key.Enter or Key.NumpadEnter)
                return ShortcutBindResult.Reserved;
            if (key is not (>= Key.A and <= Key.Z or >= Key.Digit1 and <= Key.Digit0 or
                >= Key.Numpad0 and <= Key.Numpad9 or Key.NumpadPlus or Key.NumpadMinus or
                Key.UpArrow or Key.DownArrow or Key.LeftArrow or Key.RightArrow or Key.Equals or Key.Minus or
                Key.Tab or Key.Escape or Key.Backquote or Key.PageUp or Key.PageDown or Key.Home or Key.End or Key.Delete or
                Key.Insert or Key.Space or >= Key.F1 and <= Key.F12))
                return ShortcutBindResult.Unsupported;

            if (key == Key.NumpadPlus && current.Length > (int)ShortcutAction.PitchIncrease &&
                current[(int)ShortcutAction.PitchIncrease] == Key.Equals)
            {
                conflict = ShortcutAction.PitchIncrease;
                if (action != conflict) return ShortcutBindResult.Conflict;
            }
            if (key == Key.NumpadMinus && current.Length > (int)ShortcutAction.PitchDecrease &&
                current[(int)ShortcutAction.PitchDecrease] == Key.Minus)
            {
                conflict = ShortcutAction.PitchDecrease;
                if (action != conflict) return ShortcutBindResult.Conflict;
            }
            if ((action == ShortcutAction.PitchIncrease && key == Key.Equals) ||
                (action == ShortcutAction.PitchDecrease && key == Key.Minus))
            {
                Key alias = action == ShortcutAction.PitchIncrease ? Key.NumpadPlus : Key.NumpadMinus;
                int owner = Array.IndexOf(current, alias);
                if (owner >= 0 && owner != (int)action)
                {
                    conflict = (ShortcutAction)owner;
                    return ShortcutBindResult.Conflict;
                }
            }
            for (int i = 0; i < current.Length; i++)
            {
                if (i == (int)action || current[i] != key) continue;
                conflict = (ShortcutAction)i;
                return ShortcutBindResult.Conflict;
            }
            return ShortcutBindResult.Applied;
        }

        internal static bool CanClear(ShortcutAction action) =>
            action is ShortcutAction.WorldCommand or ShortcutAction.Inventory or ShortcutAction.Pickup or
                ShortcutAction.ZoomIn or ShortcutAction.ZoomOut || action >= ShortcutAction.TiltUp &&
                action is not (ShortcutAction.Cancel or ShortcutAction.GroupAssignModifier);

        internal static string ActionLabel(ShortcutAction action)
        {
            if (action is >= ShortcutAction.Group1 and <= ShortcutAction.Group0)
                return UiText.Get("ShortcutGroup", action == ShortcutAction.Group0 ? 0 : (int)action - (int)ShortcutAction.Group1 + 1);
            if (action is >= ShortcutAction.Inventory1 and <= ShortcutAction.Inventory8)
                return UiText.Get("ShortcutInventorySlot", (int)action - (int)ShortcutAction.Inventory1 + 1);
            return UiText.Get("Shortcut" + action);
        }

        internal string KeyLabel(ShortcutAction action)
        {
            if (action == ShortcutAction.WorldCommand && IsDefault(action)) return UiText.Get("ShortcutRightClick");
            if (action == ShortcutAction.QueueModifier && IsDefault(action)) return "Shift";
            if (action is ShortcutAction.ZoomIn or ShortcutAction.ZoomOut && IsDefault(action))
                return UiText.Get("ShortcutMouseWheel");
            if (action == ShortcutAction.PitchIncrease && IsDefault(action)) return "+";
            if (action == ShortcutAction.PitchDecrease && IsDefault(action)) return "−";
            return KeyLabel(this[action]);
        }

        private static string KeyLabel(Key key) => key switch
        {
            Key.None => UiText.Get("ShortcutUnbound"),
            Key.Escape => "Esc",
            Key.UpArrow => "↑",
            Key.DownArrow => "↓",
            Key.LeftArrow => "←",
            Key.RightArrow => "→",
            Key.NumpadPlus => UiText.Get("ShortcutNumpad", "+"),
            Key.NumpadMinus => UiText.Get("ShortcutNumpad", "−"),
            Key.LeftShift => UiText.Get("ShortcutLeftShift"),
            Key.RightShift => UiText.Get("ShortcutRightShift"),
            _ when key >= Key.Digit1 && key <= Key.Digit0 => key.ToString().Substring("Digit".Length),
            _ when key >= Key.Numpad0 && key <= Key.Numpad9 => UiText.Get("ShortcutNumpad", key.ToString().Substring("Numpad".Length)),
            _ => Keyboard.current?[key].displayName ?? key.ToString()
        };
    }
}

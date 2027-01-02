using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal static class ApprovedCommonTraits
    {
        [Serializable]
        private sealed class Asset
        {
            public Entry[] entries;
        }

        [Serializable]
        internal sealed class Entry
        {
            public string trait, id, ko, en, koInfo, enInfo;
            public float[] values;
            public bool active;
            internal CommonTrait Trait { get; set; }
            internal float Value(int index) => values[index];
            internal string Title(bool korean) => korean ? ko : en;
            internal string Details(bool korean, float[] appliedValues = null) =>
                string.Format(CultureInfo.InvariantCulture, korean ? koInfo : enInfo,
                    (appliedValues ?? values).Select(value => (object)value).ToArray());
        }

        private static readonly Lazy<Dictionary<CommonTrait, Entry>> Catalog = new(Load);
        internal static IEnumerable<Entry> Entries => Catalog.Value.Values;
        internal static Entry Find(CommonTrait trait) => Catalog.Value.TryGetValue(trait, out var entry) ? entry : null;
        internal static float Value(CommonTrait trait, int index) => Catalog.Value[trait].Value(index);

        internal static LastStandTuning LastStandEffect => new(Value(CommonTrait.LastStand, 3),
            Value(CommonTrait.LastStand, 1), Value(CommonTrait.LastStand, 2));

        internal static int CartridgeCapacityStat(EquipmentCatalogCategory category)
        {
            int index = category switch
            {
                EquipmentCatalogCategory.Automatic => 0,
                EquipmentCatalogCategory.SemiAuto => 1,
                EquipmentCatalogCategory.Machine => 2,
                EquipmentCatalogCategory.Sniper => 3,
                EquipmentCatalogCategory.GrenadeLauncher => 4,
                EquipmentCatalogCategory.Mortar => 5,
                _ => -1
            };
            return index < 0 ? 0 : (int)Value(CommonTrait.CartridgeCapacity, index);
        }

        internal static (InjuryTreatment Treatment, int? Healing) SelfAid(TraitRun traits) =>
            traits?.Equipped(CommonTrait.FieldMedic) == true
            ? (InjuryTreatment.FieldMedicSelfAid, (int)traits.EquippedBalanceValue(CommonTrait.FieldMedic, 1))
            : (InjuryTreatment.SelfAid, null);

        private static Dictionary<CommonTrait, Entry> Load()
        {
            var source = Resources.Load<TextAsset>("CommonTraitBalance");
            var entries = source != null ? JsonUtility.FromJson<Asset>(source.text)?.entries : null;
            if (entries == null) throw new InvalidOperationException("Common trait balance asset is missing.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var result = new Dictionary<CommonTrait, Entry>();
            foreach (var entry in entries)
            {
                if (entry == null || !Enum.TryParse(entry.trait, out CommonTrait trait) || !Enum.IsDefined(typeof(CommonTrait), trait) ||
                    trait == CommonTrait.None || !MonsterCatalog.ValidId(entry.id) || !ids.Add(entry.id) ||
                    string.IsNullOrWhiteSpace(entry.ko) || string.IsNullOrWhiteSpace(entry.en) ||
                    string.IsNullOrWhiteSpace(entry.koInfo) || string.IsNullOrWhiteSpace(entry.enInfo) ||
                    entry.values == null || entry.values.Any(value => !float.IsFinite(value) || value < 0) ||
                    !result.TryAdd(trait, entry))
                    throw new InvalidOperationException("Invalid common trait balance entry.");
                if (trait == CommonTrait.LastStand && (entry.values.Length != 5 ||
                    entry.values[0] <= 0 || entry.values[3] <= 0 || entry.values[4] != 1))
                    throw new InvalidOperationException("Last stand requires positive health and duration and one use per match.");
                if (trait == CommonTrait.Escape && (entry.values.Length != 3 ||
                    entry.values[0] > 100 || entry.values[1] > 100))
                    throw new InvalidOperationException("Escape requires two percentages and a cooldown.");
                if (trait == CommonTrait.EnergyCycle && (entry.values.Length != 2 || entry.values[0] > 100))
                    throw new InvalidOperationException("Energy saving requires a percentage and a cooldown.");
                if (trait == CommonTrait.LuckyDraw && (entry.values.Length != 2 ||
                    entry.values.Any(value => value != (int)value) || entry.values.Sum() != 100))
                    throw new InvalidOperationException("Lucky draw odds must be two whole percentages totaling 100.");
                if (trait == CommonTrait.CartridgeCapacity && (entry.values.Length != 6 ||
                    entry.values.Any(value => (double)value > int.MaxValue || value != MathF.Truncate(value))))
                    throw new InvalidOperationException("Cartridge capacity requires six whole-number category bonuses.");
                entry.Trait = trait;
                _ = entry.Details(true);
                _ = entry.Details(false);
            }
            return result;
        }
    }
}

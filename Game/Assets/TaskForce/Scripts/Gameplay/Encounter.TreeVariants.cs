using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private const int TreeVariantSeedSalt = 0x5415fe;
        private readonly SortedDictionary<string, TreeVariantSite> treeSites = new(StringComparer.Ordinal);
        private TreeVariantCheckpoint[] treeVariants;
        private bool validTreeSites = true;

        private void ReadTreeSites()
        {
            foreach (var site in FindObjectsByType<TreeVariantSite>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (site.gameObject.scene != gameObject.scene) continue;
                Vector3 point = site.transform.position;
                if (!site.TryGetId(out var id) || !CheckpointNumber.Vector(point) ||
                    !supportMap.Bounds.Contains(MapRoute.Flat(point)) || !treeSites.TryAdd(id.ToString("N"), site))
                {
                    validTreeSites = false;
                    Debug.LogWarning("Map tree variant site has invalid visuals, position or a duplicate stable ID.", site);
                }
            }
        }

        internal static TreeVariant RollTreeVariant(CheckpointRandom random, float infectedPercent) =>
            random.NextDouble() * 100 < infectedPercent ? TreeVariant.Infected : TreeVariant.Normal;

        private TreeVariantCheckpoint[] CaptureTreeVariants() => treeVariants?.Select(CopyTreeVariant).ToArray();

        private static TreeVariantCheckpoint CopyTreeVariant(TreeVariantCheckpoint row) =>
            new() { id = row.id, position = row.position, variant = row.variant };

        private bool MatchesTreeVariants(TreeVariantCheckpoint[] saved) => saved == null || saved.Length == 0 ||
            (validTreeSites && saved.Length == treeSites.Count && saved.All(row =>
                treeSites.TryGetValue(Guid.ParseExact(row.id, "N").ToString("N"), out var site) &&
                site != null && site.transform.position.Equals(row.position)));

        private void GenerateTreeVariants()
        {
            if (!validTreeSites || treeSites.Count == 0 || !supportMap.enableTreeVariants) return;
            float chance = supportMap.infectedTreePercent;
            if (!float.IsFinite(chance) || chance is < 0 or > 100)
            {
                Debug.LogWarning("Map tree variant percentage must be between 0 and 100.", supportMap);
                return;
            }

            var random = new CheckpointRandom(matchSeed ^ TreeVariantSeedSalt);
            ApplyTreeVariants(treeSites.Select(pair => new TreeVariantCheckpoint
            {
                id = pair.Key, position = pair.Value.transform.position, variant = RollTreeVariant(random, chance)
            }).ToArray());
        }

        private void ApplyTreeVariants(TreeVariantCheckpoint[] saved)
        {
            // Saves made without the feature keep the authored visuals.
            if (saved == null || saved.Length == 0) return;
            treeVariants = saved.Select(CopyTreeVariant).ToArray();
            foreach (var row in treeVariants)
                treeSites[Guid.ParseExact(row.id, "N").ToString("N")].Show(row.variant);
        }
    }
}

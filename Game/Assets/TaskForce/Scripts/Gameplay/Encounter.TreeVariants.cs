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
        private readonly Dictionary<Guid, Combatant> fixedTreeActors = new();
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

        private TreeVariantCheckpoint[] CaptureTreeVariants() => treeVariants?.Select(CaptureTreeVariant).ToArray();

        private TreeVariantCheckpoint CaptureTreeVariant(TreeVariantCheckpoint row)
        {
            var saved = CopyTreeVariant(row);
            if (fixedTreeActors.TryGetValue(Guid.ParseExact(row.id, "N"), out var actor))
            {
                saved.hasCreatureState = true;
                saved.removed = !actor.Alive;
                saved.health = saved.removed ? 0 : actor.CurrentHealth;
                saved.resources = new CreatureResourceCheckpoint(actor.Maximum, default);
                double now = Time.timeAsDouble;
                saved.disruption = saved.removed ? default : actor.CaptureCreatureDisruption(now);
                saved.stun = saved.removed ? 0 : actor.GameStunRemaining(now);
            }
            return saved;
        }

        private static TreeVariantCheckpoint CopyTreeVariant(TreeVariantCheckpoint row) => new()
        {
            id = row.id, position = row.position, variant = row.variant,
            hasCreatureState = row.hasCreatureState, removed = row.removed, health = row.health, resources = row.resources,
            disruption = row.disruption, stun = row.stun
        };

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
            {
                var id = Guid.ParseExact(row.id, "N");
                var site = treeSites[id.ToString("N")];
                site.Show(row.variant, row.removed);
                if (row.variant == TreeVariant.Infected && !row.removed && !fixedTreeActors.ContainsKey(id))
                    SpawnFixedTree(site, id, row);
            }
        }

        private void SpawnFixedTree(TreeVariantSite site, Guid id, TreeVariantCheckpoint row)
        {
            var definition = MonsterDefinition.FixedTreeCreature;
            double health = row.hasCreatureState ? row.health : definition.Health;
            if (!CreatureLives.TryRegister(id, definition.Grade, health, MonsterSpawnSource.FixedTree)) return;

            // The authored site owns the visuals and footprint. The child carries only creature state.
            var movement = CreateCreatureRoot(definition.Id);
            movement.transform.SetParent(site.transform, false);
            var actor = movement.gameObject.AddComponent<Combatant>();
            actor.Defeated += OnEnemyDefeated;
            actor.gameObject.SetActive(true);
            actor.Initialize(this, null, monster: definition);
            actor.RestoreFixedTreeIdentity(id, health, row.resources);
            double now = Time.timeAsDouble;
            actor.RestoreCreatureDisruption(row.disruption, now);
            actor.RestoreGameStun(now, row.stun);
            Actors.Add(actor);
            fixedTreeActors.Add(id, actor);
        }

        private void MarkFixedTreeRemoved(Guid id)
        {
            if (treeSites.TryGetValue(id.ToString("N"), out var site))
                site.Show(TreeVariant.Infected, removed: true);
        }
    }
}

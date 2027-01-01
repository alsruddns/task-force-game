using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct MatchImpact
    {
        public double hp, shield;
        public int kills;

        internal void Add(double health, double protection, bool defeat = false)
        {
            hp += health;
            shield += protection;
            if (defeat) kills++;
        }
    }

    [Serializable]
    internal struct ClassifiedHealthLoss
    {
        public GameDamageType type;
        public GameDamageSource source;
        public double hp;

        private static bool Approved(GameDamageType type, GameDamageSource source) =>
            (type == GameDamageType.Environmental && source == GameDamageSource.Environment) ||
            (type is GameDamageType.Infection or GameDamageType.Bleeding && source == GameDamageSource.Status);

        internal static bool Valid(IReadOnlyCollection<ClassifiedHealthLoss> rows) =>
            rows == null || (rows.Count <= 3 && rows.All(row => Approved(row.type, row.source) &&
                double.IsFinite(row.hp) && row.hp > 0) && rows.Select(row => (row.type, row.source)).Distinct().Count() == rows.Count);

        internal static void Add(ref List<ClassifiedHealthLoss> rows, GameDamageClassification classification, double hp)
        {
            if (hp <= 0 || classification.Type is not GameDamageType type || !Approved(type, classification.Source)) return;
            rows ??= new();
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.type != type || row.source != classification.Source) continue;
                row.hp += hp;
                rows[i] = row;
                return;
            }
            rows.Add(new ClassifiedHealthLoss { type = type, source = classification.Source, hp = hp });
        }
    }

    [Serializable]
    internal sealed class MatchEventCount
    {
        public string id;
        public int count;
    }

    [Serializable]
    internal sealed class MemberMatchStats
    {
        public int id;
        public MatchImpact[] direct = new MatchImpact[MatchStatistics.GradeBuckets];
        public MatchImpact[] installation = new MatchImpact[MatchStatistics.GradeBuckets];
        public MatchImpact friendlyDealt, friendlyTaken, received, environmentTaken, statusTaken;
        public List<ClassifiedHealthLoss> classifiedHealthLoss;
        public double selfHp, allyHp, receivedHp, selfMp, allyMp, receivedMp, naturalHp, naturalMp;
        public double installationMp, installationRepair, aliveSeconds;
        public double installationHp, installationHpAfterExtraction, installationMpAfterExtraction;
        public int selfConditions, allyConditions, conditionsReceived, revivedOthers, revivalsReceived, deaths, installationsPlaced;
        public string earnedXp = "0", postCapXp = "0";
        public List<MatchEventCount> skills = new(), items = new(), acquiredItems = new();

        internal bool Valid => direct?.Length == MatchStatistics.GradeBuckets &&
            installation?.Length == MatchStatistics.GradeBuckets && skills != null && items != null &&
            ClassifiedHealthLoss.Valid(classifiedHealthLoss) &&
            CheckpointNumber.Time(installationHp) && CheckpointNumber.Time(installationHpAfterExtraction) &&
            CheckpointNumber.Time(installationMpAfterExtraction) &&
            installationHpAfterExtraction <= installationHp && installationMpAfterExtraction <= installationMp &&
            (acquiredItems == null || acquiredItems.All(entry => entry != null &&
                !string.IsNullOrWhiteSpace(entry.id) && entry.count > 0));

        internal static void Count(List<MatchEventCount> events, string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            foreach (var entry in events)
            {
                if (entry.id != id) continue;
                entry.count++;
                return;
            }
            events.Add(new MatchEventCount { id = id, count = 1 });
        }
    }

    [Serializable]
    internal sealed class MatchStatisticsSnapshot
    {
        public int version = 1;
        public MemberMatchStats team;
        public MemberMatchStats[] members;
        public MatchImpact[] environmentMonsters;
        public string[] acquiredInstanceIds;
        internal bool Valid => version == 1 && team?.Valid == true && members is { Length: > 0 and <= 8 } &&
            members.All(member => member?.Valid == true) && environmentMonsters?.Length == MatchStatistics.GradeBuckets &&
            (acquiredInstanceIds == null ||
                acquiredInstanceIds.All(id => Guid.TryParseExact(id, "N", out var instance) && instance != Guid.Empty) &&
                acquiredInstanceIds.Distinct(StringComparer.OrdinalIgnoreCase).Count() == acquiredInstanceIds.Length);
    }

    internal enum MatchDamageOrigin { Actor, Installation, Environment, Status }

    internal sealed class MatchStatistics
    {
        internal const int GradeBuckets = 5; // 0 is unclassified or a future grade.
        private sealed class Member
        {
            internal readonly SquadUnit Unit;
            internal MemberMatchStats Stats;
            internal double? AliveSince = 0;

            internal Member(SquadUnit unit, int id)
            {
                Unit = unit;
                Stats = new MemberMatchStats { id = id };
            }

            internal void CloseLife(double now)
            {
                if (!AliveSince.HasValue) return;
                Stats.aliveSeconds += Math.Max(0, now - AliveSince.Value);
                AliveSince = null;
            }
        }

        private readonly Dictionary<SquadUnit, Member> byUnit = new();
        private readonly List<Member> roster = new();
        private readonly HashSet<Guid> acquiredInstances = new();
        private MemberMatchStats team = new();
        private readonly MatchImpact[] environmentMonsters = new MatchImpact[GradeBuckets];
        private string frozen;

        internal MatchStatistics(IReadOnlyList<SquadUnit> units)
        {
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                var member = new Member(unit, unit.DeploymentMember?.Id ?? i + 1);
                byUnit.Add(unit, member);
                roster.Add(member);
            }
        }

        internal void Restore(MatchStatisticsSnapshot snapshot, IReadOnlyList<RestoredSquadMember> restored, double elapsed)
        {
            team = Copy(snapshot.team);
            team.aliveSeconds = 0; // Capture derives this from the roster.
            acquiredInstances.Clear();
            foreach (string id in snapshot.acquiredInstanceIds ?? Array.Empty<string>())
                acquiredInstances.Add(Guid.ParseExact(id, "N"));
            System.Array.Copy(snapshot.environmentMonsters, environmentMonsters, GradeBuckets);
            for (int i = 0; i < roster.Count; i++)
            {
                roster[i].Stats = Copy(snapshot.members[i]);
                roster[i].AliveSince = restored[i].State.life == SquadLife.Active ? elapsed : null;
            }
        }

        private Member Find(SquadUnit unit) => unit != null && byUnit.TryGetValue(unit, out var member) ? member : null;
        private static int Bucket(int grade) => grade is >= 1 and <= 4 ? grade : 0;

        internal void Damage(SquadUnit source, SquadUnit target, bool monster, int grade, MatchDamageOrigin origin,
            double hp, double shield, bool lethal, double at, GameDamageClassification classification = default)
        {
            if (frozen != null || (hp <= 0 && shield <= 0)) return;
            var attacker = Find(source)?.Stats;
            var victim = Find(target);
            if (monster)
            {
                int bucket = Bucket(grade);
                bool defeat = lethal && hp > 0;
                if (attacker != null)
                {
                    var personal = origin == MatchDamageOrigin.Installation ? attacker.installation : attacker.direct;
                    var total = origin == MatchDamageOrigin.Installation ? team.installation : team.direct;
                    personal[bucket].Add(hp, shield, defeat);
                    total[bucket].Add(hp, shield, defeat);
                }
                else if (origin == MatchDamageOrigin.Environment) environmentMonsters[bucket].Add(hp, shield, defeat);
                return;
            }
            if (victim == null) return;
            victim.Stats.received.Add(hp, shield);
            team.received.Add(hp, shield);
            ClassifiedHealthLoss.Add(ref victim.Stats.classifiedHealthLoss, classification, hp);
            ClassifiedHealthLoss.Add(ref team.classifiedHealthLoss, classification, hp);
            if (attacker != null)
            {
                attacker.friendlyDealt.Add(hp, shield);
                team.friendlyDealt.Add(hp, shield);
                victim.Stats.friendlyTaken.Add(hp, shield);
                team.friendlyTaken.Add(hp, shield);
            }
            else if (origin == MatchDamageOrigin.Environment)
            {
                victim.Stats.environmentTaken.Add(hp, shield);
                team.environmentTaken.Add(hp, shield);
            }
            if (origin == MatchDamageOrigin.Status)
            {
                victim.Stats.statusTaken.Add(hp, shield);
                team.statusTaken.Add(hp, shield);
            }
            if (!lethal || !victim.AliveSince.HasValue) return;
            victim.CloseLife(at);
            victim.Stats.deaths++;
            team.deaths++;
        }

        internal void EndLife(SquadUnit unit, double at)
        {
            if (frozen == null) Find(unit)?.CloseLife(at);
        }

        internal void Revive(SquadUnit source, SquadUnit target, double at)
        {
            if (frozen != null || Find(target) is not Member patient || patient.AliveSince.HasValue) return;
            patient.AliveSince = at;
            patient.Stats.revivalsReceived++;
            team.revivalsReceived++;
            if (Find(source) is Member medic)
            {
                medic.Stats.revivedOthers++;
                team.revivedOthers++;
            }
        }

        internal void Support(SquadUnit source, SquadUnit target, double hp = 0, double mp = 0, int conditions = 0,
            bool installation = false)
        {
            if (frozen != null || Find(target)?.Stats is not MemberMatchStats recipient) return;
            recipient.receivedHp += hp;
            recipient.receivedMp += mp;
            recipient.conditionsReceived += conditions;
            team.receivedHp += hp;
            team.receivedMp += mp;
            team.conditionsReceived += conditions;
            if (Find(source)?.Stats is not MemberMatchStats provider) return;
            bool afterExtraction = source.HasExtracted;
            AddSupport(provider);
            AddSupport(team);

            void AddSupport(MemberMatchStats totals)
            {
                if (installation)
                {
                    totals.installationHp += hp;
                    totals.installationMp += mp;
                    if (source == target) totals.selfHp += hp;
                    else totals.allyHp += hp;
                    if (afterExtraction)
                    {
                        totals.installationHpAfterExtraction += hp;
                        totals.installationMpAfterExtraction += mp;
                    }
                    return;
                }
                if (source == target)
                {
                    totals.selfHp += hp;
                    totals.selfMp += mp;
                    totals.selfConditions += conditions;
                }
                else
                {
                    totals.allyHp += hp;
                    totals.allyMp += mp;
                    totals.allyConditions += conditions;
                }
            }
        }

        internal void RecordHealthEffect(HealthEffectResult result)
        {
            if (frozen != null || result.Blocked || !double.IsFinite(result.HealthDelta) || result.HealthDelta <= 0) return;
            var recipient = roster.Find(member => member.Unit.UnitId == result.TargetEntityId)?.Unit;
            if (recipient == null) return;
            var provider = string.IsNullOrEmpty(result.SourceEntityId) ? null :
                roster.Find(member => member.Unit.UnitId == result.SourceEntityId)?.Unit;
            Support(provider, recipient, hp: result.HealthDelta);
        }

        internal void NaturalRecovery(SquadUnit owner, double hp, double mp)
        {
            if (frozen != null || (hp <= 0 && mp <= 0) || Find(owner)?.Stats is not MemberMatchStats member) return;
            member.naturalHp += hp;
            member.naturalMp += mp;
            team.naturalHp += hp;
            team.naturalMp += mp;
        }

        internal void InstallationWork(SquadUnit owner, bool placed, double repaired = 0)
        {
            if (frozen != null || Find(owner)?.Stats is not MemberMatchStats member) return;
            member.installationRepair += repaired;
            team.installationRepair += repaired;
            if (!placed) return;
            member.installationsPlaced++;
            team.installationsPlaced++;
        }

        internal void CountUse(SquadUnit owner, string id, bool skill)
        {
            if (frozen != null || Find(owner)?.Stats is not MemberMatchStats member) return;
            MemberMatchStats.Count(skill ? member.skills : member.items, id);
            MemberMatchStats.Count(skill ? team.skills : team.items, id);
        }

        internal void CountAcquisition(SquadUnit owner, ItemInstance item)
        {
            if (frozen != null || item == null || Find(owner)?.Stats is not MemberMatchStats member ||
                !acquiredInstances.Add(item.InstanceId)) return;
            MemberMatchStats.Count(member.acquiredItems, item.Definition.Id);
            MemberMatchStats.Count(team.acquiredItems, item.Definition.Id);
        }

        internal string Freeze(double at) => frozen ??= Capture(at);

        internal string Capture(double at)
        {
            if (frozen != null) return frozen;
            var snapshot = new MatchStatisticsSnapshot
            {
                team = Copy(team), members = new MemberMatchStats[roster.Count], environmentMonsters = environmentMonsters,
                acquiredInstanceIds = acquiredInstances.Select(id => id.ToString("N")).OrderBy(id => id, StringComparer.Ordinal).ToArray()
            };
            decimal earned = 0, postCap = 0;
            for (int i = 0; i < roster.Count; i++)
            {
                var member = roster[i];
                var row = snapshot.members[i] = Copy(member.Stats);
                if (member.AliveSince is double since) row.aliveSeconds += Math.Max(0, at - since);
                var progression = member.Unit.Progression;
                snapshot.team.aliveSeconds += row.aliveSeconds;
                decimal xp = progression.TotalEarnedExperience, excess = progression.PostCapExperience;
                row.earnedXp = xp.ToString(CultureInfo.InvariantCulture);
                row.postCapXp = excess.ToString(CultureInfo.InvariantCulture);
                earned += xp;
                postCap += excess;
            }
            snapshot.team.earnedXp = earned.ToString(CultureInfo.InvariantCulture);
            snapshot.team.postCapXp = postCap.ToString(CultureInfo.InvariantCulture);
            return JsonUtility.ToJson(snapshot);
        }

        private static MemberMatchStats Copy(MemberMatchStats source) =>
            JsonUtility.FromJson<MemberMatchStats>(JsonUtility.ToJson(source));

        internal static MatchStatisticsSnapshot Read(string saved)
        {
            if (string.IsNullOrEmpty(saved)) return null;
            try
            {
                var parsed = JsonUtility.FromJson<MatchStatisticsSnapshot>(saved);
                if (parsed?.Valid != true) return null;
                parsed.team.acquiredItems ??= new();
                foreach (var member in parsed.members) member.acquiredItems ??= new();
                return parsed;
            }
            catch (ArgumentException) { return null; }
        }
    }
}

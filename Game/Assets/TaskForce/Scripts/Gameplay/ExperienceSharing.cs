using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class ExperienceSharing
    {
        private readonly float radius;
        private int nextRemainderRecipient;

        internal ExperienceSharing(float radius)
        {
            if (!float.IsFinite(radius) || radius <= 0)
                throw new ArgumentOutOfRangeException(nameof(radius));
            this.radius = radius;
        }

        internal bool IsEligible(bool alive, Vector3 memberPosition, Vector3 defeatPosition, bool extracted = false) =>
            alive && !extracted && (memberPosition - defeatPosition).sqrMagnitude <= radius * radius;

        internal void DistributeMatch(decimal reward, IReadOnlyList<UnitProgression> recipients)
        {
            if (reward <= 0 || recipients.Count == 0) return;
            decimal amount = MatchAward(reward, recipients);
            foreach (var member in recipients)
                member.AwardExperience(amount);
        }

        internal static decimal MatchAward(decimal reward, IReadOnlyList<UnitProgression> recipients)
        {
            int growing = 0;
            foreach (var member in recipients)
                if (!member.AtMaximumLevel) growing++;
            return reward * MatchCoreRules.Multiplier(growing);
        }

        internal void Distribute(int total, IReadOnlyList<UnitProgression> recipients)
        {
            if (total <= 0 || recipients.Count == 0) return;

            int count = recipients.Count;
            int baseAward = total / count;
            int remainder = total % count;
            int first = nextRemainderRecipient % count;
            nextRemainderRecipient = (first + remainder) % count;
            for (int offset = 0; offset < count; offset++)
            {
                int amount = baseAward + (offset < remainder ? 1 : 0);
                if (amount > 0)
                    recipients[(first + offset) % count].AwardExperience(amount);
            }
        }
    }
}

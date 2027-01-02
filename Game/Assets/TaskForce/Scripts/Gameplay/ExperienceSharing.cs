using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class ExperienceSharing
    {
        private readonly MatchExperienceSharingPolicy policy;
        internal float Radius => policy.radius;
        internal MatchExperienceSharingPolicy Capture() => policy.Copy();
        private int nextRemainderRecipient;

        internal ExperienceSharing(float radius) : this(WithRadius(radius)) { }

        internal ExperienceSharing(MatchExperienceSharingPolicy policy)
        {
            if (!policy.Valid) throw new ArgumentOutOfRangeException(nameof(policy));
            this.policy = policy.Copy();
        }

        private static MatchExperienceSharingPolicy WithRadius(float radius)
        {
            var policy = MatchExperienceSharingPolicy.Default;
            policy.radius = radius;
            return policy;
        }

        internal bool IsEligible(bool alive, Vector3 memberPosition, Vector3 defeatPosition, bool extracted = false) =>
            alive && !extracted && (memberPosition - defeatPosition).sqrMagnitude <= Radius * Radius;

        internal void DistributeMatch(decimal reward, IReadOnlyList<UnitProgression> recipients)
        {
            if (reward <= 0 || recipients.Count == 0) return;
            decimal amount = MatchAward(reward, recipients);
            foreach (var member in recipients)
                member.AwardMatchExperience(amount);
        }

        internal decimal MatchAward(decimal reward, IReadOnlyList<UnitProgression> recipients)
        {
            int growing = 0;
            foreach (var member in recipients)
                if (!member.AtMaximumLevel) growing++;
            return reward * policy.Multiplier(growing);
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

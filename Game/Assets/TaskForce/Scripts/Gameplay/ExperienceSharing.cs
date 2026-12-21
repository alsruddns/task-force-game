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

        internal bool IsEligible(bool alive, Vector3 memberPosition, Vector3 defeatPosition) =>
            alive && (memberPosition - defeatPosition).sqrMagnitude <= radius * radius;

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

using System;

namespace TaskForce.Rts
{
    [Flags]
    internal enum HelpTopic
    {
        None = 0, Selection = 1, Overload = 2, InventoryFull = 4, Unspent = 8,
        Injury = 16, Rescue = 32, Discovery = 64
    }

    internal sealed class ContextHelp
    {
        private const double VisibleSeconds = 6;
        private static readonly HelpTopic[] Priority =
        {
            HelpTopic.Rescue, HelpTopic.Injury, HelpTopic.InventoryFull, HelpTopic.Overload,
            HelpTopic.Selection, HelpTopic.Unspent, HelpTopic.Discovery
        };

        private double expires;
        private int resetRevision;
        internal HelpTopic Current { get; private set; }

        internal void Dismiss() => Current = HelpTopic.None;

        internal HelpTopic Update(GameDisplayOptions display, HelpTopic available, bool blocked, double realTime)
        {
            if (resetRevision != display.HelpResetRevision)
            {
                resetRevision = display.HelpResetRevision;
                Dismiss();
            }
            if (blocked || !display.Shows(HudDisplay.ContextHelp))
            {
                Dismiss();
                return Current;
            }
            if (Current != HelpTopic.None && realTime < expires && (available & Current) != 0) return Current;
            Dismiss();
            var unseen = available & ~display.SeenHelp;
            foreach (var topic in Priority)
            {
                if ((unseen & topic) == 0) continue;
                display.RememberHelp(topic);
                expires = realTime + VisibleSeconds;
                Current = topic;
                break;
            }
            return Current;
        }
    }
}

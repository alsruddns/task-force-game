using System;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class ContextHelpTests
    {
        [Test]
        public void ImportantAlertsSuppressUnseenTipsAndDismissAnInterruptedTip()
        {
            var display = new GameDisplayOptions();
            var tips = new ContextHelp();
            const HelpTopic available = HelpTopic.Selection | HelpTopic.Unspent;
            Assert.That(tips.Update(display, available, true, 1), Is.EqualTo(HelpTopic.None));
            Assert.That(display.SeenHelp, Is.EqualTo(HelpTopic.None));
            Assert.That(tips.Update(display, available, false, 2), Is.EqualTo(HelpTopic.Selection));
            Assert.That(tips.Update(display, available, true, 3), Is.EqualTo(HelpTopic.None));
            Assert.That(tips.Update(display, available, false, 4), Is.EqualTo(HelpTopic.Unspent));
            Assert.That(tips.Update(display, available, false, 10), Is.EqualTo(HelpTopic.None));
        }

        [Test]
        public void OneTipAtATimeAndOptOutDoesNotEraseHistory()
        {
            var display = new GameDisplayOptions();
            var tips = new ContextHelp();
            const HelpTopic available = HelpTopic.Rescue | HelpTopic.Injury | HelpTopic.InventoryFull |
                HelpTopic.Overload | HelpTopic.Discovery;
            Assert.That(tips.Update(display, available, false, 1), Is.EqualTo(HelpTopic.Rescue));
            Assert.That(tips.Update(display, available, false, 2), Is.EqualTo(HelpTopic.Rescue));
            display.Toggle(HudDisplay.ContextHelp);
            Assert.That(tips.Update(display, available, false, 3), Is.EqualTo(HelpTopic.None));
            display.Toggle(HudDisplay.ContextHelp);
            Assert.That(tips.Update(display, available, false, 4), Is.EqualTo(HelpTopic.Injury));
            Assert.That(tips.Update(display, available, false, 10), Is.EqualTo(HelpTopic.InventoryFull));
            tips.Dismiss();
            Assert.That(tips.Update(display, available, false, 11), Is.EqualTo(HelpTopic.Overload));
            Assert.That(tips.Update(display, HelpTopic.Discovery, false, 12), Is.EqualTo(HelpTopic.Discovery));
            display.ResetHelp();
            Assert.That(tips.Update(display, available, false, 13), Is.EqualTo(HelpTopic.Rescue));
        }

        [Test]
        public void SeenHistoryAndOptOutPersistAcrossOpeningLocalPreferences()
        {
            string key = "taskforce.help-tests." + Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetString(key, "{\"version\":4,\"scale\":100,\"visible\":1}");
                var display = GameDisplayOptions.Open(key, true, false);
                Assert.That(display.Shows(HudDisplay.ContextHelp), Is.True);
                Assert.That(display.Shows(HudDisplay.Roster), Is.True);
                display.RememberHelp(HelpTopic.Selection);
                display.Toggle(HudDisplay.ContextHelp);
                var reopened = GameDisplayOptions.Open(key, true, false);
                Assert.That(reopened.Shows(HudDisplay.ContextHelp), Is.False);
                Assert.That(reopened.SeenHelp, Is.EqualTo(HelpTopic.Selection));
                reopened.ResetHelp();
                Assert.That(GameDisplayOptions.Open(key, true, false).SeenHelp, Is.EqualTo(HelpTopic.None));
            }
            finally { PlayerPrefs.DeleteKey(key); }
        }
    }
}

using System;
using System.Linq;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    internal static class UnlockGoalText
    {
        internal static (string Title, string Detail) Describe(TraitProfile profile, FormationSettings.Role[] roles, string id)
        {
            if (id.StartsWith(TraitProfile.RoleGoalPrefix, StringComparison.Ordinal))
            {
                string roleId = id.Substring(TraitProfile.RoleGoalPrefix.Length);
                var role = Array.Find(roles, entry => entry != null && entry.id == roleId);
                if (role != null && MatchCoreRules.HasRole(role.id))
                    return Xp(profile, UiText.Role(role.id, role.label), role.unlockExperience, profile.HasRole(role));
            }
            if (id.StartsWith(TraitProfile.TraitGoalPrefix, StringComparison.Ordinal) &&
                CommonTraits.TryParse(id.Substring(TraitProfile.TraitGoalPrefix.Length), out var trait) &&
                CommonTraits.Find(trait) is CommonTraitDefinition definition)
            {
                string name = UiText.Get(definition.LabelKey);
                bool done = profile.IsUnlocked(trait);
                if (definition.RequiresHellClear)
                {
                    var requirement = Array.Find(roles, role => role != null && role.id == definition.RequiredRole);
                    return (Heading(name, done ? "UnlockGoalDone" : "UnlockGoalOpen"),
                        UiText.Get("EncyclopediaHell", UiText.Role(definition.RequiredRole, requirement?.label ?? definition.RequiredRole)));
                }
                if (definition.UnlockExperience > 0) return Xp(profile, name, definition.UnlockExperience, done);
            }
            return (UiText.Get("UnlockGoalLegacy"), UiText.Get("UnlockGoalUnknown"));
        }

        private static (string Title, string Detail) Xp(TraitProfile profile, string name, int cost, bool completed)
        {
            decimal balance = profile.ExactExperience;
            string state = completed ? "UnlockGoalDone" : balance >= cost ? "UnlockGoalReady" : "UnlockGoalOpen";
            string detail = UiText.Get("UnlockGoalXp", SurvivalSettlementText.Experience(balance),
                SurvivalSettlementText.Experience(cost));
            if (!completed && balance < cost)
                detail += " · " + UiText.Get("UnlockGoalXpLeft", SurvivalSettlementText.Experience(cost - balance));
            return (Heading(name, state), detail);
        }

        private static string Heading(string name, string state) => name + " · " + UiText.Get(state);
    }

    public sealed partial class FormationPanel
    {
        private bool CanManageUnlockGoals =>
            command.HasMapSettlement && command.ActiveEncounter == null && command.SandboxMember == null &&
            !command.QaRolePreview && traitProfile?.CanSave == true;

        private void DrawEncyclopediaGoalButton(string entryId)
        {
            string id;
            Func<bool> pin;
            if (encyclopediaTab == 2 &&
                Array.Find(settings.roles, candidate => candidate != null && candidate.id == entryId && candidate.unlockExperience > 0) is FormationSettings.Role role)
            {
                id = TraitProfile.RoleGoalPrefix + role.id;
                pin = () => traitProfile.PinRoleGoal(role);
            }
            else if (encyclopediaTab == 3 && CommonTraits.TryParse(entryId, out var trait) &&
                     CommonTraits.Find(trait) is CommonTraitDefinition definition)
            {
                id = TraitProfile.TraitGoalPrefix + definition.Id;
                pin = () => traitProfile.PinTraitGoal(trait);
            }
            else return;

            bool pinned = traitProfile.UnlockGoals.Contains(id);
            bool full = traitProfile.UnlockGoals.Count >= TraitProfile.UnlockGoalLimit;
            var button = SaveButton(saveCard, "Toggle Encyclopedia Unlock Goal",
                pinned ? "UnlockGoalRemove" : full ? "UnlockGoalFull" : "UnlockGoalAdd", 544, 448, 110, () =>
                {
                    if (!CanManageUnlockGoals) return;
                    if (pinned) traitProfile.RemoveUnlockGoal(id);
                    else pin();
                    DrawEncyclopedia();
                });
            button.interactable = pinned || !full;
        }

        private int DrawUnlockGoalCards()
        {
            var goals = traitProfile.UnlockGoals;
            Label(saveCard, UiText.Get("UnlockGoalsHeading", goals.Count, TraitProfile.UnlockGoalLimit),
                24, 132, 632, 22, 16).name = "Unlock Goals Heading";
            if (goals.Count == 0)
            {
                Label(saveCard, UiText.Get("UnlockGoalsEmpty"), 24, 155, 632, 24, 14);
                return 181;
            }

            for (int i = 0; i < goals.Count; i++)
            {
                string id = goals[i];
                int top = 156 + 41 * i;
                var goal = UnlockGoalText.Describe(traitProfile, settings.roles, id);
                var text = Label(saveCard, goal.Title + "\n" + goal.Detail, 24, top, 512, 39, 15);
                text.name = "Unlock Goal " + i;
                text.supportRichText = false;
                SaveButton(saveCard, "Remove Unlock Goal " + i, "UnlockGoalRemove", 544, top, 110, () =>
                {
                    if (CanManageUnlockGoals && traitProfile.RemoveUnlockGoal(id)) DrawAccountPage();
                });
            }

            return 160 + goals.Count * 41;
        }
    }
}

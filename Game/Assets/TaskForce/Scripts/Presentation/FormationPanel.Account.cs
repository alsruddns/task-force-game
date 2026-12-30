using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private enum AccountPage { Closed, Profile, Updates }
        private AccountPage accountPage;
        private Button formationProfile;
        private int profileTab, updateTab;
        private bool updatesFromProfile;
        private static readonly string[] ProfileTabs = { "AccountOverview", "EncyclopediaRoles", "EncyclopediaTraits" };
        private static readonly string[] UpdateTabs = { "UpdatesContent", "UpdatesFeatures", "UpdatesBalance", "UpdatesFixes" };
        private static readonly (string Source, string Key)[][] VerifiedChanges =
        {
            new[] { ("TF-MAP-01A / TF-CORE-07A", "UpdatesMap01"), ("TF-CORE-10B", "UpdatesRoster"),
                ("TF-CORE-13B", "UpdatesEnvironmentItems") },
            new[] { ("TF-CORE-14B", "UpdatesAccount"), ("TF-CORE-14A", "UpdatesSubtitles"),
                ("TF-CORE-13D", "UpdatesReturnCards"), ("TF-CORE-08C", "UpdatesSaves") },
            new[] { ("TF-CORE-04B → TF-CORE-09B", "UpdatesMedicHealing") },
            new[] { ("TF-CORE-12C", "UpdatesPassage") }
        };

        private void OpenAccountProfile()
        {
            accountPage = AccountPage.Profile;
            profileTab = 0;
            DrawAccountPage();
        }

        private void OpenUpdateHistory()
        {
            updatesFromProfile = accountPage == AccountPage.Profile;
            accountPage = AccountPage.Updates;
            updateTab = 0;
            DrawAccountPage();
        }

        private void CloseAccountPage()
        {
            if (accountPage == AccountPage.Updates && updatesFromProfile)
            {
                accountPage = AccountPage.Profile;
                DrawAccountPage();
                return;
            }

            accountPage = AccountPage.Closed;
            if (paused) DrawPause();
            else CloseSaveMenu();
        }

        private void DrawAccountPage()
        {
            bool updates = accountPage == AccountPage.Updates;
            StartSavePage(updates ? "UpdatesTitle" : "AccountProfile");
            var version = Label(saveCard, UiText.Get("AccountDevelopmentVersion", Application.version), 26, 56, 628, 24, 16);
            version.name = "Development Version";
            string[] tabs = updates ? UpdateTabs : ProfileTabs;
            float width = (632f - 8 * (tabs.Length - 1)) / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                int selected = i;
                SaveButton(saveCard, (updates ? "Update Category " : "Profile Tab ") + i, tabs[i], 24 + (width + 8) * i, 90,
                    width, () =>
                    {
                        if (updates) updateTab = selected;
                        else profileTab = selected;
                        DrawAccountPage();
                    }).interactable = (updates ? updateTab : profileTab) != i;
            }

            int textTop = !updates && profileTab == 0 && CanManageUnlockGoals ? DrawUnlockGoalCards() : 132;
            DrawAccountText(updates ? UpdateText() : ProfileText(), updates ? "Update History Text" : "Account Profile Text", textTop);
            SaveButton(saveCard, "Account Back", "SaveBack", 24, 448, 115, CloseAccountPage);
            if (!updates)
            {
                SaveButton(saveCard, "Profile Match History", "SettlementHistory", 156, 448, 164, () =>
                {
                    CloseSaveMenu();
                    OpenMatchHistory();
                });
                SaveButton(saveCard, "Open Update History", "UpdatesTitle", 336, 448, 180, OpenUpdateHistory);
            }
        }

        private void DrawAccountText(string message, string objectName, int top)
        {
            int height = 430 - top;
            var viewport = Element<Image>(saveCard, "Account Text Scroll", new Vector2(632, height), new Vector2(24, -top));
            viewport.color = new Color(.055f, .08f, .10f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var body = Label(viewport.transform, message, 12, 8, 607, height - 16, 16);
            body.name = objectName;
            body.alignment = TextAnchor.UpperLeft;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.supportRichText = false;
            body.raycastTarget = false;
            body.rectTransform.sizeDelta = new Vector2(607, Mathf.Max(height - 16, body.preferredHeight + 16));
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = body.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36;
            scroll.verticalNormalizedPosition = 1;
        }

        private string ProfileText()
        {
            if (!traitProfile.CanSave) return UiText.Get("AccountUnavailable");
            var text = new StringBuilder();
            if (profileTab == 1)
            {
                foreach (var role in settings.roles)
                    text.AppendLine(UiText.Get("AccountUnlockRow", UiText.Role(role.id, role.label), UnlockLabel(traitProfile.HasRole(role))));
                if (!command.QaRolePreview)
                {
                    text.AppendLine();
                    foreach (var role in MatchCoreRules.PreReleaseRoles)
                        text.AppendLine(UiText.Get("AccountUnlockRow", PreReleaseRoleName(role), PreReleaseRoleSummary(role)));
                }
            }
            else if (profileTab == 2)
            {
                foreach (var definition in CommonTraits.Definitions)
                    text.AppendLine(UiText.Get("AccountUnlockRow", UiText.Get(definition.LabelKey), UnlockLabel(traitProfile.IsUnlocked(definition.Trait))));
            }
            else
            {
                text.AppendLine(UiText.Get("AccountXp", SurvivalSettlementText.Experience(traitProfile.ExactExperience)));
                text.AppendLine(UiText.Get("AccountRecordedMatches", traitProfile.MatchHistoryCount)).AppendLine();
                text.AppendLine(UiText.Get("AccountMap01Results"));
                var results = traitProfile.Map01DifficultyResults();
                foreach (WeatherDifficulty difficulty in Enum.GetValues(typeof(WeatherDifficulty)))
                {
                    var result = results[(int)difficulty];
                    bool unlocked = traitProfile.DifficultyUnlocked(difficulty);
                    text.AppendLine(UiText.Get("AccountDifficultyRow", UiText.Get("Difficulty" + difficulty),
                        UnlockLabel(unlocked), result.All, result.Partial, result.Failed));
                    if (!unlocked && DifficultyUnlockHint(difficulty) is string hint)
                        text.Append("  ").AppendLine(hint);
                }
            }

            return text.ToString().TrimEnd();
        }

        private static string UnlockLabel(bool unlocked) =>
            UiText.Get(unlocked ? "TraitUnlocked" : "AccountLocked");

        private string UpdateText()
        {
            var text = new StringBuilder(UiText.Get("UpdatesVerified")).AppendLine().AppendLine();
            foreach (var change in VerifiedChanges[updateTab])
                text.AppendLine(change.Source).AppendLine(UiText.Get(change.Key)).AppendLine();
            return text.ToString().TrimEnd();
        }
    }
}

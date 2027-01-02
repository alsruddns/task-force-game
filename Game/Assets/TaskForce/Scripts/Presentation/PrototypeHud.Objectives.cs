using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private RectTransform sideObjectivePanel;
        private readonly RectTransform[] objectiveMarkers = new RectTransform[2];
        private readonly Button[] objectiveButtons = new Button[2];
        private readonly Text[] objectiveCaptions = new Text[2];
        private readonly SurvivalObjectives.Site[] displayedObjectives = new SurvivalObjectives.Site[2];

        private void CreateSideObjectiveHud()
        {
            if (!command.HasMapSettlement || disasterMap == null) return;
            sideObjectivePanel = CreatePanel("Side Objectives HUD", objectivePanel, Vector2.zero,
                new Vector2(186, MinimapTop), new Vector2(150, 116));
            sideObjectivePanel.pivot = new Vector2(0, 1);
            for (int index = 0; index < objectiveButtons.Length; index++)
            {
                int slot = index;
                objectiveMarkers[index] = CreateBarPart("Side objective marker", disasterMap, new Color(.9f, .82f, .26f));
                objectiveButtons[index] = CreateHudButton(sideObjectivePanel, "Side objective " + (index + 1),
                    5 + index * 55, out objectiveCaptions[index], 4, 142);
                PositionTop((RectTransform)objectiveButtons[index].transform, 4, 5 + index * 55, 142, 50);
                PositionTop(objectiveCaptions[index].rectTransform, 3, 2, 136, 46);
                objectiveCaptions[index].fontSize = 12;
                objectiveCaptions[index].resizeTextForBestFit = true;
                objectiveCaptions[index].resizeTextMinSize = 10;
                objectiveCaptions[index].resizeTextMaxSize = 12;
                objectiveCaptions[index].alignment = TextAnchor.MiddleCenter;
                objectiveButtons[index].onClick.AddListener(() =>
                {
                    EventSystem.current?.SetSelectedGameObject(null);
                    var site = displayedObjectives[slot];
                    var encounter = command.ActiveEncounter;
                    if (!command.AcceptsWorldInput || encounter == null ||
                        site?.Available(encounter.StatisticsTime) != true) return;
                    bool visible = encounter.ObjectiveVisible(site);
                    if (visible && command.InteractWithObjective(site)) RefreshSideObjectiveHud();
                    else if (TryObjectiveMapFocus(command.MinimapLayout, site, visible, out var point))
                        cameraController.FocusMapPoint(point);
                });
            }
            sideObjectivePanel.gameObject.SetActive(false);
        }

        internal static bool TryObjectiveMapFocus(Map01Layout map, SurvivalObjectives.Site site, bool visible, out Vector3 point)
        {
            point = default;
            if (map == null || site == null) return false;
            if (visible)
            {
                point = site.Point;
                return true;
            }
            if (!map.TryGetRegion(site.Region, out var region)) return false;
            point = new Vector3(region.center.x, 0f, region.center.y);
            return true;
        }

        private void ShowObjectiveResult(string id, SkillResult result)
        {
            string key = result switch
            {
                SkillResult.Applied when id == SurvivalObjectiveRules.Research => "ObjectiveResearchReceived",
                SkillResult.Applied => "ObjectiveConfirmed",
                SkillResult.NoPath => "ObjectiveNoRoute",
                SkillResult.InvalidTarget => "ObjectiveUnavailable",
                SkillResult.Blocked => "ObjectiveSelectMember",
                SkillResult.Cancelled => "ObjectiveOrderCancelled",
                _ => null
            };
            if (key != null) ShowStatus(key);
        }

        private static string AlphaRescueCaption(string title, Encounter encounter)
        {
            string caption = title + "\n" + UiText.Get("ObjectiveAlphaContact");
            if (encounter.TemporaryRescueMember is { HasExtracted: true })
                return caption + "\n" + UiText.Get("Boarded");

            var evacuation = encounter.Evacuation;
            if (evacuation?.VisibleSite == null) return caption;

            string phase = evacuation.CanBoard ? "ObjectiveAlphaBoarding" :
                evacuation.Phase == EvacuationPhase.Incoming ? "ObjectiveAlphaShipIncoming" : null;
            return phase == null ? caption : caption + "\n" + UiText.Get(phase);
        }

        private void RefreshSideObjectiveHud()
        {
            if (sideObjectivePanel == null) return;
            var encounter = command.ActiveEncounter;
            var objectives = encounter?.SideObjectives;
            bool any = false;
            var map = command.MinimapLayout;
            for (int index = 0; index < objectiveButtons.Length; index++)
            {
                var site = objectives != null && index < objectives.Sites.Count ? objectives.Sites[index] : null;
                displayedObjectives[index] = site;
                bool active = map != null && encounter?.MatchEnded == false && site != null &&
                    (site.Completed || site.Available(encounter.StatisticsTime));
                any |= active;
                objectiveButtons[index].gameObject.SetActive(active);
                bool visible = active && encounter.ObjectiveVisible(site);
                objectiveMarkers[index].gameObject.SetActive(visible && command.Display.Shows(HudDisplay.MapObjectives));
                if (visible) SetMapMarker(objectiveMarkers[index], MapCoordinates(map.Bounds, MapRoute.Flat(site.Point)), 8);
                if (!active) continue;

                var activeUnit = command.ActiveSkillUnit;
                bool approaching = activeUnit?.SkillOrders?.CurrentObjectiveId == site.Id;
                bool reachable = visible && encounter.CanInteractWithObjective(activeUnit, site);
                string status = UiText.Get(site.Completed
                    ? site.Id == SurvivalObjectiveRules.Research ? "ObjectiveResearchDone" : "ObjectiveCompleted"
                    : approaching ? "ObjectiveApproaching" : reachable ? "ObjectiveInteract" :
                        visible ? "ObjectiveLocate" : "ObjectiveSearchArea");
                string title = UiText.Get(SurvivalObjectiveRules.Label(site.Id));
                if (site.Completed)
                {
                    objectiveCaptions[index].text = site.Id == SurvivalObjectiveRules.Rescue
                        ? AlphaRescueCaption(title, encounter)
                        : title + "\n" + status;
                }
                else
                {
                    string region = WeatherRegionName(site.Region, UiText.IsKorean);
                    string location = visible ? UiText.Get("ObjectiveKnownFloor", region, site.Floor) : region;
                    objectiveCaptions[index].text = title + "\n" + location + "\n" + status;
                }
                objectiveButtons[index].interactable = !site.Completed;
            }
            if (sideObjectivePanel.gameObject.activeSelf != any)
            {
                sideObjectivePanel.gameObject.SetActive(any);
                if (currentCreatureCounts != null) RefreshRadioLayout();
            }
        }
    }
}

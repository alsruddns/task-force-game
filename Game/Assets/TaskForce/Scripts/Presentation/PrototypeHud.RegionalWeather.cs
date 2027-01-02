using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private const float MapInset = .055f;
        private const float MinimapRightMargin = 16, MinimapBottomMargin = 12;
        private const float MinimapMaximumSize = 180, MinimapCaptionRise = 19;
        private RectTransform disasterMap, mapDistrict, mapEvacuation, mapCameraArea, mapCameraDot;
        private Canvas mapCanvas;
        private RadioSurveyMapGraphic mapSurvey;
        private SupplyScanMapGraphic mapSupplyScan;
        private SurveyFacilityMapGraphic mapSurveyFacilities;
        private SurveyConcealmentMapGraphic mapSurveySignals;
        private AbyssWormMapGraphic mapAbyssWorms;
        private VisibleCreatureMapGraphic mapCreatures;
        private SupportFacilityMapGraphic mapSupportFacilities;
        private StaticSupportMapGraphic mapStaticSupport;
        private StaticSupportSelectionGraphic mapStaticSupportSelection;
        private Text mapStaticSupportDetails, mapStaticSupportSpecialization;
        private System.Guid? selectedStaticSupport, pendingStaticSupportFinale;
        private Button mapStaticSupportFinale;
        private Text mapStaticSupportFinaleLabel;
        private readonly List<(System.Guid Id, SquadUnit Owner, Vector3 Position, float Radius, double Remaining)> mapStaticSupportEntries = new();
        private RawImage mapSight, mapLayeredSight;
        private Text mapTitle, regionalAlert;
        private bool mapTitleKorean;
        internal const float MinimapActiveMemberSize = 5f;
        internal const float MinimapEmphasizedMemberSize = 7f;
        private static readonly Quaternion SelectedDiamond = Quaternion.Euler(0, 0, 45);
        private static readonly Color MapFriendlyColor = new(.34f, .91f, 1f);
        private static readonly Color MapSelectedColor = new(.90f, .98f, .52f);
        private static readonly Color MapActiveColor = new(1f, .76f, .40f);
        private readonly Image[] mapSquad = new Image[8];
        private readonly Outline[] mapSquadOutline = new Outline[8];
        private readonly Image[] mapSquadCross = new Image[8];
        private readonly RectTransform[] mapHazards = new RectTransform[4];
        private (bool Korean, WeatherKind Kind, int Level, string Region, int Remaining)? shownRegionalWarning;

        private void CreateRegionalWeatherMap(Transform canvas)
        {
            regionalAlert = CreateLabel("Regional Weather Alert", objectivePanel, 0, -MinimapTop, 310);
            regionalAlert.rectTransform.anchorMin = regionalAlert.rectTransform.anchorMax = Vector2.zero;
            regionalAlert.fontSize = 12;
            regionalAlert.raycastTarget = false;
            regionalAlert.gameObject.SetActive(false);

            if (command.MinimapLayout == null || (!command.HasMapSettlement && command.FloorRules == null)) return;
            mapCanvas = canvas.GetComponentInParent<Canvas>();
            disasterMap = CreatePanel("Map01 Minimap", canvas, new Vector2(1, 0),
                new Vector2(-MinimapRightMargin, MinimapBottomMargin), new Vector2(MinimapMaximumSize, MinimapMaximumSize));
            var baseOutline = CreateBarPart("Map01 outline", disasterMap, new Color(.35f, .45f, .47f));
            SetMapRect(baseOutline, Vector2.one * .045f, Vector2.one * .955f);
            var interior = CreateBarPart("Map01 surface", disasterMap, new Color(.13f, .22f, .19f));
            SetMapRect(interior, Vector2.one * MapInset, Vector2.one * (1f - MapInset));
            interior.gameObject.AddComponent<RectMask2D>();
            CreateMapTerrain(interior, command.MinimapLayout);
            var sight = new GameObject("Minimap exploration shade", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            sight.transform.SetParent(interior, false);
            mapSight = sight.GetComponent<RawImage>();
            mapSight.raycastTarget = false;
            SetMapRect(mapSight.rectTransform, Vector2.zero, Vector2.one);
            var layeredSight = new GameObject("Minimap floor exploration shade", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(RawImage));
            layeredSight.transform.SetParent(sight.transform, false);
            mapLayeredSight = layeredSight.GetComponent<RawImage>();
            mapLayeredSight.raycastTarget = false;
            layeredSight.SetActive(false);
            var survey = new GameObject("Minimap supply survey", typeof(RectTransform), typeof(CanvasRenderer), typeof(RadioSurveyMapGraphic));
            survey.transform.SetParent(interior, false);
            mapSurvey = survey.GetComponent<RadioSurveyMapGraphic>();
            mapSurvey.raycastTarget = false;
            mapSurvey.color = new Color(.48f, .87f, .72f, .92f);
            SetMapRect(mapSurvey.rectTransform, Vector2.zero, Vector2.one);

            var scan = new GameObject("Minimap scanned supplies", typeof(RectTransform), typeof(CanvasRenderer), typeof(SupplyScanMapGraphic));
            scan.transform.SetParent(interior, false);
            mapSupplyScan = scan.GetComponent<SupplyScanMapGraphic>();
            mapSupplyScan.raycastTarget = false;
            mapSupplyScan.color = new Color(.98f, .82f, .43f, .95f);
            SetMapRect(mapSupplyScan.rectTransform, Vector2.zero, Vector2.one);

            var facilities = new GameObject("Minimap survey facilities", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(SurveyFacilityMapGraphic));
            facilities.transform.SetParent(interior, false);
            mapSurveyFacilities = facilities.GetComponent<SurveyFacilityMapGraphic>();
            mapSurveyFacilities.raycastTarget = false;
            mapSurveyFacilities.color = new Color(.4f, .84f, .92f, .95f);
            SetMapRect(mapSurveyFacilities.rectTransform, Vector2.zero, Vector2.one);

            var creatures = new GameObject("Minimap visible creatures", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(VisibleCreatureMapGraphic));
            creatures.transform.SetParent(interior, false);
            mapCreatures = creatures.GetComponent<VisibleCreatureMapGraphic>();
            mapCreatures.raycastTarget = false;
            mapCreatures.DisplayMode = command.Display.ColorVision;
            SetMapRect(mapCreatures.rectTransform, Vector2.zero, Vector2.one);

            var signals = new GameObject("Minimap concealment signals", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(SurveyConcealmentMapGraphic));
            signals.transform.SetParent(interior, false);
            mapSurveySignals = signals.GetComponent<SurveyConcealmentMapGraphic>();
            mapSurveySignals.raycastTarget = false;
            mapSurveySignals.color = new Color(.7f, .91f, 1f, .95f);
            SetMapRect(mapSurveySignals.rectTransform, Vector2.zero, Vector2.one);

            var worms = new GameObject("Minimap Abyss Worms", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(AbyssWormMapGraphic));
            worms.transform.SetParent(interior, false);
            mapAbyssWorms = worms.GetComponent<AbyssWormMapGraphic>();
            mapAbyssWorms.raycastTarget = false;
            mapAbyssWorms.color = new Color(1f, .74f, .18f, .95f);
            SetMapRect(mapAbyssWorms.rectTransform, Vector2.zero, Vector2.one);

            var supportFacilities = new GameObject("Minimap general support facilities", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(SupportFacilityMapGraphic));
            supportFacilities.transform.SetParent(interior, false);
            mapSupportFacilities = supportFacilities.GetComponent<SupportFacilityMapGraphic>();
            mapSupportFacilities.raycastTarget = false;
            SetMapRect(mapSupportFacilities.rectTransform, Vector2.zero, Vector2.one);

            var staticSupport = new GameObject("Minimap static support", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(StaticSupportMapGraphic));
            staticSupport.transform.SetParent(interior, false);
            mapStaticSupport = staticSupport.GetComponent<StaticSupportMapGraphic>();
            mapStaticSupport.raycastTarget = false;
            mapStaticSupport.color = new Color(.74f, .63f, 1f);
            SetMapRect(mapStaticSupport.rectTransform, Vector2.zero, Vector2.one);
            var selectionMarker = new GameObject("Minimap selected support marker", typeof(RectTransform),
                typeof(StaticSupportSelectionGraphic));
            selectionMarker.transform.SetParent(disasterMap, false);
            mapStaticSupportSelection = selectionMarker.GetComponent<StaticSupportSelectionGraphic>();
            mapStaticSupportSelection.color = MapSelectedColor;
            mapStaticSupportSelection.raycastTarget = false;
            mapStaticSupportSelection.rectTransform.pivot = Vector2.one * .5f;
            mapStaticSupportSelection.rectTransform.localRotation = SelectedDiamond;
            mapStaticSupportSelection.gameObject.SetActive(false);
            var supportDetails = CreatePanel("Minimap support details", disasterMap, Vector2.up,
                new Vector2(-6, 0), new Vector2(274, 190));
            supportDetails.pivot = Vector2.one;
            supportDetails.GetComponent<Image>().raycastTarget = false;
            mapStaticSupportDetails = CreateLabel("Minimap support information", supportDetails, 6, 4, 262);
            mapStaticSupportDetails.supportRichText = false;
            mapStaticSupportDetails.raycastTarget = false;
            PositionTop(mapStaticSupportDetails.rectTransform, 6, 4, 262, 42);
            mapStaticSupportSpecialization = CreateLabel("Minimap support specialization", supportDetails, 6, 49, 262);
            mapStaticSupportSpecialization.supportRichText = false;
            mapStaticSupportSpecialization.raycastTarget = false;
            PositionTop(mapStaticSupportSpecialization.rectTransform, 6, 49, 262, 107);
            mapStaticSupportFinale = CreateHudButton(supportDetails, "Minimap support finale", 158,
                out mapStaticSupportFinaleLabel, 6, 262);
            mapStaticSupportFinale.onClick.AddListener(() =>
                pendingStaticSupportFinale = pendingStaticSupportFinale.HasValue ? null : selectedStaticSupport);
            supportDetails.gameObject.SetActive(false);

            var trigger = disasterMap.gameObject.AddComponent<EventTrigger>();
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(data =>
            {
                if (data is PointerEventData pointer)
                    HandleMinimapClick(pointer.position, pointer.pressEventCamera, pointer.button, Application.isFocused);
            });
            trigger.triggers.Add(click);

            mapTitle = CreateLabel("Minimap caption", disasterMap, 6, -MinimapCaptionRise, 168);
            mapTitle.fontSize = 11;
            mapTitle.raycastTarget = false;
            mapTitleKorean = UiText.IsKorean;
            mapTitle.text = UiText.Get("MinimapTitle");
            mapDistrict = CreateBarPart("Regional Weather Extent", disasterMap, new Color(.65f, .12f, .07f, .28f));
            AddMapOutline(mapDistrict, new Color(1f, .33f, .24f), 2);
            mapCameraArea = CreateBarPart("Minimap camera extent", disasterMap, new Color(.95f, .95f, .89f, .06f));
            AddMapOutline(mapCameraArea, new Color(.95f, .95f, .89f, .78f), 1);
            mapCameraDot = CreateBarPart("Minimap camera center", disasterMap, new Color(.96f, .96f, .9f));
            for (int i = 0; i < mapSquad.Length; i++)
            {
                mapSquad[i] = CreateBarPart("Minimap friendly " + (i + 1), disasterMap, MapFriendlyColor).GetComponent<Image>();
                var outline = mapSquad[i].gameObject.AddComponent<Outline>();
                outline.effectColor = ColorVisionPalette.Outline;
                outline.effectDistance = new Vector2(1, -1);
                outline.enabled = false;
                mapSquadOutline[i] = outline;
                var bar = CreateBarPart("Active friendly vertical bar", mapSquad[i].rectTransform, MapActiveColor);
                SetMapMarker(bar, Vector2.one * .5f, new Vector2(2, MinimapEmphasizedMemberSize));
                bar.gameObject.SetActive(false);
                mapSquadCross[i] = bar.GetComponent<Image>();
            }
            for (int i = 0; i < mapHazards.Length; i++)
                mapHazards[i] = CreateBarPart("Tornado " + (i + 1), disasterMap, new Color(1f, .65f, .26f));
            mapEvacuation = CreateBarPart("Rescue ship marker", disasterMap, new Color(.33f, .94f, .53f));
            disasterMap.gameObject.SetActive(false);
            if (command.HasMapSettlement)
            {
                CreateSideObjectiveHud();
                CreateMapNotes(canvas);
            }
        }

        private static void CreateMapTerrain(RectTransform terrain, Map01Layout layout)
        {
            var bounds = layout.Bounds;
            Vector2 Normalized(Vector2 point) => new(Mathf.InverseLerp(bounds.xMin, bounds.xMax, point.x),
                Mathf.InverseLerp(bounds.yMin, bounds.yMax, point.y));
            void Line(string name, Vector2 from, Vector2 to, float worldWidth, Color color)
            {
                var a = Normalized(from);
                var b = Normalized(to);
                var direction = b - a;
                if (direction.sqrMagnitude <= 0) return;
                var part = CreateBarPart(name, terrain, color);
                part.anchorMin = part.anchorMax = (a + b) * .5f;
                // The map stays square, so a normalized width and length share the same scale.
                var length = direction.magnitude;
                part.anchorMin -= new Vector2(length * .5f, worldWidth / bounds.height * .5f);
                part.anchorMax += new Vector2(length * .5f, worldWidth / bounds.height * .5f);
                part.offsetMin = part.offsetMax = Vector2.zero;
                part.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            }
            void Polyline(string name, Vector2[] path, float width, Color color)
            {
                for (int i = 1; i < path.Length; i++) Line(name, path[i - 1], path[i], width, color);
            }

            foreach (var zone in layout.terrainZones)
            {
                if (zone.floor != 1 || !bounds.Overlaps(zone.bounds)) continue;
                var color = zone.walkable ? new Color(.43f, .49f, .41f, .3f) : new Color(.56f, .53f, .43f, .68f);
                SetMapRect(CreateBarPart("Authored terrain", terrain, color),
                    Normalized(zone.bounds.min), Normalized(zone.bounds.max));
            }

            var water = new Color(.16f, .48f, .63f);
            Polyline("Main river", layout.mainRiver, Map01Layout.MainRiverWidth, water);
            Polyline("River branch", layout.riverBranch, Map01Layout.BranchRiverWidth, water);

            var road = new Color(.61f, .62f, .51f);
            if (layout.outerBridges.Length >= 2)
            {
                float edge = Map01Layout.Width * .5f - layout.ringRoadInset;
                var west = layout.outerBridges[0];
                var south = layout.outerBridges[1];
                Polyline("Outer ring road", new[] { west.to, new Vector2(-edge, edge), new Vector2(edge, edge),
                    new Vector2(edge, -edge), south.to }, 24, road);
                Polyline("Outer ring road", new[] { south.from, new Vector2(-edge, -edge), west.from }, 24, road);
            }
            foreach (var crossing in layout.internalBridges) Line("Bridge", crossing.from, crossing.to, Map01Layout.BridgeWidth, road);
            foreach (var crossing in layout.outerBridges) Line("Bridge", crossing.from, crossing.to, Map01Layout.BridgeWidth, road);
            foreach (var region in layout.regions)
                SetMapMarker(CreateBarPart("Region " + region.id, terrain, new Color(.75f, .73f, .55f, .86f)),
                    Normalized(region.center), 4);
        }

        private static void AddMapOutline(RectTransform parent, Color color, float width)
        {
            for (int i = 0; i < 4; i++)
            {
                var edge = CreateBarPart("Outline", parent, color);
                bool horizontal = i < 2;
                float side = i % 2;
                edge.anchorMin = horizontal ? new Vector2(0, side) : new Vector2(side, 0);
                edge.anchorMax = horizontal ? new Vector2(1, side) : new Vector2(side, 1);
                edge.pivot = Vector2.one * .5f;
                edge.anchoredPosition = Vector2.zero;
                edge.sizeDelta = horizontal ? new Vector2(0, width) : new Vector2(width, 0);
            }
        }

        private static void SetMapRect(RectTransform transform, Vector2 min, Vector2 max)
        {
            transform.anchorMin = min;
            transform.anchorMax = max;
            transform.offsetMin = transform.offsetMax = Vector2.zero;
        }

        private static void SetMapMarker(RectTransform marker, Vector2 normalized, float size)
        {
            SetMapMarker(marker, normalized, Vector2.one * size);
        }

        private static void SetMapMarker(RectTransform marker, Vector2 normalized, Vector2 size)
        {
            if (marker.anchorMin == normalized && marker.anchorMax == normalized && marker.sizeDelta == size) return;
            SetMapRect(marker, normalized, normalized);
            marker.sizeDelta = size;
        }

        internal static Vector2 MapCoordinates(Rect map, Vector2 position) =>
            Vector2.one * MapInset +
            new Vector2(Mathf.InverseLerp(map.xMin, map.xMax, position.x),
                Mathf.InverseLerp(map.yMin, map.yMax, position.y)) * (1f - 2f * MapInset);

        internal static bool TryMinimapWorldPoint(Rect map, Rect panel, Vector2 point, out Vector2 world)
        {
            world = default;
            if (!panel.Contains(point)) return false;
            var min = panel.min + panel.size * MapInset;
            var size = panel.size * (1f - 2f * MapInset);
            var uv = new Vector2((point.x - min.x) / size.x, (point.y - min.y) / size.y);
            if (uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) return false;
            world = map.min + Vector2.Scale(map.size, uv);
            return true;
        }

        internal static float MinimapSize(float canvasWidth) => Mathf.Clamp(canvasWidth * .5f - 284f, 96f, MinimapMaximumSize);

        private Camera MinimapEventCamera =>
            mapCanvas == null || mapCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mapCanvas.worldCamera;

        internal bool PointerOverMinimap(Vector2 screen) => disasterMap != null && disasterMap.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(disasterMap, screen, MinimapEventCamera);

        internal bool HandleMinimapClick(Vector2 screen, Camera eventCamera, PointerEventData.InputButton button, bool focused)
        {
            if (!focused) return false;
            if (MapNotesOpen) return button == PointerEventData.InputButton.Left && TryPickMapNotePoint(screen, eventCamera);
            if (button == PointerEventData.InputButton.Left) return TryPanMinimap(screen, eventCamera);
            if (button != PointerEventData.InputButton.Right || !TryMinimapClickPoint(screen, eventCamera, out var world))
                return false;

            if (selectedStaticSupport is System.Guid marker && command.Display.Shows(HudDisplay.MapFacilities))
            {
                var encounter = command.ActiveEncounter;
                double now = Time.timeAsDouble;
                if (encounter?.IsStaticSupportOnDisplayedMap(marker, now) == true)
                {
                    bool endOnArrival = pendingStaticSupportFinale == marker;
                    if (encounter.TryMoveStaticSupport(marker, world, now, endOnArrival)) pendingStaticSupportFinale = null;
                }
                else selectedStaticSupport = pendingStaticSupportFinale = null;
                return true;
            }

            return input.TryIssueMinimapMove(world, input.QueueModifierHeld);
        }

        private void SelectStaticSupportOnMap(Vector2 point)
        {
            if (!command.Display.Shows(HudDisplay.MapFacilities)) return;
            var encounter = command.ActiveEncounter;
            var bounds = command.MinimapLayout.Bounds;
            var normalized = MapCoordinates(bounds, point);
            encounter.ReadStaticSupportDetails(mapStaticSupportEntries, Time.timeAsDouble, displayedSurfaceOnly: true);
            float distance = 7 * 7;
            selectedStaticSupport = pendingStaticSupportFinale = null;
            foreach (var entry in mapStaticSupportEntries)
            {
                var offset = MapCoordinates(bounds, MapRoute.Flat(entry.Position)) - normalized;
                float squared = Vector2.Scale(offset, disasterMap.rect.size).sqrMagnitude;
                if (squared >= distance) continue;
                selectedStaticSupport = entry.Id;
                distance = squared;
            }
            RefreshStaticSupportSelection(bounds, encounter);
        }

        private void RefreshStaticSupportSelection(Rect bounds, Encounter encounter)
        {
            if (command.Display.Shows(HudDisplay.MapFacilities) && selectedStaticSupport is System.Guid id)
            {
                encounter.ReadStaticSupportDetails(mapStaticSupportEntries, Time.timeAsDouble, displayedSurfaceOnly: true);
                foreach (var entry in mapStaticSupportEntries)
                {
                    if (entry.Id != id) continue;
                    bool showFrame = command.Display.UsesColorVisionCues;
                    var rect = mapStaticSupportSelection.rectTransform;
                    var rotation = showFrame ? Quaternion.identity : SelectedDiamond;
                    if (rect.localRotation != rotation) rect.localRotation = rotation;
                    mapStaticSupportSelection.ShowFrame = showFrame;
                    SetMapMarker(rect, MapCoordinates(bounds, MapRoute.Flat(entry.Position)), showFrame ? 10 : 8);
                    mapStaticSupportSelection.gameObject.SetActive(true);
                    mapStaticSupportDetails.text = UiText.Get("MinimapStaticSupportSelected",
                        entry.Owner.DeploymentMember?.Name ?? entry.Owner.name, entry.Radius,
                        System.Math.Ceiling(entry.Remaining), ClassSkills.StaticSupportRules.movementReference);
                    var marker = encounter.FindStaticSupport(entry.Id);
                    mapStaticSupportSpecialization.text = StaticSupportSpecializationDetails(
                        entry.Owner.Progression.SkillRank(GrowthSkill.R), marker);
                    bool canFinish = encounter.CanEndStaticSupportOnArrival(id, Time.timeAsDouble);
                    mapStaticSupportFinale.gameObject.SetActive(canFinish);
                    mapStaticSupportFinaleLabel.text = UiText.Get(pendingStaticSupportFinale == id
                        ? "StaticSupportFinaleChoosePoint" : "StaticSupportSpecialization4");
                    mapStaticSupportDetails.transform.parent.gameObject.SetActive(true);
                    return;
                }
                selectedStaticSupport = null;
            }
            pendingStaticSupportFinale = null;
            mapStaticSupportSelection.gameObject.SetActive(false);
            mapStaticSupportDetails.transform.parent.gameObject.SetActive(false);
        }

        private static string StaticSupportSpecializationDetails(int rank, InstalledStructure marker)
        {
            var rules = ClassSkills.StaticSupportRules;
            var lines = new string[rules.specializations.Length + 2];
            lines[0] = UiText.Get("StaticSupportDurability", marker?.Health ?? 0, marker?.MaximumHealth ?? 0,
                rules.defenseReference, rules.criticalDefenseReference);
            lines[1] = UiText.Get(rules.machineRepairReference ? "StaticSupportContactRepair" : "StaticSupportDurabilityUnavailable");
            string locked = UiText.Get("EncyclopediaLocked");
            string unavailable = UiText.Get("TankSpecializationUnlinked");
            for (int index = 0; index < rules.specializations.Length; index++)
            {
                string name = UiText.IsKorean ? rules.specializations[index] : UiText.Get($"StaticSupportSpecialization{index + 1}");
                string state = rank <= index ? locked : index == GrowthInvestment.Limit - 1
                    ? UiText.Get("StaticSupportFinaleAvailable") : unavailable;
                lines[index + 2] = UiText.Get("StaticSupportSpecializationRow", index + 1, name, state);
            }
            return string.Join("\n", lines);
        }

        internal bool TryPanMinimap(Vector2 screen, Camera eventCamera)
        {
            if (MapNotesOpen || !TryMinimapClickPoint(screen, eventCamera, out var world)) return false;
            SelectStaticSupportOnMap(world);
            cameraController.FocusMapPoint(new Vector3(world.x, 0f, world.y));
            return true;
        }

        private bool TryMinimapClickPoint(Vector2 screen, Camera eventCamera, out Vector2 world)
        {
            world = default;
            return PointerOverMinimap(screen) && command.AcceptsWorldInput &&
                command.GetComponent<FormationPanel>()?.BlocksWorldInput != true && !LiveGrowthPlanOpen &&
                EventSystem.current?.currentSelectedGameObject?.GetComponentInParent<InputField>() == null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(disasterMap, screen, eventCamera, out var point) &&
                TryMinimapWorldPoint(command.MinimapLayout.Bounds, disasterMap.rect, point, out world);
        }

        private void RefreshRegionalWeather()
        {
            if (regionalAlert == null) return;
            var encounter = command.ActiveEncounter;
            var runtime = encounter?.RegionalWeather;
            var weather = encounter?.Weather;
            if (runtime == null || weather == null || !encounter.RegionalWeatherVisible)
            {
                HideRegionalWeatherHud();
                return;
            }
            var warning = weather.Warning;
            bool preparing = warning.RegionId != null;
            var shown = preparing ? warning : weather.Active;
            bool found = runtime.TryBounds(shown.RegionId, out var bounds);
            if (!WeatherCycle.IsRegional(shown.Kind) || !found)
            {
                HideRegionalWeatherHud();
                return;
            }
            var stamp = (UiText.IsKorean, warning.Kind, warning.Level, warning.RegionId, (int)System.Math.Ceiling(warning.Remaining));
            SetRegionalAlertVisible(preparing);
            if (preparing && shownRegionalWarning != stamp)
            {
                shownRegionalWarning = stamp;
                regionalAlert.text = UiText.Get("WeatherRegionalWarning",
                    WeatherDisplayName(warning, stamp.Item1), stamp.Item5);
            }

            if (disasterMap == null) return;
            bool showWeatherMap = command.Display.Shows(HudDisplay.MapWeather);
            mapDistrict.gameObject.SetActive(showWeatherMap);
            Rect map = runtime.MapBounds;
            SetMapRect(mapDistrict, MapCoordinates(map, bounds.min), MapCoordinates(map, bounds.max));

            for (int i = 0; i < mapHazards.Length; i++)
            {
                bool track = showWeatherMap && !preparing && i < runtime.ActiveCount;
                mapHazards[i].gameObject.SetActive(track);
                if (track) SetMapMarker(mapHazards[i], MapCoordinates(map, runtime.Positions[i]), 5);
            }
        }

        private void SetRegionalAlertVisible(bool visible)
        {
            if (regionalAlert.gameObject.activeSelf == visible) return;
            regionalAlert.gameObject.SetActive(visible);
            RefreshRadioLayout();
        }

        private void HideRegionalWeatherHud()
        {
            SetRegionalAlertVisible(false);
            if (disasterMap == null) return;
            mapDistrict.gameObject.SetActive(false);
            foreach (var hazard in mapHazards) hazard.gameObject.SetActive(false);
        }

        private void RefreshMinimap()
        {
            if (disasterMap == null) return;
            var encounter = command.ActiveEncounter;
            bool visible = encounter != null && !encounter.MatchEnded && command.Display.Shows(HudDisplay.Minimap);
            disasterMap.gameObject.SetActive(visible);
            if (!visible || !command.AcceptsWorldInput) CloseMapNotes();
            if (!visible) return;
            RefreshMapNoteMarks();

            var bounds = command.MinimapLayout.Bounds;
            var shade = encounter.ReadExplorationShade();
            if (mapSight.texture != shade) mapSight.texture = shade;
            var layered = encounter.LayeredExplorationShade;
            if (mapLayeredSight.texture != layered || mapLayeredSight.gameObject.activeSelf != (layered != null))
            {
                mapLayeredSight.texture = layered;
                mapLayeredSight.gameObject.SetActive(layered != null);
                if (layered != null)
                {
                    var area = encounter.LayeredExplorationShadeBounds;
                    SetMapRect(mapLayeredSight.rectTransform,
                        (area.min - bounds.min) / bounds.size, (area.max - bounds.min) / bounds.size);
                }
            }
            double now = Time.timeAsDouble;
            bool showSupplies = command.Display.Shows(HudDisplay.MapSupplies);
            bool showSurveyAreas = command.Display.Shows(HudDisplay.MapSurveyAreas);
            bool showFacilities = command.Display.Shows(HudDisplay.MapFacilities);
            mapSupplyScan.gameObject.SetActive(showSupplies);
            mapSurvey.gameObject.SetActive(showSurveyAreas);
            mapSurveyFacilities.gameObject.SetActive(showFacilities);
            mapSupportFacilities.gameObject.SetActive(showFacilities);
            mapStaticSupport.gameObject.SetActive(showFacilities);
            bool colorCues = command.Display.UsesColorVisionCues;
            mapSupplyScan.OutlineMarker = colorCues;
            mapStaticSupport.OutlineMarker = colorCues;
            mapSupportFacilities.ShowKindGlyphs = colorCues;
            if (showSupplies) mapSupplyScan.Show(bounds, encounter, now);
            if (showSurveyAreas) mapSurvey.Show(bounds, encounter.ActiveRadioSurveys(now));
            if (showFacilities)
            {
                mapSurveyFacilities.Show(bounds, encounter, now);
                mapSupportFacilities.Show(bounds, encounter, now);
                mapStaticSupport.Show(bounds, encounter, now);
            }
            mapCreatures.DisplayMode = command.Display.ColorVision;
            mapCreatures.Show(bounds, encounter, now);
            mapSurveySignals.Show(bounds, encounter, now);
            mapAbyssWorms.Show(bounds, encounter, now);
            RefreshStaticSupportSelection(bounds, encounter);
            var canvas = (RectTransform)disasterMap.parent;
            float size = MinimapSize(canvas.rect.width);
            if (disasterMap.sizeDelta.x != size)
            {
                disasterMap.sizeDelta = Vector2.one * size;
                mapTitle.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size - 12);
            }
            if (mapTitleKorean != UiText.IsKorean)
            {
                mapTitleKorean = UiText.IsKorean;
                mapTitle.text = UiText.Get("MinimapTitle");
            }

            var members = command.SquadMembers;
            bool showSquad = command.Display.Shows(HudDisplay.MapSquad);
            var palette = ColorVisionPalette.For(command.Display.ColorVision);
            bool emphasize = colorCues || (command.Display.Emphasis & SelectionEmphasis.Minimap) != 0;
            var lead = command.ActiveSkillUnit;
            for (int i = 0; i < mapSquad.Length; i++)
            {
                var member = i < members.Count ? members[i] : null;
                bool show = showSquad && member != null && member.gameObject.activeInHierarchy && !member.HasExtracted &&
                    member.TryGetComponent<Combatant>(out var actor) && actor.Alive;
                var marker = mapSquad[i];
                marker.gameObject.SetActive(show);
                if (!show) continue;
                bool active = member == lead;
                bool selected = member.IsSelected;
                marker.color = colorCues ? (active || selected ? palette.Selected : palette.Friend)
                    : active ? MapActiveColor : selected ? MapSelectedColor : MapFriendlyColor;
                mapSquadOutline[i].enabled = colorCues;
                mapSquadCross[i].color = marker.color;
                bool cross = emphasize && active;
                mapSquadCross[i].gameObject.SetActive(cross);
                var rotation = emphasize && selected && !active ? SelectedDiamond : Quaternion.identity;
                if (marker.rectTransform.localRotation != rotation) marker.rectTransform.localRotation = rotation;
                var sizeDelta = cross ? new Vector2(MinimapEmphasizedMemberSize, 2) :
                    Vector2.one * (active ? MinimapActiveMemberSize : selected ? 4f : 3f);
                SetMapMarker(marker.rectTransform, MapCoordinates(bounds, MapRoute.Flat(member.transform.position)), sizeDelta);
            }

            var rescue = encounter.Evacuation?.VisibleSite;
            mapEvacuation.gameObject.SetActive(command.Display.Shows(HudDisplay.MapObjectives) && rescue.HasValue);
            if (mapEvacuation.gameObject.activeSelf)
                SetMapMarker(mapEvacuation, MapCoordinates(bounds, MapRoute.Flat(rescue.Value)), 8);
            RefreshMinimapCamera(bounds);
        }

        private void RefreshMinimapCamera(Rect bounds)
        {
            SetMapMarker(mapCameraDot, MapCoordinates(bounds, cameraController.Focus), 3);
            var camera = cameraController.ViewCamera;
            Rect extent = default;
            bool hasExtent = cameraController.Pitch >= 18f && TryCameraGroundExtent(camera, bounds, out extent);
            mapCameraArea.gameObject.SetActive(hasExtent);
            if (hasExtent)
                SetMapRect(mapCameraArea, MapCoordinates(bounds, extent.min), MapCoordinates(bounds, extent.max));
        }

        internal static bool TryCameraGroundExtent(Camera camera, Rect bounds, out Rect extent)
        {
            extent = default;
            var ground = new Plane(Vector3.up, Vector3.zero);
            Vector2 minimum = new(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 maximum = new(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < 4; i++)
            {
                var ray = camera.ViewportPointToRay(new Vector3(i % 2, i / 2, 0));
                if (!ground.Raycast(ray, out float distance) || distance > camera.farClipPlane) return false;
                var point = MapRoute.Flat(ray.GetPoint(distance));
                if (!float.IsFinite(point.x) || !float.IsFinite(point.y)) return false;
                minimum = Vector2.Min(minimum, point);
                maximum = Vector2.Max(maximum, point);
            }
            minimum = Vector2.Max(minimum, bounds.min);
            maximum = Vector2.Min(maximum, bounds.max);
            if (minimum.x >= maximum.x || minimum.y >= maximum.y) return false;
            extent = Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
            return true;
        }


        internal static string WeatherRegionName(string id, bool korean)
        {
            string key = id switch
            {
                "forward-base" => "WeatherRegionForwardBase",
                "military" => "WeatherRegionMilitary",
                "research" => "WeatherRegionResearch",
                "port" => "WeatherRegionPort",
                "forest-checkpoint" => "WeatherRegionForest",
                "city-hospital" => "WeatherRegionHospital",
                "industry-logistics" => "WeatherRegionIndustry",
                _ => null
            };
            return key == null ? id : UiText.Format(key, korean);
        }
    }

    internal sealed class SupplyScanMapGraphic : MinimapPointGraphic
    {
        protected override void ReadPoints(Encounter encounter, List<Vector3> points, double now) =>
            encounter.ReadSupplyScanMarkers(points, now);
    }

    internal sealed class StaticSupportMapGraphic : MinimapPointGraphic
    {
        protected override bool Square => OutlineMarker;

        protected override void ReadPoints(Encounter encounter, List<Vector3> points, double now) =>
            encounter.ReadStaticSupportMarkers(points, now);
    }

    internal sealed class SurveyFacilityMapGraphic : MinimapPointGraphic
    {
        protected override bool Square => true;

        protected override void ReadPoints(Encounter encounter, List<Vector3> points, double now) =>
            encounter.ReadSurveyFacilityMarkers(points, now);
    }

    internal sealed class SurveyConcealmentMapGraphic : MinimapPointGraphic
    {
        protected override void ReadPoints(Encounter encounter, List<Vector3> points, double now) =>
            encounter.ReadSurveyConcealmentMarkers(points, now);
    }

    internal sealed class AbyssWormMapGraphic : MinimapPointGraphic
    {
        protected override void ReadPoints(Encounter encounter, List<Vector3> points, double now) =>
            encounter.ReadAbyssWormMarkers(points, now);
    }

    internal sealed class VisibleCreatureMapGraphic : MinimapPointGraphic
    {
        private ColorVisionMode displayMode;
        protected override float HalfSize => Triangle ? 2f : 1.25f;
        protected override bool Triangle => displayMode != ColorVisionMode.Off;

        internal ColorVisionMode DisplayMode
        {
            get => displayMode;
            set
            {
                var tint = value == ColorVisionMode.Off ? new Color(1f, .29f, .28f) : ColorVisionPalette.For(value).Enemy;
                if (displayMode == value && color == tint) return;
                displayMode = value;
                color = tint;
                SetVerticesDirty();
            }
        }

        protected override void ReadPoints(Encounter encounter, List<Vector3> points, double now) =>
            encounter.ReadVisibleCreatureMinimapPoints(points);
    }

    internal abstract class MinimapPointGraphic : MaskableGraphic
    {
        private List<Vector3> markers = new(), buffer = new();
        private Rect bounds;
        private bool outlineMarker;

        internal int MarkerCount => markers.Count;
        internal bool OutlineMarker
        {
            get => outlineMarker;
            set
            {
                if (outlineMarker == value) return;
                outlineMarker = value;
                SetVerticesDirty();
            }
        }

        protected virtual bool Square => false;
        protected virtual bool Triangle => false;
        protected virtual float HalfSize => Square ? 2.5f : 2f;
        protected abstract void ReadPoints(Encounter encounter, List<Vector3> points, double now);

        internal void Show(Rect mapBounds, Encounter encounter, double now)
        {
            ReadPoints(encounter, buffer, now);
            if (bounds == mapBounds && SameMarkers()) return;
            bounds = mapBounds;
            (markers, buffer) = (buffer, markers);
            SetVerticesDirty();
        }

        private bool SameMarkers()
        {
            if (markers.Count != buffer.Count) return false;
            for (int i = 0; i < markers.Count; i++)
                if (markers[i] != buffer[i]) return false;
            return true;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (markers.Count == 0) return;
            var rect = rectTransform.rect;
            var scale = new Vector2(rect.width / bounds.width, rect.height / bounds.height);
            float halfSize = HalfSize;
            Vector2 top = Square ? new Vector2(-1, 1) : Vector2.up;
            Vector2 right = Square ? Vector2.one : Vector2.right;
            foreach (var point in markers)
            {
                var center = rect.min + Vector2.Scale(MapRoute.Flat(point) - bounds.min, scale);
                if (Triangle)
                {
                    AddTriangle(mesh, center, halfSize + 1, ColorVisionPalette.Outline);
                    AddTriangle(mesh, center, halfSize, color);
                    continue;
                }

                if (OutlineMarker)
                    AddMarkerQuad(mesh, center, top, right, halfSize + 1, ColorVisionPalette.Outline);
                AddMarkerQuad(mesh, center, top, right, halfSize, color);
            }
        }

        internal static void AddMarkerQuad(VertexHelper mesh, Vector2 center, Vector2 top, Vector2 right,
            float halfSize, Color32 tint)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(center + top * halfSize, tint, Vector2.zero);
            mesh.AddVert(center + right * halfSize, tint, Vector2.zero);
            mesh.AddVert(center - top * halfSize, tint, Vector2.zero);
            mesh.AddVert(center - right * halfSize, tint, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index + 2, index + 3, index);
        }

        private static void AddTriangle(VertexHelper mesh, Vector2 center, float halfSize, Color tint)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(center + new Vector2(0, halfSize), tint, Vector2.zero);
            mesh.AddVert(center + new Vector2(halfSize, -halfSize), tint, Vector2.zero);
            mesh.AddVert(center + new Vector2(-halfSize, -halfSize), tint, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
        }
    }

    internal sealed class StaticSupportSelectionGraphic : Image
    {
        private bool showFrame;
        internal bool ShowFrame
        {
            get => showFrame;
            set
            {
                if (showFrame == value) return;
                showFrame = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if (!showFrame)
            {
                base.OnPopulateMesh(mesh);
                return;
            }

            mesh.Clear();
            Rect outer = rectTransform.rect;
            var inner = Rect.MinMaxRect(outer.xMin + 1, outer.yMin + 1, outer.xMax - 1, outer.yMax - 1);
            AddCorners(mesh, outer);
            AddCorners(mesh, inner);
            for (int edge = 0; edge < 4; edge++)
            {
                int next = (edge + 1) % 4;
                mesh.AddTriangle(edge, next, next + 4);
                mesh.AddTriangle(next + 4, edge + 4, edge);
            }
        }

        private static void AddCorners(VertexHelper mesh, Rect rect)
        {
            mesh.AddVert(new Vector2(rect.xMin, rect.yMax), Color.white, Vector2.zero);
            mesh.AddVert(rect.max, Color.white, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, rect.yMin), Color.white, Vector2.zero);
            mesh.AddVert(rect.min, Color.white, Vector2.zero);
        }
    }

    internal sealed class SupportFacilityMapGraphic : MaskableGraphic
    {
        private static readonly Vector2 UpperLeft = new(-1, 1), UpperRight = Vector2.one;
        private List<Encounter.SupportFacilityMarker> markers = new(), buffer = new();
        private Rect bounds;
        private bool showKindGlyphs;
        internal IReadOnlyList<Encounter.SupportFacilityMarker> Markers => markers;

        internal bool ShowKindGlyphs
        {
            get => showKindGlyphs;
            set
            {
                if (showKindGlyphs == value) return;
                showKindGlyphs = value;
                SetVerticesDirty();
            }
        }

        internal void Show(Rect mapBounds, Encounter encounter, double now)
        {
            encounter.ReadSupportFacilityMarkers(buffer, now);
            if (bounds == mapBounds && SameMarkers()) return;
            bounds = mapBounds;
            (markers, buffer) = (buffer, markers);
            SetVerticesDirty();
        }

        private bool SameMarkers()
        {
            if (markers.Count != buffer.Count) return false;
            for (int i = 0; i < markers.Count; i++)
                if (markers[i].Id != buffer[i].Id || markers[i].Kind != buffer[i].Kind ||
                    markers[i].Point != buffer[i].Point) return false;
            return true;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (markers.Count == 0) return;
            var rect = rectTransform.rect;
            var scale = new Vector2(rect.width / bounds.width, rect.height / bounds.height);
            const float halfSize = 2.5f;
            foreach (var marker in markers)
            {
                var center = rect.min + Vector2.Scale(MapRoute.Flat(marker.Point) - bounds.min, scale);
                Color32 tint = marker.Kind switch
                {
                    InstallationKind.RestSite => new Color(.58f, .89f, .54f),
                    InstallationKind.FieldInfirmary => new Color(.97f, .55f, .54f),
                    InstallationKind.SupplyStorage => new Color(.98f, .82f, .41f),
                    InstallationKind.ReconRadar => new Color(.57f, .85f, 1f),
                    _ => new Color(.74f, .81f, 1f)
                };
                if (ShowKindGlyphs)
                    MinimapPointGraphic.AddMarkerQuad(mesh, center, UpperLeft, UpperRight, halfSize + 1,
                        ColorVisionPalette.Outline);
                MinimapPointGraphic.AddMarkerQuad(mesh, center, UpperLeft, UpperRight, halfSize, tint);
                if (ShowKindGlyphs) AddKindGlyph(mesh, center, marker.Kind);
            }
        }

        private static void AddKindGlyph(VertexHelper mesh, Vector2 center, InstallationKind kind)
        {
            // Each group of three bits is one row of the symbol, from top to bottom.
            int glyph = kind switch
            {
                InstallationKind.RestSite => 0b101_101_000,
                InstallationKind.FieldInfirmary => 0b010_111_010,
                InstallationKind.SupplyStorage => 0b111_101_111,
                InstallationKind.Light => 0b111_101_010,
                InstallationKind.Generator => 0b011_010_110,
                InstallationKind.Campfire => 0b010_110_111,
                InstallationKind.ReconRadar => 0b100_010_001,
                InstallationKind.TrainingTankSupport => 0b111_010_010,
                _ => 0
            };
            const float cellSize = 1.15f;
            for (int index = 0; index < 9; index++)
            {
                if ((glyph & (1 << (8 - index))) == 0) continue;
                var offset = new Vector2(index % 3 - 1, 1 - index / 3) * cellSize;
                MinimapPointGraphic.AddMarkerQuad(mesh, center + offset, UpperLeft, UpperRight, cellSize / 2,
                    ColorVisionPalette.Outline);
            }
        }
    }

    internal sealed class RadioSurveyMapGraphic : MaskableGraphic
    {
        private IReadOnlyList<FlareVision.RevealArea> areas;
        private Rect bounds;
        private int count;
        private System.Guid newest;

        internal void Show(Rect mapBounds, IReadOnlyList<FlareVision.RevealArea> active)
        {
            var newestId = active.Count == 0 ? System.Guid.Empty : active[active.Count - 1].Id;
            if (areas == active && bounds == mapBounds && count == active.Count && newest == newestId) return;
            areas = active;
            bounds = mapBounds;
            count = active.Count;
            newest = newestId;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (areas == null || areas.Count == 0) return;
            const int segments = 32;
            var rect = rectTransform.rect;
            var scale = new Vector2(rect.width / bounds.width, rect.height / bounds.height);
            foreach (var area in areas)
            {
                var center = rect.min + Vector2.Scale(MapRoute.Flat(area.Center) - bounds.min, scale);
                var outer = scale * area.Radius;
                var inner = outer - Vector2.one * 1.5f;
                int first = mesh.currentVertCount;
                for (int i = 0; i <= segments; i++)
                {
                    float angle = i * 2 * Mathf.PI / segments;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    mesh.AddVert(center + Vector2.Scale(direction, outer), color, Vector2.zero);
                    mesh.AddVert(center + Vector2.Scale(direction, inner), color, Vector2.zero);
                    if (i == 0) continue;
                    int index = first + (i - 1) * 2;
                    mesh.AddTriangle(index, index + 1, index + 2);
                    mesh.AddTriangle(index + 2, index + 1, index + 3);
                }
            }
        }
    }
}

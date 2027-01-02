using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public sealed partial class Encounter : MonoBehaviour
    {
        public CombatSettings Config { get; private set; }
        private MapEnvironmentTime environmentTime;
        internal WorldClock WorldTime => environmentTime?.World;
        internal WeatherCycle Weather => environmentTime?.Weather;
        private double windElapsed;
        private double WindClock => Evacuation?.Elapsed ?? windElapsed;
        internal WindState? Wind => environmentTime?.WindAt(WindClock);
        internal double? WindSecondsUntilChange
        {
            get
            {
                if (environmentTime == null || MatchEnded) return null;
                double remaining = environmentTime.WindRemaining(WindClock);
                return Evacuation != null && remaining >= Evacuation.TimeUntilClose ? null : remaining;
            }
        }
        internal RegionalWeather RegionalWeather { get; private set; }
        internal bool RegionalWeatherVisible { get; private set; }
        private System.Action<WeatherCycle.WeatherEvent, double> applyRegionalDamage;
        internal bool PlayerCombatAtNight => WorldTime?.IsNight == true;
        private int matchSeed;
        internal bool CoreMatch { get; private set; }
        internal VisionSettings VisionSettings { get; private set; }
        internal InfectionSettings InfectionSettings { get; private set; }
        private SquadVision squadVision;
        private readonly HashSet<Combatant> spottedEnemies = new();
        private float nextMarkerScan;
        internal WaveSession WaveDemo { get; private set; }
        private readonly List<SupplyCrate> supplyCrates = new();
        private readonly SupplyMarkers.Layout supplyMarkerLayout = new();
        internal IReadOnlyList<SupplyCrate> SupplyCrates => supplyCrates;
        internal int SupplyMarkerRemovalRevision { get; private set; }

        internal bool StartWaveDemo(WaveSettings settings, SurvivalSettings survival = null, bool useDemoTime = false)
        {
            if (WaveDemo != null || settings == null || !settings.IsValid) return false;
            float finalSeconds = survival == null ? 0 : useDemoTime ? survival.demoFinalAfterSeconds : survival.finalAfterSeconds;
            if (survival != null && !survival.IsValid(finalSeconds)) return false;
            bool fullSurvival = survival != null && !useDemoTime;
            if (fullSurvival && (!float.IsFinite(survival.regularIntervalSeconds) ||
                survival.regularIntervalSeconds <= 0 || survival.miniBossHealth <= 0))
                return false;
            WaveDemo = new WaveSession(this, settings, Time.timeAsDouble, survival, finalSeconds, fullSurvival);
            return true;
        }

        private void Update()
        {
            if (MatchEnded || Time.timeScale <= 0) return;
            double step = Evacuation?.Advance(Time.deltaTime) ?? Time.deltaTime;
            AnnounceRescueArrival();
            double now = Time.timeAsDouble - (Time.deltaTime - step);
            WaveDemo?.Update(now);
            if (WaveDemo?.Status.Phase == WavePhase.Cleared)
            {
                HideRegionalWeather();
                SurvivalWaves?.Stop();
                Roaming?.Stop();
                Weather?.EndMatch();
            }
            if (Farming != null && WaveDemo?.Status.Phase != WavePhase.Cleared) AdvanceFarm(now - farmStarted);
            if (CoreMatch && step > 0 && WaveDemo?.Status.Phase != WavePhase.Cleared)
            {
                windElapsed += step;
                AdvanceEnvironment(step);
                if (!MatchEnded)
                {
                    AdvanceCorpseCooldowns(now);
                    AdvanceStaticSupportMovement(now, step);
                    AdvanceStaticSupport(now);
                    AdvanceCreatureLinks(now);
                    AdvanceTimedCreatureAreas(now);
                    AdvancePyroBurns(now);
                    AdvancePlacementMarkerOverlaps();
                    AdvanceSupplySharing(now);
                    AdvanceManaPractice(step);
                    AdvanceTerrainContamination(step);
                    AdvanceInstallations(now, (float)step);
                    AdvanceNeutralCreatures((float)step);
                }
            }
            ResolveMapEvacuation();
        }

        private void AdvanceEnvironment(double delta)
        {
            if (WorldTime == null) return;
            if (!squad.Exists(IsActiveOriginalMember) && !WaitingForTemporaryRescue)
            {
                HideRegionalWeather();
                wyvernExposureStates.Clear();
                SurvivalWaves?.Stop();
                Roaming?.Stop();
                Weather?.EndMatch();
                return;
            }

            bool wasNight = WorldTime.IsNight;
            WorldTime.Advance(delta);
            if (wasNight != WorldTime.IsNight) nextMarkerScan = 0;
            RegionalWeatherVisible = true;
            RearmSilenceBeforePopulationGrowth();
            AdvanceSurvivalWaves(delta);
            AdvanceRoaming(delta);
            ObserveSilenceEvent();
            wyvernWeatherContacts.Clear();
            AdvanceWeather(delta);
            AdvanceWyvernEnvironment(delta);

            static bool IsActiveOriginalMember(SquadUnit unit) => unit != null && unit.isActiveAndEnabled &&
                !unit.HasExtracted && unit.TryGetComponent<Combatant>(out var actor) && actor.Alive;
        }

        private void HideRegionalWeather()
        {
            if (!RegionalWeatherVisible) return;
            RegionalWeatherVisible = false;
            RegionalWeather?.Sample(default, 0);
        }

        private double weatherClockAnchor;

        private void AdvanceWeather(double delta)
        {
            if (Weather == null) return;
            var previous = Weather.ActiveKind;
            float previousMovement = Weather.Movement;
            var exposure = Weather.Advance(delta, applyRegionalDamage);
            weatherClockAnchor = Time.timeAsDouble - System.Math.Max(0, Time.deltaTime - delta);
            SyncRegionalWeather();
            RefreshWeather(previous, previousMovement);
            if (exposure.HealthLoss <= 0 && exposure.EnergyLoss <= 0) return;
            foreach (var unit in squad)
                if (unit != null && !unit.HasExtracted && unit.TryGetComponent<Combatant>(out var actor) && actor.Alive)
                    actor.ApplyWeatherExposure(exposure.HealthLoss, exposure.EnergyLoss);
        }

        internal bool RestoreWeather(WeatherState snapshot)
        {
            if (Weather == null) return false;
            var previous = Weather.ActiveKind;
            float previousMovement = Weather.Movement;
            float previousSight = Weather.Sight;
            if (!Weather.TryRestore(snapshot)) return false;
            weatherClockAnchor = Time.timeAsDouble;
            SyncRegionalWeather();
            if (previousSight != Weather.Sight) InvalidateCarriedSight();
            RefreshWeather(previous, previousMovement);
            return true;
        }

        private void SyncRegionalWeather()
        {
            if (RegionalWeather == null) return;
            var weather = Weather.Active;
            RegionalWeather.Sample(weather, weather.Age);
        }

        private void ApplyRegionalDamage(WeatherCycle.WeatherEvent weather, double seconds)
        {
            if (!RegionalWeather.TryBounds(weather.RegionId, out var bounds)) return;
            if (weather.Kind == WeatherKind.Earthquake)
            {
                double amount = RegionalWeather.EarthquakeDamage(weather.Level, seconds);
                for (int i = installations.Count - 1; i >= 0; i--)
                {
                    var installation = installations[i];
                    Vector3 point = installation.transform.position;
                    if (bounds.Contains(new Vector2(point.x, point.z))) installation.Damage(amount);
                }
                return;
            }

            double remaining = seconds;
            while (remaining > .0000001)
            {
                double step = RegionalWeather.SampleStep(remaining);
                RegionalWeather.Sample(weather, weather.Age - remaining + step * .5);
                foreach (var actor in Actors)
                {
                    if (actor == null || !actor.Alive) continue;
                    Vector3 point = actor.transform.position;
                    double amount = RegionalWeather.ContactDamage(new Vector2(point.x, point.z), bounds, step);
                    if (amount > 0)
                    {
                        if (weather.Kind == WeatherKind.Tornado && actor.InstallationOwner != null)
                            wyvernWeatherContacts.Add(actor.InstallationOwner);
                        actor.ReceiveTornadoDamage(amount);
                    }
                }
                if (weather.Kind == WeatherKind.Tornado)
                    NotifyGroundSupplyArea(point => RegionalWeather.ContactDamage(MapRoute.Flat(point), bounds, step));
                remaining -= step;
            }
        }

        private void RefreshWeather(WeatherKind previous, float previousMovement)
        {
            if (previous != Weather.ActiveKind) InvalidateCarriedSight();
            if (previousMovement == Weather.Movement) return;
            foreach (var actor in squadCombatants)
                if (actor != null && actor.CanReceiveMatchEffects)
                    actor.RefreshWeatherMovement();
        }

        internal ExtractionProgress ReadBoarding(Vector3 center, SurvivalSettings settings)
        {
            int living = 0;
            int boarded = 0;
            foreach (var unit in squad)
            {
                if (unit == null || !unit.isActiveAndEnabled ||
                    !unit.TryGetComponent<Combatant>(out var actor) || !actor.Alive) continue;
                living++;
                if (ExtractionProgress.IsInside(unit.transform.position, center, settings.boardingRadius))
                    boarded++;
            }
            return new ExtractionProgress(living, boarded, settings);
        }

        internal void StopAfterBoarding(Vector3 center, SurvivalSettings settings)
        {
            foreach (var unit in squad)
                if (unit != null && unit.TryGetComponent<Combatant>(out var member) && member.Alive &&
                    ExtractionProgress.IsInside(unit.transform.position, center, settings.boardingRadius))
                    unit.HasExtracted = true;

            foreach (var actor in Actors)
                if (actor != null && actor.Alive) actor.SetOrder(Order.Stop);
        }

        public bool IsSpotted(Combatant enemy)
        {
            if (enemy == null || !enemy.Enemy || !enemy.Alive) return false;
            var point = enemy.transform.position;
            double now = Time.timeAsDouble;
            return reconRadar.Covers(point, now) || CanSquadSee(point);
        }

        internal void ReadVisibleCreatureMinimapPoints(List<Vector3> points)
        {
            points.Clear();
            foreach (var enemy in spottedEnemies)
            {
                // The dedicated worm layer supplies its single marker in both phases.
                if (enemy == null || !enemy.Alive || enemy.CreatureConcealed || enemy.IsAbyssWorm) continue;
                points.Add(enemy.CreatureMarkerPosition);
            }
            supportFloors?.CullMarkersAboveDisplayedFloor(points);
        }

        internal bool IsCreaturePresented(Combatant enemy) => IsCreaturePresented(enemy, Time.timeAsDouble);

        private bool IsCreaturePresented(Combatant enemy, double now, List<SquadVision.ObserverSight> observers = null)
        {
            if (enemy == null || enemy.CreatureConcealed || squadVision == null || !enemy.Enemy || !enemy.Alive ||
                (enemy.IsAbyssWorm && !enemy.isActiveAndEnabled)) return false;

            Vector3 point = enemy.CreatureMarkerPosition;
            if (enemy.IsBuriedAbyssWormAt(now))
                return FlareVision.Covers(point, now, RevealSource.InventoryIllumination);
            return CreatureLinkCovers(point) || reconRadar.Covers(point, now) || CanSquadSeeAt(point, now, observers);
        }

        internal FlareVision FlareVision => squadVision.Flares;
        internal bool CanSquadSee(Vector3 point) => CanSquadSeeAt(point, Time.timeAsDouble);

        private bool CanSquadSeeAt(Vector3 point, double now, List<SquadVision.ObserverSight> observers = null) =>
            InstallationLightCovers(point) || (observers != null
                ? squadVision.CanSeeDuringPresentation(point, now, observers)
                : squadVision.CanSee(point, now, PlayerCombatAtNight, Weather?.Sight ?? 0));

        // Supplies and neutral map objectives opt into continuous exploration visibility.
        internal bool CanExploreMapPoint(Vector3 point) =>
            CreatureLinkCovers(point) || CanExploreBaseMapPoint(point) || StaticSupportCoversExploration(point, Time.timeAsDouble);

        private bool CanExploreBaseMapPoint(Vector3 point) => ExplorationLightCovers(point, installations) ||
            squadVision.CanSee(point, Time.timeAsDouble, PlayerCombatAtNight, Weather?.Sight ?? 0, explorationClock: WorldTime);

        private readonly List<SquadVision.ObserverSight> creaturePresentationObservers = new();
        private readonly List<SquadVision.ObserverSight> explorationObservers = new();
        private readonly List<FlareVision.RevealArea> explorationReveals = new();
        private readonly List<InstalledStructure> explorationLights = new();

        private void SampleExploration(Rect bounds, int size, bool[] samples, Rect detail, Vector3[] detailPoints,
            bool[] detailSamples, double now)
        {
            squadVision.CopyObservers(explorationObservers, Weather?.Sight ?? 0, explorationClock: WorldTime);
            if (!MatchEnded)
            {
                foreach (var marker in staticSupport)
                    if (marker.ExpiresAt > now) explorationObservers.Add(marker.Sight);
                CopyCreatureLinkSight(explorationObservers);
                // Survey observers are only used to draw terrain; the existing item and creature paths are separate.
                foreach (var area in radioSurveys.Areas)
                    explorationObservers.Add(new SquadVision.ObserverSight(area.Center,
                        supportFloors?.FloorAt(area.Center) ?? 1, area.Radius));
            }
            explorationReveals.Clear();
            foreach (var area in FlareVision.Areas)
                if (FlareVision.IsActive(area, now)) explorationReveals.Add(area);
            explorationLights.Clear();
            foreach (var value in installations)
                if (value.Active && value.LightOn) explorationLights.Add(value);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var point = GroundExplorationSamplePoint(bounds, size, x, y);
                    samples[y * size + x] = detail.Contains(MapRoute.Flat(point)) || IsVisible(point);
                }

            if (detailPoints != null)
                for (int i = 0; i < detailPoints.Length; i++)
                    detailSamples[i] = IsVisible(detailPoints[i]);

            bool IsVisible(Vector3 point) =>
                Revealed(point) || squadVision.CanSeeExplorationSample(point, explorationObservers);

            bool Revealed(Vector3 point)
            {
                foreach (var area in explorationReveals)
                    if (area.Covers(point, now)) return true;
                return ExplorationLightCovers(point, explorationLights);
            }
        }

        internal static Vector3 GroundExplorationSamplePoint(Rect bounds, int size, int x, int y) =>
            new(bounds.xMin + (x + .5f) / size * bounds.width, 0, bounds.yMin + (y + .5f) / size * bounds.height);

        internal void AddTestFlare(Vector3 point)
        {
            squadVision.AddFlare(point, Time.timeAsDouble);
            nextMarkerScan = 0;
        }

        private void LateUpdate()
        {
            double now = Time.timeAsDouble;
            AdvanceAutoMedicine(now);
            AdvanceAutomaticRecoveryItems(now);
            AdvanceAutomaticFacilityRepair(now);
            ExpireMonsterDefeatFields(now);
            if (MatchEnded || squadVision == null || Time.time < nextMarkerScan) return;
            nextMarkerScan = Time.time + VisionSettings.scanInterval;
            RefreshCreaturePresentation(now);
        }

        internal void RefreshCreaturePresentation(double now)
        {
            FlareVision.RemoveExpired(now);
            reconRadar.RemoveExpired(now);
            spottedEnemies.Clear();
            squadVision.CopyObservers(creaturePresentationObservers, Weather?.Sight ?? 0, PlayerCombatAtNight);
            foreach (var actor in Actors)
            {
                bool presented = IsCreaturePresented(actor, now, creaturePresentationObservers);
                if (actor != null && actor.Enemy && actor.Alive && !actor.IsAbyssWorm)
                    actor.SetCreaturePresentationVisible(presented);
                if (!presented) continue;

                spottedEnemies.Add(actor);
                if (actor.Monster != null) encyclopedia?.DiscoverMonster(actor.Monster.Id);
            }
            encyclopedia?.Flush();
        }
        internal readonly List<Combatant> Actors = new();
        private readonly Stack<Combatant> pool = new(), airWavePool = new(), undergroundWavePool = new();
        private readonly List<SquadUnit> squad = new();
        private ExperienceSharing experienceSharing;
        private MatchGrowthPolicy matchGrowth;
        internal StaminaPolicy MatchStamina { get; private set; }
        private Material skin;
        private Camera view;
        private Material installationMaterial;
        private readonly TerrainCueBuffer terrainCues = new();

        internal void PresentCreatureTerrainCue(Combatant actor, TerrainCue cue, double now)
        {
            if (IsCreaturePresented(actor))
                terrainCues.TryPlay(actor.WorldEntityId, cue, actor.transform.position, now);
        }

        internal string PresentedMonsterMana(Combatant actor)
        {
            if (actor == null || !actor.Enemy || actor.CreatureConcealed || !spottedEnemies.Contains(actor)) return null;
            var mana = actor.MonsterManaStatus;
            return mana.Maximum > 0 ? UiText.Get("DisplayCreatureMana", mana.Current, mana.Maximum) : null;
        }

        internal string PresentedCreatureDisruption(Combatant actor, double now)
        {
            if (actor == null || !actor.Enemy || actor.CreatureConcealed || !spottedEnemies.Contains(actor)) return null;
            var status = actor.CreatureDisruptionAt(now);
            if (status.Remaining <= 0) return null;
            foreach (var other in spottedEnemies)
                if (other != null && !other.CreatureConcealed && actor.HasDisruptedCreatureRival(other, now))
                    return UiText.Get("DisplayCreatureRivalry", status.Remaining, status.SpeedBonus * 100);
            return UiText.Get("DisplayCreatureDisruption", status.Remaining, status.SpeedBonus * 100);
        }

        internal string PresentedCreatureMobility(Combatant actor, double now)
        {
            if (actor == null || !actor.Alive || !actor.Enemy || actor.CreatureConcealed || !spottedEnemies.Contains(actor))
                return null;
            var status = actor.CreatureMobilityAt(now);
            if (status.Remaining <= 0) return null;
            return actor.Monster?.Id == Map01MonsterDesignCatalog.AlphaPredatorId
                ? UiText.Get("DisplayAlphaFrenzy", status.Remaining, status.MovementBonus, status.AttackSpeedBonus * 100)
                : UiText.Get("DisplayHunterMobility", status.Remaining, status.MovementBonus);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (view == null) view = Camera.main;
            if (view == null) return;
            var previous = GUI.color;
            var command = GetComponent<UnitCommand>();
            var display = command?.Display;
            bool contrast = display?.Shows(HudDisplay.Contrast) == true;
            double now = Time.timeAsDouble;
            terrainCues.Draw(view, now);
            foreach (var actor in Actors)
            {
                bool worm = actor.IsAbyssWorm;
                Vector3 markerPosition = actor.CreatureMarkerPosition;
                if (worm)
                {
                    bool positionVisible = TryReadAbyssWormMarker(actor, now, out markerPosition);
                    actor.DrawAbyssWormEmergence(view, now, positionVisible);
                    if (!positionVisible) continue;
                }
                if (TryReadSurveyConcealmentMarker(actor, now, out var signal))
                {
                    Vector3 markerPoint = view.WorldToScreenPoint(signal + Vector3.up * 2.25f);
                    if (markerPoint.z > 0)
                    {
                        GUI.color = new Color(.75f, .9f, 1f);
                        UiText.DrawMarker(new Rect(markerPoint.x - 36, Screen.height - markerPoint.y, 100, 20),
                            "DisplayWorldCaption", UiText.Get("DisplaySurveyConcealment"));
                    }
                }
                if (!actor.Alive || (!worm && actor.Enemy && (actor.CreatureConcealed || !spottedEnemies.Contains(actor)))) continue;
                if (actor.TrySupplyPreview(Time.timeAsDouble, out var landing, out double remaining))
                    SupplyMarkers.DrawIncoming(view, landing, remaining);
                Vector3 p = view.WorldToScreenPoint(markerPosition + Vector3.up * 2.25f);
                if (p.z <= 0) continue;
                Color marker = contrast ? (actor.Enemy ? new Color(1f, .76f, .25f) : new Color(.35f, .73f, 1f))
                    : actor.IsMiniBoss ? new Color(1f, .74f, .18f) : actor.Enemy ? Color.red : Color.green;
                if (display?.Shows(HudDisplay.Health) != false)
                {
                    Rect bar = new(p.x - 16, Screen.height - p.y, 32, 4);
                    GUI.color = Color.black;
                    GUI.DrawTexture(bar, Texture2D.whiteTexture);
                    bar.width *= (float)(actor.CurrentHealth / actor.Maximum);
                    GUI.color = marker;
                    GUI.DrawTexture(bar, Texture2D.whiteTexture);
                    if (PresentedMonsterMana(actor) is string mana)
                    {
                        GUI.color = contrast ? new Color(.65f, .88f, 1f) : new Color(.55f, .78f, 1f);
                        UiText.DrawMarker(new Rect(p.x - 40, Screen.height - p.y + 5, 122, 20), "DisplayWorldCaption", mana);
                    }
                }

                string caption = "";
                if (display?.Shows(HudDisplay.Identity) != false)
                {
                    if (actor.Monster is MonsterDefinition monster) caption = UiText.Get(monster.LabelKey);
                    else if (actor.IsMiniBoss) caption = UiText.Get("DisplayElite");
                    if (contrast) caption = (actor.Enemy ? "◆ " : "● ") + caption;
                }
                if (!actor.Enemy && display?.Shows(HudDisplay.Names) == true)
                    caption += actor.InstallationOwner?.name ?? "";
                if (display?.Shows(HudDisplay.Levels) == true)
                {
                    long level = actor.Enemy ? actor.Monster?.Grade ?? 1 : actor.InstallationOwner?.Progression?.Level ?? 1;
                    caption += $" Lv {level}";
                }
                GUI.color = marker;
                if (!string.IsNullOrEmpty(caption))
                    UiText.DrawMarker(new Rect(p.x - 66, Screen.height - p.y - 24, 170, 22), "DisplayWorldCaption", caption);
                if (PresentedCreatureDisruption(actor, now) is string disruption)
                {
                    GUI.color = new Color(.84f, .72f, 1f);
                    UiText.DrawMarker(new Rect(p.x - 54, Screen.height - p.y + 22, 170, 22), "DisplayWorldCaption", disruption);
                }
                if (PresentedPyroBurn(actor, now) is string burn)
                {
                    GUI.color = new Color(1f, .81f, .62f);
                    UiText.DrawMarker(new Rect(p.x - 54, Screen.height - p.y + 40, 185, 22), "DisplayWorldCaption", burn);
                }
                if (PresentedCreatureMobility(actor, now) is string mobility)
                {
                    GUI.color = new Color(.66f, .94f, .82f);
                    UiText.DrawMarker(new Rect(p.x - 54, Screen.height - p.y + 58, 260, 22), "DisplayWorldCaption", mobility);
                }
                if (actor.InstallationOwner is { IsSelected: true } selected &&
                    wyvernExposureStates.TryGetValue(selected, out var exposure) &&
                    exposure is WyvernExposureState.OverlapPending or WyvernExposureState.IndoorStatePending)
                    UiText.DrawMarker(new Rect(p.x - 80, Screen.height - p.y + 8, 180, 22),
                        exposure == WyvernExposureState.OverlapPending ? "WyvernOverlapPending" : "WyvernExposureUnknown");
                if (actor.HasInjury(Injury.Critical) && display?.Shows(HudDisplay.Injuries) != false)
                {
                    GUI.color = new Color(1f, .68f, .37f);
                    int offset = string.IsNullOrEmpty(caption) ? 23 : 43;
                    UiText.DrawMarker(new Rect(p.x - 40, Screen.height - p.y - offset, 144, 22),
                        "InjuryTimer", UiText.Get("InjuryCritical"), System.Math.Ceiling(actor.InjuryRemaining(Injury.Critical)));
                }
            }
            DrawInstallationCaptions(display);
            DrawInventorySmokeAreas(now);
            damageReadouts.Draw(view, squad, now, display?.ColorVision ?? ColorVisionMode.Off);
            GUI.color = previous;
            if (squadVision != null) FlareMarkers.Draw(view, FlareVision, Time.timeAsDouble);
            if (reconRadar.Areas.Count > 0) FlareMarkers.Draw(view, reconRadar, Time.timeAsDouble, radar: true);
            Vector2 cursor = Event.current.mousePosition;
            Vector2 pointer = new(cursor.x, Screen.height - cursor.y);
            var receiver = IsProductionSurvival && command?.AcceptsWorldInput == true ? command.ActiveSkillUnit : null;
            var (markers, hoveredSupply) = SupplyMarkers.Draw(view, supplyCrates, supplyMarkerLayout, SupplyVisibility,
                CapturePickupMarkers, receiver != null && Application.isFocused ? pointer : null,
                command?.GetComponent<RtsInputController>()?.SelectedGroundSupply, SupplyMarkerRemovalRevision);
            if (CapturePickupMarkers)
            {
                drawnPickupMarkers = markers;
                pickupMarkerFrame = Time.frameCount;
            }
            if (CoreMatch) DrawCorpses(view);
            DrawSideObjectives(view);
            if (RegionalWeatherVisible && RegionalWeather != null)
                for (int i = 0; i < RegionalWeather.ActiveCount; i++)
                {
                    var position = RegionalWeather.Positions[i];
                    var projected = view.WorldToScreenPoint(new Vector3(position.x, 2.5f, position.y));
                    if (projected.z <= 0) continue;
                    GUI.color = new Color(1f, .55f, .2f);
                    UiText.DrawMarker(new Rect(projected.x - 42, Screen.height - projected.y - 12, 100, 24), "WeatherTornado");
                    GUI.color = previous;
                }
            if (WaveDemo?.RescuePoint is Vector3 rescue)
                RescueMarker.Draw(view, rescue, WaveDemo.BoardingRadius, WaveDemo.Status.Phase == WavePhase.Cleared);
            if (Evacuation?.VisibleSite is Vector3 extraction)
                RescueMarker.Draw(view, extraction, Evacuation.BoardingRadius, false,
                    Evacuation.CanBoard ? "EvacuationBoardMarker" : "EvacuationIncomingMarker");
            if (hoveredSupply?.MarkerItem != null && command.GetComponent<RtsInputController>()?.AllowsSupplyPreview(pointer) == true)
                SupplyMarkers.DrawSupportPreview(cursor, DescribeSupportPickup(receiver, hoveredSupply));
        }

        internal WeatherDifficulty Difficulty { get; private set; } = WeatherDifficulty.Normal;
        internal bool IsolatedRoleRoster { get; private set; }
        internal float WalkingMetersPerSecondPerStat { get; private set; } = Map01Layout.MetersPerSecondPerStat;
        internal NaturalRecoveryPolicy MatchNaturalRecovery { get; private set; } = NaturalRecoveryPolicy.Default;
        internal InjuryDistribution MatchInjuryDistribution { get; private set; } = InjuryDistribution.Default;

        internal Injury? RollInjury(int grade, InjuryProfile profile, double chanceRoll, double weightRoll, float reduction,
            double? gradeChance = null) =>
            InjuryRules.Roll(grade, profile, chanceRoll, weightRoll, reduction, gradeChance, MatchInjuryDistribution);

        private void DrawInstallationCaptions(GameDisplayOptions display)
        {
            if (squadVision == null) return;
            foreach (var facility in installations)
            {
                if (facility == null || !facility.Active) continue;
                Vector3 position = facility.transform.position;
                Vector3 point = view.WorldToScreenPoint(position + Vector3.up * 1.4f);
                if (point.z <= 0 || point.x < 0 || point.x > Screen.width || point.y < 0 || point.y > Screen.height ||
                    !CanSquadSee(position)) continue;

                string caption = UiText.Get("Installation" + facility.Kind);
                if (display?.Shows(HudDisplay.Names) == true && facility.Owner != null)
                    caption += $" · {facility.Owner.name}";
                if (display?.Shows(HudDisplay.Health) != false)
                    caption += $" · {Mathf.CeilToInt((float)facility.Health)}/{facility.MaximumHealth:0}";
                GUI.color = new Color(.82f, .94f, 1);
                UiText.DrawMarker(new Rect(point.x - 40, Screen.height - point.y - 22, 210, 22),
                    "DisplayWorldCaption", caption);
            }
        }

        internal void Begin(UnitSelection selection, CombatSettings config, ProgressionSettings progression, VisionSettings vision, SupplySettings supplies, InfectionSettings infection, StaminaPolicy stamina, MapFloorRules floors = null, bool coreMatch = false, Map01Layout map = null, bool enableRoaming = false, bool enableEvacuation = false,
            TraitProfile profile = null, bool isolatedSettlement = false, MapMatchCheckpoint restoring = null,
            WeatherDifficulty difficulty = WeatherDifficulty.Normal, bool scheduledLootQa = false, bool scheduledGearQa = false,
            bool scheduledSeatQa = false, bool isolatedRoleRoster = false)
        {
            if (isolatedRoleRoster && (!UnitCommand.AllowsIsolatedRosterRuntime || !coreMatch || !isolatedSettlement ||
                profile is not { IsRegularProfile: false }))
                throw new System.InvalidOperationException("An isolated roster requires a test runtime and an in-memory profile.");
            IsolatedRoleRoster = isolatedRoleRoster;
            damageReadouts.Clear();
            checkpointSelection = selection;
            InfectionSettings = infection;
            infection.Validate();
            CoreMatch = coreMatch;
            terrainContamination = coreMatch && map != null ? new TerrainContamination(map.terrainContamination, map) : null;
            // Legacy checkpoints used the original fixed conversion even after a map balance edit.
            WalkingMetersPerSecondPerStat = restoring != null
                ? restoring.WalkingMetersPerSecondPerStat
                : map?.WalkingMetersPerSecondPerStat ?? Map01Layout.MetersPerSecondPerStat;
            MatchStamina = restoring?.staminaPolicy.WithFallback(stamina) ?? stamina;
            if (restoring == null)
                MatchNaturalRecovery = NaturalRecoveryPolicy.Read(map);
            else if (restoring.naturalRecovery.TryRestore(out var naturalRecovery))
                MatchNaturalRecovery = naturalRecovery;
            if (restoring == null)
                MatchInjuryDistribution = InjuryDistribution.Read(map);
            else if (restoring.injuryDistribution.TryRestore(out var injuryDistribution))
                MatchInjuryDistribution = injuryDistribution;
            Difficulty = restoring?.difficulty ?? difficulty;
            if (coreMatch)
            {
                matchSeed = restoring?.matchSeed ?? ReadMatchSeed();
                balanceVersion = restoring == null || restoring.balanceVersion == SurvivalMatchRecord.CurrentBalanceVersion
                    ? SurvivalMatchRecord.CurrentBalanceVersion : null;
                var registered = map?.regions ?? System.Array.Empty<Map01Layout.Region>();
                var regionalSettings = map?.regionalWeather ?? new RegionalWeatherSettings();
                if (map != null)
                {
                    RegionalWeather = new RegionalWeather(regionalSettings, map.Bounds, registered);
                    registered = System.Array.FindAll(registered, region => RegionalWeather.TryBounds(region.id, out _));
                    applyRegionalDamage = ApplyRegionalDamage;
                }
                environmentTime = new MapEnvironmentTime(matchSeed, map?.weather ?? new WeatherSettings(), registered,
                    regionalSettings.warningSeconds, difficulty: Difficulty,
                    windIntervalSeconds: restoring?.wind.IntervalSeconds ?? map?.WindPeriod ?? WindCycle.IntervalSeconds,
                    worldDaySeconds: map?.WorldDayPeriod ?? WorldClock.CycleSeconds,
                    savedWeather: restoring?.weather, daylightSchedule: restoring?.world.daylightSchedule ?? map?.daylightSchedule ?? default,
                    explorationVision: restoring?.world.explorationVision.WithDefault()
                        ?? map?.ExplorationVision ?? ExplorationVisionTuning.Default);
                weatherClockAnchor = Time.timeAsDouble;
                SyncRegionalWeather();
            }
            supportFloors = floors;
            supportMap = map;
            FacilityRetrieval = FacilityRetrievalPolicy.Read(map);
            mapEnvironmentExposure = map != null ? new MapEnvironmentExposure(map, gameObject.scene) : null;
            ReadNpcDestinationExclusions(map);
            if (coreMatch)
            {
                EnsurePlacementRules();
                if (map != null)
                {
                    ReadEnvironmentParts();
                    ReadTreeSites();
                }
            }
            this.scheduledSeatQa = scheduledSeatQa && scheduledLootQa && isolatedSettlement && Application.isBatchMode;
            Config = config;
            config.Validate();
            VisionSettings = coreMatch ? MatchCoreRules.ForMapVision(vision) : vision;
            squadVision = new SquadVision(selection, VisionSettings, floors, SuppressesInventoryIlluminationAt,
                BlocksPassageExploration);
            experienceSharing = coreMatch
                ? new ExperienceSharing(restoring?.experienceSharing.Restore() ?? MatchExperienceSharingPolicy.Read(map))
                : new ExperienceSharing(progression.sharingRadius);
            if (coreMatch) matchGrowth = restoring?.growth.Restore() ?? MatchGrowthPolicy.Read(map);
            PrepareFarm(map, supplies);
            if (restoring == null) ConfigureSupplies(supplies);
            else if (supplies?.IsValid == true) equipmentPickupDistance = supplies.pickupDistance;
            if (coreMatch && map != null && enableEvacuation) PrepareRescueMember(checkpointSelection);
            foreach (var unit in restoring == null ? selection.Units : System.Array.Empty<SquadUnit>())
            {
                unit.Progression = coreMatch ? MatchCoreRules.NewProgression(matchGrowth) : new UnitProgression(progression);
                unit.HasExtracted = false;
                if (coreMatch)
                {
                    var deployment = unit.DeploymentMember;
                    unit.AutomaticRecoveryItems = deployment?.RecoveryOptions ?? default;
                    unit.AutomaticPickup = default;
                    bool recoverBoxes = deployment?.TraitAt(0) == CommonTrait.ResourceRecovery ||
                        deployment?.TraitAt(1) == CommonTrait.ResourceRecovery;
                    bool bandolier = deployment?.TraitAt(0) == CommonTrait.Bandolier ||
                        deployment?.TraitAt(1) == CommonTrait.Bandolier;
                    var design = IsolatedRoleRoster ? MatchCoreRules.FindPreReleaseRole(deployment?.RoleId) : null;
                    unit.Inventory = design == null
                        ? new UnitInventory(deployment?.RoleId, config.coreStartingArmor, recoverBoxes, bandolier)
                        : UnitInventory.CreateIsolatedRoleInventory(design, config.coreStartingArmor, unit.Progression);
                }
                else if (supplies != null && supplies.IsValid)
                    unit.Inventory = new UnitInventory(supplies.generalSlots);
                squad.Add(unit);
                var actor = unit.gameObject.AddComponent<Combatant>();
                actor.Initialize(this, unit.Navigation, isolatedRoleFixture: IsolatedRoleRoster);
                if (coreMatch) unit.Inventory.SupplyManagementStackBonus = actor.RunTraits.SupplyStackBonus;
                if (coreMatch && unit.IsLeader) SetSquadLeader(actor);
                Actors.Add(actor);
                squadCombatants.Add(actor);
                if (coreMatch) unit.AutoGrowth = actor.CreateAutoGrowth(unit.DeploymentMember?.Growth);
            }

            RefreshIsolatedLeaderMovement();
            StartFarm(restoring != null, scheduledLootQa && isolatedSettlement && Application.isBatchMode, scheduledGearQa);
            skin = new Material(selection.Units[0].GetComponentInChildren<MeshRenderer>().sharedMaterial);
            skin.color = new Color(.85f, .14f, .06f);
            installationMaterial = new Material(skin) { color = new Color(.22f, .55f, .58f) };
            if (coreMatch && map != null)
            {
                StartSurvivalWaves(map, restoring?.waves.hasSettings == true ? restoring.waves.settings : null);
                if (enableRoaming) StartRoaming(map, restoring?.roaming.hasSettings == true ? restoring.roaming.settings : null);
                if (enableEvacuation)
                {
                    StartMapEvacuation(map);
                    SideObjectives = SurvivalObjectives.FromMap(map, matchSeed);
                    ConfigureSurvivalSettlement(profile, isolatedSettlement, restoring?.runId);
                    if (restoring == null) AnnounceMission(MissionDialogueEvent.Start);
                }
            }
            if (restoring != null) return;
            if (IsolatedRoleRoster)
            {
                var resolve = CheckpointItemLookup();
                foreach (var actor in squadCombatants)
                {
                    if (actor.RunTraits.Equipped(CommonTrait.InitialSupplies))
                        supplyCrates.AddRange(InitialSupplyReward.Create(actor.transform.position, resolve, equipmentPickupDistance));
                    if (actor.RunTraits.Equipped(CommonTrait.LuckyDraw))
                    {
                        var reward = LuckyDrawReward.Create(RunId, matchSeed, actor.InstallationOwner.DeploymentMember,
                            actor.transform.position, equipmentPickupDistance);
                        if (reward != null) supplyCrates.Add(reward);
                        var definition = reward?.MarkerItem.Definition;
                        Farming?.RecordEquipmentLoot(SupplySource.LuckyDrawQa,
                            definition == null ? FarmEquipmentBucket.Unknown : FarmEquipmentLootRow.BucketFor(definition),
                            definition?.Level ?? 0, definition == null ? FarmPlacement.NoCandidate : FarmPlacement.Spawned);
                    }
                }
            }
            if (coreMatch && map != null) GenerateTreeVariants();
            int count = config.count;
            var args = System.Environment.GetCommandLineArgs();
            int flag = System.Array.IndexOf(args, "-tfBench");
            int requestedEnemies = 0;
            bool bench = !Application.isEditor && flag >= 0;
            if (bench)
            {
                if (flag + 1 >= args.Length || !int.TryParse(args[flag + 1], out requestedEnemies) ||
                    requestedEnemies is not (0 or 50 or 100 or 300 or 500))
                {
                    Debug.LogError("Usage: -tfBench 0|50|100|300|500");
                    Application.Quit(2);
                    return;
                }
                count = requestedEnemies;
            }
            for (int i = 0; i < count; i++)
            {
                Vector3 point = bench ? new Vector3(5 + (i % 25) * .95f, 0, -9 + (i / 25) * .95f)
                    : config.origin + new Vector3(i % config.columns, 0, i / config.columns) * config.spacing;
                Spawn(point);
            }
            if (bench)
            {
                foreach (var actor in Actors)
                    if (actor.Enemy) actor.SetOrder(Order.Hunt, Actors[0]);
                gameObject.AddComponent<EncounterSample>().Begin(Actors, requestedEnemies);
            }
        }

        private void ConfigureSupplies(SupplySettings settings)
        {
            if (settings == null || !settings.IsValid) return;

            var occupied = new HashSet<Vector3>();
            AddSupplyCrates(settings.cratePositions, settings.treatment, settings.pickupDistance, occupied);
            AddSupplyCrates(settings.cureCratePositions, settings.infectionCure, settings.pickupDistance, occupied);
            equipmentPickupDistance = settings.pickupDistance;
            if (!CoreMatch || settings.equipment == null) return;
            int generatorLimit = (farmLayout?.farming ?? new FarmPolicy()).generatorLimit;
            foreach (var placement in settings.equipment)
            {
                var definition = MapSupplyPlacement.FixedItem(settings, placement);
                if (definition?.Installation == InstallationKind.OccupiedStation && !scheduledSeatQa) continue;
                bool generator = definition?.Installation == InstallationKind.Generator;
                if (generator && placement.quantity > generatorLimit - fixedGenerators) continue;
                if (definition == null || !ResolveFixedSupply(placement.position, placement.floor, out var point) ||
                    !occupied.Add(point)) continue;
                AddInventoryCrate(point, definition, placement.quantity);
                if (generator) fixedGenerators += placement.quantity;
            }
        }

        private void AddSupplyCrates(Vector3[] points, GeneralItemDefinition item, float distance, HashSet<Vector3> occupied)
        {
            if (points == null) return;
            foreach (var point in points)
                if (ResolveFixedSupply(point, 1, out var resolved) && occupied.Add(resolved))
                    supplyCrates.Add(new SupplyCrate(resolved, item, distance));
        }

        private float equipmentPickupDistance = 3.5f;

        internal SupplyActionResult? InventoryTransferAccess(SquadUnit source, SquadUnit target, int slot)
        {
            if (!CanHandleInventory(source) || !CanHandleInventory(target) || source == target)
                return SupplyActionResult.TransferUnavailable;
            if (!UnitInventory.InTransferRange(source.transform.position, target.transform.position))
                return SupplyActionResult.TransferTooFar;
            if (!SameSupportFloor(source.transform.position, target.transform.position))
                return SupplyActionResult.TransferDifferentFloor;
            if (NeedsSupportTransferPath(slot, source.Inventory.At(slot)?.Definition) &&
                !source.Navigation.CanReachDirectly(target.transform.position))
                return SupplyActionResult.TransferPathBlocked;
            return null;
        }

        internal static bool NeedsSupportTransferPath(int slot, ItemDefinition definition) =>
            (uint)slot < UnitInventory.GeneralSlots && definition != null &&
            (AutomaticPickupOptions.Includes(AutomaticPickupOptions.ValidMask, definition.Id) ||
                definition.Effect is ItemEffect.Backpack or ItemEffect.EnergyPack or ItemEffect.Communications or ItemEffect.Fuel);

        internal SupplyActionResult TransferInventory(SquadUnit source, SquadUnit target, int slot, int quantity)
        {
            if (InventoryTransferAccess(source, target, slot) is { } blocked) return blocked;
            return source.Inventory.TransferTo(target.Inventory, slot, quantity) ? SupplyActionResult.ItemsTransferred :
                SupplyActionResult.TransferUnavailable;
        }

        private bool CanHandleInventory(SquadUnit unit) => unit != null && squad.Contains(unit) &&
            !unit.HasExtracted && unit.Inventory?.HasEquipmentSlots == true &&
            unit.TryGetComponent<Combatant>(out var actor) && actor.Alive && !actor.ActionBlocked;

        internal bool TryResolveInventoryDrop(SquadUnit unit, Vector3 requested, out Vector3 point)
        {
            point = default;
            if (!CanHandleInventory(unit) || supportMap == null || !supportMap.Bounds.Contains(MapRoute.Flat(requested)) ||
                !TryResolveSpawnPoint(requested, out var resolved)) return false;

            Vector3 origin = unit.transform.position;
            float rangeSquared = equipmentPickupDistance * equipmentPickupDistance;
            if ((origin - requested).sqrMagnitude > rangeSquared || (origin - resolved).sqrMagnitude > rangeSquared ||
                !OnSameSupplyFloor(origin, requested) || !OnSameSupplyFloor(origin, resolved) ||
                !CanExploreMapPoint(resolved) || !unit.Navigation.CanReachDirectly(resolved)) return false;
            point = resolved;
            return true;
        }

        internal SupplyActionResult DropInventory(SquadUnit unit, int slot, int quantity, Vector3? requested = null)
        {
            if (!requested.HasValue && slot is (UnitInventory.PrimarySlot or UnitInventory.ArmorSlot))
                return quantity == 1 ? DropEquipment(unit, slot) : SupplyActionResult.TransferUnavailable;
            Vector3 point;
            if (requested.HasValue)
            {
                if (!TryResolveInventoryDrop(unit, requested.Value, out point)) return SupplyActionResult.TransferUnavailable;
            }
            else if (!CanHandleInventory(unit) || !TryResolveSpawnPoint(unit.transform.position, out point))
                return SupplyActionResult.TransferUnavailable;

            if (slot is UnitInventory.PrimarySlot or UnitInventory.ArmorSlot)
                return quantity == 1 ? DropEquipmentAt(unit, slot, point) : SupplyActionResult.TransferUnavailable;
            var items = unit.Inventory.Drop(slot, quantity);
            if (items == null) return SupplyActionResult.TransferUnavailable;
            supplyCrates.Add(new SupplyCrate(point, items, equipmentPickupDistance, SupplySource.Dropped));
            return SupplyActionResult.EquipmentDropped;
        }

        internal SupplyActionResult DropEquipment(SquadUnit unit, int slot)
        {
            if (unit == null || unit.HasExtracted || !unit.TryGetComponent<Combatant>(out var actor) || !actor.Alive)
                return SupplyActionResult.SelectOneLivingMember;
            if (actor.ActionBlocked) return SupplyActionResult.ActionBlocked;
            if (!TryResolveSpawnPoint(unit.transform.position, out var point))
                return SupplyActionResult.EquipmentUnavailable;
            return DropEquipmentAt(unit, slot, point);
        }

        private SupplyActionResult DropEquipmentAt(SquadUnit unit, int slot, Vector3 point)
        {
            var item = unit.Inventory?.RemoveEquipmentFromUi(slot);
            if (item == null) return SupplyActionResult.EquipmentUnavailable;
            var crate = item.Definition.CanMountInDisplaySlot
                ? new SupplyCrate(point, new[] { item }, equipmentPickupDistance, SupplySource.Dropped)
                : new SupplyCrate(point, item, equipmentPickupDistance, SupplySource.Dropped);
            supplyCrates.Add(crate);
            return SupplyActionResult.EquipmentDropped;
        }

        internal SupplyActionResult TakeNearbySupply(SquadUnit unit)
        {
            if (unit.TryGetComponent<Combatant>(out var actor) && actor.ActionBlocked)
                return SupplyActionResult.ActionBlocked;
            Vector3 origin = unit.transform.position;
            SupplyCrate nearest = null;
            float distanceSquared = float.PositiveInfinity;
            foreach (var crate in supplyCrates)
            {
                if (crate.IsEmpty || !CanContactSupply(unit, crate, origin)) continue;

                float candidateDistance = (crate.Position - origin).sqrMagnitude;
                if (candidateDistance >= distanceSquared) continue;
                nearest = crate;
                distanceSquared = candidateDistance;
            }

            if (nearest != null)
            {
                unit.Inventory?.CancelAutomaticRecovery();
                return CollectSquadSupply(unit, nearest);
            }
            return SupplyActionResult.NoCrateInRange;
        }

        public Combatant Spawn(Vector3 point)
        {
            return TryResolveSpawnPoint(point, out var resolved) ? SpawnResolved(resolved) : null;
        }

        internal Combatant SpawnMonster(Vector3 point, string definitionId)
        {
            if (!CoreMatch) return null;
            var definition = MonsterCatalog.Live.Find(definitionId);
            return definition?.CanSpawn == true && TryResolveSpawnPoint(point, out var resolved)
                ? SpawnResolved(resolved, monster: definition) : null;
        }

        internal static bool TryResolveSpawnPoint(Vector3 point, out Vector3 resolved)
        {
            resolved = default;
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y) || !float.IsFinite(point.z) ||
                !NavMesh.SamplePosition(point, out var hit, 1f, NavMesh.AllAreas))
                return false;

            resolved = hit.position;
            return true;
        }

        internal Combatant SpawnResolved(Vector3 point, int miniBossHealth = 0, MonsterDefinition monster = null,
            bool specialEvent = false, bool restoring = false)
        {
            if (specialEvent ? monster?.CanSpawnSpecialEvent != true : monster != null && !monster.CanSpawn) return null;
            Combatant enemy;
            if (!pool.TryPop(out enemy))
            {
                var movement = CreateCreatureRoot(Config.infected.id);
                var root = movement.gameObject;
                var model = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                model.transform.SetParent(root.transform, false);
                model.transform.localPosition = Vector3.up;
                model.GetComponent<Renderer>().sharedMaterial = skin;
                movement.BindGround(root.AddComponent<NavMeshAgent>());
                enemy = root.AddComponent<Combatant>();
                enemy.Defeated += OnEnemyDefeated;
                Actors.Add(enemy);
            }
            enemy.transform.position = point;
            enemy.gameObject.SetActive(true);
            enemy.Initialize(this, null, miniBossHealth, monster);
            enemy.gameObject.name = monster?.Id ?? Config.infected.id;
            if (enemy.StealthDetectionRadius > 0) enemyDetectors.Add(enemy);
            if (monster?.NearbyAura.Radius > 0) monsterAuraSources.Add(enemy);
            if (!restoring && monster?.Id == Map01MonsterDesignCatalog.HunterId)
                enemy.AdvanceAutomaticCreatureMovementEffects(Time.timeAsDouble);
            return enemy;
        }

        private Combatant SpawnDirectWaveCreature(Vector3 anchor, MonsterDefinition definition)
        {
            if (supportMap == null || !definition.CanSpawnDirectWave ||
                !CheckpointNumber.Vector(anchor) || !supportMap.Bounds.Contains(MapRoute.Flat(anchor))) return null;

            float offset = SandboxCreatureCheckpoint.HeightOffset(definition.Habitat);
            if (!DirectWavePool(definition.Habitat).TryPop(out var creature))
            {
                var movement = CreateCreatureRoot(definition.Id);
                var design = Map01MonsterDesignCatalog.Find(definition.Id);
                if (design == null)
                {
                    Destroy(movement.gameObject);
                    return null;
                }
                NeutralCreaturePlacement.CreateMarker(movement.transform, "Temporary creature model", movement.transform.position,
                    design, visualHeight: Mathf.Max(0, -offset));
                creature = movement.gameObject.AddComponent<Combatant>();
                creature.Defeated += OnEnemyDefeated;
                Actors.Add(creature);
            }
            creature.gameObject.SetActive(true);
            creature.Initialize(this, null, monster: definition);
            creature.gameObject.name = definition.Id;
            creature.GetComponent<CreatureNavigation>().BindDirectMovement(new NeutralCreatureCheckpoint
            {
                id = creature.WorldEntityId.ToString("N"), definition = definition.Id, habitat = definition.Habitat,
                anchor = anchor, heightOffset = offset
            }, supportMap.Bounds, definition);
            if (creature.StealthDetectionRadius > 0) enemyDetectors.Add(creature);
            if (definition.IlluminationSuppressionRadius > 0) illuminationSuppressors.Add(creature);
            return creature;
        }

        private Stack<Combatant> DirectWavePool(MonsterHabitat habitat) =>
            habitat == MonsterHabitat.Underground ? undergroundWavePool : airWavePool;

        private CreatureNavigation CreateCreatureRoot(string definitionId)
        {
            var root = new GameObject(definitionId);
            root.SetActive(false);
            root.transform.SetParent(transform);
            return root.AddComponent<CreatureNavigation>();
        }

        private void OnEnemyDefeated(Combatant enemy, int generation)
        {
            if (MatchEnded || !enemy.TryClaimDefeat(generation)) return;
            EndCreatureLinksFor(enemy, Time.timeAsDouble);
            CreatureLives.Remove(enemy.WorldEntityId, SurvivalWaves, Roaming);
            if (enemy.Monster?.CanSpawnFixedTree == true)
            {
                MarkFixedTreeRemoved(enemy.WorldEntityId);
                return;
            }
            RecordTerrainDefeat(enemy.transform.position, enemy.MonsterGrade);
            ResolveMonsterDefeatArea(enemy, Time.timeAsDouble);

            var recipients = new List<UnitProgression>(squad.Count);
            Vector3 defeatPosition = enemy.transform.position;
            foreach (var unit in squad)
            {
                if (unit != null && unit.TryGetComponent<Combatant>(out var member) &&
                    experienceSharing.IsEligible(member.Alive, unit.transform.position, defeatPosition, unit.HasExtracted))
                    recipients.Add(unit.Progression);
            }
            if (CoreMatch) experienceSharing.DistributeMatch(enemy.Monster?.Experience ?? MatchCoreRules.Reward(enemy.MonsterGrade), recipients);
            else experienceSharing.Distribute(Config.infected.experienceReward, recipients);
        }

        internal void Recycle(Combatant enemy)
        {
            EndCreatureLinksFor(enemy, Time.timeAsDouble);
            spottedEnemies.Remove(enemy);
            enemyDetectors.Remove(enemy);
            if (enemy == silenceActor)
            {
                CreatureLives.Remove(enemy.WorldEntityId, SurvivalWaves);
                silenceActor = null;
            }
            if (enemy.Monster?.NearbyAura.Radius > 0) monsterAuraSources.Remove(enemy);
            if (enemy.Monster?.IlluminationSuppressionRadius > 0) illuminationSuppressors.Remove(enemy);
            WaveDemo?.Remove(enemy);
            if (enemy.Monster?.CanSpawnFixedTree == true) return;
            if (enemy.UsesDirectCreatureMovement) DirectWavePool(enemy.Monster.Habitat).Push(enemy);
            else pool.Push(enemy);
        }
        private void OnDestroy()
        {
            if (rescueMemberSlot != null) Destroy(rescueMemberSlot.gameObject);
            if (explorationShade != null) Destroy(explorationShade);
            if (layeredShade != null) Destroy(layeredShade);
            Destroy(skin);
            Destroy(installationMaterial);
        }
    }
}

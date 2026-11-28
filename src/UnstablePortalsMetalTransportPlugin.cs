using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace UnstablePortalsMetalTransport
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class UnstablePortalsMetalTransportPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.kernelpanik.unstableportalsmetaltransport";
        public const string PluginName = "Unstable Portals: Metal Transport";
        public const string PluginVersion = "1.3.0";

        private Harmony _harmony;

        internal static ConfigEntry<int> SurtlingCoreCost { get; private set; }
        internal static ConfigEntry<int> GreydwarfEyeCost { get; private set; }
        internal static ConfigEntry<string> CustomItemCosts { get; private set; }
        internal static ConfigEntry<bool> ChargeStableTravel { get; private set; }
        internal static ConfigEntry<string> StableTravelItemCosts { get; private set; }
        internal static ConfigEntry<float> PortalDamagePercent { get; private set; }
        internal static ConfigEntry<bool> DamageSourcePortal { get; private set; }
        internal static ConfigEntry<bool> DamageDestinationPortal { get; private set; }
        internal static ConfigEntry<bool> PreventSourcePortalDestruction { get; private set; }
        internal static ConfigEntry<float> MinimumSourcePortalHealthPercent { get; private set; }
        internal static ConfigEntry<float> PlayerDamageMaxHealthPercent { get; private set; }
        internal static ConfigEntry<float> PlayerDamageCurrentHealthPercent { get; private set; }
        internal static ConfigEntry<float> PlayerDamageFlat { get; private set; }
        internal static ConfigEntry<bool> PreventPlayerDeath { get; private set; }
        internal static ConfigEntry<bool> InverseRunePulse { get; private set; }
        internal static ConfigEntry<float> RuneBrightnessMultiplier { get; private set; }
        internal static ConfigEntry<bool> EnableHealthSensitiveEffects { get; private set; }
        internal static ConfigEntry<bool> EnableUnstableSound { get; private set; }
        internal static ConfigEntry<float> MinimumPitchMultiplier { get; private set; }
        internal static ConfigEntry<float> MaximumPitchMultiplier { get; private set; }

        private void Awake()
        {
            SurtlingCoreCost = Config.Bind(
                "Toll",
                "SurtlingCoreCost",
                1,
                new ConfigDescription(
                    "Fallback Surtling Core cost used when CustomItemCosts is blank.",
                    new AcceptableValueRange<int>(0, 100)));
            GreydwarfEyeCost = Config.Bind(
                "Toll",
                "GreydwarfEyeCost",
                5,
                new ConfigDescription(
                    "Fallback Greydwarf Eye cost used when CustomItemCosts is blank.",
                    new AcceptableValueRange<int>(0, 1000)));
            CustomItemCosts = Config.Bind(
                "Toll",
                "CustomItemCosts",
                "",
                "Optional complete toll recipe using prefab names and quantities, for example Coins:20,Ruby:2. Separate entries with commas or semicolons. When blank, SurtlingCoreCost and GreydwarfEyeCost are used for backward compatibility.");
            ChargeStableTravel = Config.Bind(
                "Toll",
                "ChargeStableTravel",
                false,
                "Require a separate toll for otherwise normal, stable portal travel. Stable trips do not trigger instability effects or damage.");
            StableTravelItemCosts = Config.Bind(
                "Toll",
                "StableTravelItemCosts",
                "GreydwarfEye:5",
                "Complete stable-travel toll recipe using the same PrefabName:Quantity format as CustomItemCosts.");
            PortalDamagePercent = Config.Bind(
                "Portal Damage",
                "DamagePercent",
                10f,
                new ConfigDescription(
                    "Percentage of each affected portal's maximum health removed per paid trip.",
                    new AcceptableValueRange<float>(0f, 100f)));
            DamageSourcePortal = Config.Bind(
                "Portal Damage",
                "DamageSourcePortal",
                true,
                "Damage the portal the player enters after a successful paid trip.");
            DamageDestinationPortal = Config.Bind(
                "Portal Damage",
                "DamageDestinationPortal",
                true,
                "Damage the linked destination portal after a successful paid trip.");
            PreventSourcePortalDestruction = Config.Bind(
                "Portal Damage",
                "PreventSourcePortalDestruction",
                false,
                "Block restricted-item travel before payment when the configured damage would destroy the source portal. This does not inspect or protect the destination portal.");
            MinimumSourcePortalHealthPercent = Config.Bind(
                "Portal Damage",
                "MinimumSourcePortalHealthPercent",
                0f,
                new ConfigDescription(
                    "When source protection is enabled, also block a trip that would leave the source portal below this percentage of maximum health. Zero only prevents destruction.",
                    new AcceptableValueRange<float>(0f, 100f)));
            PlayerDamageMaxHealthPercent = Config.Bind(
                "Player Damage",
                "MaxHealthPercent",
                0f,
                new ConfigDescription(
                    "Damage the player by this percentage of maximum health after a successful paid trip.",
                    new AcceptableValueRange<float>(0f, 100f)));
            PlayerDamageCurrentHealthPercent = Config.Bind(
                "Player Damage",
                "CurrentHealthPercent",
                0f,
                new ConfigDescription(
                    "Damage the player by this percentage of current health after a successful paid trip. All player-damage components use the same pre-damage health snapshot and are added together.",
                    new AcceptableValueRange<float>(0f, 100f)));
            PlayerDamageFlat = Config.Bind(
                "Player Damage",
                "FlatDamage",
                0f,
                new ConfigDescription(
                    "Flat player damage added after the percentage-based damage for a successful paid trip.",
                    new AcceptableValueRange<float>(0f, 10000f)));
            PreventPlayerDeath = Config.Bind(
                "Player Damage",
                "PreventPlayerDeath",
                false,
                "Cap configured unstable-travel player damage so it cannot reduce the player below 1 HP.");
            InverseRunePulse = Config.Bind(
                "Visuals",
                "InverseRunePulse",
                true,
                "Pulse the portal frame emission/runes in the opposite color phase from the particles and light.");
            RuneBrightnessMultiplier = Config.Bind(
                "Visuals",
                "RuneBrightnessMultiplier",
                3f,
                new ConfigDescription(
                    "HDR brightness multiplier for the pulsing frame emission/runes.",
                    new AcceptableValueRange<float>(0.5f, 10f)));
            EnableHealthSensitiveEffects = Config.Bind(
                "Visuals",
                "EnableHealthSensitiveEffects",
                true,
                "Accelerate and dark-orange-bias the unstable portal pulse and pitch wobble as source portal health falls.");
            EnableUnstableSound = Config.Bind(
                "Audio",
                "EnableUnstableSound",
                true,
                "Pitch-wobble the portal's existing sound while the restricted-item toll effect is active.");
            MinimumPitchMultiplier = Config.Bind(
                "Audio",
                "MinimumPitchMultiplier",
                0.82f,
                new ConfigDescription(
                    "Lowest pitch multiplier used by the instability wobble. Values below 1 sound deeper.",
                    new AcceptableValueRange<float>(0.5f, 1.5f)));
            MaximumPitchMultiplier = Config.Bind(
                "Audio",
                "MaximumPitchMultiplier",
                0.96f,
                new ConfigDescription(
                    "Highest pitch multiplier used by the instability wobble. Values above 1 sound higher.",
                    new AcceptableValueRange<float>(0.5f, 1.5f)));

            _harmony = new Harmony(PluginGuid);
            try
            {
                PortalPatches.Install(_harmony, Logger);
                Logger.LogInfo(PluginName + " " + PluginVersion + " loaded.");
            }
            catch (Exception exception)
            {
                Logger.LogError("Could not install portal patches: " + exception);
            }
        }

        private void Update()
        {
            PortalPatches.UpdatePortalVisuals();
            PortalPatches.UpdatePendingPortalDamage();
        }

        private void OnDestroy()
        {
            PortalPatches.RestorePortalVisuals();
            PortalPatches.ClearPendingPortalDamage();
            if (_harmony != null)
            {
                _harmony.UnpatchSelf();
            }
        }
    }

    internal static class PortalPatches
    {
        private const string CorePrefabName = "SurtlingCore";
        private const string EyePrefabName = "GreydwarfEye";
        private static readonly TimeSpan PendingTripLifetime = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan PendingDamageLifetime = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan AudioCaptureRetryInterval = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan PortalHealthSampleInterval = TimeSpan.FromMilliseconds(500);
        private static readonly ConditionalWeakTable<object, PendingTrip> PendingTrips =
            new ConditionalWeakTable<object, PendingTrip>();
        private static readonly ConditionalWeakTable<object, PortalVisualState> PortalVisualStates =
            new ConditionalWeakTable<object, PortalVisualState>();
        private static readonly List<WeakReference> ActiveVisualPortals = new List<WeakReference>();
        private static readonly List<PendingPortalDamage> PendingDestinationDamage =
            new List<PendingPortalDamage>();

        private static ManualLogSource _log;
        private static Type _playerType;
        private static Type _wearNTearType;
        private static Type _hitDataType;
        private static Type _zNetSceneType;
        private static Type _audioSourceType;
        private static DateTime _nextDamagePollUtc;
        private static string _cachedCustomItemCosts;
        private static int _cachedCoreCost = int.MinValue;
        private static int _cachedEyeCost = int.MinValue;
        private static TollRecipe _cachedTollRecipe;
        private static string _lastTollConfigurationWarning;
        private static string _cachedStableItemCosts;
        private static TollRecipe _cachedStableTollRecipe;
        private static string _lastStableTollConfigurationWarning;

        [ThreadStatic]
        private static object _portalBeingUpdated;

        [ThreadStatic]
        private static bool _portalUpdateUsesToll;

        [ThreadStatic]
        private static bool _sourcePortalTravelBlocked;

        [ThreadStatic]
        private static object _portalBeingTeleported;

        [ThreadStatic]
        private static bool _checkingNormalEligibility;

        private sealed class PendingTrip
        {
            public DateTime ExpiresUtc;
            public object Inventory;
            public object SourcePortal;
            public object DestinationPortalId;
            public TollRecipe Toll;
            public bool IsUnstable;
            public bool EligibilityOverrideUsed;
        }

        private sealed class PendingPortalDamage
        {
            public DateTime ExpiresUtc;
            public object DestinationPortalId;
            public float DamagePercent;
        }

        private sealed class InventorySnapshot
        {
            public object Inventory;
            public bool HasEligibleRestrictedItem;
            public bool HasAbsoluteRestriction;
            public readonly List<object> Items = new List<object>();
        }

        private sealed class TollRequirement
        {
            public string PrefabName;
            public int Amount;
        }

        private sealed class TollRecipe
        {
            public readonly List<TollRequirement> Requirements = new List<TollRequirement>();
            public bool IsValid = true;
            public string Error;
        }

        private sealed class ParticleVisualState
        {
            public object Particle;
            public PropertyInfo MainProperty;
            public PropertyInfo StartColorProperty;
            public ConstructorInfo GradientConstructor;
            public object OriginalStartColor;
        }

        private sealed class AudioVisualState
        {
            public object AudioSource;
            public PropertyInfo PitchProperty;
            public float OriginalPitch;
        }

        private sealed class PortalVisualState
        {
            public FieldInfo TargetColorField;
            public object OriginalTargetColor;
            public ConstructorInfo ColorConstructor;
            public object Light;
            public PropertyInfo LightColorProperty;
            public object OriginalLightColor;
            public readonly List<ParticleVisualState> Particles = new List<ParticleVisualState>();
            public readonly List<AudioVisualState> AudioSources = new List<AudioVisualState>();
            public DateTime NextAudioCaptureUtc;
            public bool AudioPitchModified;
            public bool ListedAsActive;
            public bool DiagnosticsLogged;
            public bool AudioMissingDiagnosticLogged;
            public bool AudioRecoveryLogged;
            public bool TollEffectActive;
            public float HealthRatio = 1f;
            public bool NextTripWouldBeBlocked;
            public DateTime NextHealthSampleUtc;
            public double PulsePhase;
            public DateTime LastPulseUtc;
        }

        internal static void Install(Harmony harmony, ManualLogSource log)
        {
            _log = log;
            Type teleportWorldType = RequireType("TeleportWorld");
            Type humanoidType = RequireType("Humanoid");
            _playerType = RequireType("Player");
            _wearNTearType = RequireType("WearNTear");
            _hitDataType = RequireType("HitData");
            _zNetSceneType = RequireType("ZNetScene");
            _audioSourceType = AccessTools.TypeByName("UnityEngine.AudioSource");

            MethodInfo portalTeleport = teleportWorldType
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(method => method.Name == "Teleport" &&
                    method.GetParameters().Any(parameter =>
                        parameter.ParameterType.IsAssignableFrom(_playerType) ||
                        _playerType.IsAssignableFrom(parameter.ParameterType)));
            if (portalTeleport == null)
            {
                throw new MissingMethodException("TeleportWorld.Teleport(Player)");
            }

            MethodInfo isTeleportable = humanoidType.GetMethod(
                "IsTeleportable",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new[] { typeof(bool) },
                null);
            if (isTeleportable == null || isTeleportable.ReturnType != typeof(bool))
            {
                throw new MissingMethodException("Humanoid.IsTeleportable(bool)");
            }

            MethodInfo playerTeleportTo = _playerType
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(method => method.Name == "TeleportTo" &&
                    method.DeclaringType == _playerType && method.ReturnType == typeof(bool));
            if (playerTeleportTo == null)
            {
                throw new MissingMethodException("Player.TeleportTo(...)");
            }

            MethodInfo updatePortal = teleportWorldType.GetMethod(
                "UpdatePortal",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                Type.EmptyTypes,
                null);
            if (updatePortal == null)
            {
                throw new MissingMethodException("TeleportWorld.UpdatePortal()");
            }

            HarmonyMethod portalPrefix = PatchMethod(nameof(PortalTeleportPrefix));
            HarmonyMethod portalPostfix = PatchMethod(nameof(PortalTeleportPostfix));
            HarmonyMethod teleportablePostfix = PatchMethod(nameof(HumanoidIsTeleportablePostfix));
            HarmonyMethod teleportToPostfix = PatchMethod(nameof(PlayerTeleportToPostfix));
            HarmonyMethod updatePortalPrefix = PatchMethod(nameof(PortalUpdatePrefix));
            HarmonyMethod updatePortalPostfix = PatchMethod(nameof(PortalUpdatePostfix));

            // A finalizer clears travel context even if the game or another patch throws.
            harmony.Patch(portalTeleport, prefix: portalPrefix, finalizer: portalPostfix);
            harmony.Patch(isTeleportable, postfix: teleportablePostfix);
            harmony.Patch(playerTeleportTo, postfix: teleportToPostfix);
            harmony.Patch(updatePortal, prefix: updatePortalPrefix, postfix: updatePortalPostfix);

            _log.LogInfo("Patched " + portalTeleport.DeclaringType.Name + "." + portalTeleport.Name + ", " +
                         isTeleportable.DeclaringType.Name + "." + isTeleportable.Name + ", and " +
                         playerTeleportTo.DeclaringType.Name + "." + playerTeleportTo.Name +
                         "; toll eligibility is tracked through " + updatePortal.DeclaringType.Name + "." +
                         updatePortal.Name + " and pulsing visuals use the plugin frame loop.");
        }

        private static HarmonyMethod PatchMethod(string name)
        {
            return new HarmonyMethod(typeof(PortalPatches).GetMethod(
                name, BindingFlags.Static | BindingFlags.NonPublic));
        }

        private static Type RequireType(string name)
        {
            Type type = AccessTools.TypeByName(name);
            if (type == null)
            {
                throw new TypeLoadException("Could not find Valheim type " + name + ".");
            }
            return type;
        }

        private static bool PortalTeleportPrefix(object __instance, object[] __args)
        {
            _sourcePortalTravelBlocked = false;
            object player = FindPlayer(__args);
            if (player == null || !IsLocalPlayer(player))
            {
                return true;
            }

            _portalBeingTeleported = __instance;
            RemovePendingTrip(player);
            InventorySnapshot snapshot = ReadInventory(player);
            if (snapshot == null || snapshot.HasAbsoluteRestriction)
            {
                return true;
            }

            bool allowAllItems = ReadBoolField(__instance, "m_allowAllItems");
            bool unstableTravel = !allowAllItems && snapshot.HasEligibleRestrictedItem &&
                                  !IsNormallyTeleportable(player, allowAllItems);
            if (!unstableTravel && !ConfiguredChargeStableTravel)
            {
                return true;
            }

            TollRecipe toll = unstableTravel
                ? GetConfiguredToll()
                : GetConfiguredStableToll();
            if (!HasRequiredToll(snapshot, toll))
            {
                string purpose = unstableTravel
                    ? " to use a portal while carrying metal."
                    : " for stable portal travel.";
                ShowCenterMessage(player, "You need " + DescribeToll(toll) + purpose);
                return false;
            }

            string sourceHealthBlockMessage;
            if (unstableTravel && ShouldBlockSourcePortalTravel(
                    __instance,
                    out sourceHealthBlockMessage))
            {
                _sourcePortalTravelBlocked = true;
                ShowCenterMessage(player, sourceHealthBlockMessage);
                return false;
            }

            SetPendingTrip(
                player,
                snapshot.Inventory,
                __instance,
                GetConnectedPortalId(__instance),
                toll,
                unstableTravel);
            return true;
        }

        private static void PortalTeleportPostfix(object[] __args)
        {
            try
            {
                object player = FindPlayer(__args);
                if (player != null && HasPendingTrip(player))
                {
                    // A successful Player.TeleportTo postfix removes the trip first. If it is
                    // still present here, Valheim rejected or did not start the teleport.
                    RemovePendingTrip(player);
                }
            }
            finally
            {
                _sourcePortalTravelBlocked = false;
                _portalBeingTeleported = null;
            }
        }

        private static void PortalUpdatePrefix(object __instance)
        {
            _portalBeingUpdated = __instance;
            _portalUpdateUsesToll = false;
        }

        private static void PortalUpdatePostfix(object __instance)
        {
            try
            {
                bool useTollEffect = ReferenceEquals(_portalBeingUpdated, __instance) &&
                    _portalUpdateUsesToll;
                SetPortalTollEffect(__instance, useTollEffect);
            }
            catch (Exception exception)
            {
                _log.LogDebug("Could not update the unstable portal effect: " + exception.Message);
            }
            finally
            {
                _portalBeingUpdated = null;
                _portalUpdateUsesToll = false;
            }
        }

        internal static void UpdatePortalVisuals()
        {
            if (ActiveVisualPortals.Count == 0)
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            for (int index = ActiveVisualPortals.Count - 1; index >= 0; index--)
            {
                object portal = ActiveVisualPortals[index].Target;
                if (portal == null)
                {
                    ActiveVisualPortals.RemoveAt(index);
                    continue;
                }

                PortalVisualState state;
                if (!PortalVisualStates.TryGetValue(portal, out state) || !state.TollEffectActive)
                {
                    if (state != null)
                    {
                        state.ListedAsActive = false;
                    }
                    ActiveVisualPortals.RemoveAt(index);
                    continue;
                }

                try
                {
                    RefreshPortalHealthState(portal, state, now, false);
                    float purpleBlend = GetPulseBlend(now, state);
                    ApplyPortalPulseFrame(portal, state, purpleBlend);
                }
                catch (Exception exception)
                {
                    // A destroyed Unity object can leave a live managed wrapper briefly.
                    _log.LogDebug("Stopped animating a portal visual: " + exception.Message);
                    state.TollEffectActive = false;
                    state.ListedAsActive = false;
                    ActiveVisualPortals.RemoveAt(index);
                }
            }
        }

        private static void HumanoidIsTeleportablePostfix(
            object __instance,
            object[] __args,
            ref bool __result)
        {
            if (_checkingNormalEligibility || __instance == null || !_playerType.IsInstanceOfType(__instance) ||
                !IsLocalPlayer(__instance))
            {
                return;
            }

            InventorySnapshot snapshot = ReadInventory(__instance);
            if (snapshot == null || snapshot.HasAbsoluteRestriction)
            {
                return;
            }

            bool allowAllItems = __args != null && __args.Length > 0 &&
                                 __args[0] is bool && (bool)__args[0];
            bool unstableTravel = !allowAllItems && snapshot.HasEligibleRestrictedItem && !__result;
            if (!unstableTravel)
            {
                if (ConfiguredChargeStableTravel &&
                    (_portalBeingUpdated != null || _portalBeingTeleported != null) &&
                    !HasRequiredToll(snapshot, GetConfiguredStableToll()))
                {
                    __result = false;
                }
                return;
            }

            if (__result || !HasRequiredToll(snapshot, GetConfiguredToll()))
            {
                return;
            }

            if (_sourcePortalTravelBlocked)
            {
                return;
            }

            __result = true;

            if (_portalBeingUpdated != null)
            {
                _portalUpdateUsesToll = true;
            }

            PendingTrip trip = GetPendingTrip(__instance);
            if (trip != null)
            {
                // This distinguishes toll-enabled travel from portals/world settings that
                // already allow the inventory for free.
                trip.EligibilityOverrideUsed = true;
            }
        }

        private static void PlayerTeleportToPostfix(object __instance, ref bool __result)
        {
            if (!__result || __instance == null)
            {
                return;
            }

            PendingTrip trip = GetPendingTrip(__instance);
            if (trip == null || (trip.IsUnstable && !trip.EligibilityOverrideUsed))
            {
                return;
            }

            if (!ConsumeToll(trip.Inventory, trip.Toll))
            {
                _log.LogWarning("Portal travel succeeded, but the configured toll could not be removed.");
                RemovePendingTrip(__instance);
                return;
            }

            RemovePendingTrip(__instance);
            string tollDescription = DescribeToll(trip.Toll);
            if (trip.Toll != null && trip.Toll.Requirements.Count > 0)
            {
                ShowCenterMessage(__instance, "The portal consumes " + tollDescription + ".");
            }

            if (!trip.IsUnstable)
            {
                _log.LogInfo("Charged " + tollDescription + " for stable portal travel.");
                return;
            }

            float damagePercent = ConfiguredDamagePercent;
            if (damagePercent > 0f && ConfiguredDamageSource)
            {
                ApplyPortalDamage(trip.SourcePortal, damagePercent);
            }
            if (damagePercent > 0f && ConfiguredDamageDestination && trip.DestinationPortalId != null)
            {
                QueueDestinationDamage(trip.DestinationPortalId, damagePercent);
            }

            _log.LogInfo("Charged " + tollDescription + " for restricted-item portal travel.");
            ApplyPlayerDamage(__instance);
        }

        private static bool IsNormallyTeleportable(object player, bool allowAllItems)
        {
            bool previousCheck = _checkingNormalEligibility;
            try
            {
                // Consult the game's current rules without applying our own toll override.
                // World modifiers and other mods may already permit restricted cargo.
                _checkingNormalEligibility = true;
                MethodInfo method = player.GetType().GetMethod(
                    "IsTeleportable", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new[] { typeof(bool) }, null);
                return method != null && (bool)method.Invoke(player, new object[] { allowAllItems });
            }
            finally
            {
                _checkingNormalEligibility = previousCheck;
            }
        }

        private static object FindPlayer(object[] arguments)
        {
            if (arguments == null || _playerType == null)
            {
                return null;
            }
            return arguments.FirstOrDefault(argument =>
                argument != null && _playerType.IsInstanceOfType(argument));
        }

        private static bool IsLocalPlayer(object player)
        {
            FieldInfo localPlayerField = _playerType.GetField(
                "m_localPlayer", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            object localPlayer = localPlayerField == null ? null : localPlayerField.GetValue(null);
            return localPlayer == null || ReferenceEquals(localPlayer, player);
        }

        private static void SetPortalTollEffect(object portal, bool active)
        {
            if (portal == null)
            {
                return;
            }

            PortalVisualState state;
            if (!PortalVisualStates.TryGetValue(portal, out state))
            {
                if (!active)
                {
                    return;
                }
                state = CapturePortalVisualState(portal);
                PortalVisualStates.Add(portal, state);
            }

            if (state.TollEffectActive == active)
            {
                return;
            }
            state.TollEffectActive = active;
            if (active)
            {
                AddActivePortal(portal, state);
                DateTime now = DateTime.UtcNow;
                state.LastPulseUtc = default(DateTime);
                RefreshPortalHealthState(portal, state, now, true);
                ApplyPortalPulseFrame(portal, state, GetPulseBlend(now, state));
                return;
            }

            RemoveActivePortal(portal, state);
            RestorePortalState(portal, state);
        }

        private static void AddActivePortal(object portal, PortalVisualState state)
        {
            if (state.ListedAsActive)
            {
                return;
            }

            state.ListedAsActive = true;
            ActiveVisualPortals.Add(new WeakReference(portal));
        }

        private static void RemoveActivePortal(object portal, PortalVisualState state)
        {
            state.ListedAsActive = false;
            for (int index = ActiveVisualPortals.Count - 1; index >= 0; index--)
            {
                object candidate = ActiveVisualPortals[index].Target;
                if (candidate == null || ReferenceEquals(candidate, portal))
                {
                    ActiveVisualPortals.RemoveAt(index);
                }
            }
        }

        private static void RestorePortalState(object portal, PortalVisualState state)
        {
            if (state.TargetColorField != null && state.OriginalTargetColor != null)
            {
                state.TargetColorField.SetValue(portal, state.OriginalTargetColor);
            }
            foreach (ParticleVisualState particleState in state.Particles)
            {
                object mainModule = particleState.MainProperty.GetValue(particleState.Particle, null);
                particleState.StartColorProperty.SetValue(
                    mainModule,
                    particleState.OriginalStartColor,
                    null);
            }
            if (state.Light != null && state.LightColorProperty != null)
            {
                state.LightColorProperty.SetValue(state.Light, state.OriginalLightColor, null);
            }
            RestorePortalAudio(state);
        }

        private static void ApplyPortalPulseFrame(
            object portal,
            PortalVisualState state,
            float purpleBlend)
        {
            purpleBlend = GetHealthAdjustedPurpleBlend(state, purpleBlend);
            if (state.ColorConstructor != null)
            {
                object portalColor = CreateBlendedPulseColor(state, purpleBlend);
                float runeBlend = ConfiguredInverseRunePulse ? 1f - purpleBlend : purpleBlend;
                object runeColor = CreateBlendedPulseColor(
                    state,
                    runeBlend,
                    ConfiguredRuneBrightnessMultiplier);
                if (portalColor != null && runeColor != null)
                {
                    if (state.TargetColorField != null)
                    {
                        // Valheim uses m_colorTargetfound for the model emission, which is
                        // where the glowing frame symbols/runes are rendered.
                        state.TargetColorField.SetValue(portal, runeColor);
                    }
                    foreach (ParticleVisualState particleState in state.Particles)
                    {
                        object mainModule = particleState.MainProperty.GetValue(
                            particleState.Particle,
                            null);
                        object gradient = particleState.GradientConstructor.Invoke(new[] { portalColor });
                        particleState.StartColorProperty.SetValue(mainModule, gradient, null);
                    }
                    if (state.Light != null && state.LightColorProperty != null)
                    {
                        state.LightColorProperty.SetValue(state.Light, portalColor, null);
                    }
                }
            }
            ApplyPortalAudioPitch(portal, state, purpleBlend);
        }

        private static void ApplyPortalAudioPitch(
            object portal,
            PortalVisualState state,
            float purpleBlend)
        {
            if (!ConfiguredUnstableSound)
            {
                RestorePortalAudio(state);
                return;
            }

            DateTime now = DateTime.UtcNow;
            if (state.AudioSources.Count == 0 && now >= state.NextAudioCaptureUtc)
            {
                state.NextAudioCaptureUtc = now + AudioCaptureRetryInterval;
                CapturePortalAudioSources(portal, state);
                if (state.AudioSources.Count > 0 && state.AudioMissingDiagnosticLogged &&
                    !state.AudioRecoveryLogged && _log != null)
                {
                    state.AudioRecoveryLogged = true;
                    _log.LogDebug("A late-created portal audio source was discovered; pitch wobble resumed.");
                }
            }

            float minimum = Math.Min(ConfiguredMinimumPitchMultiplier, ConfiguredMaximumPitchMultiplier);
            float maximum = Math.Max(ConfiguredMinimumPitchMultiplier, ConfiguredMaximumPitchMultiplier);
            float multiplier = minimum + (maximum - minimum) * purpleBlend;

            for (int index = state.AudioSources.Count - 1; index >= 0; index--)
            {
                AudioVisualState audioState = state.AudioSources[index];
                try
                {
                    audioState.PitchProperty.SetValue(
                        audioState.AudioSource,
                        audioState.OriginalPitch * multiplier,
                        null);
                    state.AudioPitchModified = true;
                }
                catch
                {
                    // Unity can destroy a child AudioSource before its portal wrapper is collected.
                    state.AudioSources.RemoveAt(index);
                }
            }

        }

        private static void RestorePortalAudio(PortalVisualState state)
        {
            if (!state.AudioPitchModified)
            {
                return;
            }

            foreach (AudioVisualState audioState in state.AudioSources)
            {
                try
                {
                    audioState.PitchProperty.SetValue(
                        audioState.AudioSource,
                        audioState.OriginalPitch,
                        null);
                }
                catch
                {
                    // The portal or its audio child may already be shutting down.
                }
            }
            state.AudioPitchModified = false;
        }

        private static float GetPulseBlend(DateTime utcNow, PortalVisualState state)
        {
            // Keep phase independent of frequency so health changes cannot jump the pulse.
            if (state.LastPulseUtc != default(DateTime))
            {
                double elapsed = Math.Max(0d, (utcNow - state.LastPulseUtc).TotalSeconds);
                state.PulsePhase = (state.PulsePhase +
                    elapsed / GetPulseCycleSeconds(state.HealthRatio)) % 1d;
            }
            state.LastPulseUtc = utcNow;
            return (float)(0.5d - 0.5d * Math.Cos(state.PulsePhase * Math.PI * 2d));
        }

        private static double GetPulseCycleSeconds(float healthRatio)
        {
            if (!ConfiguredHealthSensitiveEffects)
            {
                return 2.6d;
            }

            float clampedHealth = Math.Max(0f, Math.Min(1f, healthRatio));
            float stress = 1f - clampedHealth;
            return 2.6d - 1.95d * stress;
        }

        private static float GetHealthAdjustedPurpleBlend(
            PortalVisualState state,
            float purpleBlend)
        {
            float clampedBlend = Math.Max(0f, Math.Min(1f, purpleBlend));
            if (!ConfiguredHealthSensitiveEffects || state == null)
            {
                return clampedBlend;
            }

            float health = Math.Max(0f, Math.Min(1f, state.HealthRatio));
            float maximumPurple = 1f - 0.55f * (1f - health);
            if (state.NextTripWouldBeBlocked)
            {
                maximumPurple = Math.Min(maximumPurple, 0.25f);
            }
            return clampedBlend * maximumPurple;
        }

        private static void RefreshPortalHealthState(
            object portal,
            PortalVisualState state,
            DateTime utcNow,
            bool force)
        {
            if (!ConfiguredHealthSensitiveEffects)
            {
                state.HealthRatio = 1f;
                state.NextTripWouldBeBlocked = false;
                return;
            }
            if (!force && utcNow < state.NextHealthSampleUtc)
            {
                return;
            }

            state.NextHealthSampleUtc = utcNow + PortalHealthSampleInterval;
            object wearNTear = FindComponent(portal, _wearNTearType);
            float currentHealth;
            float maximumHealth;
            if (wearNTear == null ||
                !TryReadPortalHealth(wearNTear, out currentHealth, out maximumHealth) ||
                maximumHealth <= 0f)
            {
                state.HealthRatio = 1f;
                state.NextTripWouldBeBlocked = false;
                return;
            }

            state.HealthRatio = Math.Max(0f, Math.Min(1f, currentHealth / maximumHealth));
            state.NextTripWouldBeBlocked =
                GetSourcePortalHealthBlockMessage(currentHealth, maximumHealth) != null;
        }

        private static object CreateBlendedPulseColor(
            PortalVisualState state,
            float purpleBlend,
            float brightnessMultiplier = 1f)
        {
            // The endpoints are deliberately somewhat dark. The glow remains visible, but
            // the slow color swing reads as strain rather than a celebratory rainbow effect.
            float orangeWeight = 1f - purpleBlend;
            return state.ColorConstructor.Invoke(new object[]
            {
                (1.00f * orangeWeight + 0.62f * purpleBlend) * brightnessMultiplier,
                (0.12f * orangeWeight + 0.06f * purpleBlend) * brightnessMultiplier,
                (0.015f * orangeWeight + 1.05f * purpleBlend) * brightnessMultiplier,
                1f
            });
        }

        private static PortalVisualState CapturePortalVisualState(object portal)
        {
            PortalVisualState state = new PortalVisualState();
            state.TargetColorField = FindField(portal.GetType(), "m_colorTargetfound");
            if (state.TargetColorField != null)
            {
                state.OriginalTargetColor = state.TargetColorField.GetValue(portal);
                state.ColorConstructor = state.TargetColorField.FieldType.GetConstructor(
                    new[] { typeof(float), typeof(float), typeof(float), typeof(float) });
            }

            object effectFade = ReadField(portal, "m_target_found");
            IEnumerable particles = effectFade == null ? null : ReadField(effectFade, "m_particles") as IEnumerable;
            if (particles != null && state.TargetColorField != null)
            {
                foreach (object particle in particles)
                {
                    if (particle == null)
                    {
                        continue;
                    }

                    PropertyInfo mainProperty = particle.GetType().GetProperty(
                        "main", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    object mainModule = mainProperty == null ? null : mainProperty.GetValue(particle, null);
                    PropertyInfo startColorProperty = mainModule == null
                        ? null
                        : mainModule.GetType().GetProperty(
                            "startColor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (startColorProperty == null || !startColorProperty.CanRead || !startColorProperty.CanWrite)
                    {
                        continue;
                    }

                    ConstructorInfo gradientConstructor = startColorProperty.PropertyType.GetConstructor(
                        new[] { state.TargetColorField.FieldType });
                    if (gradientConstructor == null)
                    {
                        continue;
                    }

                    state.Particles.Add(new ParticleVisualState
                    {
                        Particle = particle,
                        MainProperty = mainProperty,
                        StartColorProperty = startColorProperty,
                        GradientConstructor = gradientConstructor,
                        OriginalStartColor = startColorProperty.GetValue(mainModule, null)
                    });
                }
            }

            state.Light = effectFade == null ? null : ReadField(effectFade, "m_light");
            if (state.Light != null)
            {
                state.LightColorProperty = state.Light.GetType().GetProperty(
                    "color", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (state.LightColorProperty != null && state.LightColorProperty.CanRead &&
                    state.LightColorProperty.CanWrite)
                {
                    state.OriginalLightColor = state.LightColorProperty.GetValue(state.Light, null);
                }
                else
                {
                    state.LightColorProperty = null;
                }
            }

            CapturePortalAudioSources(portal, state);
            state.NextAudioCaptureUtc = DateTime.UtcNow + AudioCaptureRetryInterval;
            LogMissingPortalComponents(state);

            return state;
        }

        private static void LogMissingPortalComponents(PortalVisualState state)
        {
            if (state.DiagnosticsLogged)
            {
                return;
            }
            state.DiagnosticsLogged = true;

            List<string> missing = new List<string>();
            if (state.TargetColorField == null || state.ColorConstructor == null)
            {
                missing.Add("frame rune color");
            }
            if (state.Particles.Count == 0)
            {
                missing.Add("particle system");
            }
            if (state.Light == null || state.LightColorProperty == null)
            {
                missing.Add("portal light");
            }
            if (state.AudioSources.Count == 0)
            {
                missing.Add("audio source");
                state.AudioMissingDiagnosticLogged = true;
            }

            if (missing.Count > 0 && _log != null)
            {
                _log.LogDebug(
                    "Portal instability compatibility: could not find " +
                    string.Join(", ", missing.ToArray()) +
                    ". Available effects will continue; missing audio will be retried.");
            }
        }

        private static void CapturePortalAudioSources(object portal, PortalVisualState state)
        {
            if (_audioSourceType == null)
            {
                return;
            }

            MethodInfo getComponents = portal.GetType()
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(method =>
                {
                    ParameterInfo[] parameters = method.GetParameters();
                    return method.Name == "GetComponentsInChildren" && !method.IsGenericMethod &&
                           parameters.Length == 2 && parameters[0].ParameterType == typeof(Type) &&
                           parameters[1].ParameterType == typeof(bool);
                });
            object[] arguments = { _audioSourceType, true };
            if (getComponents == null)
            {
                getComponents = portal.GetType()
                    .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(method =>
                    {
                        ParameterInfo[] parameters = method.GetParameters();
                        return method.Name == "GetComponentsInChildren" && !method.IsGenericMethod &&
                               parameters.Length == 1 && parameters[0].ParameterType == typeof(Type);
                    });
                arguments = new object[] { _audioSourceType };
            }
            if (getComponents == null)
            {
                return;
            }

            IEnumerable audioSources = getComponents.Invoke(portal, arguments) as IEnumerable;
            if (audioSources == null)
            {
                return;
            }

            foreach (object audioSource in audioSources)
            {
                if (audioSource == null)
                {
                    continue;
                }

                PropertyInfo pitchProperty = audioSource.GetType().GetProperty(
                    "pitch", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (pitchProperty == null || !pitchProperty.CanRead || !pitchProperty.CanWrite)
                {
                    continue;
                }

                state.AudioSources.Add(new AudioVisualState
                {
                    AudioSource = audioSource,
                    PitchProperty = pitchProperty,
                    OriginalPitch = Convert.ToSingle(pitchProperty.GetValue(audioSource, null))
                });
            }
        }

        internal static void RestorePortalVisuals()
        {
            object[] portals = ActiveVisualPortals
                .Select(reference => reference.Target)
                .Where(portal => portal != null)
                .ToArray();
            ActiveVisualPortals.Clear();

            foreach (object portal in portals)
            {
                try
                {
                    PortalVisualState state;
                    if (!PortalVisualStates.TryGetValue(portal, out state))
                    {
                        continue;
                    }
                    state.ListedAsActive = false;
                    state.TollEffectActive = false;
                    RestorePortalState(portal, state);
                }
                catch
                {
                    // A portal may be in the middle of being destroyed during shutdown.
                }
            }
        }

        private static int ConfiguredCoreCost
        {
            get
            {
                return Math.Max(0, UnstablePortalsMetalTransportPlugin.SurtlingCoreCost == null
                    ? 1
                    : UnstablePortalsMetalTransportPlugin.SurtlingCoreCost.Value);
            }
        }

        private static int ConfiguredEyeCost
        {
            get
            {
                return Math.Max(0, UnstablePortalsMetalTransportPlugin.GreydwarfEyeCost == null
                    ? 5
                    : UnstablePortalsMetalTransportPlugin.GreydwarfEyeCost.Value);
            }
        }

        private static bool ConfiguredChargeStableTravel
        {
            get
            {
                return UnstablePortalsMetalTransportPlugin.ChargeStableTravel != null &&
                       UnstablePortalsMetalTransportPlugin.ChargeStableTravel.Value;
            }
        }

        private static float ConfiguredDamagePercent
        {
            get
            {
                float value = UnstablePortalsMetalTransportPlugin.PortalDamagePercent == null
                    ? 10f
                    : UnstablePortalsMetalTransportPlugin.PortalDamagePercent.Value;
                return Math.Max(0f, Math.Min(100f, value));
            }
        }

        private static bool ConfiguredDamageSource
        {
            get
            {
                return UnstablePortalsMetalTransportPlugin.DamageSourcePortal == null ||
                       UnstablePortalsMetalTransportPlugin.DamageSourcePortal.Value;
            }
        }

        private static bool ConfiguredDamageDestination
        {
            get
            {
                return UnstablePortalsMetalTransportPlugin.DamageDestinationPortal == null ||
                       UnstablePortalsMetalTransportPlugin.DamageDestinationPortal.Value;
            }
        }

        private static bool ConfiguredPreventSourcePortalDestruction
        {
            get
            {
                return UnstablePortalsMetalTransportPlugin.PreventSourcePortalDestruction != null &&
                       UnstablePortalsMetalTransportPlugin.PreventSourcePortalDestruction.Value;
            }
        }

        private static float ConfiguredMinimumSourcePortalHealthPercent
        {
            get
            {
                float value = UnstablePortalsMetalTransportPlugin.MinimumSourcePortalHealthPercent == null
                    ? 0f
                    : UnstablePortalsMetalTransportPlugin.MinimumSourcePortalHealthPercent.Value;
                return Math.Max(0f, Math.Min(100f, value));
            }
        }

        private static float ConfiguredPlayerDamageMaxHealthPercent
        {
            get
            {
                float value = UnstablePortalsMetalTransportPlugin.PlayerDamageMaxHealthPercent == null
                    ? 0f
                    : UnstablePortalsMetalTransportPlugin.PlayerDamageMaxHealthPercent.Value;
                return Math.Max(0f, Math.Min(100f, value));
            }
        }

        private static float ConfiguredPlayerDamageCurrentHealthPercent
        {
            get
            {
                float value = UnstablePortalsMetalTransportPlugin.PlayerDamageCurrentHealthPercent == null
                    ? 0f
                    : UnstablePortalsMetalTransportPlugin.PlayerDamageCurrentHealthPercent.Value;
                return Math.Max(0f, Math.Min(100f, value));
            }
        }

        private static float ConfiguredPlayerDamageFlat
        {
            get
            {
                float value = UnstablePortalsMetalTransportPlugin.PlayerDamageFlat == null
                    ? 0f
                    : UnstablePortalsMetalTransportPlugin.PlayerDamageFlat.Value;
                return Math.Max(0f, Math.Min(10000f, value));
            }
        }

        private static bool ConfiguredPreventPlayerDeath
        {
            get
            {
                return UnstablePortalsMetalTransportPlugin.PreventPlayerDeath != null &&
                       UnstablePortalsMetalTransportPlugin.PreventPlayerDeath.Value;
            }
        }

        private static bool ConfiguredInverseRunePulse
        {
            get
            {
                return UnstablePortalsMetalTransportPlugin.InverseRunePulse == null ||
                       UnstablePortalsMetalTransportPlugin.InverseRunePulse.Value;
            }
        }

        private static float ConfiguredRuneBrightnessMultiplier
        {
            get
            {
                float value = UnstablePortalsMetalTransportPlugin.RuneBrightnessMultiplier == null
                    ? 3f
                    : UnstablePortalsMetalTransportPlugin.RuneBrightnessMultiplier.Value;
                return Math.Max(0.5f, Math.Min(10f, value));
            }
        }

        private static bool ConfiguredHealthSensitiveEffects
        {
            get
            {
                return UnstablePortalsMetalTransportPlugin.EnableHealthSensitiveEffects == null ||
                       UnstablePortalsMetalTransportPlugin.EnableHealthSensitiveEffects.Value;
            }
        }

        private static bool ConfiguredUnstableSound
        {
            get
            {
                return UnstablePortalsMetalTransportPlugin.EnableUnstableSound == null ||
                       UnstablePortalsMetalTransportPlugin.EnableUnstableSound.Value;
            }
        }

        private static float ConfiguredMinimumPitchMultiplier
        {
            get
            {
                float value = UnstablePortalsMetalTransportPlugin.MinimumPitchMultiplier == null
                    ? 0.82f
                    : UnstablePortalsMetalTransportPlugin.MinimumPitchMultiplier.Value;
                return Math.Max(0.5f, Math.Min(1.5f, value));
            }
        }

        private static float ConfiguredMaximumPitchMultiplier
        {
            get
            {
                float value = UnstablePortalsMetalTransportPlugin.MaximumPitchMultiplier == null
                    ? 0.96f
                    : UnstablePortalsMetalTransportPlugin.MaximumPitchMultiplier.Value;
                return Math.Max(0.5f, Math.Min(1.5f, value));
            }
        }

        private static TollRecipe GetConfiguredToll()
        {
            string customCosts = UnstablePortalsMetalTransportPlugin.CustomItemCosts == null
                ? ""
                : (UnstablePortalsMetalTransportPlugin.CustomItemCosts.Value ?? "").Trim();
            int coreCost = ConfiguredCoreCost;
            int eyeCost = ConfiguredEyeCost;
            if (_cachedTollRecipe != null &&
                string.Equals(customCosts, _cachedCustomItemCosts, StringComparison.Ordinal) &&
                coreCost == _cachedCoreCost && eyeCost == _cachedEyeCost)
            {
                return _cachedTollRecipe;
            }

            TollRecipe recipe = string.IsNullOrWhiteSpace(customCosts)
                ? CreateLegacyTollRecipe(coreCost, eyeCost)
                : ParseCustomTollRecipe(customCosts);
            _cachedCustomItemCosts = customCosts;
            _cachedCoreCost = coreCost;
            _cachedEyeCost = eyeCost;
            _cachedTollRecipe = recipe;

            if (!recipe.IsValid && !string.Equals(
                    _lastTollConfigurationWarning,
                    customCosts,
                    StringComparison.Ordinal))
            {
                _lastTollConfigurationWarning = customCosts;
                _log.LogWarning(
                    "Invalid Toll.CustomItemCosts configuration: " + recipe.Error +
                    " Restricted-item portal travel will remain blocked until it is corrected.");
            }

            return recipe;
        }

        private static TollRecipe GetConfiguredStableToll()
        {
            string configuredCosts = UnstablePortalsMetalTransportPlugin.StableTravelItemCosts == null
                ? "GreydwarfEye:5"
                : (UnstablePortalsMetalTransportPlugin.StableTravelItemCosts.Value ?? "").Trim();
            if (_cachedStableTollRecipe != null && string.Equals(
                    configuredCosts,
                    _cachedStableItemCosts,
                    StringComparison.Ordinal))
            {
                return _cachedStableTollRecipe;
            }

            TollRecipe recipe = string.IsNullOrWhiteSpace(configuredCosts)
                ? new TollRecipe()
                : ParseCustomTollRecipe(configuredCosts);
            _cachedStableItemCosts = configuredCosts;
            _cachedStableTollRecipe = recipe;

            if (!recipe.IsValid && !string.Equals(
                    _lastStableTollConfigurationWarning,
                    configuredCosts,
                    StringComparison.Ordinal))
            {
                _lastStableTollConfigurationWarning = configuredCosts;
                _log.LogWarning(
                    "Invalid Toll.StableTravelItemCosts configuration: " + recipe.Error +
                    " Stable portal travel will remain blocked until it is corrected.");
            }

            return recipe;
        }

        private static TollRecipe CreateLegacyTollRecipe(int coreCost, int eyeCost)
        {
            TollRecipe recipe = new TollRecipe();
            if (coreCost > 0)
            {
                recipe.Requirements.Add(new TollRequirement
                {
                    PrefabName = CorePrefabName,
                    Amount = coreCost
                });
            }
            if (eyeCost > 0)
            {
                recipe.Requirements.Add(new TollRequirement
                {
                    PrefabName = EyePrefabName,
                    Amount = eyeCost
                });
            }
            return recipe;
        }

        private static TollRecipe ParseCustomTollRecipe(string configuredValue)
        {
            TollRecipe recipe = new TollRecipe();
            Dictionary<string, TollRequirement> requirements =
                new Dictionary<string, TollRequirement>(StringComparer.OrdinalIgnoreCase);
            string[] entries = configuredValue.Split(new[] { ',', ';' });
            foreach (string untrimmedEntry in entries)
            {
                string entry = untrimmedEntry.Trim();
                int separator = entry.IndexOf(':');
                if (entry.Length == 0 || separator <= 0 || separator != entry.LastIndexOf(':'))
                {
                    return InvalidTollRecipe(
                        "each entry must use PrefabName:Quantity (problem entry: '" + entry + "').");
                }

                string prefabName = entry.Substring(0, separator).Trim();
                string amountText = entry.Substring(separator + 1).Trim();
                int amount;
                if (prefabName.Length == 0 || !int.TryParse(amountText, out amount) || amount <= 0)
                {
                    return InvalidTollRecipe(
                        "quantities must be positive whole numbers (problem entry: '" + entry + "').");
                }

                TollRequirement requirement;
                if (requirements.TryGetValue(prefabName, out requirement))
                {
                    if (requirement.Amount > int.MaxValue - amount)
                    {
                        return InvalidTollRecipe(
                            "the combined quantity for '" + prefabName + "' is too large.");
                    }
                    requirement.Amount += amount;
                    continue;
                }

                requirement = new TollRequirement
                {
                    PrefabName = prefabName,
                    Amount = amount
                };
                requirements.Add(prefabName, requirement);
                recipe.Requirements.Add(requirement);
            }
            return recipe;
        }

        private static TollRecipe InvalidTollRecipe(string error)
        {
            return new TollRecipe
            {
                IsValid = false,
                Error = error
            };
        }

        private static bool HasRequiredToll(InventorySnapshot snapshot, TollRecipe toll)
        {
            if (snapshot == null || toll == null || !toll.IsValid)
            {
                return false;
            }

            return toll.Requirements.All(requirement =>
                CountItems(snapshot.Items, item => ItemMatchesRequirement(item, requirement)) >=
                requirement.Amount);
        }

        private static string DescribeToll(TollRecipe toll)
        {
            if (toll == null || !toll.IsValid)
            {
                return "a valid configured toll";
            }

            List<string> parts = toll.Requirements
                .Select(DescribeTollRequirement)
                .ToList();
            if (parts.Count == 0)
            {
                return "no items";
            }
            if (parts.Count == 1)
            {
                return parts[0];
            }
            if (parts.Count == 2)
            {
                return parts[0] + " and " + parts[1];
            }
            return string.Join(", ", parts.Take(parts.Count - 1).ToArray()) +
                   ", and " + parts[parts.Count - 1];
        }

        private static string DescribeTollRequirement(TollRequirement requirement)
        {
            if (string.Equals(
                    requirement.PrefabName,
                    CorePrefabName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return requirement.Amount + " Surtling " +
                       (requirement.Amount == 1 ? "Core" : "Cores");
            }
            if (string.Equals(
                    requirement.PrefabName,
                    EyePrefabName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return requirement.Amount + " Greydwarf " +
                       (requirement.Amount == 1 ? "Eye" : "Eyes");
            }
            return requirement.Amount + " " + requirement.PrefabName;
        }

        private static object GetConnectedPortalId(object portal)
        {
            try
            {
                object nview = ReadField(portal, "m_nview");
                if (nview == null)
                {
                    return null;
                }

                MethodInfo getZdo = nview.GetType().GetMethod(
                    "GetZDO", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, Type.EmptyTypes, null);
                object zdo = getZdo == null ? null : getZdo.Invoke(nview, null);
                if (zdo == null)
                {
                    return null;
                }

                MethodInfo getConnection = zdo.GetType()
                    .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(method =>
                    {
                        ParameterInfo[] parameters = method.GetParameters();
                        return method.Name == "GetConnectionZDOID" && parameters.Length == 1 &&
                               parameters[0].ParameterType.IsEnum;
                    });
                if (getConnection == null)
                {
                    return null;
                }

                Type connectionType = getConnection.GetParameters()[0].ParameterType;
                object portalConnection = Enum.Parse(connectionType, "Portal", true);
                object destinationId = getConnection.Invoke(zdo, new[] { portalConnection });
                return IsNoneZdoId(destinationId) ? null : destinationId;
            }
            catch (Exception exception)
            {
                _log.LogDebug("Could not resolve the destination portal: " + exception.Message);
                return null;
            }
        }

        private static bool IsNoneZdoId(object zdoId)
        {
            if (zdoId == null)
            {
                return true;
            }
            MethodInfo isNone = zdoId.GetType().GetMethod(
                "IsNone", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null);
            return isNone != null && Convert.ToBoolean(isNone.Invoke(zdoId, null));
        }

        private static void QueueDestinationDamage(object destinationPortalId, float damagePercent)
        {
            PendingDestinationDamage.Add(new PendingPortalDamage
            {
                ExpiresUtc = DateTime.UtcNow + PendingDamageLifetime,
                DestinationPortalId = destinationPortalId,
                DamagePercent = damagePercent
            });
            _nextDamagePollUtc = DateTime.MinValue;
        }

        internal static void UpdatePendingPortalDamage()
        {
            if (PendingDestinationDamage.Count == 0 || DateTime.UtcNow < _nextDamagePollUtc)
            {
                return;
            }

            _nextDamagePollUtc = DateTime.UtcNow + TimeSpan.FromMilliseconds(250);
            for (int index = PendingDestinationDamage.Count - 1; index >= 0; index--)
            {
                PendingPortalDamage pending = PendingDestinationDamage[index];
                if (pending.ExpiresUtc < DateTime.UtcNow)
                {
                    _log.LogWarning("Destination portal did not load in time; its toll damage was not applied.");
                    PendingDestinationDamage.RemoveAt(index);
                    continue;
                }

                object destination = FindLoadedZNetObject(pending.DestinationPortalId);
                if (destination != null && ApplyPortalDamage(destination, pending.DamagePercent))
                {
                    PendingDestinationDamage.RemoveAt(index);
                }
            }
        }

        internal static void ClearPendingPortalDamage()
        {
            PendingDestinationDamage.Clear();
            _nextDamagePollUtc = DateTime.MinValue;
        }

        private static object FindLoadedZNetObject(object zdoId)
        {
            try
            {
                if (_zNetSceneType == null || zdoId == null)
                {
                    return null;
                }

                FieldInfo instanceField = _zNetSceneType.GetField(
                    "instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                PropertyInfo instanceProperty = _zNetSceneType.GetProperty(
                    "instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                object scene = instanceField != null
                    ? instanceField.GetValue(null)
                    : (instanceProperty == null ? null : instanceProperty.GetValue(null, null));
                if (scene == null)
                {
                    return null;
                }

                MethodInfo findInstance = _zNetSceneType
                    .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(method =>
                    {
                        ParameterInfo[] parameters = method.GetParameters();
                        return method.Name == "FindInstance" && parameters.Length == 1 &&
                               parameters[0].ParameterType.IsInstanceOfType(zdoId);
                    });
                return findInstance == null ? null : findInstance.Invoke(scene, new[] { zdoId });
            }
            catch (Exception exception)
            {
                _log.LogDebug("Could not look up the destination portal: " + exception.Message);
                return null;
            }
        }

        private static bool ApplyPortalDamage(object portalOrGameObject, float damagePercent)
        {
            try
            {
                object wearNTear = FindComponent(portalOrGameObject, _wearNTearType);
                if (wearNTear == null || _hitDataType == null)
                {
                    return false;
                }

                object maximumHealthValue = ReadField(wearNTear, "m_health");
                float maximumHealth = maximumHealthValue == null
                    ? 0f
                    : Convert.ToSingle(maximumHealthValue);
                float damage = maximumHealth * damagePercent / 100f;
                if (damage <= 0f)
                {
                    return true;
                }

                object hit = CreateRawDamageHit(damage);
                if (hit == null)
                {
                    return false;
                }

                SetHitPoint(hit, wearNTear);
                SetEnumField(hit, "m_hitType", "Structural");

                MethodInfo damageMethod = wearNTear.GetType().GetMethod(
                    "Damage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new[] { _hitDataType }, null);
                if (damageMethod == null)
                {
                    return false;
                }
                damageMethod.Invoke(wearNTear, new[] { hit });
                return true;
            }
            catch (Exception exception)
            {
                _log.LogWarning("Could not damage a toll portal: " + exception.Message);
                return false;
            }
        }

        private static bool ShouldBlockSourcePortalTravel(
            object sourcePortal,
            out string message)
        {
            message = null;
            if (!ConfiguredPreventSourcePortalDestruction || !ConfiguredDamageSource ||
                ConfiguredDamagePercent <= 0f)
            {
                return false;
            }

            try
            {
                object wearNTear = FindComponent(sourcePortal, _wearNTearType);
                float currentHealth;
                float maximumHealth;
                if (wearNTear == null ||
                    !TryReadPortalHealth(wearNTear, out currentHealth, out maximumHealth))
                {
                    message = "Travel blocked: cannot verify source portal health while source protection is enabled.";
                    return true;
                }

                message = GetSourcePortalHealthBlockMessage(currentHealth, maximumHealth);
                return message != null;
            }
            catch (Exception exception)
            {
                _log.LogDebug(
                    "Source-portal destruction prevention could not inspect the portal: " +
                    exception.Message);
                message = "Travel blocked: cannot verify source portal health while source protection is enabled.";
                return true;
            }
        }

        private static string GetSourcePortalHealthBlockMessage(
            float currentHealth,
            float maximumHealth)
        {
            if (!ConfiguredPreventSourcePortalDestruction || !ConfiguredDamageSource ||
                ConfiguredDamagePercent <= 0f || maximumHealth <= 0f)
            {
                return null;
            }

            float damage = maximumHealth * ConfiguredDamagePercent / 100f;
            float remainingHealth = currentHealth - damage;
            if (remainingHealth <= 0f)
            {
                return "Travel blocked: the instability would destroy this portal.";
            }

            float remainingPercent = remainingHealth / maximumHealth * 100f;
            if (remainingPercent + 0.0001f < ConfiguredMinimumSourcePortalHealthPercent)
            {
                return "Travel blocked: source portal health would fall below the " +
                       ConfiguredMinimumSourcePortalHealthPercent.ToString("0.##") +
                       "% reserve.";
            }
            return null;
        }

        private static bool TryReadPortalHealth(
            object wearNTear,
            out float currentHealth,
            out float maximumHealth)
        {
            return TryReadPortalHealthCore(wearNTear, out currentHealth, out maximumHealth) &&
                maximumHealth > 0f && !float.IsNaN(maximumHealth) && !float.IsInfinity(maximumHealth) &&
                currentHealth >= 0f && !float.IsNaN(currentHealth) && !float.IsInfinity(currentHealth);
        }

        private static bool TryReadPortalHealthCore(
            object wearNTear,
            out float currentHealth,
            out float maximumHealth)
        {
            currentHealth = 0f;
            maximumHealth = 0f;

            object maximumHealthValue = ReadField(wearNTear, "m_health");
            if (maximumHealthValue == null)
            {
                return false;
            }
            maximumHealth = Convert.ToSingle(maximumHealthValue);
            if (maximumHealth <= 0f || float.IsNaN(maximumHealth) || float.IsInfinity(maximumHealth))
            {
                return false;
            }

            if (TryInvokeFloatMethod(wearNTear, "GetHealth", out currentHealth) &&
                !float.IsNaN(currentHealth) && !float.IsInfinity(currentHealth))
            {
                return true;
            }

            float healthPercentage;
            if (TryInvokeFloatMethod(wearNTear, "GetHealthPercentage", out healthPercentage) &&
                !float.IsNaN(healthPercentage) && !float.IsInfinity(healthPercentage))
            {
                currentHealth = maximumHealth * healthPercentage;
                return true;
            }

            PropertyInfo currentHealthProperty = wearNTear.GetType().GetProperty(
                "CurrentHealth", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (currentHealthProperty != null && currentHealthProperty.CanRead)
            {
                currentHealth = Convert.ToSingle(currentHealthProperty.GetValue(wearNTear, null));
                return true;
            }

            FieldInfo currentHealthField = FindField(wearNTear.GetType(), "CurrentHealth");
            if (currentHealthField != null)
            {
                currentHealth = Convert.ToSingle(currentHealthField.GetValue(wearNTear));
                return true;
            }

            return TryReadWearNTearZdoHealth(wearNTear, maximumHealth, out currentHealth);
        }

        private static bool TryReadWearNTearZdoHealth(
            object wearNTear,
            float maximumHealth,
            out float currentHealth)
        {
            currentHealth = 0f;
            object nview = ReadField(wearNTear, "m_nview");
            if (nview == null)
            {
                return false;
            }

            MethodInfo getZdo = nview.GetType().GetMethod(
                "GetZDO", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null);
            object zdo = getZdo == null ? null : getZdo.Invoke(nview, null);
            if (zdo == null)
            {
                return false;
            }

            Type zdoVarsType = AccessTools.TypeByName("ZDOVars");
            FieldInfo healthHashField = zdoVarsType == null
                ? null
                : zdoVarsType.GetField(
                    "s_health", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            object healthKey = healthHashField == null ? null : healthHashField.GetValue(null);

            MethodInfo getFloat = zdo.GetType()
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(method =>
                {
                    ParameterInfo[] parameters = method.GetParameters();
                    return method.Name == "GetFloat" && parameters.Length == 2 &&
                           parameters[1].ParameterType == typeof(float) &&
                           ((healthKey != null && parameters[0].ParameterType.IsInstanceOfType(healthKey)) ||
                            parameters[0].ParameterType == typeof(string));
                });
            if (getFloat == null)
            {
                return false;
            }

            object key = getFloat.GetParameters()[0].ParameterType == typeof(string)
                ? (object)"health"
                : healthKey;
            if (key == null)
            {
                return false;
            }

            currentHealth = Convert.ToSingle(getFloat.Invoke(zdo, new[] { key, (object)maximumHealth }));
            return true;
        }

        private static void ApplyPlayerDamage(object player)
        {
            float maxHealthPercent = ConfiguredPlayerDamageMaxHealthPercent;
            float currentHealthPercent = ConfiguredPlayerDamageCurrentHealthPercent;
            float flatDamage = ConfiguredPlayerDamageFlat;
            if (maxHealthPercent <= 0f && currentHealthPercent <= 0f && flatDamage <= 0f)
            {
                return;
            }

            try
            {
                float currentHealth;
                float maximumHealth;
                if (!TryInvokeFloatMethod(player, "GetHealth", out currentHealth) ||
                    !TryInvokeFloatMethod(player, "GetMaxHealth", out maximumHealth))
                {
                    _log.LogWarning("Could not read player health, so portal player damage was not applied.");
                    return;
                }

                float damage = maximumHealth * maxHealthPercent / 100f +
                               currentHealth * currentHealthPercent / 100f +
                               flatDamage;
                if (ConfiguredPreventPlayerDeath)
                {
                    damage = Math.Min(damage, Math.Max(0f, currentHealth - 1f));
                }
                if (damage <= 0f)
                {
                    return;
                }

                object hit = CreateRawDamageHit(damage);
                if (hit == null)
                {
                    _log.LogWarning("Could not create player portal damage data.");
                    return;
                }

                SetHitPoint(hit, player);
                SetBoolFieldIfPresent(hit, "m_blockable", false);
                SetBoolFieldIfPresent(hit, "m_dodgeable", false);
                SetBoolFieldIfPresent(hit, "m_ignorePVP", true);

                MethodInfo damageMethod = player.GetType().GetMethod(
                    "Damage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new[] { _hitDataType }, null);
                if (damageMethod == null)
                {
                    _log.LogWarning("Could not find the player damage method.");
                    return;
                }

                damageMethod.Invoke(player, new[] { hit });
                _log.LogInfo(
                    "Applied " + damage.ToString("0.##") +
                    " configured player damage after restricted-item portal travel.");
            }
            catch (Exception exception)
            {
                _log.LogWarning("Could not damage the player after portal travel: " + exception.Message);
            }
        }

        private static object CreateRawDamageHit(float damage)
        {
            if (_hitDataType == null)
            {
                return null;
            }

            ConstructorInfo hitConstructor = _hitDataType.GetConstructor(new[] { typeof(float) });
            object hit = hitConstructor == null
                ? Activator.CreateInstance(_hitDataType)
                : hitConstructor.Invoke(new object[] { damage });
            if (hitConstructor != null)
            {
                return hit;
            }

            object damageTypes = ReadField(hit, "m_damage");
            FieldInfo rawDamage = damageTypes == null
                ? null
                : FindField(damageTypes.GetType(), "m_damage");
            FieldInfo hitDamage = FindField(hit.GetType(), "m_damage");
            if (rawDamage == null || hitDamage == null)
            {
                return null;
            }

            rawDamage.SetValue(damageTypes, damage);
            hitDamage.SetValue(hit, damageTypes);
            return hit;
        }

        private static bool TryInvokeFloatMethod(object instance, string methodName, out float value)
        {
            value = 0f;
            if (instance == null)
            {
                return false;
            }

            MethodInfo method = instance.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                Type.EmptyTypes,
                null);
            if (method == null)
            {
                return false;
            }

            object result = method.Invoke(instance, null);
            if (result == null)
            {
                return false;
            }

            value = Convert.ToSingle(result);
            return true;
        }

        private static void SetBoolFieldIfPresent(object instance, string fieldName, bool value)
        {
            FieldInfo field = FindField(instance.GetType(), fieldName);
            if (field != null && field.FieldType == typeof(bool))
            {
                field.SetValue(instance, value);
            }
        }

        private static object FindComponent(object instance, Type componentType)
        {
            if (instance == null || componentType == null)
            {
                return null;
            }
            if (componentType.IsInstanceOfType(instance))
            {
                return instance;
            }

            MethodInfo getComponent = instance.GetType().GetMethod(
                "GetComponent", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, new[] { typeof(Type) }, null);
            object component = getComponent == null
                ? null
                : getComponent.Invoke(instance, new object[] { componentType });
            if (component != null)
            {
                return component;
            }

            PropertyInfo gameObjectProperty = instance.GetType().GetProperty(
                "gameObject", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            object gameObject = gameObjectProperty == null ? null : gameObjectProperty.GetValue(instance, null);
            if (gameObject == null || ReferenceEquals(gameObject, instance))
            {
                return null;
            }
            return FindComponent(gameObject, componentType);
        }

        private static void SetHitPoint(object hit, object component)
        {
            FieldInfo pointField = FindField(hit.GetType(), "m_point");
            PropertyInfo transformProperty = component.GetType().GetProperty(
                "transform", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            object transform = transformProperty == null ? null : transformProperty.GetValue(component, null);
            PropertyInfo positionProperty = transform == null
                ? null
                : transform.GetType().GetProperty(
                    "position", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            object position = positionProperty == null ? null : positionProperty.GetValue(transform, null);
            if (pointField != null && position != null && pointField.FieldType.IsInstanceOfType(position))
            {
                pointField.SetValue(hit, position);
            }
        }

        private static void SetEnumField(object instance, string fieldName, string value)
        {
            FieldInfo field = FindField(instance.GetType(), fieldName);
            if (field != null && field.FieldType.IsEnum)
            {
                field.SetValue(instance, Enum.Parse(field.FieldType, value, true));
            }
        }

        private static InventorySnapshot ReadInventory(object humanoid)
        {
            try
            {
                MethodInfo getInventory = humanoid.GetType().GetMethod(
                    "GetInventory", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                object inventory = getInventory == null ? null : getInventory.Invoke(humanoid, null);
                if (inventory == null)
                {
                    return null;
                }

                IEnumerable items = GetAllItems(inventory);
                if (items == null)
                {
                    return null;
                }

                InventorySnapshot snapshot = new InventorySnapshot { Inventory = inventory };
                foreach (object item in items)
                {
                    if (item == null)
                    {
                        continue;
                    }

                    int stack = ReadIntField(item, "m_stack", 1);
                    if (stack <= 0)
                    {
                        continue;
                    }
                    snapshot.Items.Add(item);

                    object shared = ReadField(item, "m_shared");
                    if (shared == null)
                    {
                        continue;
                    }

                    int toolTier = ReadIntField(shared, "m_toolTier", 0);
                    if (toolTier >= 1000)
                    {
                        snapshot.HasAbsoluteRestriction = true;
                    }
                    else if (!ReadBoolField(shared, "m_teleportable"))
                    {
                        snapshot.HasEligibleRestrictedItem = true;
                    }
                }
                return snapshot;
            }
            catch (Exception exception)
            {
                _log.LogWarning("Could not inspect player inventory: " + exception.Message);
                return null;
            }
        }

        private static IEnumerable GetAllItems(object inventory)
        {
            MethodInfo getAllItems = inventory.GetType().GetMethod(
                "GetAllItems", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null);
            return getAllItems == null ? null : getAllItems.Invoke(inventory, null) as IEnumerable;
        }

        private sealed class TollDebit
        {
            public object Item;
            public FieldInfo StackField;
            public int OriginalStack;
            public int Amount;
        }

        private static bool ConsumeToll(object inventory, TollRecipe toll)
        {
            IList liveItems = null;
            object[] originalItems = null;
            List<TollDebit> plan = new List<TollDebit>();
            bool mutationStarted = false;
            try
            {
                if (toll == null || !toll.IsValid)
                {
                    return false;
                }
                if (toll.Requirements.Count == 0)
                {
                    return true;
                }

                // Valheim exposes its mutable inventory list through GetAllItems. Keep
                // both membership and stack snapshots so a later failure can be undone.
                liveItems = GetAllItems(inventory) as IList;
                if (liveItems == null || liveItems.IsReadOnly || liveItems.IsFixedSize)
                {
                    return false;
                }
                originalItems = liveItems.Cast<object>().ToArray();
                foreach (object item in originalItems.Where(item => item != null))
                {
                    FieldInfo stackField = FindField(item.GetType(), "m_stack");
                    if (stackField == null)
                    {
                        return false;
                    }
                    plan.Add(new TollDebit
                    {
                        Item = item,
                        StackField = stackField,
                        OriginalStack = Convert.ToInt32(stackField.GetValue(item))
                    });
                }

                // Allocate each unit only once, across the entire recipe, before mutation.
                foreach (TollRequirement requirement in toll.Requirements)
                {
                    int remaining = requirement.Amount;
                    foreach (TollDebit debit in plan.Where(debit => ItemMatchesRequirement(debit.Item, requirement)))
                    {
                        int amount = Math.Min(remaining, Math.Max(0, debit.OriginalStack - debit.Amount));
                        debit.Amount += amount;
                        remaining -= amount;
                        if (remaining == 0) { break; }
                    }
                    if (remaining != 0) { return false; }
                }

                MethodInfo removeItem = inventory.GetType()
                    .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(method => method.Name == "RemoveItem" &&
                        method.GetParameters().Length == 1 &&
                        plan.Where(debit => debit.Amount > 0).All(debit =>
                            method.GetParameters()[0].ParameterType.IsInstanceOfType(debit.Item)));
                if (removeItem == null) { return false; }

                foreach (TollDebit debit in plan.Where(debit => debit.Amount > 0))
                {
                    mutationStarted = true;
                    if (debit.Amount == debit.OriginalStack)
                    {
                        object result = removeItem.Invoke(inventory, new[] { debit.Item });
                        if ((result is bool && !(bool)result) || liveItems.Contains(debit.Item))
                        {
                            throw new InvalidOperationException("Inventory refused to remove a toll item.");
                        }
                    }
                    else
                    {
                        debit.StackField.SetValue(debit.Item, debit.OriginalStack - debit.Amount);
                    }
                }

                NotifyInventoryChanged(inventory);
                return true;
            }
            catch (Exception exception)
            {
                if (mutationStarted)
                {
                    try
                    {
                        foreach (TollDebit debit in plan)
                        {
                            debit.StackField.SetValue(debit.Item, debit.OriginalStack);
                        }
                        liveItems.Clear();
                        foreach (object item in originalItems) { liveItems.Add(item); }
                        NotifyInventoryChanged(inventory);
                    }
                    catch (Exception rollbackException)
                    {
                        _log.LogError("Could not fully restore the portal toll inventory: " + rollbackException.Message);
                    }
                }
                _log.LogWarning("Could not consume the configured portal toll: " + exception.Message);
                return false;
            }
        }

        private static void NotifyInventoryChanged(object inventory)
        {
            MethodInfo changed = inventory.GetType().GetMethod(
                "Changed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null);
            if (changed != null) { changed.Invoke(inventory, null); }
        }

        private static long CountItems(IEnumerable<object> items, Func<object, bool> predicate)
        {
            long count = 0L;
            foreach (object item in items.Where(predicate))
            {
                count += Math.Max(0, ReadIntField(item, "m_stack", 1));
            }
            return count;
        }

        private static bool ItemMatchesRequirement(object item, TollRequirement requirement)
        {
            if (item == null || requirement == null)
            {
                return false;
            }

            string prefabName = GetItemPrefabName(item);
            if (!string.IsNullOrEmpty(prefabName))
            {
                // A known prefab must match exactly; display-name aliases can otherwise
                // let one modded item satisfy two different recipe requirements.
                return string.Equals(prefabName, requirement.PrefabName, StringComparison.OrdinalIgnoreCase);
            }

            // Preserve the original default toll fallback only when no prefab is available.
            if (string.Equals(
                    requirement.PrefabName,
                    CorePrefabName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return IsSurtlingCore(item);
            }
            if (string.Equals(
                    requirement.PrefabName,
                    EyePrefabName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return IsGreydwarfEye(item);
            }
            return false;
        }

        private static string GetItemPrefabName(object item)
        {
            return ReadName(ReadField(item, "m_dropPrefab"));
        }

        private static bool IsSurtlingCore(object item)
        {
            string prefabName = GetItemPrefabName(item);
            if (string.Equals(prefabName, CorePrefabName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            object shared = ReadField(item, "m_shared");
            string sharedName = (shared == null ? null : ReadField(shared, "m_name")) as string;
            return string.Equals(sharedName, "$item_surtlingcore", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(sharedName, "Surtling core", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsGreydwarfEye(object item)
        {
            string prefabName = GetItemPrefabName(item);
            if (string.Equals(prefabName, EyePrefabName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            object shared = ReadField(item, "m_shared");
            string sharedName = (shared == null ? null : ReadField(shared, "m_name")) as string;
            return string.Equals(sharedName, "$item_greydwarfeye", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(sharedName, "$item_greydwarf_eye", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(sharedName, "Greydwarf eye", StringComparison.OrdinalIgnoreCase);
        }

        private static string ReadName(object value)
        {
            if (value == null)
            {
                return null;
            }
            PropertyInfo nameProperty = value.GetType().GetProperty(
                "name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return nameProperty == null ? null : nameProperty.GetValue(value, null) as string;
        }

        private static object ReadField(object instance, string fieldName)
        {
            if (instance == null)
            {
                return null;
            }
            FieldInfo field = FindField(instance.GetType(), fieldName);
            return field == null ? null : field.GetValue(instance);
        }

        private static bool ReadBoolField(object instance, string fieldName)
        {
            object value = ReadField(instance, fieldName);
            return value is bool && (bool)value;
        }

        private static int ReadIntField(object instance, string fieldName, int fallback)
        {
            object value = ReadField(instance, fieldName);
            return value == null ? fallback : Convert.ToInt32(value);
        }

        private static FieldInfo FindField(Type type, string fieldName)
        {
            while (type != null)
            {
                FieldInfo field = type.GetField(
                    fieldName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    return field;
                }
                type = type.BaseType;
            }
            return null;
        }

        private static void ShowCenterMessage(object player, string text)
        {
            try
            {
                MethodInfo messageMethod = player.GetType()
                    .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(method => method.Name == "Message")
                    .FirstOrDefault(method =>
                    {
                        ParameterInfo[] parameters = method.GetParameters();
                        return parameters.Length >= 2 && parameters[0].ParameterType.IsEnum &&
                               parameters[1].ParameterType == typeof(string);
                    });
                if (messageMethod == null)
                {
                    return;
                }

                ParameterInfo[] parameters = messageMethod.GetParameters();
                object[] arguments = new object[parameters.Length];
                arguments[0] = Enum.Parse(parameters[0].ParameterType, "Center", true);
                arguments[1] = text;
                for (int index = 2; index < parameters.Length; index++)
                {
                    arguments[index] = parameters[index].HasDefaultValue
                        ? parameters[index].DefaultValue
                        : (parameters[index].ParameterType.IsValueType
                            ? Activator.CreateInstance(parameters[index].ParameterType)
                            : null);
                }
                messageMethod.Invoke(player, arguments);
            }
            catch (Exception exception)
            {
                _log.LogDebug("Could not show portal message: " + exception.Message);
            }
        }

        private static void SetPendingTrip(
            object player,
            object inventory,
            object sourcePortal,
            object destinationPortalId,
            TollRecipe toll,
            bool isUnstable)
        {
            RemovePendingTrip(player);
            PendingTrips.Add(player, new PendingTrip
            {
                ExpiresUtc = DateTime.UtcNow + PendingTripLifetime,
                Inventory = inventory,
                SourcePortal = sourcePortal,
                DestinationPortalId = destinationPortalId,
                Toll = toll,
                IsUnstable = isUnstable
            });
        }

        private static PendingTrip GetPendingTrip(object player)
        {
            PendingTrip trip;
            if (!PendingTrips.TryGetValue(player, out trip))
            {
                return null;
            }
            if (trip.ExpiresUtc >= DateTime.UtcNow)
            {
                return trip;
            }
            RemovePendingTrip(player);
            return null;
        }

        private static bool HasPendingTrip(object player)
        {
            return GetPendingTrip(player) != null;
        }

        private static void RemovePendingTrip(object player)
        {
            if (player != null)
            {
                PendingTrips.Remove(player);
            }
        }
    }
}

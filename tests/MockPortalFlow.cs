using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

public sealed class SharedData
{
    public bool m_teleportable;
    public string m_name;
    public int m_toolTier;
}

public sealed class DropPrefab
{
    public string name { get; set; }
}

public sealed class ItemData
{
    public int m_stack;
    public SharedData m_shared;
    public DropPrefab m_dropPrefab;
}

public sealed class Inventory
{
    public bool AllowRestrictedItems;
    private readonly List<ItemData> _items = new List<ItemData>();
    public List<ItemData> GetAllItems() { return _items; }
    public void Add(ItemData item) { _items.Add(item); }
    public int RemoveCalls;
    public int FailRemovalOnCall;
    public void RemoveItem(ItemData item)
    {
        RemoveCalls++;
        if (RemoveCalls == FailRemovalOnCall) { throw new InvalidOperationException("Simulated removal failure"); }
        _items.Remove(item);
    }
    public void Changed() { }

    public bool IsTeleportable(bool allowAllItems)
    {
        if (_items.Any(item => item.m_shared.m_toolTier >= 1000)) { return false; }
        return allowAllItems || AllowRestrictedItems || _items.All(item => item.m_shared.m_teleportable);
    }
}

public class Humanoid
{
    protected readonly Inventory Inventory = new Inventory();
    public Inventory GetInventory() { return Inventory; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public bool IsTeleportable(bool allowAllItems) { return Inventory.IsTeleportable(allowAllItems); }
}

public enum MessageType
{
    TopLeft,
    Center
}

public sealed class Player : Humanoid
{
    public static Player m_localPlayer;
    public bool TeleportStarted { get; private set; }
    public bool RejectTeleport { get; set; }
    public float CurrentHealth { get; set; } = 100f;
    public float MaximumHealth { get; set; } = 100f;
    public readonly List<string> Messages = new List<string>();

    [MethodImpl(MethodImplOptions.NoInlining)]
    public bool TeleportTo(int position, int rotation, bool distantTeleport)
    {
        if (RejectTeleport) { return false; }
        TeleportStarted = true;
        return true;
    }

    public void Message(MessageType type, string text, int amount = 0, object icon = null)
    {
        Messages.Add(text);
    }

    public float GetHealth() { return CurrentHealth; }
    public float GetMaxHealth() { return MaximumHealth; }
    public void Damage(HitData hit) { CurrentHealth -= hit.m_damage.m_damage; }
}

public struct MockColor
{
    public float R;
    public float G;
    public float B;
    public float A;

    public MockColor(float red, float green, float blue, float alpha)
    {
        R = red;
        G = green;
        B = blue;
        A = alpha;
    }
}

public struct MockGradient
{
    public MockColor Color;
    public MockGradient(MockColor color) { Color = color; }
}

public sealed class MockParticle
{
    public MockGradient StartColor;
    public MockParticle(MockColor color) { StartColor = new MockGradient(color); }
    public MockMainModule main { get { return new MockMainModule(this); } }
}

public struct MockMainModule
{
    private readonly MockParticle _particle;
    public MockMainModule(MockParticle particle) { _particle = particle; }
    public MockGradient startColor
    {
        get { return _particle.StartColor; }
        set { _particle.StartColor = value; }
    }
}

public sealed class MockLight
{
    public MockColor color { get; set; }
}

public sealed class MockAudioSource
{
    private float _pitch = 1f;
    public int PitchWriteCount { get; private set; }

    public float pitch
    {
        get { return _pitch; }
        set
        {
            _pitch = value;
            PitchWriteCount++;
        }
    }
}

public sealed class MockEffectFade
{
    private readonly MockParticle[] m_particles;
    private readonly MockLight m_light;

    public MockEffectFade(MockColor color)
    {
        m_particles = new[] { new MockParticle(color) };
        m_light = new MockLight { color = color };
    }

    public MockParticle Particle { get { return m_particles[0]; } }
    public MockLight Light { get { return m_light; } }
}

public sealed class HitData
{
    public struct DamageTypes
    {
        public float m_damage;
    }

    public enum HitType
    {
        Undefined,
        Structural
    }

    public DamageTypes m_damage;
    public HitType m_hitType;

    public HitData(float damage)
    {
        m_damage.m_damage = damage;
    }
}

public sealed class WearNTear
{
    public float m_health = 100f;
    public float CurrentHealth = 100f;

    public float GetHealth() { return CurrentHealth; }

    public void Damage(HitData hit)
    {
        CurrentHealth -= hit.m_damage.m_damage;
    }
}

public enum ConnectionType
{
    Portal
}

public sealed class MockZdo
{
    public string DestinationId;
    public string GetConnectionZDOID(ConnectionType type) { return DestinationId; }
}

public sealed class MockZNetView
{
    public MockZdo Zdo;
    public MockZdo GetZDO() { return Zdo; }
}

public sealed class ZNetScene
{
    public static ZNetScene instance { get; } = new ZNetScene();
    public object Destination;

    public object FindInstance(string id)
    {
        return id == "destination" ? Destination : null;
    }
}

public sealed class TeleportWorld
{
    public bool ThrowOnTeleport;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Teleport(Player player)
    {
        if (ThrowOnTeleport) { throw new InvalidOperationException("Simulated portal failure"); }
        if (player.IsTeleportable(m_allowAllItems)) { player.TeleportTo(0, 0, true); }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void UpdatePortal()
    {
        Player.m_localPlayer.IsTeleportable(m_allowAllItems);
    }

    public bool m_allowAllItems;
    public MockColor m_colorTargetfound = new MockColor(1f, 1f, 1f, 1f);
    public MockEffectFade m_target_found;
    public WearNTear Wear = new WearNTear();
    public MockAudioSource Audio = new MockAudioSource();
    public bool IncludeAudio = true;
    public int AudioLookupCount;
    public MockZNetView m_nview;

    public TeleportWorld()
    {
        m_target_found = new MockEffectFade(m_colorTargetfound);
    }

    public object GetComponent(Type componentType)
    {
        return componentType == typeof(WearNTear) ? Wear : null;
    }

    public object[] GetComponentsInChildren(Type componentType, bool includeInactive)
    {
        AudioLookupCount++;
        return componentType == typeof(MockAudioSource) && IncludeAudio
            ? new object[] { Audio }
            : new object[0];
    }
}

internal static class MockPortalFlow
{
    private static Type Patches;
    private static MethodInfo PortalPrefix;
    private static MethodInfo PortalPostfix;
    private static MethodInfo TeleportablePostfix;
    private static MethodInfo TeleportToPostfix;
    private static MethodInfo PortalUpdatePrefix;
    private static MethodInfo PortalUpdatePostfix;
    private static MethodInfo UpdatePortalVisuals;
    private static MethodInfo ApplyPortalPulseFrame;
    private static MethodInfo GetPulseCycleSeconds;
    private static MethodInfo UpdatePendingPortalDamage;

    private static ItemData Item(string prefabName, bool teleportable, int stack, int toolTier = 0)
    {
        return new ItemData
        {
            m_stack = stack,
            m_dropPrefab = new DropPrefab { name = prefabName },
            m_shared = new SharedData
            {
                m_name = "$item_" + prefabName.ToLowerInvariant(),
                m_teleportable = teleportable,
                m_toolTier = toolTier
            }
        };
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) { throw new InvalidOperationException(message); }
    }

    private static int Count(Player player, string prefabName)
    {
        return player.GetInventory().GetAllItems()
            .Where(item => item.m_dropPrefab.name == prefabName)
            .Sum(item => item.m_stack);
    }

    private static bool PatchedIsTeleportable(Player player, bool allowAllItems)
    {
        object[] arguments =
        {
            player,
            new object[] { allowAllItems },
            player.IsTeleportable(allowAllItems)
        };
        TeleportablePostfix.Invoke(null, arguments);
        return (bool)arguments[2];
    }

    private static void Travel(TeleportWorld portal, Player player)
    {
        Player.m_localPlayer = player;
        object[] portalArguments = { player };
        object runOriginal = PortalPrefix.Invoke(null, new object[] { portal, portalArguments });

        if (!(runOriginal is bool) || (bool)runOriginal)
        {
            if (PatchedIsTeleportable(player, portal.m_allowAllItems))
            {
                bool result = player.TeleportTo(0, 0, true);
                object[] teleportArguments = { player, result };
                TeleportToPostfix.Invoke(null, teleportArguments);
            }
        }

        PortalPostfix.Invoke(null, new object[] { portalArguments });
    }

    private static void UpdatePortalEligibility(TeleportWorld portal, Player player)
    {
        Player.m_localPlayer = player;
        PortalUpdatePrefix.Invoke(null, new object[] { portal });
        PatchedIsTeleportable(player, portal.m_allowAllItems);
        PortalUpdatePostfix.Invoke(null, new object[] { portal });
    }

    private static void SetConfig<T>(
        string propertyName,
        string section,
        string key,
        T value)
    {
        string path = Path.Combine(
            Path.GetTempPath(),
            "UnstablePortalsMetalTransport.Tests." + Guid.NewGuid().ToString("N") + ".cfg");
        ConfigFile config = new ConfigFile(path, false);
        ConfigEntry<T> entry = config.Bind(section, key, value);
        PropertyInfo property = typeof(
            UnstablePortalsMetalTransport.UnstablePortalsMetalTransportPlugin).GetProperty(
                propertyName,
                BindingFlags.Static | BindingFlags.NonPublic);
        property.SetValue(null, entry, null);
    }

    private static void SetUnstableSoundConfig(bool enabled)
    {
        SetConfig("EnableUnstableSound", "Audio", "EnableUnstableSound", enabled);
    }

    public static int Main(string[] args)
    {
        Patches = typeof(UnstablePortalsMetalTransport.UnstablePortalsMetalTransportPlugin).Assembly
            .GetType("UnstablePortalsMetalTransport.PortalPatches", true);
        BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        Patches.GetField("_playerType", flags).SetValue(null, typeof(Player));
        Patches.GetField("_wearNTearType", flags).SetValue(null, typeof(WearNTear));
        Patches.GetField("_hitDataType", flags).SetValue(null, typeof(HitData));
        Patches.GetField("_zNetSceneType", flags).SetValue(null, typeof(ZNetScene));
        Patches.GetField("_audioSourceType", flags).SetValue(null, typeof(MockAudioSource));
        Patches.GetField("_log", flags).SetValue(null, new ManualLogSource("UnstablePortalsMetalTransport.Tests"));
        PortalPrefix = Patches.GetMethod("PortalTeleportPrefix", flags);
        PortalPostfix = Patches.GetMethod("PortalTeleportPostfix", flags);
        TeleportablePostfix = Patches.GetMethod("HumanoidIsTeleportablePostfix", flags);
        TeleportToPostfix = Patches.GetMethod("PlayerTeleportToPostfix", flags);
        PortalUpdatePrefix = Patches.GetMethod("PortalUpdatePrefix", flags);
        PortalUpdatePostfix = Patches.GetMethod("PortalUpdatePostfix", flags);
        UpdatePortalVisuals = Patches.GetMethod("UpdatePortalVisuals", flags);
        ApplyPortalPulseFrame = Patches.GetMethod("ApplyPortalPulseFrame", flags);
        GetPulseCycleSeconds = Patches.GetMethod("GetPulseCycleSeconds", flags);
        UpdatePendingPortalDamage = Patches.GetMethod("UpdatePendingPortalDamage", flags);

        if (args.Contains("--harmony"))
        {
            RunHarmonySmoke();
            Console.WriteLine("All Harmony patch-installation smoke tests passed.");
            return 0;
        }

        Player ordinary = new Player();
        ordinary.GetInventory().Add(Item("Wood", true, 10));
        ordinary.GetInventory().Add(Item("SurtlingCore", true, 2));
        ordinary.GetInventory().Add(Item("GreydwarfEye", true, 10));
        TeleportWorld ordinaryPortal = new TeleportWorld();
        Travel(ordinaryPortal, ordinary);
        Assert(ordinary.TeleportStarted, "Ordinary travel should succeed.");
        Assert(Count(ordinary, "SurtlingCore") == 2, "Ordinary travel must be free.");
        Assert(Count(ordinary, "GreydwarfEye") == 10, "Ordinary travel must not consume Eyes.");
        Assert(ordinaryPortal.Wear.CurrentHealth == 100f, "Ordinary travel must not damage a portal.");

        SetConfig("ChargeStableTravel", "Toll", "ChargeStableTravel", true);
        SetConfig(
            "StableTravelItemCosts",
            "Toll",
            "StableTravelItemCosts",
            "GreydwarfEye:5");
        Player paidStablePlayer = new Player();
        paidStablePlayer.GetInventory().Add(Item("Wood", true, 1));
        paidStablePlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
        TeleportWorld stablePortal = new TeleportWorld();
        Travel(stablePortal, paidStablePlayer);
        Assert(paidStablePlayer.TeleportStarted,
            "Stable travel should succeed when its optional toll is enabled and available.");
        Assert(Count(paidStablePlayer, "GreydwarfEye") == 0,
            "Stable travel should consume exactly its configured toll after success.");
        Assert(Math.Abs(stablePortal.Wear.CurrentHealth - 100f) < 0.001f,
            "Stable travel must not apply unstable portal damage.");
        Assert(Math.Abs(paidStablePlayer.CurrentHealth - 100f) < 0.001f,
            "Stable travel must not apply unstable player damage.");

        Player unpaidStablePlayer = new Player();
        unpaidStablePlayer.GetInventory().Add(Item("Wood", true, 1));
        Travel(new TeleportWorld(), unpaidStablePlayer);
        Assert(!unpaidStablePlayer.TeleportStarted,
            "Stable travel should remain blocked when its enabled toll is missing.");
        Assert(unpaidStablePlayer.Messages.Any(message =>
                message.Contains("5 Greydwarf Eyes") && message.Contains("stable portal travel")),
            "A missing stable toll should explain the requirement.");

        Player rejectedStablePlayer = new Player { RejectTeleport = true };
        rejectedStablePlayer.GetInventory().Add(Item("Wood", true, 1));
        rejectedStablePlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
        Travel(new TeleportWorld(), rejectedStablePlayer);
        Assert(Count(rejectedStablePlayer, "GreydwarfEye") == 5,
            "A stable teleport that does not start must not consume its toll.");

        Player allowAllStablePlayer = new Player();
        allowAllStablePlayer.GetInventory().Add(Item("BlackMetal", false, 1));
        allowAllStablePlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
        TeleportWorld allowAllStablePortal = new TeleportWorld { m_allowAllItems = true };
        Travel(allowAllStablePortal, allowAllStablePlayer);
        Assert(allowAllStablePlayer.TeleportStarted,
            "An allow-all-items portal should use the stable toll path.");
        Assert(Count(allowAllStablePlayer, "GreydwarfEye") == 0,
            "An allow-all-items portal should charge the enabled stable toll.");
        Assert(Math.Abs(allowAllStablePortal.Wear.CurrentHealth - 100f) < 0.001f,
            "An allow-all-items stable trip must not apply unstable portal damage.");
        SetConfig("ChargeStableTravel", "Toll", "ChargeStableTravel", false);

        Player noCore = new Player();
        noCore.GetInventory().Add(Item("CopperOre", false, 10));
        Travel(new TeleportWorld(), noCore);
        Assert(!noCore.TeleportStarted, "Restricted travel without a Core must fail.");
        Assert(noCore.Messages.Any(message =>
                message.Contains("1 Surtling Core") && message.Contains("5 Greydwarf Eyes")),
            "The configured toll requirement should be shown.");

        Player stackOfCores = new Player();
        stackOfCores.GetInventory().Add(Item("Iron", false, 30));
        stackOfCores.GetInventory().Add(Item("SurtlingCore", true, 2));
        stackOfCores.GetInventory().Add(Item("GreydwarfEye", true, 10));
        Player.m_localPlayer = stackOfCores;
        TeleportWorld purplePortal = new TeleportWorld();
        TeleportWorld destinationPortal = new TeleportWorld();
        ZNetScene.instance.Destination = destinationPortal;
        purplePortal.m_nview = new MockZNetView
        {
            Zdo = new MockZdo { DestinationId = "destination" }
        };
        MockColor originalPortalColor = purplePortal.m_colorTargetfound;
        PortalUpdatePrefix.Invoke(null, new object[] { purplePortal });
        Assert(PatchedIsTeleportable(stackOfCores, false),
            "Metal plus a Core should activate the portal's normal effect.");
        PortalUpdatePostfix.Invoke(null, new object[] { purplePortal });

        IList activeVisualPortals = (IList)Patches
            .GetField("ActiveVisualPortals", flags)
            .GetValue(null);
        Assert(activeVisualPortals.Count == 1,
            "Only the active toll portal should enter the per-frame animation list.");

        object visualStates = Patches.GetField("PortalVisualStates", flags).GetValue(null);
        MethodInfo tryGetVisualState = visualStates.GetType().GetMethod("TryGetValue");
        object[] visualStateArguments = { purplePortal, null };
        Assert((bool)tryGetVisualState.Invoke(visualStates, visualStateArguments),
            "The toll portal should have a captured visual state.");
        object visualState = visualStateArguments[1];

        double healthyPulseCycle = (double)GetPulseCycleSeconds.Invoke(null, new object[] { 1f });
        double criticalPulseCycle = (double)GetPulseCycleSeconds.Invoke(null, new object[] { 0.1f });
        Assert(criticalPulseCycle < healthyPulseCycle,
            "The instability warning should pulse faster as source portal health falls.");

        ApplyPortalPulseFrame.Invoke(null, new[] { (object)purplePortal, visualState, 0f });
        Assert(purplePortal.m_colorTargetfound.B > purplePortal.m_colorTargetfound.R,
            "The frame runes should be purple while the portal effect is dark orange.");
        Assert(purplePortal.m_colorTargetfound.B > 2.5f,
            "The frame runes should retain visible HDR emission brightness.");
        Assert(purplePortal.m_target_found.Particle.StartColor.Color.R >
               purplePortal.m_target_found.Particle.StartColor.Color.B,
            "One end of the portal-effect pulse should be dark orange.");
        Assert(purplePortal.m_target_found.Light.color.R > purplePortal.m_target_found.Light.color.B,
            "The portal light should be dark orange opposite the purple frame runes.");
        Assert(Math.Abs(purplePortal.Audio.pitch - 0.82f) < 0.001f,
            "The instability sound should reach its deeper pitch endpoint.");

        ApplyPortalPulseFrame.Invoke(null, new[] { (object)purplePortal, visualState, 1f });
        Assert(purplePortal.m_colorTargetfound.R > purplePortal.m_colorTargetfound.B,
            "The frame runes should be dark orange while the portal effect is purple.");
        Assert(purplePortal.m_colorTargetfound.R >= 3f,
            "The orange frame-rune endpoint should retain HDR emission brightness.");
        Assert(purplePortal.m_target_found.Particle.StartColor.Color.B >
               purplePortal.m_target_found.Particle.StartColor.Color.G,
            "The toll portal's existing particle animation should pulse purple.");
        Assert(purplePortal.m_target_found.Light.color.B > purplePortal.m_target_found.Light.color.G,
            "The toll portal's existing light should pulse purple.");
        Assert(Math.Abs(purplePortal.Audio.pitch - 0.96f) < 0.001f,
            "The instability sound should wobble toward its upper pitch endpoint.");
        UpdatePortalVisuals.Invoke(null, null);
        Assert(Count(stackOfCores, "SurtlingCore") == 2,
            "Merely activating the portal effect must not charge a Core.");
        Assert(Count(stackOfCores, "GreydwarfEye") == 10,
            "Merely activating the portal effect must not charge Eyes.");
        Travel(purplePortal, stackOfCores);
        Assert(stackOfCores.TeleportStarted, "Restricted travel with a Core should succeed.");
        Assert(Count(stackOfCores, "SurtlingCore") == 1, "Exactly one Core should be consumed.");
        Assert(Count(stackOfCores, "GreydwarfEye") == 5, "Exactly five Eyes should be consumed.");
        Assert(purplePortal.Wear.CurrentHealth == 90f,
            "A paid trip should damage the source portal by 10% of maximum health.");
        UpdatePendingPortalDamage.Invoke(null, null);
        Assert(destinationPortal.Wear.CurrentHealth == 90f,
            "A paid trip should damage the linked destination portal after it loads.");

        SetConfig(
            "CustomItemCosts",
            "Toll",
            "CustomItemCosts",
            "Coins:1,Ruby:2,coins:2");
        Player customTollPlayer = new Player();
        customTollPlayer.GetInventory().Add(Item("Iron", false, 1));
        customTollPlayer.GetInventory().Add(Item("Coins", true, 1));
        customTollPlayer.GetInventory().Add(Item("Coins", true, 2));
        customTollPlayer.GetInventory().Add(Item("Ruby", true, 2));
        Travel(new TeleportWorld(), customTollPlayer);
        Assert(customTollPlayer.TeleportStarted,
            "A complete arbitrary-item toll should permit restricted travel without the legacy items.");
        Assert(Count(customTollPlayer, "Coins") == 0 && Count(customTollPlayer, "Ruby") == 0,
            "Duplicate custom entries should combine case-insensitively and consume exact quantities.");

        Player incompleteCustomTollPlayer = new Player();
        incompleteCustomTollPlayer.GetInventory().Add(Item("Copper", false, 1));
        incompleteCustomTollPlayer.GetInventory().Add(Item("Coins", true, 3));
        incompleteCustomTollPlayer.GetInventory().Add(Item("Ruby", true, 1));
        Travel(new TeleportWorld(), incompleteCustomTollPlayer);
        Assert(!incompleteCustomTollPlayer.TeleportStarted,
            "A player missing one custom toll component must remain blocked.");
        Assert(Count(incompleteCustomTollPlayer, "Coins") == 3 &&
               Count(incompleteCustomTollPlayer, "Ruby") == 1,
            "An incomplete custom toll must not consume any component.");

        SetConfig("CustomItemCosts", "Toll", "CustomItemCosts", "Coins:not-a-number");
        Player invalidCustomTollPlayer = new Player();
        invalidCustomTollPlayer.GetInventory().Add(Item("Tin", false, 1));
        invalidCustomTollPlayer.GetInventory().Add(Item("Coins", true, 100));
        Travel(new TeleportWorld(), invalidCustomTollPlayer);
        Assert(!invalidCustomTollPlayer.TeleportStarted,
            "An invalid custom toll configuration must block instead of allowing free travel.");
        Assert(Count(invalidCustomTollPlayer, "Coins") == 100,
            "An invalid custom toll configuration must not consume inventory.");
        Assert(invalidCustomTollPlayer.Messages.Any(message =>
                message.Contains("valid configured toll")),
            "An invalid custom toll configuration should produce a useful player message.");
        SetConfig("CustomItemCosts", "Toll", "CustomItemCosts", "");

        SetConfig("PlayerDamageMaxHealthPercent", "Player Damage", "MaxHealthPercent", 10f);
        SetConfig("PlayerDamageCurrentHealthPercent", "Player Damage", "CurrentHealthPercent", 20f);
        SetConfig("PlayerDamageFlat", "Player Damage", "FlatDamage", 5f);
        Player damagedPlayer = new Player { MaximumHealth = 200f, CurrentHealth = 150f };
        damagedPlayer.GetInventory().Add(Item("Copper", false, 1));
        damagedPlayer.GetInventory().Add(Item("SurtlingCore", true, 1));
        damagedPlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
        Travel(new TeleportWorld(), damagedPlayer);
        Assert(Math.Abs(damagedPlayer.CurrentHealth - 95f) < 0.001f,
            "Player damage should add 10% maximum HP, 20% pre-hit current HP, and 5 flat HP.");

        SetConfig("PlayerDamageFlat", "Player Damage", "FlatDamage", 1000f);
        SetConfig("PreventPlayerDeath", "Player Damage", "PreventPlayerDeath", true);
        Player nonlethalDamagePlayer = new Player { MaximumHealth = 100f, CurrentHealth = 30f };
        nonlethalDamagePlayer.GetInventory().Add(Item("Iron", false, 1));
        nonlethalDamagePlayer.GetInventory().Add(Item("SurtlingCore", true, 1));
        nonlethalDamagePlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
        Travel(new TeleportWorld(), nonlethalDamagePlayer);
        Assert(Math.Abs(nonlethalDamagePlayer.CurrentHealth - 1f) < 0.001f,
            "Nonlethal player damage should cap the configured hit at a 1 HP floor.");

        SetConfig("ChargeStableTravel", "Toll", "ChargeStableTravel", true);
        Player stableDuringDamagePlayer = new Player { MaximumHealth = 100f, CurrentHealth = 30f };
        stableDuringDamagePlayer.GetInventory().Add(Item("Wood", true, 1));
        stableDuringDamagePlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
        Travel(new TeleportWorld(), stableDuringDamagePlayer);
        Assert(Math.Abs(stableDuringDamagePlayer.CurrentHealth - 30f) < 0.001f,
            "Stable travel must not apply configured unstable player damage.");
        SetConfig("ChargeStableTravel", "Toll", "ChargeStableTravel", false);
        SetConfig("PreventPlayerDeath", "Player Damage", "PreventPlayerDeath", false);

        Player freePlayer = new Player { MaximumHealth = 200f, CurrentHealth = 150f };
        freePlayer.GetInventory().Add(Item("Wood", true, 1));
        Travel(new TeleportWorld(), freePlayer);
        Assert(Math.Abs(freePlayer.CurrentHealth - 150f) < 0.001f,
            "Ordinary portal travel must not damage the player.");
        SetConfig("PlayerDamageMaxHealthPercent", "Player Damage", "MaxHealthPercent", 0f);
        SetConfig("PlayerDamageCurrentHealthPercent", "Player Damage", "CurrentHealthPercent", 0f);
        SetConfig("PlayerDamageFlat", "Player Damage", "FlatDamage", 0f);

        SetConfig(
            "PreventSourcePortalDestruction",
            "Portal Damage",
            "PreventSourcePortalDestruction",
            true);
        SetConfig(
            "MinimumSourcePortalHealthPercent",
            "Portal Damage",
            "MinimumSourcePortalHealthPercent",
            15f);
        Player protectedTripPlayer = new Player();
        protectedTripPlayer.GetInventory().Add(Item("Iron", false, 1));
        protectedTripPlayer.GetInventory().Add(Item("SurtlingCore", true, 1));
        protectedTripPlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
        TeleportWorld fragileSourcePortal = new TeleportWorld();
        fragileSourcePortal.Wear.CurrentHealth = 10f;
        Travel(fragileSourcePortal, protectedTripPlayer);
        Assert(!protectedTripPlayer.TeleportStarted,
            "Source-portal protection should block a trip whose damage would destroy the source.");
        Assert(Count(protectedTripPlayer, "SurtlingCore") == 1 &&
               Count(protectedTripPlayer, "GreydwarfEye") == 5,
            "A source-protection block must not consume the toll.");
        Assert(Math.Abs(fragileSourcePortal.Wear.CurrentHealth - 10f) < 0.001f,
            "A source-protection block must not damage the source portal.");
        Assert(protectedTripPlayer.Messages.Any(message => message.Contains("would destroy this portal")),
            "A source-protection block should explain why travel was rejected.");

        Player reserveTripPlayer = new Player();
        reserveTripPlayer.GetInventory().Add(Item("Copper", false, 1));
        reserveTripPlayer.GetInventory().Add(Item("SurtlingCore", true, 1));
        reserveTripPlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
        TeleportWorld reserveSourcePortal = new TeleportWorld();
        reserveSourcePortal.Wear.CurrentHealth = 20f;
        UpdatePortalEligibility(reserveSourcePortal, reserveTripPlayer);
        object[] reserveVisualStateArguments = { reserveSourcePortal, null };
        Assert((bool)tryGetVisualState.Invoke(visualStates, reserveVisualStateArguments),
            "A reserve-blocked portal should still expose its unstable warning effect.");
        object reserveVisualState = reserveVisualStateArguments[1];
        ApplyPortalPulseFrame.Invoke(null, new[] { (object)reserveSourcePortal, reserveVisualState, 1f });
        Assert(reserveSourcePortal.m_target_found.Particle.StartColor.Color.R >
               reserveSourcePortal.m_target_found.Particle.StartColor.Color.B,
            "A trip that would violate the health reserve should strongly bias the portal toward orange.");
        Travel(reserveSourcePortal, reserveTripPlayer);
        Assert(!reserveTripPlayer.TeleportStarted,
            "Source protection should block a trip that would leave health below the reserve.");
        Assert(reserveTripPlayer.Messages.Any(message => message.Contains("15% reserve")),
            "A reserve-protection block should identify the configured health reserve.");
        Assert(Count(reserveTripPlayer, "SurtlingCore") == 1 &&
               Count(reserveTripPlayer, "GreydwarfEye") == 5,
            "A reserve-protection block must not consume the toll.");

        Player reserveBoundaryPlayer = new Player();
        reserveBoundaryPlayer.GetInventory().Add(Item("Silver", false, 1));
        reserveBoundaryPlayer.GetInventory().Add(Item("SurtlingCore", true, 1));
        reserveBoundaryPlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
        TeleportWorld reserveBoundaryPortal = new TeleportWorld();
        reserveBoundaryPortal.Wear.CurrentHealth = 25f;
        Travel(reserveBoundaryPortal, reserveBoundaryPlayer);
        Assert(reserveBoundaryPlayer.TeleportStarted,
            "A trip leaving exactly the configured minimum health should remain allowed.");
        Assert(Math.Abs(reserveBoundaryPortal.Wear.CurrentHealth - 15f) < 0.001f,
            "The boundary trip should leave the source at exactly the configured reserve.");

        Player reserveVisualCleanupPlayer = new Player();
        reserveVisualCleanupPlayer.GetInventory().Add(Item("Wood", true, 1));
        UpdatePortalEligibility(reserveSourcePortal, reserveVisualCleanupPlayer);

        Player destinationNotProtectedPlayer = new Player();
        destinationNotProtectedPlayer.GetInventory().Add(Item("Tin", false, 1));
        destinationNotProtectedPlayer.GetInventory().Add(Item("SurtlingCore", true, 1));
        destinationNotProtectedPlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
        TeleportWorld safeSourcePortal = new TeleportWorld();
        TeleportWorld fragileDestinationPortal = new TeleportWorld();
        fragileDestinationPortal.Wear.CurrentHealth = 10f;
        ZNetScene.instance.Destination = fragileDestinationPortal;
        safeSourcePortal.m_nview = new MockZNetView
        {
            Zdo = new MockZdo { DestinationId = "destination" }
        };
        Travel(safeSourcePortal, destinationNotProtectedPlayer);
        Assert(destinationNotProtectedPlayer.TeleportStarted,
            "Source-only protection must not reject travel based on destination health.");
        UpdatePendingPortalDamage.Invoke(null, null);
        Assert(Math.Abs(fragileDestinationPortal.Wear.CurrentHealth) < 0.001f,
            "Destination damage should remain unchanged when source-only protection is enabled.");
        SetConfig(
            "PreventSourcePortalDestruction",
            "Portal Damage",
            "PreventSourcePortalDestruction",
            false);
        SetConfig(
            "MinimumSourcePortalHealthPercent",
            "Portal Damage",
            "MinimumSourcePortalHealthPercent",
            0f);

        Player normalVisualPlayer = new Player();
        normalVisualPlayer.GetInventory().Add(Item("Wood", true, 1));
        Player.m_localPlayer = normalVisualPlayer;
        PortalUpdatePrefix.Invoke(null, new object[] { purplePortal });
        Assert(PatchedIsTeleportable(normalVisualPlayer, false), "Normal cargo should remain teleportable.");
        PortalUpdatePostfix.Invoke(null, new object[] { purplePortal });
        Assert(purplePortal.m_colorTargetfound.R == originalPortalColor.R &&
               purplePortal.m_colorTargetfound.G == originalPortalColor.G &&
               purplePortal.m_colorTargetfound.B == originalPortalColor.B,
            "The portal's original color should be restored outside the toll case.");
        Assert(Math.Abs(purplePortal.Audio.pitch - 1f) < 0.001f,
            "The portal's original audio pitch should be restored outside the toll case.");
        Assert(activeVisualPortals.Count == 0,
            "An inactive portal should be removed from the per-frame animation list.");
        purplePortal.m_colorTargetfound = new MockColor(0.2f, 0.3f, 0.4f, 1f);
        UpdatePortalVisuals.Invoke(null, null);
        Assert(Math.Abs(purplePortal.m_colorTargetfound.R - 0.2f) < 0.001f &&
               Math.Abs(purplePortal.m_colorTargetfound.G - 0.3f) < 0.001f &&
               Math.Abs(purplePortal.m_colorTargetfound.B - 0.4f) < 0.001f,
            "Inactive portals must not be processed by the animation loop.");

        Player lateAudioPlayer = new Player();
        lateAudioPlayer.GetInventory().Add(Item("Copper", false, 1));
        lateAudioPlayer.GetInventory().Add(Item("SurtlingCore", true, 1));
        lateAudioPlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
        TeleportWorld lateAudioPortal = new TeleportWorld { IncludeAudio = false };
        UpdatePortalEligibility(lateAudioPortal, lateAudioPlayer);
        object[] lateStateArguments = { lateAudioPortal, null };
        Assert((bool)tryGetVisualState.Invoke(visualStates, lateStateArguments),
            "The late-audio portal should have a captured visual state.");
        object lateAudioState = lateStateArguments[1];
        Assert((bool)lateAudioState.GetType().GetField("DiagnosticsLogged").GetValue(lateAudioState),
            "Missing-component diagnostics should be recorded once per portal.");
        Assert((bool)lateAudioState.GetType().GetField("AudioMissingDiagnosticLogged")
                .GetValue(lateAudioState),
            "A missing audio source should be included in compatibility diagnostics.");
        Assert(lateAudioPortal.AudioLookupCount == 1,
            "Initial portal capture should perform one audio lookup.");
        DateTime audioRetryDeadline = (DateTime)lateAudioState.GetType().GetField("NextAudioCaptureUtc")
            .GetValue(lateAudioState);
        UpdatePortalVisuals.Invoke(null, null);
        Assert((DateTime)lateAudioState.GetType().GetField("NextAudioCaptureUtc").GetValue(lateAudioState) ==
               audioRetryDeadline,
            "Frames before the audio retry deadline must not keep postponing audio discovery.");
        lateAudioPortal.IncludeAudio = true;
        lateAudioState.GetType().GetField("NextAudioCaptureUtc")
            .SetValue(lateAudioState, DateTime.MinValue);
        UpdatePortalVisuals.Invoke(null, null);
        Assert(lateAudioPortal.AudioLookupCount >= 2,
            "An active portal should retry audio discovery when its source appears late.");
        Assert(Math.Abs(lateAudioPortal.Audio.pitch - 1f) > 0.001f,
            "A late-created audio source should receive the instability pitch effect.");
        UpdatePortalEligibility(lateAudioPortal, normalVisualPlayer);

        Player disabledAudioPlayer = new Player();
        disabledAudioPlayer.GetInventory().Add(Item("Tin", false, 1));
        disabledAudioPlayer.GetInventory().Add(Item("SurtlingCore", true, 1));
        disabledAudioPlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
        TeleportWorld disabledAudioPortal = new TeleportWorld();
        UpdatePortalEligibility(disabledAudioPortal, disabledAudioPlayer);
        Assert(Math.Abs(disabledAudioPortal.Audio.pitch - 1f) > 0.001f,
            "Enabled unstable audio should alter the portal pitch.");
        SetUnstableSoundConfig(false);
        UpdatePortalVisuals.Invoke(null, null);
        Assert(Math.Abs(disabledAudioPortal.Audio.pitch - 1f) < 0.001f,
            "Disabling unstable audio should restore the original pitch once.");
        disabledAudioPortal.Audio.pitch = 1.23f;
        int externalPitchWriteCount = disabledAudioPortal.Audio.PitchWriteCount;
        UpdatePortalVisuals.Invoke(null, null);
        Assert(Math.Abs(disabledAudioPortal.Audio.pitch - 1.23f) < 0.001f &&
               disabledAudioPortal.Audio.PitchWriteCount == externalPitchWriteCount,
            "Disabled unstable audio must leave another mod's pitch value untouched.");
        SetUnstableSoundConfig(true);
        UpdatePortalEligibility(disabledAudioPortal, normalVisualPlayer);

        activeVisualPortals.Add(new WeakReference(null));
        Assert(activeVisualPortals.Count == 1,
            "The destroyed-portal test should add one dead active reference.");
        UpdatePortalVisuals.Invoke(null, null);
        Assert(activeVisualPortals.Count == 0,
            "Destroyed portals should be removed safely from the animation loop.");

        Player lastCore = new Player();
        lastCore.GetInventory().Add(Item("SilverOre", false, 1));
        lastCore.GetInventory().Add(Item("SurtlingCore", true, 1));
        lastCore.GetInventory().Add(Item("GreydwarfEye", true, 5));
        Travel(new TeleportWorld(), lastCore);
        Assert(lastCore.TeleportStarted, "Travel with the final Core should succeed.");
        Assert(Count(lastCore, "SurtlingCore") == 0, "A depleted Core stack should be removed.");
        Assert(Count(lastCore, "GreydwarfEye") == 0, "A depleted Eye stack should be removed.");

        Player failedTeleport = new Player { RejectTeleport = true };
        failedTeleport.GetInventory().Add(Item("TinOre", false, 1));
        failedTeleport.GetInventory().Add(Item("SurtlingCore", true, 2));
        failedTeleport.GetInventory().Add(Item("GreydwarfEye", true, 10));
        Travel(new TeleportWorld(), failedTeleport);
        Assert(Count(failedTeleport, "SurtlingCore") == 2,
            "A teleport that does not start must not be charged.");
        Assert(Count(failedTeleport, "GreydwarfEye") == 10,
            "A failed teleport must not consume Eyes.");

        Player absoluteBlock = new Player();
        absoluteBlock.GetInventory().Add(Item("QuestItem", false, 1, 1000));
        absoluteBlock.GetInventory().Add(Item("SurtlingCore", true, 1));
        absoluteBlock.GetInventory().Add(Item("GreydwarfEye", true, 5));
        Travel(new TeleportWorld(), absoluteBlock);
        Assert(!absoluteBlock.TeleportStarted, "Absolute restrictions must remain blocked.");
        Assert(Count(absoluteBlock, "SurtlingCore") == 1, "A blocked trip must not be charged.");

        Player allItemsPortal = new Player();
        allItemsPortal.GetInventory().Add(Item("BlackMetal", false, 1));
        allItemsPortal.GetInventory().Add(Item("SurtlingCore", true, 1));
        allItemsPortal.GetInventory().Add(Item("GreydwarfEye", true, 5));
        Travel(new TeleportWorld { m_allowAllItems = true }, allItemsPortal);
        Assert(allItemsPortal.TeleportStarted, "An allow-all-items portal should still work.");
        Assert(Count(allItemsPortal, "SurtlingCore") == 1, "An allow-all-items portal must be free.");
        Assert(Count(allItemsPortal, "GreydwarfEye") == 5,
            "An allow-all-items portal must not consume Eyes.");

        RunReviewRegressions();
        Console.WriteLine("All mock portal-flow tests passed.");
        return 0;
    }

    private static void RunReviewRegressions()
    {
        Player worldAllowed = new Player();
        worldAllowed.GetInventory().AllowRestrictedItems = true;
        worldAllowed.GetInventory().Add(Item("Iron", false, 1));
        TeleportWorld worldAllowedPortal = new TeleportWorld();
        Travel(worldAllowedPortal, worldAllowed);
        Assert(worldAllowed.TeleportStarted && worldAllowedPortal.Wear.CurrentHealth == 100f,
            "World rules that already allow metal must remain free with stable tolls disabled.");
        SetConfig("ChargeStableTravel", "Toll", "ChargeStableTravel", true);
        Player worldStable = new Player();
        worldStable.GetInventory().AllowRestrictedItems = true;
        worldStable.GetInventory().Add(Item("Iron", false, 1));
        worldStable.GetInventory().Add(Item("GreydwarfEye", true, 5));
        TeleportWorld worldStablePortal = new TeleportWorld();
        Travel(worldStablePortal, worldStable);
        Assert(worldStable.TeleportStarted && Count(worldStable, "GreydwarfEye") == 0 &&
               worldStablePortal.Wear.CurrentHealth == 100f,
            "Naturally allowed metal travel must use only the optional stable toll.");
        Player outsidePortal = new Player();
        outsidePortal.GetInventory().Add(Item("Wood", true, 1));
        Player.m_localPlayer = outsidePortal;
        Assert(PatchedIsTeleportable(outsidePortal, false),
            "Stable tolls must not change teleport eligibility outside a portal interaction.");
        TeleportWorld unpaidPortal = new TeleportWorld();
        object[] args = { outsidePortal };
        object allowed = PortalPrefix.Invoke(null, new object[] { unpaidPortal, args });
        Assert(allowed is bool && !(bool)allowed,
            "A missing stable toll must skip portal travel even if its original method bypasses eligibility.");
        PortalPostfix.Invoke(null, new object[] { args });
        SetConfig("ChargeStableTravel", "Toll", "ChargeStableTravel", false);

        SetConfig("PreventSourcePortalDestruction", "Portal Damage", "PreventSourcePortalDestruction", true);
        foreach (float invalidHealth in new[] { 0f, float.NaN, float.PositiveInfinity })
        {
            Player protectedPlayer = new Player();
            protectedPlayer.GetInventory().Add(Item("Iron", false, 1));
            protectedPlayer.GetInventory().Add(Item("SurtlingCore", true, 1));
            protectedPlayer.GetInventory().Add(Item("GreydwarfEye", true, 5));
            TeleportWorld unreadable = new TeleportWorld();
            unreadable.Wear.m_health = invalidHealth;
            Travel(unreadable, protectedPlayer);
            Assert(!protectedPlayer.TeleportStarted,
                "Enabled source protection must block travel when maximum health is invalid.");
            Assert(Count(protectedPlayer, "SurtlingCore") == 1 && Count(protectedPlayer, "GreydwarfEye") == 5,
                "A health-inspection failure must preserve the toll.");
            Assert(protectedPlayer.Messages.Any(message => message.Contains("verify")),
                "A health-inspection failure should explain why travel was blocked.");
        }
        SetConfig("PreventSourcePortalDestruction", "Portal Damage", "PreventSourcePortalDestruction", false);

        BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        MethodInfo parse = Patches.GetMethod("ParseCustomTollRecipe", flags);
        MethodInfo consume = Patches.GetMethod("ConsumeToll", flags);
        Inventory inventory = new Inventory();
        ItemData coins = Item("Coins", true, 10);
        ItemData ruby = Item("Ruby", true, 2);
        ItemData amber = Item("Amber", true, 1);
        inventory.Add(coins);
        inventory.Add(ruby);
        inventory.Add(amber);
        inventory.FailRemovalOnCall = 2;
        object recipe = parse.Invoke(null, new object[] { "Coins:3,Ruby:2,Amber:1" });
        Assert(!(bool)consume.Invoke(null, new[] { (object)inventory, recipe }),
            "A failed toll removal must report failure.");
        Assert(inventory.GetAllItems().SequenceEqual(new[] { coins, ruby, amber }) &&
               coins.m_stack == 10 && ruby.m_stack == 2 && amber.m_stack == 1,
            "A failed later removal must restore earlier stack changes, removed items, and item order.");

        // A real prefab name takes precedence over a reused display-name token.
        SetConfig("CustomItemCosts", "Toll", "CustomItemCosts", "ModdedCore:1,SurtlingCore:1");
        Player overlap = new Player();
        overlap.GetInventory().Add(Item("Iron", false, 1));
        ItemData aliasCore = Item("ModdedCore", true, 1);
        aliasCore.m_shared.m_name = "$item_surtlingcore";
        overlap.GetInventory().Add(aliasCore);
        Travel(new TeleportWorld(), overlap);
        Assert(!overlap.TeleportStarted && Count(overlap, "ModdedCore") == 1,
            "One item must not satisfy both its prefab requirement and a default-item display-name fallback.");
        SetConfig("CustomItemCosts", "Toll", "CustomItemCosts", "");

        Type stateType = Patches.GetNestedType("PortalVisualState", BindingFlags.NonPublic);
        object pulseState = Activator.CreateInstance(stateType, true);
        MethodInfo pulse = Patches.GetMethod("GetPulseBlend", flags);
        DateTime now = new DateTime(2026, 10, 25, 12, 0, 0, DateTimeKind.Utc);
        float before = (float)pulse.Invoke(null, new[] { (object)now, pulseState });
        stateType.GetField("HealthRatio").SetValue(pulseState, 0.1f);
        float after = (float)pulse.Invoke(null, new[] { (object)now, pulseState });
        Assert(Math.Abs(before - after) < 0.00001f,
            "Changing health at the same timestamp must preserve animation phase.");
        pulse.Invoke(null, new[] { (object)now.AddSeconds(0.1), pulseState });
        double phase = (double)stateType.GetField("PulsePhase").GetValue(pulseState);
        double expected = 0.1 / (double)GetPulseCycleSeconds.Invoke(null, new object[] { 0.1f });
        Assert(Math.Abs(phase - expected) < 0.00001,
            "Subsequent frames must advance at the new health-dependent rate.");
    }

    private static void RunHarmonySmoke()
    {
        Harmony harmony = new Harmony("com.kernelpanik.unstableportalsmetaltransport.tests");
        try
        {
            Patches.GetMethod("Install", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { harmony, new ManualLogSource("PortalPatchSmoke") });
            // Installation discovers Unity's AudioSource; visual tests use a managed stand-in.
            Patches.GetField("_audioSourceType", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, typeof(MockAudioSource));
            Player player = new Player();
            player.GetInventory().Add(Item("Iron", false, 1));
            player.GetInventory().Add(Item("SurtlingCore", true, 2));
            player.GetInventory().Add(Item("GreydwarfEye", true, 10));
            Player.m_localPlayer = player;
            TeleportWorld portal = new TeleportWorld();
            portal.UpdatePortal();
            portal.Teleport(player);
            Assert(player.TeleportStarted && Count(player, "SurtlingCore") == 1 &&
                   Count(player, "GreydwarfEye") == 5 && portal.Wear.CurrentHealth == 90f,
                "Real Harmony patches must enable restricted travel, charge once, and damage the source.");

            Player worldAllowed = new Player();
            worldAllowed.GetInventory().AllowRestrictedItems = true;
            worldAllowed.GetInventory().Add(Item("Iron", false, 1));
            Player.m_localPlayer = worldAllowed;
            portal.Teleport(worldAllowed);
            Assert(worldAllowed.TeleportStarted && portal.Wear.CurrentHealth == 90f,
                "The normally-allowed eligibility probe must not be overridden by our real Harmony postfix.");

            SetConfig("ChargeStableTravel", "Toll", "ChargeStableTravel", true);
            Player unpaid = new Player();
            unpaid.GetInventory().Add(Item("Wood", true, 1));
            Player.m_localPlayer = unpaid;
            portal.Teleport(unpaid);
            Assert(!unpaid.TeleportStarted && unpaid.IsTeleportable(false),
                "A real prefix must block unpaid stable travel while leaving other eligibility callers alone.");

            Player failing = new Player();
            failing.GetInventory().Add(Item("Wood", true, 1));
            failing.GetInventory().Add(Item("GreydwarfEye", true, 5));
            Player.m_localPlayer = failing;
            try { new TeleportWorld { ThrowOnTeleport = true }.Teleport(failing); }
            catch (InvalidOperationException) { }
            Assert(Count(failing, "GreydwarfEye") == 5 &&
                   Patches.GetField("_portalBeingTeleported", BindingFlags.Static | BindingFlags.NonPublic)
                       .GetValue(null) == null,
                "The Harmony finalizer must clear pending travel context after an exception.");
            failing.TeleportTo(0, 0, true);
            Assert(Count(failing, "GreydwarfEye") == 5,
                "A later unrelated teleport must not charge an abandoned portal trip.");
        }
        finally
        {
            harmony.UnpatchSelf();
        }
    }
}

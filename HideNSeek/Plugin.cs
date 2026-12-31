using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using HideNSeek.Menus;
using HideNSeek.Networking;
using HideNSeek.Utils;
using System.Reflection;

namespace HideNSeek
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        private const string TerminalSection = "Terminal";
        private const string MiscSection = "Misc";
        private const string SeekerSection = "Seeker";
        private const string HiderSection = "Hider";
        private const string MoonSection = "Moon";

        internal new static ManualLogSource Logger { get; private set; }
        internal new static ConfigFile Config { get; private set; }

        // Terminal
        internal static ConfigEntry<bool> ConfigEnableFreeMoons { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableItemPurchase { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableDecorationPurchase { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableVehiclePurchase { get; private set; }

        // Misc
        internal static ConfigEntry<string> ConfigLanguage { get; private set; }
        internal static ConfigEntry<bool> ConfigShowRoleSelectionHelpMessage { get; private set; }
        internal static ConfigEntry<bool> ConfigEnableRandomRoles { get; private set; }
        internal static ConfigEntry<int> ConfigPlayersPerSeeker { get; private set; }
        internal static ConfigEntry<bool> ConfigEnableSpectators { get; private set; }
        internal static ConfigEntry<string> ConfigSpectatorChatRoleTagColor { get; private set; }
        internal static ConfigEntry<bool> ConfigEnableChatRoleTags { get; private set; }
        internal static ConfigEntry<bool> ConfigEnableNameTagRoles { get; private set; }
        internal static ConfigEntry<bool> ConfigEnableGlobalChat { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableChatDistanceWarning { get; private set; }
        internal static ConfigEntry<bool> ConfigEnableTeleportPlayersToShipOnAutoLeave { get; private set; }
        internal static ConfigEntry<bool> ConfigEnablePreventAutoLeave { get; private set; }
        internal static ConfigEntry<bool> ConfigEnableHidersWinAtMidnight { get; private set; }
        internal static ConfigEntry<bool> ConfigEnableInstantAutoLeave { get; private set; }
        internal static ConfigEntry<bool> ConfigEnableLockShipDoorsAfterWin { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableEarlyVoteLeave { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableEarlyVoteLeaveText { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableQuota { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableShotgunMisfire { get; private set; }

        // Seeker
        internal static ConfigEntry<bool> ConfigSeekerEnableUnlimitedBattery { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableUnlimitedStamina { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableAnnounceDeath { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableTeleportToShipWhenAllDie { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableAutoLeaveWhenAllDie { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerAllowedKeys { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerAllowedFlashlight { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerAllowedLadder { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerAllowedDeadBody { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerDisableLadderKillZone { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerDisableShipMonitor { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableAlwaysShowClock { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableRealtimeClock { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableRoleHUD { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableSeekersLeftHUD { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableHidersLeftHUD { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableNextTauntHUD { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableNameTag { get; private set; }
        internal static ConfigEntry<string> ConfigSeekerChatRoleTagColor { get; private set; }
        internal static ConfigEntry<string> ConfigSeekerHUDColor { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableCanEnterFactory { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableCanExitFactory { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableTeleportIntoFactory { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableLockInsideShip { get; private set; }
        internal static ConfigEntry<string> ConfigSeekerReleaseTime { get; private set; }
        internal static ConfigEntry<bool> ConfigSeekerEnableAnnounceEntrance { get; private set; }

        // Hider
        internal static ConfigEntry<bool> ConfigHiderEnableUnlimitedBattery { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableUnlimitedStamina { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableAnnounceDeath { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableTeleportToShipWhenAllDie { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableAutoLeaveWhenAllDie { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderAllowedKeys { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderAllowedFlashlight { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderAllowedLadder { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderAllowedDeadBody { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderDisableLadderKillZone { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableFarLadderReach { get; private set; }
        internal static ConfigEntry<float> ConfigHiderFarLadderReach { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableAlwaysShowClock { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableRealtimeClock { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableRoleHUD { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableSeekersLeftHUD { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableHidersLeftHUD { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableNextTauntHUD { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableNameTag { get; private set; }
        internal static ConfigEntry<string> ConfigHiderChatRoleTagColor { get; private set; }
        internal static ConfigEntry<string> ConfigHiderHUDColor { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableTaunts { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableForcedTaunts { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderDisableForcedTauntsUntilSeekerEnters { get; private set; }
        internal static ConfigEntry<int> ConfigHiderForcedTauntsInterval { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableCanEnterFactory { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableCanExitFactory { get; private set; }
        internal static ConfigEntry<bool> ConfigHiderEnableTeleportIntoFactory { get; private set; }

        // Moon
        internal static ConfigEntry<bool> ConfigDisableScrap { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableWeather { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableSteamValveHazard { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableTurrets { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableLandmines { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableSpikeRoofTraps { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableIndoorEnemies { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableOutsideEnemies { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableDaytimeEnemies { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableLockedDoors { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableClosedBigDoors { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableLightsOnStart { get; private set; }
        internal static ConfigEntry<bool> ConfigEnableLightsOnStart { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableLightsBeingChanged { get; private set; }
        internal static ConfigEntry<bool> ConfigDisablePowerOnStart { get; private set; }
        internal static ConfigEntry<bool> ConfigEnablePowerOnStart { get; private set; }
        internal static ConfigEntry<bool> ConfigDisablePowerBeingChanged { get; private set; }
        internal static ConfigEntry<bool> ConfigDisableApparatusPull { get; private set; }

        private void Awake()
        {
            Logger = base.Logger;
            Config = base.Config;
            // Terminal
            ConfigEnableFreeMoons = Config.Bind(TerminalSection, "Enable Free Moons", true, "Makes all moons free.");
            ConfigDisableItemPurchase = Config.Bind(TerminalSection, "Disable Item Purchase", true, "Stops players from buying items.");
            ConfigDisableDecorationPurchase = Config.Bind(TerminalSection, "Disable Decoration Purchase", true, "Stops players from buying decorations, suits and ship upgrades.");
            ConfigDisableVehiclePurchase = Config.Bind(TerminalSection, "Disable Vehicle Purchase", true, "Stops players from buying vehicles.");
            // Misc
            ConfigLanguage = Config.Bind(MiscSection, "Language", "English", new ConfigDescription("The language you see the mod in.", new AcceptableValueList<string>(TranslationUtils.GetLanguages())));
            ConfigShowRoleSelectionHelpMessage = Config.Bind(MiscSection, "Show Role Selection Help Message", true, "Shows how to pick a role when you join.");
            ConfigEnableRandomRoles = Config.Bind(MiscSection, "Enable Random Roles", false, "Picks who's a Seeker or Hider at random when the round starts.");
            ConfigPlayersPerSeeker = Config.Bind(MiscSection, "Players Per Seeker", 4, new ConfigDescription("Picks 1 Seeker for every this many players when roles are random.", new AcceptableValueRange<int>(2, 32)));
            ConfigEnableSpectators = Config.Bind(MiscSection, "Enable Spectators", true, "Lets players pick the Spectator role.");
            ConfigSpectatorChatRoleTagColor = Config.Bind(MiscSection, "Spectator Chat Role Tag Color", "#AAAAAA", "The color of the Spectator tag in chat, name tags and the Roles menu.");
            ConfigEnableChatRoleTags = Config.Bind(MiscSection, "Enable Chat Role Tags", true, "Shows roles next to names in chat.");
            ConfigEnableNameTagRoles = Config.Bind(MiscSection, "Enable Name Tag Roles", true, "Shows roles next to the names above players' heads.");
            ConfigEnableGlobalChat = Config.Bind(MiscSection, "Enable Global Chat", true, "Lets players chat from any distance.");
            ConfigDisableChatDistanceWarning = Config.Bind(MiscSection, "Disable Chat Distance Warning", true, "Hides the warning when you're too far away to chat.");
            ConfigEnableTeleportPlayersToShipOnAutoLeave = Config.Bind(MiscSection, "Enable Teleport Players to Ship on Auto Leave", true, "Teleports everyone to the ship when it auto leaves.");
            ConfigEnablePreventAutoLeave = Config.Bind(MiscSection, "Enable Prevent Auto Leave", false, "Stops the ship from auto leaving.");
            ConfigEnableHidersWinAtMidnight = Config.Bind(MiscSection, "Enable Hiders Win At Midnight", true, "Makes Hiders win at midnight when the ship can't auto leave.");
            ConfigEnableInstantAutoLeave = Config.Bind(MiscSection, "Enable Instant Auto Leave", true, "Makes the ship leave right after a role wins.");
            ConfigEnableLockShipDoorsAfterWin = Config.Bind(MiscSection, "Enable Lock Ship Doors After Win", true, "Keeps the ship doors closed after a role wins and everyone's inside.");
            ConfigDisableEarlyVoteLeave = Config.Bind(MiscSection, "Disable Early Vote Leave", true, "Stops dead players from voting to leave early.");
            ConfigDisableEarlyVoteLeaveText = Config.Bind(MiscSection, "Disable Early Vote Leave Text", true, "Hides the vote text when dead players can't vote.");
            ConfigDisableQuota = Config.Bind(MiscSection, "Disable Quota", true, "Disables the quota.");
            // Seeker
            ConfigSeekerEnableUnlimitedBattery = Config.Bind(SeekerSection, "Enable Unlimited Battery", true, "Gives Seekers unlimited battery.");
            ConfigSeekerEnableUnlimitedStamina = Config.Bind(SeekerSection, "Enable Unlimited Stamina", true, "Gives Seekers unlimited stamina.");
            ConfigSeekerEnableAnnounceDeath = Config.Bind(SeekerSection, "Announce Seeker Death", true, "Announces when a Seeker dies.");
            ConfigSeekerEnableTeleportToShipWhenAllDie = Config.Bind(SeekerSection, "Teleport To Ship When All Seekers Die", true, "Teleports everyone to the ship when all Seekers die.");
            ConfigSeekerEnableAutoLeaveWhenAllDie = Config.Bind(SeekerSection, "Auto Leave When All Seekers Die", true, "Makes the ship leave when all Seekers die.");
            ConfigSeekerAllowedKeys = Config.Bind(SeekerSection, "Allow Keys", true, "Lets Seekers pick up keys.");
            ConfigSeekerAllowedFlashlight = Config.Bind(SeekerSection, "Allow Flashlight", false, "Gives Seekers a flashlight.");
            ConfigSeekerAllowedLadder = Config.Bind(SeekerSection, "Allow Ladder", false, "Gives Seekers a ladder.");
            ConfigSeekerAllowedDeadBody = Config.Bind(SeekerSection, "Allow Dead Body", true, "Lets Seekers pick up dead bodies.");
            ConfigSeekerDisableLadderKillZone = Config.Bind(SeekerSection, "Disable Ladder Kill Zone", true, "Stops ladders from killing Seekers.");
            ConfigSeekerDisableShipMonitor = Config.Bind(SeekerSection, "Disable Ship Monitor", true, "Stops Seekers from using the ship monitor.");
            ConfigSeekerEnableAlwaysShowClock = Config.Bind(SeekerSection, "Enable Always Show Clock", true, "Always shows the clock for Seekers.");
            ConfigSeekerEnableRealtimeClock = Config.Bind(SeekerSection, "Enable Realtime Clock", true, "Updates the clock in real time for Seekers.");
            ConfigSeekerEnableRoleHUD = Config.Bind(SeekerSection, "Enable Role HUD", true, "Shows your role instead of your weight.");
            ConfigSeekerEnableSeekersLeftHUD = Config.Bind(SeekerSection, "Enable Seekers Left HUD", true, "Shows how many Seekers are left instead of your weight.");
            ConfigSeekerEnableHidersLeftHUD = Config.Bind(SeekerSection, "Enable Hiders Left HUD", true, "Shows how many Hiders are left instead of your weight.");
            ConfigSeekerEnableNextTauntHUD = Config.Bind(SeekerSection, "Enable Next Taunt HUD", true, "Shows when the next Hider has to taunt.");
            ConfigSeekerEnableNameTag = Config.Bind(SeekerSection, "Enable Name Tag", true, "Shows Seekers' names above their heads.");
            ConfigSeekerChatRoleTagColor = Config.Bind(SeekerSection, "Chat Role Tag Color", "#FF0000", "The color of the Seeker tag in chat, name tags and the Roles menu.");
            ConfigSeekerHUDColor = Config.Bind(SeekerSection, "HUD Color", "#FF4040", "The color of Seekers on the HUD.");
            ConfigSeekerEnableCanEnterFactory = Config.Bind(SeekerSection, "Enable Can Enter Factory", true, "Lets Seekers enter the factory.");
            ConfigSeekerEnableCanExitFactory = Config.Bind(SeekerSection, "Enable Can Exit Factory", true, "Lets Seekers leave the factory.");
            ConfigSeekerEnableTeleportIntoFactory = Config.Bind(SeekerSection, "Enable Teleport Into Factory", true, "Teleports Seekers into the factory when they're released.");
            ConfigSeekerEnableLockInsideShip = Config.Bind(SeekerSection, "Enable Lock Inside Ship", true, "Locks Seekers in the ship until they're released.");
            ConfigSeekerReleaseTime = Config.Bind(SeekerSection, "Teleport Release Time", "10 AM", new ConfigDescription("The time Seekers get released.", new AcceptableValueList<string>("6 AM", "7 AM", "8 AM", "9 AM", "10 AM", "11 AM", "12 PM", "1 PM", "2 PM", "3 PM", "4 PM", "5 PM", "6 PM", "7 PM", "8 PM", "9 PM", "10 PM", "11 PM")));
            ConfigSeekerEnableAnnounceEntrance = Config.Bind(SeekerSection, "Enable Announce Entrance", true, "Announces when a Seeker enters the factory.");
            // Hider
            ConfigHiderEnableUnlimitedBattery = Config.Bind(HiderSection, "Enable Unlimited Battery", true, "Gives Hiders unlimited battery.");
            ConfigHiderEnableUnlimitedStamina = Config.Bind(HiderSection, "Enable Unlimited Stamina", true, "Gives Hiders unlimited stamina.");
            ConfigHiderEnableAnnounceDeath = Config.Bind(HiderSection, "Announce Hider Death", true, "Announces when a Hider dies.");
            ConfigHiderEnableTeleportToShipWhenAllDie = Config.Bind(HiderSection, "Teleport To Ship When All Hiders Die", true, "Teleports everyone to the ship when all Hiders die.");
            ConfigHiderEnableAutoLeaveWhenAllDie = Config.Bind(HiderSection, "Auto Leave When All Hiders Die", true, "Makes the ship leave when all Hiders die.");
            ConfigHiderAllowedKeys = Config.Bind(HiderSection, "Allow Keys", true, "Lets Hiders pick up keys.");
            ConfigHiderAllowedFlashlight = Config.Bind(HiderSection, "Allow Flashlight", true, "Gives Hiders a flashlight.");
            ConfigHiderAllowedLadder = Config.Bind(HiderSection, "Allow Ladder", true, "Gives Hiders a ladder.");
            ConfigHiderAllowedDeadBody = Config.Bind(HiderSection, "Allow Dead Body", true, "Lets Hiders pick up dead bodies.");
            ConfigHiderDisableLadderKillZone = Config.Bind(HiderSection, "Disable Ladder Kill Zone", false, "Stops ladders from killing Hiders.");
            ConfigHiderEnableFarLadderReach = Config.Bind(HiderSection, "Enable Far Ladder Reach", false, "Lets Hiders grab ladders from far away.");
            ConfigHiderFarLadderReach = Config.Bind(HiderSection, "Far Ladder Reach", 20f, new ConfigDescription("How far away Hiders can grab ladders.", new AcceptableValueRange<float>(6f, 50f)));
            ConfigHiderEnableAlwaysShowClock = Config.Bind(HiderSection, "Enable Always Show Clock", true, "Always shows the clock for Hiders.");
            ConfigHiderEnableRealtimeClock = Config.Bind(HiderSection, "Enable Realtime Clock", true, "Updates the clock in real time for Hiders.");
            ConfigHiderEnableRoleHUD = Config.Bind(HiderSection, "Enable Role HUD", true, "Shows your role instead of your weight.");
            ConfigHiderEnableSeekersLeftHUD = Config.Bind(HiderSection, "Enable Seekers Left HUD", true, "Shows how many Seekers are left instead of your weight.");
            ConfigHiderEnableHidersLeftHUD = Config.Bind(HiderSection, "Enable Hiders Left HUD", true, "Shows how many Hiders are left instead of your weight.");
            ConfigHiderEnableNextTauntHUD = Config.Bind(HiderSection, "Enable Next Taunt HUD", true, "Shows when you have to taunt next.");
            ConfigHiderEnableNameTag = Config.Bind(HiderSection, "Enable Name Tag", false, "Shows Hiders' names above their heads.");
            ConfigHiderChatRoleTagColor = Config.Bind(HiderSection, "Chat Role Tag Color", "#00FF00", "The color of the Hider tag in chat, name tags and the Roles menu.");
            ConfigHiderHUDColor = Config.Bind(HiderSection, "HUD Color", "#40FF70", "The color of Hiders on the HUD.");
            ConfigHiderEnableTaunts = Config.Bind(HiderSection, "Enable Taunts", true, "Gives Hiders a noisemaker to taunt with.");
            ConfigHiderEnableForcedTaunts = Config.Bind(HiderSection, "Enable Forced Taunts", true, "Forces Hiders to taunt every so often.");
            ConfigHiderDisableForcedTauntsUntilSeekerEnters = Config.Bind(HiderSection, "Disable Forced Taunts Until Seeker Enters", true, "Waits until a Seeker enters the factory to force taunts.");
            ConfigHiderForcedTauntsInterval = Config.Bind(HiderSection, "Forced Taunts Interval", 60, new ConfigDescription("How many seconds between forced taunts.", new AcceptableValueRange<int>(5, 600)));
            ConfigHiderEnableCanEnterFactory = Config.Bind(HiderSection, "Enable Can Enter Factory", true, "Lets Hiders enter the factory.");
            ConfigHiderEnableCanExitFactory = Config.Bind(HiderSection, "Enable Can Exit Factory", false, "Lets Hiders leave the factory.");
            ConfigHiderEnableTeleportIntoFactory = Config.Bind(HiderSection, "Enable Teleport Into Factory", true, "Teleports Hiders into the factory when the round starts.");
            // Moon
            ConfigDisableScrap = Config.Bind(MoonSection, "Disable Scrap", true, "Stops scrap from spawning.");
            ConfigDisableWeather = Config.Bind(MoonSection, "Disable Weather", true, "Disables weather on every moon.");
            ConfigDisableSteamValveHazard = Config.Bind(MoonSection, "Disable Steam Valve Hazard", true, "Stops steam valves from bursting.");
            ConfigDisableTurrets = Config.Bind(MoonSection, "Disable Turrets", true, "Removes turrets.");
            ConfigDisableLandmines = Config.Bind(MoonSection, "Disable Landmines", true, "Removes landmines.");
            ConfigDisableSpikeRoofTraps = Config.Bind(MoonSection, "Disable Spike Roof Traps", true, "Removes spike roof traps.");
            ConfigDisableIndoorEnemies = Config.Bind(MoonSection, "Disable Indoor Enemies", true, "Stops indoor enemies from spawning.");
            ConfigDisableOutsideEnemies = Config.Bind(MoonSection, "Disable Outside Enemies", true, "Stops outside enemies from spawning.");
            ConfigDisableDaytimeEnemies = Config.Bind(MoonSection, "Disable Daytime Enemies", true, "Stops daytime enemies from spawning.");
            ConfigDisableLockedDoors = Config.Bind(MoonSection, "Disable Locked Doors", false, "Stops doors from being locked.");
            ConfigDisableClosedBigDoors = Config.Bind(MoonSection, "Disable Closed Big Doors", true, "Opens the big doors when the round starts.");
            ConfigDisableLightsOnStart = Config.Bind(MoonSection, "Disable Lights On Start", false, "Turns the lights off when the round starts.");
            ConfigEnableLightsOnStart = Config.Bind(MoonSection, "Enable Lights On Start", true, "Turns the lights on when the round starts.");
            ConfigDisableLightsBeingChanged = Config.Bind(MoonSection, "Disable Lights Being Changed", false, "Stops the lights from being turned on or off.");
            ConfigDisablePowerOnStart = Config.Bind(MoonSection, "Disable Power On Start", false, "Turns the power off when the round starts.");
            ConfigEnablePowerOnStart = Config.Bind(MoonSection, "Enable Power On Start", true, "Turns the power on when the round starts.");
            ConfigDisablePowerBeingChanged = Config.Bind(MoonSection, "Disable Power Being Changed", false, "Stops the power from being turned on or off.");
            ConfigDisableApparatusPull = Config.Bind(MoonSection, "Disable Apparatus Pull", true, "Stops players from pulling the apparatus.");
            Config.SettingChanged += ConfigNetworking.OnSettingChanged;
            ConfigLanguage.SettingChanged += RolesMenu.OnLanguageChanged;
            Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), MyPluginInfo.PLUGIN_GUID);
            Logger.LogInfo($"{MyPluginInfo.PLUGIN_NAME} is loaded!");
        }
    }
}

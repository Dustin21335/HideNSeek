using HarmonyLib;
using UnityEngine;
// ReSharper disable InconsistentNaming

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(RoundManager))]
    internal static class RoundManagerPatches
    {
        private static bool _startSettingsDone;

        [HarmonyPatch(nameof(RoundManager.SpawnScrapInLevel)), HarmonyPrefix]
        private static bool SpawnScrapInLevelPrefix()
        {
            return !Plugin.ConfigDisableScrap.Value;
        }

        [HarmonyPatch("BeginEnemySpawning"), HarmonyPrefix]
        private static bool BeginEnemySpawningPrefix()
        {
            return !Plugin.ConfigDisableIndoorEnemies.Value;
        }

        [HarmonyPatch("SpawnEnemiesOutside"), HarmonyPrefix]
        private static bool SpawnEnemiesOutsidePrefix()
        {
            return !Plugin.ConfigDisableOutsideEnemies.Value;
        }

        [HarmonyPatch("SpawnWeedEnemies"), HarmonyPrefix]
        private static bool SpawnWeedEnemiesPrefix()
        {
            return !Plugin.ConfigDisableOutsideEnemies.Value;
        }

        [HarmonyPatch("SpawnDaytimeEnemiesOutside"), HarmonyPrefix]
        private static bool SpawnDaytimeEnemiesOutsidePrefix()
        {
            return !Plugin.ConfigDisableDaytimeEnemies.Value;
        }

        [HarmonyPatch("SetLockedDoors"), HarmonyPrefix]
        private static bool SetLockedDoorsPrefix()
        {
            return !Plugin.ConfigDisableLockedDoors.Value;
        }

        [HarmonyPatch("SetBigDoorCodes"), HarmonyPostfix]
        private static void SetBigDoorCodesPostfix()
        {
            if (!Plugin.ConfigDisableClosedBigDoors.Value) return;
            foreach (TerminalAccessibleObject bigDoor in Object.FindObjectsOfType<TerminalAccessibleObject>()) bigDoor.SetDoorOpen(true);
        }

        [HarmonyPatch(nameof(RoundManager.SetLevelObjectVariables)), HarmonyPrefix]
        private static void SetLevelObjectVariablesPrefix()
        {
            _startSettingsDone = false;
        }

        [HarmonyPatch("SetPowerOffAtStart"), HarmonyPrefix]
        private static bool SetPowerOffAtStartPrefix(RoundManager __instance)
        {
            if (Plugin.ConfigDisablePowerOnStart.Value)
            {
                __instance.TurnBreakerSwitchesOff();
                __instance.onPowerSwitch.Invoke(false);
                __instance.TurnOnAllLights(false);
                return false;
            }
            if (!Plugin.ConfigEnablePowerOnStart.Value && !Plugin.ConfigEnableLightsOnStart.Value) return true;
            __instance.TurnOnAllLights(true);
            return false;
        }

        [HarmonyPatch("SetPowerOffAtStart"), HarmonyPostfix]
        private static void SetPowerOffAtStartPostfix(RoundManager __instance)
        {
            if (Plugin.ConfigDisableLightsOnStart.Value) __instance.TurnOnAllLights(false);
            _startSettingsDone = true;
        }

        [HarmonyPatch("TurnOnAllLights"), HarmonyPrefix]
        private static bool TurnOnAllLightsPrefix()
        {
            return !_startSettingsDone || !Plugin.ConfigDisableLightsBeingChanged.Value;
        }

        [HarmonyPatch("SwitchPower"), HarmonyPrefix]
        private static bool SwitchPowerPrefix()
        {
            return !_startSettingsDone || !Plugin.ConfigDisablePowerBeingChanged.Value;
        }

        [HarmonyPatch("SetSteamValveTimes"), HarmonyPostfix]
        private static void SetSteamValveTimesPostfix(RoundManager __instance)
        {
            if (!Plugin.ConfigDisableSteamValveHazard.Value) return;
            foreach (SteamValveHazard steamValveHazard in __instance.steamValves)
            {
                steamValveHazard.valveCrackTime = 0f;
                steamValveHazard.valveBurstTime = 0f;
            }
        }

        [HarmonyPatch("SetToCurrentLevelWeather"), HarmonyPrefix]
        private static void SetToCurrentLevelWeatherPrefix(RoundManager __instance)
        {
            if (Plugin.ConfigDisableWeather.Value) __instance.currentLevel.currentWeather = LevelWeatherType.None;
        }
    }
}

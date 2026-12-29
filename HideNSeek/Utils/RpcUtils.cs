using HarmonyLib;
using System.Reflection;
using Unity.Netcode;

namespace HideNSeek.Utils
{
    internal static class RpcUtils
    {
        private static readonly FieldInfo RpcExecStage = AccessTools.Field(typeof(NetworkBehaviour), "__rpc_exec_stage");

        internal static bool IsExecuting(NetworkBehaviour instance)
        {
            return (int)RpcExecStage.GetValue(instance) == 1;
        }
    }
}

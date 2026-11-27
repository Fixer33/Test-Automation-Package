using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Fixer33.TestAutomation.Netcode
{
    /// <summary>
    /// Lets smoke runs start as host or client (-smokeRole host|client) with Netcode for GameObjects.
    /// Uses the scene's NetworkManager and its transport settings (default 127.0.0.1:7777).
    /// </summary>
    public static class NetcodeSmokeRoles
    {
        /// <summary>How many players the host waits for before the scenario starts.</summary>
        public static int ExpectedPlayers { get; set; } = 2;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            ExpectedPlayers = 2;
            SmokeRunner.RoleSetup = StartRole;
        }

        public static IEnumerator StartRole(string role)
        {
            if (role == "solo") yield break;

            yield return TestApi.WaitUntil(() => NetworkManager.Singleton != null, 30f, "a NetworkManager in the scene");
            var manager = NetworkManager.Singleton;

            switch (role)
            {
                case "host":
                    if (!manager.StartHost()) throw new TestAutomationException("NetworkManager.StartHost() failed.");
                    yield return TestApi.WaitUntil(() => manager.ConnectedClientsIds.Count >= ExpectedPlayers, 60f,
                        $"{ExpectedPlayers} players connected to the host");
                    break;
                case "client":
                    if (!manager.StartClient()) throw new TestAutomationException("NetworkManager.StartClient() failed.");
                    yield return TestApi.WaitUntil(() => manager.IsConnectedClient, 60f, "client connected to the host");
                    break;
                default:
                    throw new TestAutomationException($"Unknown smoke role '{role}'. Use solo, host or client.");
            }
        }
    }
}

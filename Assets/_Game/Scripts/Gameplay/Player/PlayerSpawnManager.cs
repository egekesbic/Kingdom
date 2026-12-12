using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerSpawnManager : MonoBehaviour
{
    [SerializeField] private Transform lightSpawnPoint;
    [SerializeField] private Transform darkSpawnPoint;
    private readonly HashSet<ulong> placedPlayers = new HashSet<ulong>();
    private NetworkManager network;

    private void Awake()
    {
        network = NetworkManager.Singleton;
        if (network == null || !network.IsServer) return;
        if (network.SceneManager == null)
        {
            Debug.LogError("PlayerSpawnManager: Network Scene Management is unavailable.", this);
            return;
        }
        network.SceneManager.OnLoadEventCompleted += OnLoadCompleted;
        Debug.Log("[Spawn] Waiting for GameScene loading to finish on all peers.", this);
    }

    private void OnDestroy()
    {
        if (network != null && network.SceneManager != null)
            network.SceneManager.OnLoadEventCompleted -= OnLoadCompleted;
    }

    private void OnLoadCompleted(string sceneName, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
    {
        if (network == null || !network.IsServer || sceneName != "GameScene") return;
        if (timedOut.Count != 0)
        {
            Debug.LogError("[Spawn] GameScene load timed out for one or more players; spawn cancelled.", this);
            return;
        }
        if (lightSpawnPoint == null || darkSpawnPoint == null)
        {
            Debug.LogError("[Spawn] Assign both Light and Dark spawn points in GameScene.", this);
            return;
        }
        if (network.ConnectedClients.Count != 2)
        {
            Debug.LogError("[Spawn] Two connected players are required before spawning.", this);
            return;
        }
        foreach (var pair in network.ConnectedClients)
        {
            if (!completed.Contains(pair.Key))
            {
                Debug.LogError($"[Spawn] Client {pair.Key} did not complete GameScene load.", this);
                return;
            }
        }
        foreach (var pair in network.ConnectedClients)
        {
            ulong clientId = pair.Key;
            if (placedPlayers.Contains(clientId)) continue;
            if (!completed.Contains(clientId))
            {
                Debug.LogError($"[Spawn] Client {clientId} did not complete GameScene load.", this);
                continue;
            }

            NetworkObject player = pair.Value.PlayerObject;
            if (player == null)
            {
                var prefab = network.NetworkConfig.PlayerPrefab;
                if (prefab == null)
                {
                    Debug.LogError("[Spawn] NetworkManager Player Prefab is not assigned.", this);
                    continue;
                }
                var created = Instantiate(prefab);
                player = created.GetComponent<NetworkObject>();
                if (player == null)
                {
                    Debug.LogError("[Spawn] Player Prefab has no NetworkObject.", created);
                    Destroy(created);
                    continue;
                }
                player.SpawnAsPlayerObject(clientId, false);
                Debug.Log($"[Spawn] Created PlayerObject for client {clientId}.", player);
            }

            var role = player.GetComponent<PlayerCharacterRole>();
            var movement = player.GetComponent<PlayerMovement>();
            if (role == null || movement == null || player.GetComponent<OwnerNetworkTransform>() == null)
            {
                Debug.LogError($"[Spawn] Player {clientId} is missing role, movement, or owner NetworkTransform.", player);
                continue;
            }

            Transform target = role.CurrentRole == CharacterRole.Light ? lightSpawnPoint : darkSpawnPoint;
            movement.CompleteSpawnRpc(target.position, target.rotation);
            placedPlayers.Add(clientId);
            Debug.Log($"[Spawn] Client {clientId} ({role.CurrentRole}) placed at {target.name}.", player);
        }
    }
}
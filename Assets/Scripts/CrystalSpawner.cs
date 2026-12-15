
using UnityEngine;
using Unity.Netcode;
using System.Collections;

public class CrystalSpawner : NetworkBehaviour
{
    public GameObject crystalPrefab;    // Object in prefabs list
    private int crystalCount = 5;   // Number of crystals to spawn
    public Vector2 spawnArea = new Vector2(8f, 4.5f);   // Area in which crystals can be spawned

    private int collectedCount; // Number of crystals collected

    public override void OnNetworkSpawn()   // Connection created
    {
        if (!IsServer)
            return;

        // Call to begin creating and spawning crystals
        StartCoroutine(SpawnCrystals());
    }

    IEnumerator SpawnCrystals()
    {
        for (int i = 0; i < crystalCount; i++)
        {
            // Spawn crystals using random vector range (x,y)
            Vector3 position = new Vector3(
                Random.Range(-spawnArea.x, spawnArea.x),
                Random.Range(-spawnArea.y, spawnArea.y),
                0f
            );

            // Wait 5 seconds before spawning
            yield return new WaitForSeconds(5f);

            // Create the crystals using prefab, positioning and orientation 
            GameObject crystal = Instantiate(
                crystalPrefab,
                position,
                Quaternion.identity
            );

            // Spawn a crystal
            crystal.GetComponent<NetworkObject>().Spawn();
        }
    }

    public void CrystalCollected()
    {
        if (!IsServer)
            return;

        collectedCount++;   // Crystals collected

        Debug.Log($"Crystals collected: {collectedCount}/{crystalCount}");  // Debug

        if (collectedCount >= crystalCount)
        {
            // Once all crystals have been colelcted, check for winner
            CheckWinner();
        }
    }

    private void CheckWinner()  // Who won?
    {
        PlayerController[] players =
            FindObjectsOfType<PlayerController>();  // Find players

        int highestScore = -1;  // Score cannot be negative
        ulong winnerId = ulong.MaxValue;    // Use this to determine winner

        foreach (PlayerController player in players)
        {
            // For every player, check that their score exceeds high score
            if (player.CurrentScore > highestScore)
            {
                // Assign values of high score to player's score and winnder id
                highestScore = player.CurrentScore;
                winnerId = player.OwnerClientId;
            }
        }

        // In the event of a draw
        bool draw = false;

        foreach (PlayerController player in players)
        {
            // Neither player is the winner here: draw
            if (player.CurrentScore == highestScore &&
                player.OwnerClientId != winnerId)
            {
                draw = true;
            }
        }

        foreach (PlayerController player in players)
        {
            // Display player results for each
            player.ShowResultClientRpc(winnerId, draw);
        }
    }
}

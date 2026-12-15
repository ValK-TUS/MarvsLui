using UnityEngine;
using Unity.Netcode;

public class StartNetwork : MonoBehaviour
{
    public GameObject gameTitle;    // Mar vs. Lui

    public void StartHost()
    {
        // Start the host for button click and hide title
        NetworkManager.Singleton.StartHost();
        gameTitle.SetActive(false);
    }
    public void StartServer()
    {
        // Start the server for button click and hide title
        NetworkManager.Singleton.StartServer();
        gameTitle.SetActive(false);
    }
    public void StartClient()
    {
        // Start the client for button click and hide title
        NetworkManager.Singleton.StartClient();
        gameTitle.SetActive(false);
    }
}

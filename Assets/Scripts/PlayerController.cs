
using UnityEngine;
using Unity.Netcode;
using TMPro;

public class PlayerController : NetworkBehaviour
{
    [SerializeField] private float speed = 3f;  // Player speed

    private Camera _mainCamera;     // The camera

    // Server-controlled score, synchronised with all clients
    private NetworkVariable<int> score = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public int CurrentScore => score.Value; // Pointer to score value

    private TextMeshProUGUI scoreText;  // Player score on screen
    private TextMeshProUGUI resultText; // Player result on screen

    private void Initialize()
    {
        // Create camera
        _mainCamera = Camera.main;
    }

    public override void OnNetworkSpawn()
    {
        // Netcode for Game Objects function call
        base.OnNetworkSpawn();

        // Camera
        Initialize();

        // Check owner
        if (IsOwner)
        {
            // Only client side object will execute this code
            GameObject scoreTextObject = GameObject.Find("ScoreText");

            if (scoreTextObject != null)
            {
                // Define the score text (if not made)
                scoreText = scoreTextObject.GetComponent<TextMeshProUGUI>();
                scoreText.text = $"Score: {score.Value}";
            }

            GameObject resultTextObject = GameObject.Find("ResultText");

            if (resultTextObject != null)
            {
                // Define the result text (if not made)
                resultText = resultTextObject.GetComponent<TextMeshProUGUI>();
                resultText.gameObject.SetActive(false);
            }
        }

        // Update local score UI whenever the network score changes
        score.OnValueChanged += UpdateScoreUI;

        // Host square is magenta, client square is red
        SpriteRenderer squareRenderer = GetComponent<SpriteRenderer>();

        if (squareRenderer != null)
        {
            // Determine player square colour based on role: host or client
            bool isHostSquare =
                OwnerClientId == NetworkManager.ServerClientId;

            // Host is magenta, clients are red
            squareRenderer.material.color =
                isHostSquare ? Color.magenta : Color.red;
        }
    }

    public override void OnNetworkDespawn() // When the connection is shut down
    {
        // Prevents method being called when score changes
        score.OnValueChanged -= UpdateScoreUI;
        // Ensure despawn logic is called too
        base.OnNetworkDespawn();
    }

    private void UpdateScoreUI(int oldScore, int newScore)
    {
        // Check if client has ownership of player object
        if (IsOwner && scoreText != null)
        {
            // Update score 
            scoreText.text = $"Score: {newScore}";
        }
    }

    private void Start()    // On game start 
    {
        if (IsOwner)
        {
            // Focus camera to player
            _mainCamera = Camera.main;

            // Error check; camera is absent
            if (_mainCamera == null)
            {
                Debug.LogError("Main Camera not found!");
            }
        }
    }

    private void Update()
    {
        if (!IsOwner || !Application.isFocused || _mainCamera == null)
            return;

        // Update player position and orientation
        Vector3 mouseInput = Input.mousePosition;
        mouseInput.z = _mainCamera.nearClipPlane;

        Vector3 mouseWorldCoordinates =
            _mainCamera.ScreenToWorldPoint(mouseInput);

        transform.position = Vector3.MoveTowards(
            // Player position updates with delta time matching speed
            transform.position,
            mouseWorldCoordinates,
            Time.deltaTime * speed
        );

        if (mouseWorldCoordinates != transform.position)
        {
            // Plyer position follows current mouse positioning
            Vector3 targetDirection =
                mouseWorldCoordinates - transform.position;

            // 2D game, so no update needed
            targetDirection.z = 0f;

            // Move player up to target direction
            transform.up = targetDirection;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsSpawned || !IsOwner || !other.CompareTag("Crystal"))
            return;

        // Player collides with crystal, collect the crystal
        if (other.TryGetComponent<NetworkObject>(out var crystal)
            && crystal.IsSpawned)
        {
            CollectCrystalServerRpc(crystal.NetworkObjectId);
        }
    }

    [ServerRpc]
    private void CollectCrystalServerRpc(ulong crystalId)
    {
        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(
            crystalId, out var crystal))
            return;

        if (!crystal.CompareTag("Crystal"))
            return;

        // Remove crystal and award score on the server
        crystal.Despawn();

        score.Value++;  // Add to score

        // Tell the spawner that a crystal was collected
        FindObjectOfType<CrystalSpawner>()?.CrystalCollected();
    }

    [ClientRpc]
    public void ShowResultClientRpc(ulong winnerId, bool draw)
    {
        // If draw, ignore the rest
        if (!IsOwner)
            return;

        // Find result UI if it hasn't been assigned
        if (resultText == null)
        {
            GameObject resultObject = GameObject.Find("ResultText");

            if (resultObject != null)
            {
                resultText =
                    resultObject.GetComponent<TextMeshProUGUI>();
            }
        }

        // Error handling
        if (resultText == null)
        {
            Debug.LogError("ResultText UI could not be found!");
            return;
        }

        // Display outcome: win or lose
        resultText.gameObject.SetActive(true);

        if (NetworkManager.Singleton.LocalClientId == winnerId)     // Who got the most crystals?
        {
            // Winner
            resultText.text = "You Win!";
        }
        else
        {
            // Loser
            resultText.text = "You Lose...";
        }
    }
}

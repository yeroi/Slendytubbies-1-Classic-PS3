using UnityEngine;
using gui = UnityEngine.GUILayout;


public class GameMenusingleplayer : MonoBehaviour
{
    public GameObject PlayerPrefab;
	public GameObject TinkyPrefab;
	
	public void Awake()
	{
		Application.runInBackground = true;
	}

    public void CreatePlayer()
    {
        connected = true;
        var g = (GameObject)Network.Instantiate(PlayerPrefab, transform.position, transform.rotation, 1);
		g.GetComponent<NetworkView>().stateSynchronization = NetworkStateSynchronization.Unreliable;
        Player.ActivateCamera(g, GetComponent<Camera>());
  }
	
    void OnDisconnectedFromServer()
    {
        connected = false;
    }
    void OnPlayerDisconnected(NetworkPlayer pl)
    {
        Network.DestroyPlayerObjects(pl);
    }
    void OnServerInitialized()
    {
        CreatePlayer();
    }
    bool connected;
    void OnGUI()
    {
        if (!connected)
        {
            if (gui.Button("Start"))
            {
                Network.InitializeServer(0, 0, false);
            }
        }
    }
	void Start () {
		Network.InitializeServer(0, 0, false);
	}
}
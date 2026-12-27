using UnityEngine;


public class GameMenuVerses : MonoBehaviour
{
    public GameObject PlayerPrefab;
	public GameObject TinkyPrefab;
	public GameObject NoFog;
	public GameObject TinkySpawn;

	
	public void Awake()
	{
		Application.runInBackground = true;
        if (PhotonMenu.InGame) gameObject.AddComponent<PhotonRound>();
        else gameObject.AddComponent<RoomLobby>();
	}

    public void CreatePlayer()
    {
        Vector3 location=Player.SpawnPoint(transform);
        var g = PhotonMenu.InGame ? (GameObject)Instantiate(PlayerPrefab, location, transform.rotation) : (GameObject)Network.Instantiate(PlayerPrefab, location, transform.rotation, 1);
		if(!PhotonMenu.InGame) g.GetComponent<NetworkView>().stateSynchronization = NetworkStateSynchronization.Unreliable;
        Player.ActivateCamera(g, GetComponent<Camera>());
  }
	    public void CreateTinkyPlayer()
    {
        var t = PhotonMenu.InGame ? (GameObject)Instantiate(TinkyPrefab, TinkySpawn.transform.position, TinkySpawn.transform.rotation) : (GameObject)Network.Instantiate(TinkyPrefab, TinkySpawn.transform.position, TinkySpawn.transform.rotation, 1);
		if(!PhotonMenu.InGame) t.GetComponent<NetworkView>().stateSynchronization = NetworkStateSynchronization.Unreliable;
        Player.ActivateCamera(t, GetComponent<Camera>());
		Light lamp = t.transform.Find("Camera").GetComponent<Light>();
        if (lamp) lamp.enabled = true;		
		if (NoFog) Instantiate(NoFog, transform.position, transform.rotation);
  }
	
    void OnPlayerDisconnected(NetworkPlayer pl)
    {
        Network.RemoveRPCs(pl);
        Network.DestroyPlayerObjects(pl);
    }
    void OnConnectedToServer()
    {
        CreatePlayer();
    }
    void OnServerInitialized()
    {
        if (PhotonMenu.InGame && !PhotonMenu.Cloud.Host) CreatePlayer();
        else CreateTinkyPlayer();
    }
}

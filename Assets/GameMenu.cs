using UnityEngine;

public class GameMenu : MonoBehaviour
{
    public GameObject PlayerPrefab;
    public static GameObject Enemy;
    void OnDestroy(){Enemy=null;}
	public GameObject TinkyPrefab;

	
	public void Awake()
	{
		Application.runInBackground = true;
        if (PhotonMenu.InGame) gameObject.AddComponent<PhotonRound>();
        else gameObject.AddComponent<RoomLobby>();
	}

    public void CreatePlayer()
    {
        if(!PhotonMenu.InGame){
            foreach(var b in FindObjectsOfType<MonoBehaviour>())if(b.GetType().Name=="EnemyScript"){
                Enemy=b.gameObject;
                if(Network.isClient){b.enabled=false;var body=Enemy.GetComponent<Rigidbody>();if(body)body.isKinematic=true;}
                break;
            }
        }
        Vector3 location=Player.SpawnPoint(transform);
        var g = PhotonMenu.InGame ? (GameObject)Instantiate(PlayerPrefab, location, transform.rotation) : (GameObject)Network.Instantiate(PlayerPrefab, location, transform.rotation, 1);
        Player.ActivateCamera(g, GetComponent<Camera>());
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
        CreatePlayer();
    }
}

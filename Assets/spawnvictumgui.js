var helpless: Transform;
function Start () {
    if (!helpless || Application.loadedLevelName.StartsWith("Singleplayer") || RoundBus.Active) return;
    var owner = GetComponent(NetworkView);
    if (owner && owner.isMine && Network.peerType != NetworkPeerType.Disconnected)
        Network.Instantiate(helpless, transform.position, transform.rotation, 1);
}


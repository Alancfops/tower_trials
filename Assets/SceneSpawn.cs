using UnityEngine;

public class SceneSpawn : MonoBehaviour
{
    public Transform spawnPoint;

    void Start()
    {
        if (spawnPoint == null) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        player.transform.position = spawnPoint.position;

        // Com interpolação ligada, sincroniza o corpo para não "deslizar" do ponto antigo.
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = spawnPoint.position;
            rb.linearVelocity = Vector2.zero;
        }
        var controle = player.GetComponent<TesteJogo>();
        if (controle != null) controle.AssentarNoChao();
    }
}

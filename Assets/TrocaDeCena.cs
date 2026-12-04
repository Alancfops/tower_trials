using UnityEngine;
using UnityEngine.SceneManagement;

public class TrocaDeCena : MonoBehaviour
{
    [SerializeField] private string nomeCenaDestino = "ProximaCena"; // nome da cena a carregar

    private bool carregando;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Só o corpo do jogador (não a hitbox da espada) e só uma vez.
        if (carregando || other.isTrigger || !other.CompareTag("Player")) return;

        if (!Application.CanStreamedLevelBeLoaded(nomeCenaDestino))
        {
            Debug.LogError($"[TrocaDeCena] Cena '{nomeCenaDestino}' não está no Build Settings.", this);
            return;
        }

        carregando = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(nomeCenaDestino);
    }
}

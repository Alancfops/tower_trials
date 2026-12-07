using UnityEngine;
using UnityEngine.SceneManagement;

public class TrocaDeCena : MonoBehaviour
{
    [SerializeField] private string nomeCenaDestino = "ProximaCena"; // nome da cena a carregar
    [Tooltip("Só deixa passar depois que todos os inimigos da cena morrerem (antes dava para correr direto até a porta).")]
    [SerializeField] private bool exigirAreaLimpa = true;

    private bool carregando;
    private float proximoAviso;

    private void OnTriggerEnter2D(Collider2D other) => Tentar(other);

    // Se o jogador esperar na porta enquanto o último inimigo morre, passa sem sair e voltar.
    private void OnTriggerStay2D(Collider2D other) => Tentar(other);

    private void Tentar(Collider2D other)
    {
        // Só o corpo do jogador (não a hitbox da espada) e só uma vez.
        if (carregando || other.isTrigger || !other.CompareTag("Player")) return;

        if (exigirAreaLimpa)
        {
            int vivos = PortalDeSaida.InimigosVivos();
            if (vivos > 0)
            {
                if (Time.time >= proximoAviso)
                {
                    proximoAviso = Time.time + 2.5f;
                    string resto = vivos == 1 ? "Ainda resta 1 inimigo" : $"Ainda restam {vivos} inimigos";
                    HudProgresso.MostrarMensagem($"A porta está trancada. {resto}.", UiTema.Sangue);
                }
                return;
            }
        }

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

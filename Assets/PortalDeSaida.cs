using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Porta de saída do andar: fica fechada enquanto houver inimigo vivo na cena e abre
/// sozinha (sprite, luz e aviso) quando a área é limpa. A TrocaDeCena consulta
/// <see cref="InimigosVivos"/> e não deixa passar antes disso.
/// </summary>
public class PortalDeSaida : MonoBehaviour
{
    public SpriteRenderer porta;
    public Sprite fechado, aberto;
    public Light2D luz;

    public bool Aberto { get; private set; }
    float proximaChecagem;

    /// <summary>Inimigos ativos e ainda vivos na cena.</summary>
    public static int InimigosVivos()
    {
        int n = 0;
        foreach (var e in FindObjectsByType<EnemyLife>(FindObjectsSortMode.None))
            if (e.isActiveAndEnabled && !e.EstaMorto) n++;
        return n;
    }

    void Start() => Atualizar(true);

    void Update()
    {
        if (Aberto || Time.time < proximaChecagem) return;
        proximaChecagem = Time.time + 0.3f;
        Atualizar(false);
    }

    void Atualizar(bool inicio)
    {
        bool abrir = InimigosVivos() == 0;
        if (porta) porta.sprite = abrir ? aberto : fechado;
        if (luz) luz.enabled = abrir;
        if (!abrir) return;
        Aberto = true;
        if (!inicio) HudProgresso.MostrarMensagem("A passagem se abriu", UiTema.Ouro);
    }
}

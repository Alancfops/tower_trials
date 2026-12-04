using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tela de vitória, mostrada quando o chefe final (Arkan) morre. O EnemyLife chama <see cref="Mostrar"/>.
/// </summary>
public class TelaVitoria : TelaFim
{
    public static bool Ativa { get; private set; }

    /// <summary>Cena do chefe final (Arkan).</summary>
    public const string CenaFinal = "SceneFinalGame";
    const string CenaMenu = "SampleScene";

    protected override float Atraso => 1.6f; // deixa o chefe sumir antes da tela

    public static bool EhCenaFinal() => SceneManager.GetActiveScene().name == CenaFinal;

    public static void Mostrar()
    {
        if (Ativa) return;
        Ativa = true;
        new GameObject("Tela de Vitoria", typeof(RectTransform)).AddComponent<TelaVitoria>();
    }

    void Awake()
    {
        var br = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
        Construir(
            new Color(0.03f, 0.02f, 0.05f, 0.85f), UiTema.CorTexto,
            "Vitória",
            "Arkan Draven caiu. A torre é sua.",
            $"Nível {ProgressoJogador.Nivel}      {ProgressoJogador.Pontuacao.ToString("N0", br)} pontos",
            ("Jogar de novo", JogarNovamente),
            ("Sair", Sair));
    }

    void JogarNovamente()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(CenaMenu); // o menu inicial reseta o progresso
    }

    protected override void OnDestroy()
    {
        Ativa = false;
        base.OnDestroy();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetarEstatico() => Ativa = false;
}

using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Tela de derrota (vida do Valen chegou a zero). O PlayerLife chama <see cref="Mostrar"/>.</summary>
public class TelaDerrota : TelaFim
{
    public static bool Ativa { get; private set; }

    const string CenaMenu = "SampleScene";

    protected override float Atraso => 0.9f; // deixa ver o golpe final

    public static void Mostrar()
    {
        if (Ativa) return;
        Ativa = true;
        new GameObject("Tela de Derrota", typeof(RectTransform)).AddComponent<TelaDerrota>();
    }

    void Awake()
    {
        Construir(
            new Color(0.07f, 0.0f, 0.01f, 0.85f), new Color(0.82f, 0.2f, 0.16f),
            "Você caiu",
            "Recomece o andar com o nível que já conquistou.",
            null,
            ("Tentar de novo", TentarNovamente),
            ("Menu principal", MenuPrincipal));
    }

    void TentarNovamente()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void MenuPrincipal()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(CenaMenu);
    }

    protected override void OnDestroy()
    {
        Ativa = false;
        base.OnDestroy();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetarEstatico() => Ativa = false;
}

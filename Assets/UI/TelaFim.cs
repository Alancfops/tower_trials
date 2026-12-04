using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Base das telas de fim (vitória e derrota): escurece a tela, título grande, uma frase,
/// uma linha de estatísticas opcional e a lista de opções. Congela o jogo ao aparecer.
/// </summary>
public abstract class TelaFim : MonoBehaviour
{
    protected CanvasGroup grupo;
    private Button primeiro;

    protected abstract float Atraso { get; }

    protected void Construir(Color corFundo, Color corTitulo, string titulo, string frase, string estatisticas,
        params (string rotulo, UnityAction acao)[] botoes)
    {
        UiTema.CriarCanvas(gameObject, 100); // acima da HUD e da pausa
        UiTema.GarantirEventSystem();
        grupo = gameObject.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.interactable = false;
        grupo.blocksRaycasts = false;

        var fundo = UiTema.Imagem(transform, "Fundo", UiTema.Branco, corFundo);
        UiTema.Esticar(fundo.rectTransform);
        fundo.raycastTarget = true;
        var vinheta = UiTema.Imagem(transform, "Vinheta", UiTema.Vinheta, new Color(0, 0, 0, 0.7f));
        UiTema.Esticar(vinheta.rectTransform);

        var t = UiTema.Sombra(UiTema.Texto(transform, "Titulo", titulo, 220, corTitulo, UiTema.Fonte.Titulo), 8f);
        UiTema.Posicionar(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1700, 260));

        var f1 = UiTema.Sombra(UiTema.Texto(transform, "Frase", frase, 38, UiTema.CorTexto));
        UiTema.Posicionar(f1.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1400, 60));

        float yBotoes = 0f;
        if (!string.IsNullOrEmpty(estatisticas))
        {
            var e = UiTema.Sombra(UiTema.Texto(transform, "Estatisticas", estatisticas, 34, UiTema.Ouro, UiTema.Fonte.Forte));
            UiTema.Posicionar(e.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1400, 50));
            yBotoes = -70f;
        }

        for (int i = 0; i < botoes.Length; i++)
        {
            var b = UiTema.CriarBotao(transform, botoes[i].rotulo, botoes[i].acao, new Vector2(460, 62));
            UiTema.Posicionar((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2(0, yBotoes - 40f - i * 74f), new Vector2(460, 62));
            if (primeiro == null) primeiro = b;
        }
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(Atraso);

        Time.timeScale = 0f; // congela o jogo (o jogador ignora input pausado)
        grupo.blocksRaycasts = true;
        HudProgresso.Visivel = false;

        for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.9f)
        {
            grupo.alpha = k;
            yield return null;
        }
        grupo.alpha = 1f;
        grupo.interactable = true;
        UiTema.Selecionar(primeiro);
    }

    protected virtual void OnDestroy()
    {
        Time.timeScale = 1f;
        HudProgresso.Visivel = true;
    }

    protected static void Sair()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

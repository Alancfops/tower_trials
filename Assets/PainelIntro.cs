using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Aviso no início do andar. Usa os textos do painel da cena, mas mostra um cartão no estilo
/// de <see cref="UiTema"/>, embaixo da tela, que não pausa o jogo e some sozinho.
/// </summary>
public class PainelIntro : MonoBehaviour
{
    public GameObject painel;    // painel antigo (fornece os textos)
    public Button pularButton;   // botão antigo

    [SerializeField] private float duracao = 9f;

    private CanvasGroup grupo;
    private bool fechando;
    private Canvas canvas;

    void Start()
    {
        string titulo = "Aviso", corpo = "";
        if (painel != null)
        {
            var textos = painel.GetComponentsInChildren<TMP_Text>(true)
                .Where(t => pularButton == null || !t.transform.IsChildOf(pularButton.transform))
                .Select(t => t.text.Trim()).Where(t => t.Length > 0).ToList();
            var curto = textos.Where(t => t.Length <= 20).FirstOrDefault();
            if (curto != null)
            {
                titulo = curto.TrimEnd('!');
                if (titulo == titulo.ToUpperInvariant() && titulo.Length > 1) // "AVISO" -> "Aviso"
                    titulo = titulo.Substring(0, 1) + titulo.Substring(1).ToLowerInvariant();
            }
            corpo = textos.OrderByDescending(t => t.Length).FirstOrDefault() ?? "";
            painel.SetActive(false);
        }
        if (string.IsNullOrEmpty(corpo)) return;
        Montar(titulo, corpo);
        StartCoroutine(Ciclo());
    }

    void Montar(string titulo, string corpo)
    {
        var go = new GameObject("Aviso do Andar");
        UiTema.CriarCanvas(go, 60);
        UiTema.GarantirEventSystem();
        grupo = go.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;

        var cartao = UiTema.CriarPainel(go.transform, "Cartao");
        UiTema.Posicionar(cartao.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(1100, 170));
        cartao.raycastTarget = true;

        var t = UiTema.Sombra(UiTema.Texto(cartao.transform, "Titulo", titulo, 30, UiTema.Ouro, UiTema.Fonte.Forte, TextAlignmentOptions.TopLeft));
        UiTema.Posicionar(t.rectTransform, new Vector2(0, 1), new Vector2(40, -24), new Vector2(760, 40));

        var c = UiTema.Texto(cartao.transform, "Texto", corpo, 27, UiTema.CorTexto, UiTema.Fonte.Corpo, TextAlignmentOptions.TopLeft);
        UiTema.Posicionar(c.rectTransform, new Vector2(0, 1), new Vector2(40, -66), new Vector2(780, 90));

        var ok = UiTema.CriarBotao(cartao.transform, "Entendi", PularPainel, new Vector2(200, 56), 32);
        UiTema.Posicionar((RectTransform)ok.transform, new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(200, 56));
        canvas = go.GetComponent<Canvas>();
    }

    void Update()
    {
        // some enquanto o jogo está pausado (menu de pausa, telas de fim)
        if (canvas != null) canvas.enabled = Time.timeScale > 0f;
    }

    IEnumerator Ciclo()
    {
        for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.5f) { if (fechando) yield break; grupo.alpha = k; yield return null; }
        grupo.alpha = 1f;
        float fim = Time.unscaledTime + duracao;
        while (Time.unscaledTime < fim && !fechando)
        {
            if (Input.GetKeyDown(KeyCode.Return)) break;
            yield return null;
        }
        PularPainel();
    }

    public void PularPainel()
    {
        if (fechando || grupo == null) return;
        fechando = true;
        StartCoroutine(Fechar());
    }

    IEnumerator Fechar()
    {
        grupo.interactable = false;
        grupo.blocksRaycasts = false;
        for (float a = grupo.alpha; a > 0f; a -= Time.unscaledDeltaTime / 0.4f) { grupo.alpha = a; yield return null; }
        grupo.gameObject.SetActive(false);
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class PlayerLife : MonoBehaviour
{
    [Header("UI Vida")]
    public Image lifebar;
    public Image greenbar;
    public Image redbar;
    public Image fadePanel;
    public GameObject deathText;

    public TMP_Text lifeText;

    [Header("Configuração de Vida")]
    [Tooltip("Vida base nesta cena. O bônus de nível (ProgressoJogador) é somado no Start.")]
    public int maxLife = 10;
    public int currentLife;

    [Header("Invulnerabilidade")]
    public float invulnTime = 0.8f;
    public float blinkInterval = 0.1f;

    private SpriteRenderer sr;
    private bool invulnerable = false;
    private bool morto = false;
    private Coroutine redRoutine;
    private Coroutine blinkRoutine;

    public bool EstaMorto => morto;
    public bool VidaCheia => currentLife >= maxLife;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        ProgressoJogador.SubiuNivel += AoSubirNivel;
    }

    void OnDisable()
    {
        ProgressoJogador.SubiuNivel -= AoSubirNivel;
    }

    void Start()
    {
        maxLife += ProgressoJogador.BonusVida;
        currentLife = maxLife;
        UpdateBars(1f);
        AtualizarTexto();

        if (fadePanel != null)
        {
            Color c = fadePanel.color;
            fadePanel.color = new Color(c.r, c.g, c.b, 0f);
            fadePanel.gameObject.SetActive(true);
        }

        if (deathText != null)
            deathText.SetActive(false);

        HudProgresso.Garantir();
    }

    /// <summary>Soma (cura) ou subtrai (dano) vida. Mantida para compatibilidade.</summary>
    public void SetHealth(int amount)
    {
        if (amount < 0) ReceberDano(-amount);
        else if (amount > 0) Curar(amount);
    }

    /// <summary>Aplica dano. Retorna false se o dano foi ignorado (invulnerável ou morto).</summary>
    public bool ReceberDano(int dano)
    {
        if (dano <= 0 || morto || invulnerable) return false;

        currentLife = Mathf.Clamp(currentLife - dano, 0, maxLife);
        AtualizarBarras();

        if (currentLife <= 0)
        {
            morto = true;
            if (blinkRoutine != null) StopCoroutine(blinkRoutine);
            if (sr) sr.enabled = true;
            StartCoroutine(Die());
        }
        else
        {
            if (blinkRoutine != null) StopCoroutine(blinkRoutine);
            blinkRoutine = StartCoroutine(Blink());
        }

        return true;
    }

    /// <summary>Cura. Retorna a vida realmente recuperada.</summary>
    public int Curar(int quantidade)
    {
        if (quantidade <= 0 || morto) return 0;

        int antes = currentLife;
        currentLife = Mathf.Clamp(currentLife + quantidade, 0, maxLife);
        AtualizarBarras();
        return currentLife - antes;
    }

    void AoSubirNivel(int nivel)
    {
        if (morto) return;
        maxLife += ProgressoJogador.VidaPorNivel;
        currentLife += ProgressoJogador.VidaPorNivel;
        AtualizarBarras();
    }

    void AtualizarBarras()
    {
        float ratio = maxLife > 0 ? (float)currentLife / maxLife : 0f;
        AtualizarTexto();
        SetGreen(ratio);

        if (redRoutine != null) StopCoroutine(redRoutine);
        redRoutine = StartCoroutine(AnimateRedTo(ratio));
    }

    void AtualizarTexto()
    {
        if (lifeText != null)
            lifeText.text = currentLife.ToString();
    }

    void UpdateBars(float ratio)
    {
        SetGreen(ratio);
        SetRed(ratio);
    }

    void SetGreen(float x)
    {
        if (!greenbar) return;
        var s = greenbar.rectTransform.localScale;
        s.x = Mathf.Clamp01(x);
        greenbar.rectTransform.localScale = s;
    }

    void SetRed(float x)
    {
        if (!redbar) return;
        var s = redbar.rectTransform.localScale;
        s.x = Mathf.Clamp01(x);
        redbar.rectTransform.localScale = s;
    }

    IEnumerator AnimateRedTo(float target)
    {
        if (!redbar) yield break;

        // Na cura a barra vermelha acompanha na hora (senão fica "atrás" da verde).
        float atual = redbar.rectTransform.localScale.x;
        if (target >= atual)
        {
            SetRed(target);
            yield break;
        }

        yield return new WaitForSeconds(0.25f);
        float start = redbar.rectTransform.localScale.x;
        float t = 0f;
        float dur = 0.35f;

        while (t < dur)
        {
            t += Time.deltaTime;
            SetRed(Mathf.Lerp(start, target, t / dur));
            yield return null;
        }
        SetRed(target);
    }

    IEnumerator Blink()
    {
        invulnerable = true;
        float elapsed = 0f;

        while (elapsed < invulnTime)
        {
            if (sr) sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }

        if (sr) sr.enabled = true;
        invulnerable = false;
    }

    IEnumerator Die()
    {
        var rb = GetComponent<Rigidbody2D>();
        if (rb) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        // Animação de queda (o controller do herói tem o gatilho "morrendo").
        var anim = GetComponent<Animator>();
        if (anim != null)
            foreach (var p in anim.parameters)
                if (p.name == "morrendo") { anim.SetTrigger("morrendo"); break; }

        // Tela de derrota (Tentar novamente / Menu principal). Antes: fade + "Fim de jogo!" e
        // recarregava a cena sozinho.
        TelaDerrota.Mostrar();
        yield break;
    }
}

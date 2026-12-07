using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Plataformas dos andares: o herói alcança com um pulo normal e os inimigos que estão
// em cima não caem.
public class TestePlataformas
{
    static readonly string[] Cenas = { "scene2", "SceneGoblinFinal", "SceneGolemInicial", "SceneGolemFinal", "SceneGuardiaoInicial", "SceneFinalGame" };

    static Collider2D[] Plataformas() =>
        Object.FindObjectsByType<PlatformEffector2D>(FindObjectsSortMode.None)
              .Select(e => e.GetComponent<Collider2D>()).Where(c => c != null).ToArray();

    [UnityTest]
    public IEnumerator HeroiAlcancaPlataforma([ValueSource(nameof(Cenas))] string cena)
    {
        SceneManager.LoadScene(cena);
        yield return new WaitForSeconds(0.5f);
        Time.timeScale = 1f;

        var plats = Plataformas();
        Assert.That(plats.Length, Is.GreaterThanOrEqualTo(3), $"{cena}: poucas plataformas");
        float yChao = GameObject.Find("TM_plataformas").GetComponent<Collider2D>().bounds.max.y;
        // só a física do pulo: inimigos fora (o golpe deles empurraria o herói da laje)
        foreach (var i in GameObject.FindGameObjectsWithTag("Inimigo")) i.SetActive(false);

        // 1) do chão para o primeiro nível
        var baixa = plats.Where(p => p.bounds.max.y - yChao < 2.3f).OrderBy(p => p.bounds.min.x).First();
        yield return Pular(cena, baixa.bounds.min.x - 2.2f, yChao, baixa);

        // 2) de uma laje para a mais alta ao lado (escada / saltos)
        var alta = plats.Where(p => p.bounds.max.y - yChao >= 2.3f).OrderBy(p => p.bounds.min.x).FirstOrDefault();
        if (alta != null)
        {
            var origem = plats.Where(p => p.bounds.max.y < alta.bounds.max.y - 0.5f && p.bounds.max.x <= alta.bounds.min.x + 0.1f)
                              .OrderByDescending(p => p.bounds.max.x).First();
            yield return Pular(cena, origem.bounds.max.x - 0.6f, origem.bounds.max.y, alta);
        }
    }

    /// <summary>Põe o herói em pé em (x, yApoio), pula correndo para a direita e confere se pousou no alvo.</summary>
    static IEnumerator Pular(string cena, float x, float yApoio, Collider2D alvo)
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        var controle = player.GetComponent(System.Type.GetType("TesteJogo, Assembly-CSharp")) as Behaviour;
        controle.enabled = false;                       // o teste "aperta" os botões direto no corpo
        var rb = player.GetComponent<Rigidbody2D>();
        var corpo = player.GetComponents<Collider2D>().First(c => !c.isTrigger);
        Physics2D.SyncTransforms();
        float folga = player.transform.position.y - corpo.bounds.min.y;
        var inicio = new Vector2(x, yApoio + folga + 0.02f);
        rb.position = inicio; player.transform.position = inicio; rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(0.4f);

        float forca = (float)controle.GetType().GetField("forcaPulo", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(controle);
        rb.linearVelocity = new Vector2(6f, forca * Time.fixedDeltaTime / rb.mass);
        float fimX = alvo.bounds.center.x;
        for (float t = 0; t < 1.2f && rb.position.x < fimX; t += Time.fixedDeltaTime)
        {
            rb.linearVelocity = new Vector2(6f, rb.linearVelocity.y);
            yield return new WaitForFixedUpdate();
        }
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        yield return new WaitForSeconds(1f);

        Assert.That(corpo.bounds.min.y, Is.EqualTo(alvo.bounds.max.y).Within(0.15f),
            $"{cena}: herói não pousou na plataforma (topo {alvo.bounds.max.y:0.00}, pés {corpo.bounds.min.y:0.00})");
    }

    [UnityTest]
    public IEnumerator InimigosNaoCaemDaPlataforma([ValueSource(nameof(Cenas))] string cena)
    {
        SceneManager.LoadScene(cena);
        yield return new WaitForSeconds(0.5f);
        Time.timeScale = 1f;
        float yChao = GameObject.Find("TM_plataformas").GetComponent<Collider2D>().bounds.max.y;
        var emCima = GameObject.FindGameObjectsWithTag("Inimigo")
            .Select(g => g.GetComponent("EnemyLife")).Where(c => c != null)
            .Where(c => !(bool)c.GetType().GetProperty("EhChefe").GetValue(c))
            .Select(c => c.transform)
            .Where(t => t.GetComponents<Collider2D>().Any(k => !k.isTrigger && k.bounds.min.y > yChao + 1f)).ToList();
        if (cena != "SceneFinalGame") Assert.That(emCima.Count, Is.GreaterThan(0), $"{cena}: nenhuma plataforma com inimigo");

        // herói chega perto (no chão) para provocar perseguição
        var player = GameObject.FindGameObjectWithTag("Player");
        foreach (var e in emCima)
        {
            float y0 = e.transform.position.y;
            player.GetComponent<Rigidbody2D>().position = new Vector2(e.transform.position.x + 3f, player.transform.position.y);
            yield return new WaitForSeconds(2f);
            if (e == null) continue;
            Assert.That(e.transform.position.y, Is.GreaterThan(y0 - 0.5f), $"{cena}: {e.name} caiu da plataforma");
        }
    }

    [UnityTest]
    public IEnumerator DesceDaPlataformaComBaixo()
    {
        SceneManager.LoadScene("scene2");
        yield return new WaitForSeconds(0.5f);
        Time.timeScale = 1f;
        foreach (var i in GameObject.FindGameObjectsWithTag("Inimigo")) i.SetActive(false);
        float yChao = GameObject.Find("TM_plataformas").GetComponent<Collider2D>().bounds.max.y;
        var laje = Plataformas().OrderBy(p => p.bounds.max.y).First();

        var player = GameObject.FindGameObjectWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        var corpo = player.GetComponents<Collider2D>().First(c => !c.isTrigger);
        Physics2D.SyncTransforms();
        float folga = player.transform.position.y - corpo.bounds.min.y;
        var p0 = new Vector2(laje.bounds.center.x, laje.bounds.max.y + folga + 0.05f);
        rb.position = p0; player.transform.position = p0; rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(0.5f);
        Assert.That(corpo.bounds.min.y, Is.EqualTo(laje.bounds.max.y).Within(0.15f), "não ficou em pé na laje");

        var controle = player.GetComponent(System.Type.GetType("TesteJogo, Assembly-CSharp"));
        controle.GetType().GetMethod("DescerPlataforma", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(controle, null);
        yield return new WaitForSeconds(1.2f);
        Assert.That(corpo.bounds.min.y, Is.EqualTo(yChao).Within(0.15f), "herói não desceu até o chão");
    }

    // Bug: golem parado numa laje continuava golpeando o herói que estava no chão embaixo dele.
    [UnityTest]
    public IEnumerator InimigoNaLajeNaoAcertaQuemEstaEmbaixo([ValueSource(nameof(Cenas))] string cena)
    {
        SceneManager.LoadScene(cena);
        yield return new WaitForSeconds(0.5f);
        Time.timeScale = 1f;
        float yChao = GameObject.Find("TM_plataformas").GetComponent<Collider2D>().bounds.max.y;
        var todos = GameObject.FindGameObjectsWithTag("Inimigo")
            .Where(g => g.GetComponent("Inimigo") != null).ToList();
        var emCima = todos.Where(g => g.GetComponents<Collider2D>().Any(k => !k.isTrigger && k.bounds.min.y > yChao + 1f)).ToList();
        if (emCima.Count == 0) Assert.Ignore($"{cena}: nenhum inimigo em laje");
        // um de cada vez, os outros desligados; espinhos do chão também
        foreach (var g in todos) g.SetActive(false);
        var tipoEspinho = System.Type.GetType("DamageOnTouch, Assembly-CSharp");
        foreach (var d in Object.FindObjectsByType(tipoEspinho, FindObjectsSortMode.None)) ((Component)d).gameObject.SetActive(false);

        var player = GameObject.FindGameObjectWithTag("Player");
        var vida = player.GetComponent("PlayerLife");
        var campoVida = vida.GetType().GetField("currentLife");
        var rb = player.GetComponent<Rigidbody2D>();
        foreach (var e in emCima)
        {
            e.SetActive(true);
            var corpo = e.GetComponents<Collider2D>().First(k => !k.isTrigger);
            foreach (float lado in new[] { 0f, 0.6f, -0.6f })
            {
                Physics2D.SyncTransforms();
                rb.position = new Vector2(corpo.bounds.center.x + lado, yChao + 1f);
                rb.linearVelocity = Vector2.zero;
                int antes = (int)campoVida.GetValue(vida);
                yield return new WaitForSeconds(2.5f);
                Assert.That((int)campoVida.GetValue(vida), Is.EqualTo(antes),
                    $"{cena}: {e.name} (na laje) acertou o herói no chão embaixo dele");
            }
            e.SetActive(false);
        }
    }
}

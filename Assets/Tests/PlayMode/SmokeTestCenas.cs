using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Teste de fumaça: cada cena do Build Settings carrega e roda sem exceção; matar os
// inimigos dá XP/drops sem erro. (Qualquer Debug.LogError/exceção faz o teste falhar.)
public class SmokeTestCenas
{
    static readonly string[] Cenas =
    {
        "SampleScene", "scene2", "SceneGoblinFinal", "SceneGolemInicial",
        "SceneGolemFinal", "SceneGuardiaoInicial", "SceneFinalGame"
    };

    [UnityTest]
    public IEnumerator CenaRodaSemErros([ValueSource(nameof(Cenas))] string cena)
    {
        SceneManager.LoadScene(cena);
        yield return null;
        yield return null;

        // Menu principal pausa o jogo: "clica" em Iniciar Jornada.
        var menu = Object.FindAnyObjectByType(System.Type.GetType("MenuController, Assembly-CSharp"));
        if (menu != null) menu.GetType().GetMethod("IniciarJogo").Invoke(menu, null);
        Assert.AreEqual(1f, Time.timeScale, $"{cena}: jogo ficou pausado");

        yield return new WaitForSeconds(2f);

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) yield break; // menu sem jogador

        var inimigos = GameObject.FindGameObjectsWithTag("Inimigo");
        foreach (var i in inimigos)
            i.SendMessage("TakeDamage", 9999, SendMessageOptions.DontRequireReceiver);

        yield return new WaitForSeconds(1f);

        foreach (var i in inimigos)
            Assert.IsTrue(i == null, $"{cena}: inimigo não foi destruído após morrer");

        if (inimigos.Length > 0)
            Assert.IsNotNull(GameObject.Find("HUD Progresso"), $"{cena}: HUD de progresso não foi criada");
    }
}

using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Só roda com CAPTURA_CHEFES=1: fotografa os inimigos novos em jogo.
public class CapturaInimigos
{
    [UnityTest]
    public IEnumerator Inimigo([Values("SceneGuardiaoInicial:cavaleiro", "SceneFinalGame:esqueleto")] string caso)
    {
        if (System.Environment.GetEnvironmentVariable("CAPTURA_CHEFES") != "1")
            Assert.Ignore("defina CAPTURA_CHEFES=1");
        var partes = caso.Split(':');
        SceneManager.LoadScene(partes[0]);
        yield return new WaitForSeconds(1f);

        GameObject alvo = null;
        foreach (var g in GameObject.FindGameObjectsWithTag("Inimigo"))
            if (g.name.Contains("(" + partes[1] + ")") && (alvo == null || g.transform.position.x < alvo.transform.position.x)) alvo = g;
        Assert.IsNotNull(alvo);
        var player = GameObject.FindGameObjectWithTag("Player");
        player.transform.position = alvo.transform.position + Vector3.left * 4f + Vector3.up * 0.5f;
        yield return new WaitForSeconds(0.25f);
        CapturaTelas.Foto($"Capturas/inim_{partes[1]}_a.png");
        for (int i = 0; i < 4; i++)
        {
            yield return new WaitForSeconds(0.3f);
            CapturaTelas.Foto($"Capturas/inim_{partes[1]}_{(char)('b' + i)}.png");
        }
    }
}

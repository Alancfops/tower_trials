using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Só roda com a variável de ambiente CAPTURA_CHEFES=1: tira screenshots dos chefes em jogo
// (parado e atacando) em Capturas/. Útil para revisar sprites sem abrir o editor.
public class CapturaChefes
{
    static readonly string[] Cenas = { "SceneGoblinFinal", "SceneGolemFinal", "SceneGuardiaoInicial", "SceneFinalGame" };

    [UnityTest]
    public IEnumerator Capturar([ValueSource(nameof(Cenas))] string cena)
    {
        if (System.Environment.GetEnvironmentVariable("CAPTURA_CHEFES") != "1")
            Assert.Ignore("defina CAPTURA_CHEFES=1");

        SceneManager.LoadScene(cena);
        yield return new WaitForSeconds(1.5f);

        GameObject chefe = null; int maior = 0;
        foreach (var g in GameObject.FindGameObjectsWithTag("Inimigo"))
        {
            var v = g.GetComponent("EnemyLife"); // o assembly de testes não referencia o do jogo
            int vida = v ? (int)v.GetType().GetField("maxLife").GetValue(v) : 0;
            if (vida > maior) { maior = vida; chefe = g; }
        }
        Assert.IsNotNull(chefe);

        // Jogador do lado esquerdo do chefe, para ele virar e atacar
        var player = GameObject.FindGameObjectWithTag("Player");
        player.transform.position = chefe.transform.position + Vector3.left * 3f + Vector3.up;
        yield return new WaitForSeconds(0.3f);

        Directory.CreateDirectory("Capturas");
        var pos = chefe.GetComponent<Collider2D>().bounds.center;
        Foto(pos, $"Capturas/chefe_{cena}_a.png");
        chefe.GetComponentInChildren<Animator>().SetTrigger("atacando");
        yield return new WaitForSeconds(0.45f);
        Foto(pos, $"Capturas/chefe_{cena}_b.png");
        yield return new WaitForSeconds(0.25f);
        Foto(pos, $"Capturas/chefe_{cena}_c.png");
    }

    static void Foto(Vector3 centro, string arquivo)
    {
        var go = new GameObject("CamCaptura");
        var cam = go.AddComponent<Camera>();
        cam.CopyFrom(Camera.main);
        cam.orthographicSize = 5f;
        go.transform.position = new Vector3(centro.x, centro.y + 1f, -10f);
        var rt = new RenderTexture(960, 540, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        File.WriteAllBytes(arquivo, tex.EncodeToPNG());
        RenderTexture.active = null;
        Object.Destroy(go); rt.Release();
    }
}

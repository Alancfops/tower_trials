using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Só roda com CAPTURA_CHEFES=1: fotografa as telas (menu, HUD) incluindo a UI.
public class CapturaTelas
{
    static readonly string[] Cenas = { "SampleScene", "scene2", "SceneGoblinFinal", "SceneGuardiaoInicial", "SceneFinalGame" };

    [UnityTest]
    public IEnumerator Tela([ValueSource(nameof(Cenas))] string cena)
    {
        if (System.Environment.GetEnvironmentVariable("CAPTURA_CHEFES") != "1")
            Assert.Ignore("defina CAPTURA_CHEFES=1");
        SceneManager.LoadScene(cena);
        yield return new WaitForSecondsRealtime(1.6f);
        Foto($"Capturas/tela_{cena}_1.png");               // menu principal / banner do andar
        if (cena == "SampleScene")
        {
            var menu = Object.FindAnyObjectByType(System.Type.GetType("MenuController, Assembly-CSharp"));
            menu.GetType().GetMethod("MostrarSobre").Invoke(menu, null);
            yield return new WaitForSecondsRealtime(0.3f);
            Foto($"Capturas/tela_{cena}_historia.png");
            menu.GetType().GetMethod("IniciarJogo").Invoke(menu, null);
        }
        yield return new WaitForSecondsRealtime(2.4f);
        Foto($"Capturas/tela_{cena}_2.png");               // HUD

        var player = GameObject.FindGameObjectWithTag("Player");
        // perto do chefe (barra do chefe)
        GameObject chefe = null; int maior = 14;
        foreach (var g in GameObject.FindGameObjectsWithTag("Inimigo"))
        {
            var v = g.GetComponent("EnemyLife");
            int vida = v ? (int)v.GetType().GetField("maxLife").GetValue(v) : 0;
            if (vida > maior) { maior = vida; chefe = g; }
        }
        if (chefe != null && player != null)
        {
            player.transform.position = chefe.transform.position + Vector3.left * 6f + Vector3.up;
            chefe.SendMessage("TakeDamage", 3);
            yield return new WaitForSecondsRealtime(1.5f);
            Foto($"Capturas/tela_{cena}_chefe.png");
        }

        var mp = Object.FindAnyObjectByType(System.Type.GetType("MenuPlayer, Assembly-CSharp"));
        if (mp != null)
        {
            mp.GetType().GetMethod("AbrirMenuJogador").Invoke(mp, null);
            yield return new WaitForSecondsRealtime(0.3f);
            Foto($"Capturas/tela_{cena}_pausa.png");
            mp.GetType().GetMethod("StartOuContinuar").Invoke(mp, null);
        }

        if (player != null && cena == "SceneGoblinFinal")
        {
            var vida = player.GetComponent("PlayerLife");
            vida.GetType().GetMethod("ReceberDano").Invoke(vida, new object[] { 999 });
            yield return new WaitForSecondsRealtime(2.5f);
            Foto($"Capturas/tela_{cena}_derrota.png");
        }
        Time.timeScale = 1f;
    }

    public static void Foto(string arquivo)
    {
        Directory.CreateDirectory("Capturas");
        var cam = Camera.main;
        var trocados = new System.Collections.Generic.List<Canvas>();
        foreach (var c in Object.FindObjectsByType<Canvas>())
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
            { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; c.sortingLayerName = "Foreground"; c.sortingOrder += 30000; trocados.Add(c); }
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        File.WriteAllBytes(arquivo, tex.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null; rt.Release();
        foreach (var c in trocados) c.renderMode = RenderMode.ScreenSpaceOverlay;
    }
}

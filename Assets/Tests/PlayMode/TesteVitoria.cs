using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Mata o chefe final e confere que a tela de vitória aparece e pausa o jogo.
public class TesteVitoria
{
    [UnityTest]
    public IEnumerator MatarChefeFinalMostraVitoria()
    {
        SceneManager.LoadScene("SceneFinalGame");
        yield return new WaitForSeconds(1f);

        Component chefe = null; int maior = 0;
        foreach (var g in GameObject.FindGameObjectsWithTag("Inimigo"))
        {
            var v = g.GetComponent("EnemyLife"); // o assembly de testes não referencia o do jogo
            int vida = v ? (int)v.GetType().GetField("maxLife").GetValue(v) : 0;
            if (vida > maior) { maior = vida; chefe = v; }
        }
        Assert.IsNotNull(chefe, "chefe final não encontrado");
        Assert.IsNull(GameObject.Find("Tela de Vitoria"));

        chefe.GetType().GetMethod("TakeDamage").Invoke(chefe, new object[] { 9999 });
        yield return new WaitForSecondsRealtime(3f);

        Assert.IsNotNull(GameObject.Find("Tela de Vitoria"), "tela de vitória não apareceu");
        Assert.AreEqual(0f, Time.timeScale, "o jogo deveria pausar na vitória");

        if (System.Environment.GetEnvironmentVariable("CAPTURA_CHEFES") == "1")
        {
            // Em batchmode o overlay não é capturado: passa o canvas para a câmera e renderiza.
            Directory.CreateDirectory("Capturas");
            var cam = Camera.main;
            var canvas = GameObject.Find("Tela de Vitoria").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes("Capturas/vitoria.png", tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            rt.Release();
            yield return null;
        }
        Time.timeScale = 1f;
    }
}

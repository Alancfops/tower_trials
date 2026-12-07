using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Golpe no chão "planta" o herói: vindo correndo, ele freia em vez de deslizar com a
// animação de ataque tocando.
public class TesteAtaqueFreia
{
    [UnityTest]
    public IEnumerator GolpeCorrendoParaOHeroi()
    {
        SceneManager.LoadScene("scene2");
        yield return new WaitForSeconds(1f);
        Time.timeScale = 1f;

        var player = GameObject.FindGameObjectWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        var controle = player.GetComponent(System.Type.GetType("TesteJogo, Assembly-CSharp"));
        var campo = controle.GetType().GetField("atacandoAte", BindingFlags.NonPublic | BindingFlags.Instance);

        rb.linearVelocity = new Vector2(6f, 0f);            // correndo
        campo.SetValue(controle, Time.time + 0.36f);        // apertou ataque
        yield return new WaitForSeconds(0.2f);

        Assert.That(Mathf.Abs(rb.linearVelocity.x), Is.LessThan(0.1f), "herói continuou deslizando durante o golpe");
    }
}

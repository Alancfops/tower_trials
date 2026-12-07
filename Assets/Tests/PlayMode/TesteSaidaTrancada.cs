using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Não dá mais para correr direto até a porta: com inimigo vivo a saída fica trancada;
// depois que todos morrem o portal abre e a cena seguinte carrega.
public class TesteSaidaTrancada
{
    [UnityTest]
    public IEnumerator SaidaSoAbreComAreaLimpa()
    {
        SceneManager.LoadScene("scene2");
        yield return new WaitForSeconds(1f);

        var troca = Object.FindAnyObjectByType(System.Type.GetType("TrocaDeCena, Assembly-CSharp")) as Component;
        Assert.IsNotNull(troca, "cena sem TrocaDeCena");
        var gatilho = troca.GetComponent<Collider2D>();
        var player = GameObject.FindGameObjectWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();

        // vai até a porta com os inimigos vivos
        rb.position = gatilho.bounds.center; player.transform.position = gatilho.bounds.center;
        yield return new WaitForSeconds(1f);
        Assert.AreEqual("scene2", SceneManager.GetActiveScene().name, "passou pela porta com inimigos vivos");

        var portal = Object.FindAnyObjectByType(System.Type.GetType("PortalDeSaida, Assembly-CSharp")) as Component;
        Assert.IsNotNull(portal, "cena sem portal de saída");
        Assert.IsFalse((bool)portal.GetType().GetProperty("Aberto").GetValue(portal), "portal aberto com inimigos vivos");

        foreach (var i in GameObject.FindGameObjectsWithTag("Inimigo"))
            i.SendMessage("TakeDamage", 9999, SendMessageOptions.DontRequireReceiver);
        yield return new WaitForSeconds(2.5f);

        Assert.AreEqual("SceneGoblinFinal", SceneManager.GetActiveScene().name, "área limpa e a porta não deixou passar");
    }
}

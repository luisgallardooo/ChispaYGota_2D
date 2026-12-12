
using UnityEngine;

public class GameResultManager : MonoBehaviour
{
    public enum EstadoPartida
    {
        EnCurso,
        Victoria,
        Derrota
    }

    [Header("Referencias")]
    [SerializeField] private SiloManager silo;

    public EstadoPartida EstadoActual { get; private set; }
        = EstadoPartida.EnCurso;

    private bool eventosSuperados;
    private string mensajeResultado = "";

    private void LateUpdate()
    {
        if (EstadoActual != EstadoPartida.EnCurso || silo == null)
            return;

        // Derrota por destruccion del silo.
        if (silo.IntegridadActual <= 0f)
        {
            FinalizarPartida(
                EstadoPartida.Derrota,
                "El silo principal ha sido destruido."
            );
            return;
        }

        // Derrota por agotamiento del agua.
        if (silo.AguaActual <= 0f)
        {
            FinalizarPartida(
                EstadoPartida.Derrota,
                "El silo principal se ha quedado sin agua."
            );
            return;
        }

        // Victoria al superar todos los eventos.
        if (eventosSuperados)
        {
            FinalizarPartida(
                EstadoPartida.Victoria,
                "Has superado todos los eventos de estrés atmosférico."
            );
        }
    }

    // Metodo para conectar con el sistema de oleadas.
    public void NotificarEventosSuperados()
    {
        if (EstadoActual == EstadoPartida.EnCurso)
        {
            eventosSuperados = true;
        }
    }

    private void FinalizarPartida(
        EstadoPartida resultado,
        string mensaje)
    {
        if (EstadoActual != EstadoPartida.EnCurso)
            return;

        EstadoActual = resultado;
        mensajeResultado = mensaje;

        Debug.Log("Resultado: " + resultado + " - " + mensaje);
    }

    private void OnGUI()
    {
        if (EstadoActual == EstadoPartida.EnCurso)
            return;

        bool victoria = EstadoActual == EstadoPartida.Victoria;

        Color colorResultado = victoria
            ? new Color(0.14f, 0.42f, 0.28f)
            : new Color(0.65f, 0.18f, 0.18f);

        float ancho = Mathf.Min(480f, Screen.width * 0.85f);
        float alto = 200f;

        Rect panel = new Rect(
            (Screen.width - ancho) / 2f,
            (Screen.height - alto) / 2f,
            ancho,
            alto
        );

        Color colorAnterior = GUI.color;
        int profundidadAnterior = GUI.depth;

        GUI.depth = -1000;

        // Oscurecer el fondo.
        GUI.color = new Color(0f, 0f, 0f, 0.45f);

        GUI.DrawTexture(
            new Rect(0, 0, Screen.width, Screen.height),
            Texture2D.whiteTexture
        );

        // Borde del panel.
        GUI.color = colorResultado;
        GUI.DrawTexture(panel, Texture2D.whiteTexture);

        // Fondo blanco del panel.
        GUI.color = Color.white;

        GUI.DrawTexture(
            new Rect(
                panel.x + 3,
                panel.y + 3,
                panel.width - 6,
                panel.height - 6
            ),
            Texture2D.whiteTexture
        );

        GUIStyle titulo = new GUIStyle(GUI.skin.label);
        titulo.alignment = TextAnchor.MiddleCenter;
        titulo.fontSize = 32;
        titulo.fontStyle = FontStyle.Bold;
        titulo.normal.textColor = colorResultado;

        GUIStyle descripcion = new GUIStyle(GUI.skin.label);
        descripcion.alignment = TextAnchor.MiddleCenter;
        descripcion.fontSize = 18;
        descripcion.wordWrap = true;
        descripcion.normal.textColor = Color.black;

        GUI.Label(
            new Rect(panel.x, panel.y + 25, ancho, 60),
            victoria ? "¡VICTORIA!" : "DERROTA",
            titulo
        );

        GUI.Label(
            new Rect(panel.x + 20, panel.y + 90, ancho - 40, 85),
            mensajeResultado,
            descripcion
        );

        GUI.color = colorAnterior;
        GUI.depth = profundidadAnterior;
    }

#if UNITY_EDITOR

    [ContextMenu("Pruebas/Simular victoria")]
    private void ProbarVictoria()
    {
        if (Application.isPlaying)
        {
            NotificarEventosSuperados();
        }
    }

#endif
}

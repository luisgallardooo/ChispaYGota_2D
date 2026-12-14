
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

        using (new InterfazVivero.Escala())
        {
            GUI.depth = -1000;

            bool victoria =
                EstadoActual == EstadoPartida.Victoria;

            Color acento = victoria
                ? InterfazVivero.Verde
                : InterfazVivero.Alerta;

            float x = InterfazVivero.Ancho / 2 - 290;
            float y = InterfazVivero.Alto / 2 - 130;

            InterfazVivero.Rectangulo(
                new Rect(0, 0,
                         InterfazVivero.Ancho,
                         InterfazVivero.Alto),
                new Color(0.02f, 0.07f, 0.06f, 0.82f));

            InterfazVivero.Panel(
                new Rect(x, y, 580, 260), acento);

            InterfazVivero.Texto(
                new Rect(x + 20, y + 22, 540, 30),
                "CHISPA & GOTA", 20,
                InterfazVivero.Secundario, true,
                TextAnchor.MiddleCenter);

            InterfazVivero.Texto(
                new Rect(x + 20, y + 65, 540, 65),
                victoria ? "VICTORIA" : "DERROTA",
                44, acento, true,
                TextAnchor.MiddleCenter);

            InterfazVivero.Texto(
                new Rect(x + 35, y + 145, 510, 80),
                mensajeResultado, 20,
                InterfazVivero.Blanco, false,
                TextAnchor.MiddleCenter, true);
        }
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

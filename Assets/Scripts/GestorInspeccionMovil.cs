using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class GestorInspeccionMovil : MonoBehaviour
{
    [Header("Dependencias existentes")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private GestorEstadoHidricoPlantas gestorHidrico;
    [SerializeField] private SiloManager silo;
    [SerializeField] private GameResultManager resultado;
    [SerializeField] private Camera camaraPrincipal;

    [Header("Parametros UT 1721")]
    [SerializeField, Range(0f, 100f)]
    private float umbralDeteccion = 30f;

    [SerializeField, Min(0f)]
    private float recuperacionHidratacion = 20f;

    [SerializeField, Min(0f)]
    private float consumoAgua = 1f;

    private string mensaje = "Clic derecho sobre una planta para inspeccionar.";

    private void Awake()
    {
        if (gridManager == null)
            gridManager = FindAnyObjectByType<GridManager>();

        if (gestorHidrico == null)
            gestorHidrico =
                FindAnyObjectByType<GestorEstadoHidricoPlantas>();

        if (silo == null)
            silo = FindAnyObjectByType<SiloManager>();

        if (resultado == null)
            resultado = FindAnyObjectByType<GameResultManager>();

        if (camaraPrincipal == null)
            camaraPrincipal = Camera.main;
    }

    private void Update()
    {
        if (resultado != null &&
            resultado.EstadoActual !=
            GameResultManager.EstadoPartida.EnCurso)
            return;

        if (Mouse.current == null)
            return;

        if (!Mouse.current.rightButton.wasPressedThisFrame)
            return;

        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        InspeccionarPosicionPantalla(
            Mouse.current.position.ReadValue()
        );
    }

    public bool InspeccionarPosicionPantalla(
        Vector2 posicionPantalla)
    {
        if (camaraPrincipal == null || gridManager == null)
            return Informar("Referencias del mapa no disponibles.");

        Vector3 posicionMundo =
            camaraPrincipal.ScreenToWorldPoint(
                new Vector3(
                    posicionPantalla.x,
                    posicionPantalla.y,
                    -camaraPrincipal.transform.position.z
                )
            );

        posicionMundo.z = 0f;

        Vector3Int casilla =
            gridManager.ObtenerCasilla(posicionMundo);

        return InspeccionarCasilla(casilla);
    }

    public bool InspeccionarCasilla(Vector3Int casilla)
    {
        if (resultado != null &&
            resultado.EstadoActual !=
            GameResultManager.EstadoPartida.EnCurso)
            return Informar("La partida ha terminado.");

        if (gridManager == null || gestorHidrico == null)
            return Informar("Sistema hidrico no disponible.");

        if (gridManager.ObtenerTipoCasilla(casilla) !=
            GridManager.TipoCasilla.Planta)
            return Informar("No hay una planta en esta casilla.");

        if (!gestorHidrico.Plantas.TryGetValue(
            casilla, out var planta))
            return Informar("Planta no registrada.");

        if (!planta.esViable)
            return Informar("La planta ha perdido su viabilidad.");

        float hidratacionAnterior = planta.hidratacion;

        if (hidratacionAnterior > umbralDeteccion)
            return Informar(
                $"Planta saludable: {hidratacionAnterior:F1}%."
            );

        if (recuperacionHidratacion <= 0f ||
            hidratacionAnterior >= 100f)
            return Informar("No corresponde aplicar microaspersion.");

        if (silo == null)
            return Informar("Silo no disponible.");

        if (silo.EstadoActual == SiloManager.EstadoSilo.Destruido ||
            silo.EstadoActual == SiloManager.EstadoSilo.Agotado)
            return Informar("Silo no operativo.");

        if (silo.AguaActual < consumoAgua)
            return Informar("Agua insuficiente para microaspersion.");

        gestorHidrico.AplicarRiego(
            casilla,
            recuperacionHidratacion
        );

        if (planta.hidratacion <= hidratacionAnterior)
            return Informar("No se pudo recuperar la hidratacion.");

        silo.ConsumirAgua(consumoAgua);

        mensaje =
            $"Estres detectado. Microaspersion: " +
            $"{hidratacionAnterior:F1}% -> " +
            $"{planta.hidratacion:F1}%.";

        Debug.Log("[UT 1721] " + mensaje);

        return true;
    }

    private bool Informar(string informacion)
    {
        mensaje = informacion;
        Debug.Log("[UT 1721] " + informacion);
        return false;
    }

    private void OnGUI()
    {
        if (resultado != null &&
            resultado.EstadoActual !=
            GameResultManager.EstadoPartida.EnCurso)
            return;

        using (new InterfazVivero.Escala())
        {
            float x = InterfazVivero.Ancho / 2 - 300;
            float y = InterfazVivero.Alto - 88;

            InterfazVivero.Panel(
                new Rect(x, y, 600, 72),
                InterfazVivero.Agua);

            InterfazVivero.Texto(
                new Rect(x + 16, y + 8, 568, 22),
                "INSPECCION MOVIL", 15,
                InterfazVivero.Agua, true,
                TextAnchor.MiddleCenter);

            InterfazVivero.Texto(
                new Rect(x + 16, y + 32, 568, 30),
                mensaje, 15,
                InterfazVivero.Blanco, false,
                TextAnchor.MiddleCenter, true);
        }
    }
}

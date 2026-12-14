using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-50)]
public class GestorInspeccionMovil : MonoBehaviour
{
    [Header("Dependencias")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private GestorEstadoHidricoPlantas gestorHidrico;
    [SerializeField] private SiloManager silo;
    [SerializeField] private GameResultManager resultado;
    [SerializeField] private Camera camaraPrincipal;

    [Header("Parametros UT 1721")]
    [SerializeField, Range(0f, 100f)]
    private float umbralDeteccion = 70f;

    [SerializeField, Min(0f)]
    private float recuperacionHidratacion = 20f;

    [SerializeField, Min(0f)]
    private float consumoAgua = 1f;

    [SerializeField, Min(0.1f)]
    private float duracionMicroaspersion = 1.5f;

    public static bool ModoActivo { get; private set; }

    private Vector2 posicionVisor;
    private Vector3 posicionMicroaspersion;

    private float finMicroaspersion;
    private float finMensaje;

    private string informacionEscaneo = "";
    private string mensaje = "";

    private bool estresDetectado;

    private bool PartidaEnCurso =>
        resultado != null &&
        resultado.EstadoActual ==
        GameResultManager.EstadoPartida.EnCurso;

    private void Awake()
    {
        ModoActivo = false;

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
        if (!PartidaEnCurso)
        {
            DesactivarModo();
            return;
        }

        if (Keyboard.current != null)
        {
            if (Keyboard.current.mKey.wasPressedThisFrame)
            {
                if (ModoActivo)
                    DesactivarModo();
                else
                    ActivarModo();
            }

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
                DesactivarModo();
        }

        if (!ModoActivo || Mouse.current == null)
            return;

        posicionVisor = Mouse.current.position.ReadValue();

        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        EscanearPosicion(posicionVisor);

        if (Mouse.current.rightButton.wasPressedThisFrame)
            InspeccionarPosicionPantalla(posicionVisor);
    }

    // PA 1307: Activacion del modo telefono movil.

    public void ActivarModo()
    {
        if (!PartidaEnCurso)
            return;

        ModoActivo = true;
        mensaje = "";
        informacionEscaneo = "Deslice el visor sobre las plantas.";

        if (Mouse.current != null)
            posicionVisor = Mouse.current.position.ReadValue();

        Debug.Log("[UT 1721] Modo telefono movil activado.");
    }

    // PA 1309: Salida del modo sin modificar las plantas.

    public void DesactivarModo()
    {
        if (!ModoActivo)
            return;

        ModoActivo = false;
        mensaje = "";
        informacionEscaneo = "";
        estresDetectado = false;
        finMicroaspersion = 0f;

        Debug.Log("[UT 1721] Modo telefono movil desactivado.");
    }

    private void OnDisable()
    {
        ModoActivo = false;
    }

    private bool ObtenerCasillaPantalla(
        Vector2 posicionPantalla,
        out Vector3Int casilla)
    {
        casilla = default;

        if (camaraPrincipal == null || gridManager == null)
            return false;

        Ray rayo = camaraPrincipal.ScreenPointToRay(
            posicionPantalla);

        Plane planoMapa = new Plane(
            Vector3.forward, Vector3.zero);

        if (!planoMapa.Raycast(rayo, out float distancia))
            return false;

        Vector3 posicionMundo = rayo.GetPoint(distancia);

        casilla = gridManager.ObtenerCasilla(posicionMundo);

        return true;
    }

    // PA 1307: Escaneo continuo de plantulas.

    private void EscanearPosicion(Vector2 posicionPantalla)
    {
        estresDetectado = false;

        if (gestorHidrico == null ||
            !ObtenerCasillaPantalla(posicionPantalla, out var casilla))
        {
            informacionEscaneo = "Sistema de inspeccion no disponible.";
            return;
        }

        if (!gestorHidrico.Plantas.TryGetValue(
            casilla, out var planta))
        {
            informacionEscaneo = "Sin plantas bajo el visor.";
            return;
        }

        if (!planta.esViable)
        {
            informacionEscaneo = "Planta no viable.";
            return;
        }

        estresDetectado =
            planta.hidratacion <= umbralDeteccion;

        informacionEscaneo = estresDetectado
            ? $"Estres detectado | Hidratacion: {planta.hidratacion:F1}%"
            : $"Planta saludable | Hidratacion: {planta.hidratacion:F1}%";
    }

    public bool InspeccionarPosicionPantalla(
        Vector2 posicionPantalla)
    {
        if (!ObtenerCasillaPantalla(
            posicionPantalla, out var casilla))
            return Informar("No se pudo localizar la planta.");

        return InspeccionarCasilla(casilla);
    }

    // PA 1308: Microaspersion localizada.

    public bool InspeccionarCasilla(Vector3Int casilla)
    {
        if (!ModoActivo || !PartidaEnCurso)
            return false;

        if (gridManager == null || gestorHidrico == null)
            return Informar("Sistema hidrico no disponible.");

        if (Time.time < finMicroaspersion)
            return Informar("Microaspersion en curso.");

        if (gridManager.ObtenerTipoCasilla(casilla) !=
            GridManager.TipoCasilla.Planta)
            return Informar("No hay una planta en esta casilla.");

        if (!gestorHidrico.Plantas.TryGetValue(
            casilla, out var planta))
            return Informar("Planta no registrada.");

        if (!planta.esViable)
            return Informar("Planta no viable.");

        float anterior = planta.hidratacion;

        if (anterior > umbralDeteccion || anterior >= 100f)
            return Informar("La planta no requiere microaspersion.");

        if (recuperacionHidratacion <= 0f)
            return Informar("Microaspersion no disponible.");

        if (silo == null)
            return Informar("Silo no disponible.");

        if (silo.EstadoActual == SiloManager.EstadoSilo.Destruido ||
            silo.EstadoActual == SiloManager.EstadoSilo.Agotado)
            return Informar("Silo no operativo.");

        float aguaRequerida = Mathf.Max(0f, consumoAgua);

        if (silo.AguaActual < aguaRequerida)
            return Informar("Agua insuficiente.");

        gestorHidrico.AplicarRiego(
            casilla, recuperacionHidratacion);

        if (planta.hidratacion <= anterior)
            return Informar("No se pudo recuperar la hidratacion.");

        silo.ConsumirAgua(aguaRequerida);

        posicionMicroaspersion =
            gridManager.ObtenerPosicion(casilla);

        finMicroaspersion =
            Time.time + duracionMicroaspersion;

        Informar(
            $"Microaspersion: {anterior:F1}% -> " +
            $"{planta.hidratacion:F1}%");

        return true;
    }

    private bool Informar(string informacion)
    {
        mensaje = informacion;
        finMensaje = Time.time + 3f;

        Debug.Log("[UT 1721] " + informacion);

        return false;
    }

    private void DibujarRectangulo(Rect rect, Color color)
    {
        Color anterior = GUI.color;

        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = anterior;
    }

    private void DibujarVisor()
    {
        float x = posicionVisor.x;
        float y = Screen.height - posicionVisor.y;

        float radio = 40f;

        Color color = estresDetectado
            ? Color.yellow
            : Color.cyan;

        DibujarRectangulo(
            new Rect(x - radio, y - radio, 80, 80),
            new Color(0f, 0.8f, 0.8f, 0.12f));

        DibujarRectangulo(
            new Rect(x - radio, y - radio, 80, 2), color);

        DibujarRectangulo(
            new Rect(x - radio, y + radio, 80, 2), color);

        DibujarRectangulo(
            new Rect(x - radio, y - radio, 2, 80), color);

        DibujarRectangulo(
            new Rect(x + radio, y - radio, 2, 80), color);

        DibujarRectangulo(
            new Rect(x - 8, y, 16, 2), color);

        DibujarRectangulo(
            new Rect(x, y - 8, 2, 16), color);
    }

    private void DibujarMicroaspersion()
    {
        if (camaraPrincipal == null ||
            Time.time >= finMicroaspersion)
            return;

        Vector3 pantalla =
            camaraPrincipal.WorldToScreenPoint(
                posicionMicroaspersion);

        if (pantalla.z <= 0f)
            return;

        float x = pantalla.x;
        float y = Screen.height - pantalla.y;

        float tiempo =
            (duracionMicroaspersion -
            (finMicroaspersion - Time.time));

        // Gotas animadas sobre la zona intervenida.

        for (int i = 0; i < 18; i++)
        {
            float angulo = i * Mathf.PI * 2f / 18f;

            float fase =
                Mathf.Repeat(tiempo * 2f + i * 0.11f, 1f);

            float radio = 8f + fase * 30f;

            float gx = x + Mathf.Cos(angulo) * radio;
            float gy = y + Mathf.Sin(angulo) * radio;

            DibujarRectangulo(
                new Rect(gx, gy, 3, 7),
                new Color(0.25f, 0.8f, 1f, 1f - fase));
        }
    }

    private void OnGUI()
    {
        if (!PartidaEnCurso)
            return;

        float ancho = Mathf.Min(560f, Screen.width - 20f);
        float x = (Screen.width - ancho) / 2f;

        if (!ModoActivo)
        {
            GUI.Box(
                new Rect(x, Screen.height - 48, ancho, 34),
                "M: Activar modo telefono movil");

            return;
        }

        DibujarVisor();
        DibujarMicroaspersion();

        float y = Screen.height - 110f;

        GUI.Box(
            new Rect(x, y, ancho, 96),
            "MODO TELEFONO MOVIL ACTIVO");

        GUI.Label(
            new Rect(x + 12, y + 24, ancho - 24, 22),
            informacionEscaneo);

        GUI.Label(
            new Rect(x + 12, y + 46, ancho - 24, 22),
            "Clic derecho: microaspersion | M o ESC: salir");

        if (Time.time < finMensaje)
        {
            GUI.Label(
                new Rect(x + 12, y + 68, ancho - 24, 22),
                mensaje);
        }
    }
}

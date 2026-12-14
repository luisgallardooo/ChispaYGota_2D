using UnityEngine;

public class HUDCreditosUI : MonoBehaviour
{
    [Header("Referencias (UT 1722)")]
    [SerializeField] private GestorCreditos gestorCreditos;
    [SerializeField] private ColocadorInfraestructura colocadorInfraestructura;

    [Header("Configuración Visual")]
    [SerializeField] private float duracionAlertaSegundos = 3f;

    private string mensajeAlerta = "";
    private float tiempoRestanteAlerta = 0f;

    private GUIStyle estiloPanel;
    private GUIStyle estiloTitulo;
    private GUIStyle estiloTexto;
    private GUIStyle estiloAlerta;
    private Texture2D texFondoPanel;
    private Texture2D texFondoAlerta;

    private void Awake()
    {
        if (gestorCreditos == null)
            gestorCreditos = GetComponent<GestorCreditos>();

        if (colocadorInfraestructura == null)
            colocadorInfraestructura = GetComponent<ColocadorInfraestructura>();
    }

    private void OnEnable()
    {
        if (gestorCreditos != null)
            gestorCreditos.OnSaldoInsuficiente += MostrarAlertaSaldoInsuficiente;
    }

    private void OnDisable()
    {
        if (gestorCreditos != null)
            gestorCreditos.OnSaldoInsuficiente -= MostrarAlertaSaldoInsuficiente;
    }

    private void Update()
    {
        if (tiempoRestanteAlerta > 0f)
        {
            tiempoRestanteAlerta -= Time.deltaTime;
            if (tiempoRestanteAlerta <= 0f)
                mensajeAlerta = "";
        }
    }

    private void MostrarAlertaSaldoInsuficiente(string equipo, int costoRequerido, int saldoDisponible)
    {
        mensajeAlerta = $"SALDO INSUFICIENTE: '{equipo}' cuesta {costoRequerido} créditos (Saldo actual: {saldoDisponible}).";
        tiempoRestanteAlerta = duracionAlertaSegundos;
    }

    private void InicializarEstilos()
    {
        if (estiloPanel != null) return;

        texFondoPanel = CrearTexturaColor(new Color(0.08f, 0.12f, 0.18f, 0.88f));
        texFondoAlerta = CrearTexturaColor(new Color(0.75f, 0.15f, 0.15f, 0.94f));

        estiloPanel = new GUIStyle(GUI.skin.box);
        estiloPanel.normal.background = texFondoPanel;
        estiloPanel.padding = new RectOffset(12, 12, 10, 10);

        estiloTitulo = new GUIStyle(GUI.skin.label);
        estiloTitulo.fontSize = 15;
        estiloTitulo.fontStyle = FontStyle.Bold;
        estiloTitulo.normal.textColor = new Color(1f, 0.85f, 0.25f);

        estiloTexto = new GUIStyle(GUI.skin.label);
        estiloTexto.fontSize = 13;
        estiloTexto.normal.textColor = Color.white;

        estiloAlerta = new GUIStyle(GUI.skin.box);
        estiloAlerta.normal.background = texFondoAlerta;
        estiloAlerta.fontSize = 13;
        estiloAlerta.fontStyle = FontStyle.Bold;
        estiloAlerta.alignment = TextAnchor.MiddleCenter;
        estiloAlerta.normal.textColor = Color.white;
        estiloAlerta.padding = new RectOffset(12, 12, 8, 8);
    }

    private Texture2D CrearTexturaColor(Color color)
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }

    private GestorEstadoHidricoPlantas gestorHidricoUI;
    private Camera camaraHidratacion;

    private void Start()
    {
        gestorHidricoUI =
            FindAnyObjectByType<GestorEstadoHidricoPlantas>();

        camaraHidratacion = Camera.main;
    }

    private void DibujarHidratacion()
    {
        if (gestorHidricoUI == null ||
            camaraHidratacion == null)
            return;

        float escala = InterfazVivero.Factor;

        foreach (var registro in gestorHidricoUI.Plantas)
        {
            var planta = registro.Value;

            if (planta == null)
                continue;

            Vector3 pantalla =
                camaraHidratacion.WorldToScreenPoint(
                    planta.posicionMundo);

            if (pantalla.z <= 0f)
                continue;

            float x = pantalla.x / escala;

            float y =
                (Screen.height - pantalla.y) / escala;

            Rect indicador =
                new Rect(x - 43f, y - 46f, 86f, 28f);

            if (indicador.xMin < 0f ||
                indicador.yMin < 0f ||
                indicador.xMax > InterfazVivero.Ancho ||
                indicador.yMax > InterfazVivero.Alto)
                continue;

            if (InterfazVivero.PunteroSobreHUD(
                new Vector2(
                    indicador.center.x * escala,
                    Screen.height -
                    indicador.center.y * escala)))
                continue;

            Color color;

            if (!planta.esViable ||
                planta.hidratacion <= 0f)
            {
                color = InterfazVivero.Alerta;
            }
            else if (planta.enEstadoCritico)
            {
                color = InterfazVivero.Oro;
            }
            else if (planta.hidratacion < 100f)
            {
                color = InterfazVivero.Agua;
            }
            else
            {
                color = InterfazVivero.Verde;
            }

            InterfazVivero.Rectangulo(
                indicador,
                InterfazVivero.Fondo);

            string texto = planta.esViable
                ? $"{planta.hidratacion:0}%"
                : "NO VIABLE";

            InterfazVivero.Texto(
                new Rect(
                    indicador.x + 2,
                    indicador.y + 1,
                    82, 17),
                texto, 12, color, true,
                TextAnchor.MiddleCenter);

            InterfazVivero.Barra(
                new Rect(
                    indicador.x + 5,
                    indicador.y + 20,
                    76, 5),
                planta.hidratacion / 100f,
                color);
        }
    }

    private Vector2 scrollConstruccion;

    private void DibujarConstruccion()
    {
        if (colocadorInfraestructura == null)
            return;

        float x = InterfazVivero.Ancho - 356f;

        InterfazVivero.Panel(
            new Rect(x, 280, 340, 220),
            InterfazVivero.Verde);

        InterfazVivero.Texto(
            new Rect(x + 14, 290, 312, 24),
            "INFRAESTRUCTURA", 16,
            InterfazVivero.Verde, true);

        int cantidad =
            colocadorInfraestructura.CantidadEquipos;

        Rect vista =
            new Rect(x + 14, 324, 312, 130);

        Rect contenido = new Rect(
            0, 0, 286,
            Mathf.Max(130f, cantidad * 48f));

        scrollConstruccion = GUI.BeginScrollView(
            vista, scrollConstruccion, contenido);

        for (int i = 0; i < cantidad; i++)
        {
            var equipo =
                colocadorInfraestructura.ObtenerEquipoCatalogo(i);

            if (equipo == null)
                continue;

            bool seleccionado =
                equipo == colocadorInfraestructura
                    .EquipoSeleccionadoActual;

            Color colorAnterior = GUI.backgroundColor;
            bool habilitadoAnterior = GUI.enabled;

            GUI.backgroundColor = seleccionado
                ? InterfazVivero.Verde
                : InterfazVivero.Secundario;

            GUI.enabled = habilitadoAnterior &&
                !GestorInspeccionMovil.ModoActivo &&
                equipo.prefab != null;

            string texto =
                $"{i + 1}. {equipo.nombre}\n" +
                $"{equipo.costoCreditos} creditos" +
                (seleccionado ? " | Seleccionado" : "");

            if (GUI.Button(
                new Rect(0, i * 48f, 286, 42),
                texto))
            {
                colocadorInfraestructura.SeleccionarEquipo(i);
            }

            GUI.backgroundColor = colorAnterior;
            GUI.enabled = habilitadoAnterior;
        }

        GUI.EndScrollView();

        string instrucciones =
            GestorInspeccionMovil.ModoActivo
                ? "Construccion suspendida: modo movil activo."
                : "Clic izquierdo en terreno libre para instalar.";

        InterfazVivero.Texto(
            new Rect(x + 14, 464, 312, 24),
            instrucciones, 13,
            InterfazVivero.Secundario, false,
            TextAnchor.MiddleCenter, true);
    }

    private void OnGUI()
    {
        if (gestorCreditos == null)
            return;

        using (new InterfazVivero.Escala())
        {
            float x = InterfazVivero.Ancho - 356;

            InterfazVivero.Panel(
                new Rect(x, 16, 340, 164),
                InterfazVivero.Oro);

            InterfazVivero.Texto(
                new Rect(x + 14, 25, 312, 22),
                "CREDITOS DISPONIBLES", 15,
                InterfazVivero.Oro, true);

            InterfazVivero.Texto(
                new Rect(x + 14, 48, 312, 36),
                gestorCreditos.SaldoActual.ToString(), 32,
                InterfazVivero.Blanco, true);

            InterfazVivero.Texto(
                new Rect(x + 14, 90, 312, 20),
                $"Solar +{gestorCreditos.CreditosPorIntervaloSolar} cada " +
                $"{gestorCreditos.IntervaloGeneracionSegundos:0}s",
                14, InterfazVivero.Verde);

            InterfazVivero.Texto(
                new Rect(x + 14, 111, 312, 18),
                $"Proximo abono: {gestorCreditos.TiempoRestanteSiguienteAbono:0.0}s",
                13, InterfazVivero.Secundario);

            if (colocadorInfraestructura != null &&
                colocadorInfraestructura.EquipoSeleccionadoActual != null)
            {
                var equipo =
                    colocadorInfraestructura.EquipoSeleccionadoActual;

                InterfazVivero.Texto(
                    new Rect(x + 14, 132, 312, 34),
                    $"{equipo.nombre} | Costo: {equipo.costoCreditos}",
                    13, InterfazVivero.Oro, true,
                    TextAnchor.MiddleLeft, true);
            }

            DibujarHidratacion();
            DibujarConstruccion();

            if (!string.IsNullOrEmpty(mensajeAlerta))
            {
                InterfazVivero.Panel(
                    new Rect(x, 192, 340, 76),
                    InterfazVivero.Alerta);

                InterfazVivero.Texto(
                    new Rect(x + 12, 202, 316, 56),
                    mensajeAlerta, 14,
                    InterfazVivero.Alerta, true,
                    TextAnchor.MiddleCenter, true);
            }
        }
    }
}
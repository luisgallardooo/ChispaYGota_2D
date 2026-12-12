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

    private void OnGUI()
    {
        if (gestorCreditos == null) return;
        InicializarEstilos();

        float anchoPanel = 360f;
        float margen = 14f;
        float posX = Screen.width - anchoPanel - margen;

        GUILayout.BeginArea(new Rect(posX, margen, anchoPanel, 115f), estiloPanel);
        GUILayout.Label($"CRÉDITOS DISPONIBLES: {gestorCreditos.SaldoActual} ₡", estiloTitulo);
        GUILayout.Label($"Generación solar: +{gestorCreditos.CreditosPorIntervaloSolar} ₡ cada {gestorCreditos.IntervaloGeneracionSegundos:0}s (próx. en {gestorCreditos.TiempoRestanteSiguienteAbono:0.0}s)", estiloTexto);

        if (colocadorInfraestructura != null && colocadorInfraestructura.EquipoSeleccionadoActual != null)
        {
            var eq = colocadorInfraestructura.EquipoSeleccionadoActual;
            GUILayout.Label($"Equipo activo: {eq.nombre} | Costo: {eq.costoCreditos} ₡ [Teclas 1-3]", estiloTexto);
        }
        GUILayout.EndArea();

        if (!string.IsNullOrEmpty(mensajeAlerta))
        {
            float anchoAlerta = 460f;
            float posXAlerta = Screen.width - anchoAlerta - margen;
            GUI.Box(new Rect(posXAlerta, margen + 124f, anchoAlerta, 42f), mensajeAlerta, estiloAlerta);
        }
    }
}
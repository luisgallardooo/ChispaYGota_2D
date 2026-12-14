using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class CamaraTermicaSBC : EquipoFitomonitoreo
{
    private struct EfectoMicrogotas
    {
        public Vector3 posicionMundo;
        public float tiempoRestante;
        public float duracionTotal;
    }

    [Header("Dependencias Hídricas y Silo")]
    [SerializeField] private GestorEstadoHidricoPlantas gestorHidrico;
    [SerializeField] private SiloManager silo;
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Camera camaraPrincipal;

    [Header("Detección Térmica y Estrés Hídrico (UT 1720)")]
    [SerializeField] private float intervaloEscaneoSegundos = 1.0f;
    [SerializeField][Range(0f, 100f)] private float umbralEstresActivacion = 50f;
    [SerializeField] private float cooldownRiegoSegundos = 3.0f;
    [SerializeField] private float cantidadRiegoPorRafaga = 25f;
    [SerializeField][Min(0f)] private float consumoAguaPorPlanta = 1f;

    [Header("Visual Microgotas")]
    [SerializeField][Min(0.1f)] private float duracionMicrogotasSegundos = 1.2f;

    [Header("Opacidad y Mantenimiento")]
    [SerializeField] private bool acumularOpacidad = true;
    [SerializeField] private float opacidadPorSegundo = 0.5f;
    [SerializeField] private float opacidadMaxima = 80f;
    [SerializeField] private float costoLimpieza = 20f;
    [Range(0f, 1f)]
    [SerializeField] private float porcentajeReembolsoDesmantelamiento = 0.5f;

    [Header("Eventos / Integración Opcional")]
    [SerializeField] private UnityEvent<float> onEstresPromedioActualizado;
    [SerializeField] private UnityEvent<Vector3, float> onRiegoActivado;

    public float EstresPromedioDetectado { get; private set; }
    public float OpacidadLente { get; private set; }
    public int PuntosCriticosDetectados { get; private set; }

    private float temporizadorEscaneo;
    private float temporizadorCooldownRiego;

    private readonly List<GestorEstadoHidricoPlantas.EstadoPlanta> objetivosEnEstres =
        new List<GestorEstadoHidricoPlantas.EstadoPlanta>();

    private readonly List<EfectoMicrogotas> efectosActivos = new List<EfectoMicrogotas>();

    private void Awake()
    {
        AsegurarDependencias();
    }

    private void AsegurarDependencias()
    {
        if (gestorHidrico == null)
            gestorHidrico = FindAnyObjectByType<GestorEstadoHidricoPlantas>();

        if (silo == null)
            silo = FindAnyObjectByType<SiloManager>();

        if (gridManager == null)
            gridManager = FindAnyObjectByType<GridManager>();

        if (camaraPrincipal == null)
            camaraPrincipal = Camera.main;
    }

    private void Update()
    {
        ActualizarEfectosMicrogotas(Time.deltaTime);

        if (!Operativo)
            return;

        if (temporizadorCooldownRiego > 0f)
            temporizadorCooldownRiego -= Time.deltaTime;

        if (acumularOpacidad && OpacidadLente < opacidadMaxima)
        {
            OpacidadLente = Mathf.Min(
                opacidadMaxima,
                OpacidadLente + opacidadPorSegundo * Time.deltaTime
            );
        }

        temporizadorEscaneo += Time.deltaTime;
        if (temporizadorEscaneo >= intervaloEscaneoSegundos)
        {
            temporizadorEscaneo = 0f;
            EscanearYEvaluarRiego();
        }
    }

    public void EscanearYEvaluarRiego()
    {
        AsegurarDependencias();

        objetivosEnEstres.Clear();
        PuntosCriticosDetectados = 0;

        if (gestorHidrico == null || gestorHidrico.Plantas == null)
        {
            EstresPromedioDetectado = 0f;
            onEstresPromedioActualizado?.Invoke(EstresPromedioDetectado);
            return;
        }

        float factorEfectividadLente = 1f - Mathf.Clamp01(OpacidadLente / 100f) * 0.5f;
        float radioDeteccion = Mathf.Max(0.5f, RadioCoberturaCasillas * factorEfectividadLente);
        Vector2 posicionCamara2D = transform.position;

        float sumaEstres = 0f;
        int conteoLecturas = 0;

        foreach (var kvp in gestorHidrico.Plantas)
        {
            GestorEstadoHidricoPlantas.EstadoPlanta planta = kvp.Value;
            if (planta == null || !planta.esViable)
                continue;

            Vector2 posicionPlanta2D = planta.posicionMundo;
            if (Vector2.Distance(posicionCamara2D, posicionPlanta2D) > radioDeteccion)
                continue;

            float estres = Mathf.Clamp(100f - planta.hidratacion, 0f, 100f);
            sumaEstres += estres;
            conteoLecturas++;

            if (estres >= umbralEstresActivacion)
            {
                objetivosEnEstres.Add(planta);
            }
        }

        EstresPromedioDetectado = conteoLecturas > 0 ? sumaEstres / conteoLecturas : 0f;
        PuntosCriticosDetectados = objetivosEnEstres.Count;
        onEstresPromedioActualizado?.Invoke(EstresPromedioDetectado);

        if (PuntosCriticosDetectados > 0 && temporizadorCooldownRiego <= 0f)
        {
            ActivarRiegoAutomatico();
        }
    }

    private bool SiloOperativo()
    {
        if (silo == null)
            return false;

        if (silo.EstadoActual == SiloManager.EstadoSilo.Agotado ||
            silo.EstadoActual == SiloManager.EstadoSilo.Destruido)
            return false;

        return silo.AguaActual > 0f;
    }

    private void ActivarRiegoAutomatico()
    {
        if (!SiloOperativo())
        {
            Debug.LogWarning($"[UT 1720] Silo no operativo o sin agua para regar desde {gameObject.name}.");
            return;
        }

        int plantasRegadas = 0;
        float aguaRequerida = Mathf.Max(0f, consumoAguaPorPlanta);

        for (int i = 0; i < objetivosEnEstres.Count; i++)
        {
            GestorEstadoHidricoPlantas.EstadoPlanta planta = objetivosEnEstres[i];
            if (planta == null || !planta.esViable)
                continue;

            if (!SiloOperativo())
                break;

            if (aguaRequerida > 0f && silo.AguaActual < aguaRequerida)
                break;

            float hidratacionAntes = planta.hidratacion;
            if (hidratacionAntes >= 100f)
                continue;

            gestorHidrico.AplicarRiego(planta.celda, cantidadRiegoPorRafaga);

            if (planta.hidratacion > hidratacionAntes)
            {
                if (aguaRequerida > 0f)
                    silo.ConsumirAgua(aguaRequerida);

                plantasRegadas++;
                Vector3 posEfecto = planta.posicionMundo != Vector3.zero
                    ? planta.posicionMundo
                    : (gridManager != null ? gridManager.ObtenerPosicion(planta.celda) : transform.position);

                efectosActivos.Add(new EfectoMicrogotas
                {
                    posicionMundo = posEfecto,
                    tiempoRestante = duracionMicrogotasSegundos,
                    duracionTotal = Mathf.Max(0.1f, duracionMicrogotasSegundos)
                });

                onRiegoActivado?.Invoke(posEfecto, cantidadRiegoPorRafaga);
            }
        }

        if (plantasRegadas > 0)
        {
            temporizadorCooldownRiego = cooldownRiegoSegundos;
            Debug.Log($"[UT 1720] Riego automático aplicado en {plantasRegadas} planta(s) desde {gameObject.name}. Agua restante: {silo.AguaActual:F1}");
        }
    }

    private void ActualizarEfectosMicrogotas(float deltaTime)
    {
        for (int i = efectosActivos.Count - 1; i >= 0; i--)
        {
            EfectoMicrogotas efecto = efectosActivos[i];
            efecto.tiempoRestante -= deltaTime;

            if (efecto.tiempoRestante <= 0f)
                efectosActivos.RemoveAt(i);
            else
                efectosActivos[i] = efecto;
        }
    }

    private void OnGUI()
    {
        if (efectosActivos.Count == 0)
            return;

        if (camaraPrincipal == null)
            camaraPrincipal = Camera.main;

        if (camaraPrincipal == null)
            return;

        Color colorOriginal = GUI.color;

        for (int i = 0; i < efectosActivos.Count; i++)
        {
            EfectoMicrogotas efecto = efectosActivos[i];
            Vector3 pantalla = camaraPrincipal.WorldToScreenPoint(efecto.posicionMundo);
            if (pantalla.z <= 0f)
                continue;

            float x = pantalla.x;
            float y = Screen.height - pantalla.y;
            float progreso = 1f - Mathf.Clamp01(efecto.tiempoRestante / efecto.duracionTotal);

            for (int g = 0; g < 10; g++)
            {
                float angulo = g * Mathf.PI * 2f / 10f;
                float fase = Mathf.Repeat(progreso * 2f + g * 0.1f, 1f);
                float radio = 6f + fase * 22f;

                float gx = x + Mathf.Cos(angulo) * radio;
                float gy = y + Mathf.Sin(angulo) * radio;

                GUI.color = new Color(0.25f, 0.8f, 1f, 1f - fase);
                GUI.DrawTexture(new Rect(gx, gy, 3, 6), Texture2D.whiteTexture);
            }
        }

        GUI.color = colorOriginal;
    }

    public bool LimpiarLente(GestorCreditos gestorCreditos = null)
    {
        int costo = Mathf.RoundToInt(costoLimpieza);
        if (gestorCreditos != null && costo > 0)
        {
            if (!gestorCreditos.IntentarGastar(costo, $"Limpieza lente {NombreEquipo}"))
                return false;
        }

        OpacidadLente = 0f;
        Debug.Log($"[UT 1720] Lente limpiada en {gameObject.name}.");
        return true;
    }

    public int CalcularReembolsoDesmantelamiento()
    {
        return Mathf.RoundToInt(CostoInstalacion * porcentajeReembolsoDesmantelamiento);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, Mathf.Max(0.5f, RadioCoberturaCasillas));
    }
}
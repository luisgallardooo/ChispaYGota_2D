using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public interface ICultivoMonitoreable
{
    float IndiceEstresHidrico { get; } // 0f (sin estrés) a 100f (estrés crítico)
    Vector3 PosicionMundo { get; }
    void RecibirRiego(float cantidad);
}

public interface IReceptorRiego
{
    void ActivarRiego(Vector3 posicionCritica, float intensidad);
}

public class CamaraTermicaSBC : EquipoFitomonitoreo
{
    [Header("Detección Térmica y Estrés Hídrico (UT 1720)")]
    [SerializeField] private float intervaloEscaneoSegundos = 1.0f;
    [SerializeField] private float umbralEstresActivacion = 50f;
    [SerializeField] private float cooldownRiegoSegundos = 3.0f;
    [SerializeField] private float cantidadRiegoPorRafaga = 25f;
    [SerializeField] private LayerMask capaCultivos = ~0;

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
    private readonly List<ICultivoMonitoreable> objetivosEnEstres = new List<ICultivoMonitoreable>();

    private void Update()
    {
        if (!Operativo)
            return;

        if (temporizadorCooldownRiego > 0f)
            temporizadorCooldownRiego -= Time.deltaTime;

        if (acumularOpacidad && OpacidadLente < opacidadMaxima)
        {
            OpacidadLente = Mathf.Min(opacidadMaxima, OpacidadLente + opacidadPorSegundo * Time.deltaTime);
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
        objetivosEnEstres.Clear();
        PuntosCriticosDetectados = 0;

        // Radio en unidades de mundo basado en RadioCoberturaCasillas de EquipoFitomonitoreo
        float factorEfectividadLente = 1f - Mathf.Clamp01(OpacidadLente / 100f) * 0.5f;
        float radioDeteccion = Mathf.Max(0.5f, RadioCoberturaCasillas * factorEfectividadLente);

        Collider2D[] impactos = Physics2D.OverlapCircleAll(transform.position, radioDeteccion, capaCultivos);
        float sumaEstres = 0f;
        int conteoLecturas = 0;

        for (int i = 0; i < impactos.Length; i++)
        {
            if (impactos[i] == null) continue;

            ICultivoMonitoreable cultivo = impactos[i].GetComponent<ICultivoMonitoreable>();
            if (cultivo == null)
                cultivo = impactos[i].GetComponentInParent<ICultivoMonitoreable>();

            if (cultivo != null)
            {
                float estres = cultivo.IndiceEstresHidrico;
                sumaEstres += estres;
                conteoLecturas++;

                if (estres >= umbralEstresActivacion)
                {
                    objetivosEnEstres.Add(cultivo);
                }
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

    private void ActivarRiegoAutomatico()
    {
        temporizadorCooldownRiego = cooldownRiegoSegundos;

        for (int i = 0; i < objetivosEnEstres.Count; i++)
        {
            ICultivoMonitoreable objetivo = objetivosEnEstres[i];
            if (objetivo == null) continue;

            objetivo.RecibirRiego(cantidadRiegoPorRafaga);

            IReceptorRiego receptor = ((Component)objetivo).GetComponent<IReceptorRiego>();
            if (receptor == null)
                receptor = ((Component)objetivo).GetComponentInParent<IReceptorRiego>();

            receptor?.ActivarRiego(objetivo.PosicionMundo, cantidadRiegoPorRafaga);
            onRiegoActivado?.Invoke(objetivo.PosicionMundo, cantidadRiegoPorRafaga);
        }

        Debug.Log($"[UT 1720] Riego automático activado en {PuntosCriticosDetectados} punto(s) crítico(s) desde {gameObject.name}.");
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
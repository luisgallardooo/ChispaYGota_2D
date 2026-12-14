using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveManager : MonoBehaviour
{
    [Serializable]
    public class ConfiguracionOleada
    {
        public string nombreOleada = "Oleada";
        public float tiempoPreparacion = 2f;
        public int cantidadVectores = 3;
        public TipoAmenaza tipoAmenaza = TipoAmenaza.Calor;
        public float intensidad = 1f;
        public float velocidad = 3f;
        public float intervaloAparicion = 1f;
        public float duracionSimuladaVector = 1.5f;
    }

    [Header("Secuencia de Oleadas (UT 1823)")]
    [SerializeField] private List<ConfiguracionOleada> oleadas = new List<ConfiguracionOleada>();
    [SerializeField] private bool iniciarAutomaticamente = true;

    [Header("Pruebas sin vectores reales (fallback)")]
    [SerializeField] private bool simularFinDeVectores = false;

    [Header("Integracion")]
    [SerializeField] private VectorSpawner vectorSpawner;
    [SerializeField] private MonoBehaviour gameResultManager; // TODO: Conectar con GameResultManager

    private int indiceOleadaActual = -1;
    private ConfiguracionOleada oleadaActual;
    private int vectoresSolicitadosEnOleada = 0;
    private int vectoresActivosEnOleada = 0;
    private float estresAtmosfericoAcumulado = 0f;

    public int IndiceOleadaActual => indiceOleadaActual;
    public int VectoresSolicitadosEnOleada => vectoresSolicitadosEnOleada;
    public int VectoresActivosEnOleada => vectoresActivosEnOleada;
    public float EstresAtmosfericoAcumulado => estresAtmosfericoAcumulado;

    private void Awake()
    {
        if (vectorSpawner == null)
        {
            vectorSpawner = FindAnyObjectByType<VectorSpawner>();
        }
    }

    private void Start()
    {
        if (iniciarAutomaticamente)
        {
            IniciarSecuenciaOleadas();
        }
    }

    public void IniciarSecuenciaOleadas()
    {
        StopAllCoroutines();
        indiceOleadaActual = -1;
        oleadaActual = null;
        estresAtmosfericoAcumulado = 0f;
        StartCoroutine(EjecutarSecuencia());
    }

    private IEnumerator EjecutarSecuencia()
    {
        for (int i = 0; i < oleadas.Count; i++)
        {
            indiceOleadaActual = i;
            ConfiguracionOleada oleada = oleadas[i];
            oleadaActual = oleada;
            vectoresSolicitadosEnOleada = 0;
            vectoresActivosEnOleada = 0;

            float tiempoRestante = Mathf.Max(0f, oleada.tiempoPreparacion);
            while (tiempoRestante > 0f)
            {
                tiempoRestante -= Time.deltaTime;
                yield return null;
            }

            Debug.Log($"[UT 1823] Inicia {oleada.nombreOleada} (Vectores: {oleada.cantidadVectores}, Intervalo: {oleada.intervaloAparicion}s)");

            for (int v = 0; v < oleada.cantidadVectores; v++)
            {
                SolicitarVector(oleada, i, v);
                vectoresSolicitadosEnOleada++;
                vectoresActivosEnOleada++;

                if (v < oleada.cantidadVectores - 1 && oleada.intervaloAparicion > 0f)
                {
                    yield return new WaitForSeconds(oleada.intervaloAparicion);
                }
            }

            while (vectoresActivosEnOleada > 0)
            {
                yield return null;
            }

            Debug.Log($"[UT 1823] Finaliza {oleada.nombreOleada}. Estrés atmosférico acumulado: {estresAtmosfericoAcumulado}");
        }

        NotificarTodasLasOleadasCompletadas();
    }

    private void SolicitarVector(ConfiguracionOleada oleada, int numeroOleada, int indiceVector)
    {
        Debug.Log($"[UT 1823] {oleada.nombreOleada} (#{numeroOleada + 1}) -> Solicitar vector #{indiceVector + 1} (Tipo: {oleada.tipoAmenaza}, Intensidad: {oleada.intensidad}, Velocidad: {oleada.velocidad})");

        VectorRouteMover mover = null;
        if (vectorSpawner != null)
        {
            mover = vectorSpawner.GenerarUnVector(oleada.tipoAmenaza, oleada.intensidad, oleada.velocidad);
        }

        if (mover != null)
        {
            mover.OnRouteCompleted += HandleVectorRouteCompleted;
        }
        else if (simularFinDeVectores)
        {
            StartCoroutine(SimularFinVector(Mathf.Max(0.1f, oleada.duracionSimuladaVector)));
        }
        else
        {
            Debug.LogWarning("[UT 1823] No se obtuvo VectorRouteMover al solicitar el vector.");
            RegistrarVectorFinalizado();
        }
    }

    private void HandleVectorRouteCompleted(VectorRouteMover mover)
    {
        if (mover != null)
        {
            mover.OnRouteCompleted -= HandleVectorRouteCompleted;
        }

        AplicarEstresAtmosferico(mover);
        RegistrarVectorFinalizado();
    }

    private void AplicarEstresAtmosferico(VectorRouteMover mover)
    {
        TipoAmenaza tipo = oleadaActual != null ? oleadaActual.tipoAmenaza : TipoAmenaza.Calor;
        float intensidadBase = oleadaActual != null ? Mathf.Max(0f, oleadaActual.intensidad) : 1f;

        if (mover != null && mover.TryGetComponent<VectorAmenaza>(out VectorAmenaza amenaza))
        {
            tipo = amenaza.Tipo;
            intensidadBase = Mathf.Max(0f, amenaza.Intensidad);
        }

        float multiplicadorAmenaza = tipo switch
        {
            TipoAmenaza.Calor => 1.25f,
            _ => 1f
        };

        float impactoEstres = intensidadBase * multiplicadorAmenaza;
        estresAtmosfericoAcumulado += impactoEstres;

        Debug.Log($"[UT 1823] Estrés atmosférico aplicado (+{impactoEstres:0.##} por {tipo}) -> Total: {estresAtmosfericoAcumulado:0.##}");
    }

    private IEnumerator SimularFinVector(float segundos)
    {
        yield return new WaitForSeconds(segundos);
        RegistrarVectorFinalizado();
    }

    public void RegistrarVectorFinalizado()
    {
        if (vectoresActivosEnOleada > 0)
        {
            vectoresActivosEnOleada--;
        }
    }

    private void NotificarTodasLasOleadasCompletadas()
    {
        // TODO: Llamar directamente a gameResultManager.NotificarEventosSuperados()
        // una vez confirmada la clase/referencia con el equipo.
        Debug.Log("[UT 1823] Todas las oleadas completadas. Listo para notificar NotificarEventosSuperados() a GameResultManager.");
    }
}
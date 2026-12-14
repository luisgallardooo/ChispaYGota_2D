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
    [SerializeField] private GameResultManager gameResultManager;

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

        if (gameResultManager == null)
        {
            gameResultManager = FindAnyObjectByType<GameResultManager>();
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
        if (PartidaYaFinalizo())
        {
            return;
        }

        StopAllCoroutines();
        indiceOleadaActual = -1;
        oleadaActual = null;
        estresAtmosfericoAcumulado = 0f;
        StartCoroutine(EjecutarSecuencia());
    }

    private bool PartidaYaFinalizo()
    {
        return gameResultManager != null && gameResultManager.EstadoActual != GameResultManager.EstadoPartida.EnCurso;
    }

    private IEnumerator EjecutarSecuencia()
    {
        for (int i = 0; i < oleadas.Count; i++)
        {
            if (PartidaYaFinalizo())
            {
                Debug.Log("[UT 1823] Partida finalizada; se detiene la secuencia de oleadas.");
                yield break;
            }

            indiceOleadaActual = i;
            ConfiguracionOleada oleada = oleadas[i];
            oleadaActual = oleada;
            vectoresSolicitadosEnOleada = 0;
            vectoresActivosEnOleada = 0;

            float tiempoRestante = Mathf.Max(0f, oleada.tiempoPreparacion);
            while (tiempoRestante > 0f)
            {
                if (PartidaYaFinalizo())
                {
                    yield break;
                }

                tiempoRestante -= Time.deltaTime;
                yield return null;
            }

            if (PartidaYaFinalizo())
            {
                yield break;
            }

            Debug.Log($"[UT 1823] Inicia {oleada.nombreOleada} (Vectores: {oleada.cantidadVectores}, Intervalo: {oleada.intervaloAparicion}s)");

            for (int v = 0; v < oleada.cantidadVectores; v++)
            {
                if (PartidaYaFinalizo())
                {
                    yield break;
                }

                SolicitarVector(oleada, i, v);

                if (v < oleada.cantidadVectores - 1 && oleada.intervaloAparicion > 0f)
                {
                    yield return new WaitForSeconds(oleada.intervaloAparicion);
                }
            }

            while (vectoresActivosEnOleada > 0)
            {
                if (PartidaYaFinalizo())
                {
                    yield break;
                }

                yield return null;
            }

            Debug.Log($"[UT 1823] Finaliza {oleada.nombreOleada}. Estrés atmosférico acumulado: {estresAtmosfericoAcumulado:0.##}");
        }

        if (!PartidaYaFinalizo())
        {
            NotificarTodasLasOleadasCompletadas();
        }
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
            vectoresSolicitadosEnOleada++;
            vectoresActivosEnOleada++;
            mover.OnRouteCompleted += HandleVectorRouteCompleted;
        }
        else if (simularFinDeVectores)
        {
            vectoresSolicitadosEnOleada++;
            vectoresActivosEnOleada++;
            StartCoroutine(SimularFinVector(Mathf.Max(0.1f, oleada.duracionSimuladaVector)));
        }
        else
        {
            Debug.LogWarning("[UT 1823] No se obtuvo VectorRouteMover al solicitar el vector; no se contabiliza como vector activo.");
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
        Debug.Log("[UT 1823] Todas las oleadas completadas. Notificando a GameResultManager.NotificarEventosSuperados().");

        if (gameResultManager != null)
        {
            gameResultManager.NotificarEventosSuperados();
        }
        else
        {
            Debug.LogWarning("[UT 1823] Falta asignar GameResultManager en WaveManager.");
        }
    }
}
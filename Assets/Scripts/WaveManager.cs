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
        public string tipoVector = "EstresAtmosferico";
        public float intervaloAparicion = 1f;
        public float duracionSimuladaVector = 1.5f;
    }

    [Header("Secuencia de Oleadas (UT 1823)")]
    [SerializeField] private List<ConfiguracionOleada> oleadas = new List<ConfiguracionOleada>();
    [SerializeField] private bool iniciarAutomaticamente = true;

    [Header("Pruebas sin vectores reales")]
    [SerializeField] private bool simularFinDeVectores = true;

    [Header("Integracion")]
    [SerializeField] private MonoBehaviour generadorVectores; // TODO: Conectar con generacion de Dylan (UT 1821)
    [SerializeField] private MonoBehaviour gameResultManager; // TODO: Conectar con GameResultManager

    private int indiceOleadaActual = -1;
    private int vectoresSolicitadosEnOleada = 0;
    private int vectoresActivosEnOleada = 0;

    public int IndiceOleadaActual => indiceOleadaActual;
    public int VectoresSolicitadosEnOleada => vectoresSolicitadosEnOleada;
    public int VectoresActivosEnOleada => vectoresActivosEnOleada;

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
        StartCoroutine(EjecutarSecuencia());
    }

    private IEnumerator EjecutarSecuencia()
    {
        for (int i = 0; i < oleadas.Count; i++)
        {
            indiceOleadaActual = i;
            ConfiguracionOleada oleada = oleadas[i];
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

                if (simularFinDeVectores)
                {
                    StartCoroutine(SimularFinVector(Mathf.Max(0.1f, oleada.duracionSimuladaVector)));
                }

                if (v < oleada.cantidadVectores - 1 && oleada.intervaloAparicion > 0f)
                {
                    yield return new WaitForSeconds(oleada.intervaloAparicion);
                }
            }

            while (vectoresActivosEnOleada > 0)
            {
                yield return null;
            }

            Debug.Log($"[UT 1823] Finaliza {oleada.nombreOleada}.");
        }

        NotificarTodasLasOleadasCompletadas();
    }

    private void SolicitarVector(ConfiguracionOleada oleada, int numeroOleada, int indiceVector)
    {
        // TODO: Invocar metodo de generacion de vectores de Dylan (UT 1821) usando generadorVectores.
        Debug.Log($"[UT 1823] {oleada.nombreOleada} (#{numeroOleada + 1}) -> Solicitar vector #{indiceVector + 1} (Tipo: {oleada.tipoVector})");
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
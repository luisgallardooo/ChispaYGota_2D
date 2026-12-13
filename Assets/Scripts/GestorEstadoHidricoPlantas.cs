using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GestorEstadoHidricoPlantas : MonoBehaviour
{
    [Serializable]
    public class EstadoPlanta
    {
        public Vector3Int celda;
        public Vector3 posicionMundo;
        [Range(0f, 100f)] public float hidratacion = 100f;
        public bool enEstadoCritico = false;
        public bool esViable = true;
        public float tiempoEnCero = 0f;
        public GameObject indicadorVisual;
    }

    [Header("Referencias del Mapa")]
    [SerializeField] private GridManager gridManager;

    [Header("Parametros Hidricos (UT 1825)")]
    [SerializeField] [Range(0f, 100f)] private float hidratacionInicial = 100f;
    [SerializeField] [Range(0f, 100f)] private float umbralCritico = 30f;
    [SerializeField] private float tasaPerdidaEstresPorSegundo = 5f;
    [SerializeField] private float tiempoToleranciaCeroSegundos = 5f;
    [SerializeField] private bool aplicarEstresContinuo = false;

    [Header("Visual (Opcional)")]
    [SerializeField] private GameObject prefabIndicadorEstado;
    [SerializeField] private Color colorNormal = Color.green;
    [SerializeField] private Color colorCritico = new Color(1f, 0.55f, 0f);
    [SerializeField] private Color colorNoViable = new Color(0.35f, 0.35f, 0.35f);

    private readonly Dictionary<Vector3Int, EstadoPlanta> plantasPorCelda = new Dictionary<Vector3Int, EstadoPlanta>();

    public IReadOnlyDictionary<Vector3Int, EstadoPlanta> Plantas => plantasPorCelda;

    private void Awake()
    {
        if (gridManager == null)
        {
            gridManager = FindAnyObjectByType<GridManager>();
        }

        InicializarPlantasDesdeGrid();
    }

    public void InicializarPlantasDesdeGrid()
    {
        plantasPorCelda.Clear();

        if (gridManager == null || gridManager.plantas == null)
        {
            Debug.LogWarning("[UT 1825] No se encontro GridManager o el Tilemap de plantas.");
            return;
        }

        Tilemap mapaPlantas = gridManager.plantas;
        BoundsInt bounds = mapaPlantas.cellBounds;

        foreach (Vector3Int pos in bounds.allPositionsWithin)
        {
            if (!mapaPlantas.HasTile(pos))
                continue;

            if (gridManager.ObtenerTipoCasilla(pos) != GridManager.TipoCasilla.Planta)
                continue;

            Vector3 centroMundo = gridManager.ObtenerPosicion(pos);
            GameObject indicador = null;

            if (prefabIndicadorEstado != null)
            {
                indicador = Instantiate(prefabIndicadorEstado, centroMundo, Quaternion.identity, transform);
            }

            EstadoPlanta planta = new EstadoPlanta
            {
                celda = pos,
                posicionMundo = centroMundo,
                hidratacion = Mathf.Clamp(hidratacionInicial, 0f, 100f),
                esViable = true,
                tiempoEnCero = 0f,
                indicadorVisual = indicador
            };

            ActualizarEstadoVisual(planta);
            plantasPorCelda[pos] = planta;
        }

        Debug.Log($"[UT 1825] Inicializadas {plantasPorCelda.Count} plantas desde el Tilemap.");
    }

    private void Update()
    {
        if (plantasPorCelda.Count == 0)
            return;

        foreach (var kvp in plantasPorCelda)
        {
            EstadoPlanta planta = kvp.Value;
            if (!planta.esViable)
                continue;

            if (aplicarEstresContinuo && tasaPerdidaEstresPorSegundo > 0f)
            {
                ModificarHidratacion(planta, -tasaPerdidaEstresPorSegundo * Time.deltaTime);
            }

            ProcesarToleranciaCero(planta, Time.deltaTime);
        }
    }

    public void AplicarEstres(Vector3Int celda, float cantidadEstres)
    {
        if (cantidadEstres <= 0f) return;
        if (!plantasPorCelda.TryGetValue(celda, out EstadoPlanta planta)) return;
        if (!planta.esViable) return;

        ModificarHidratacion(planta, -cantidadEstres);
        ProcesarToleranciaCero(planta, 0f);
    }

    public void AplicarEstresATodas(float cantidadEstres)
    {
        if (cantidadEstres <= 0f) return;

        foreach (var planta in plantasPorCelda.Values)
        {
            if (!planta.esViable) continue;
            ModificarHidratacion(planta, -cantidadEstres);
            ProcesarToleranciaCero(planta, 0f);
        }
    }

    public void AplicarRiego(Vector3Int celda, float cantidadRiego)
    {
        if (cantidadRiego <= 0f) return;
        if (!plantasPorCelda.TryGetValue(celda, out EstadoPlanta planta)) return;
        if (!planta.esViable) return;

        ModificarHidratacion(planta, cantidadRiego);

        if (planta.hidratacion > 0f)
        {
            planta.tiempoEnCero = 0f;
        }
    }

    private void ModificarHidratacion(EstadoPlanta planta, float delta)
    {
        float anterior = planta.hidratacion;
        planta.hidratacion = Mathf.Clamp(planta.hidratacion + delta, 0f, 100f);

        if (planta.hidratacion > 0f)
        {
            planta.tiempoEnCero = 0f;
        }

        bool nuevoCritico = planta.esViable && planta.hidratacion > 0f && planta.hidratacion <= umbralCritico;
        bool cambioCritico = nuevoCritico != planta.enEstadoCritico;
        planta.enEstadoCritico = nuevoCritico;

        if (!Mathf.Approximately(anterior, planta.hidratacion) || cambioCritico)
        {
            ActualizarEstadoVisual(planta);
        }
    }

    private void ProcesarToleranciaCero(EstadoPlanta planta, float deltaTime)
    {
        if (!planta.esViable)
            return;

        if (planta.hidratacion <= 0f)
        {
            planta.hidratacion = 0f;
            if (deltaTime > 0f)
            {
                planta.tiempoEnCero += deltaTime;
            }

            if (planta.tiempoEnCero >= tiempoToleranciaCeroSegundos)
            {
                planta.esViable = false;
                planta.enEstadoCritico = false;
                ActualizarEstadoVisual(planta);
                Debug.Log($"[UT 1825] Planta en celda {planta.celda} perdio su viabilidad tras {planta.tiempoEnCero:F1}s al 0% de hidratacion.");
            }
        }
        else
        {
            planta.tiempoEnCero = 0f;
        }
    }

    private void ActualizarEstadoVisual(EstadoPlanta planta)
    {
        if (planta.indicadorVisual == null)
            return;

        SpriteRenderer sr = planta.indicadorVisual.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            if (!planta.esViable)
                sr.color = colorNoViable;
            else if (planta.enEstadoCritico)
                sr.color = colorCritico;
            else
                sr.color = colorNormal;
        }
    }
}
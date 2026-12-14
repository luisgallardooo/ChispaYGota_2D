using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VectorSpawner : MonoBehaviour
{
    [Serializable]
    public struct ConfiguracionVector
    {
        public TipoAmenaza tipoAmenaza;
        public float intensidad;
    }

    [Header("Referencias del mapa y prefab")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private GameObject vectorPrefab;
    [SerializeField] private Transform contenedorVectores;

    [Header("Configuración de oleada")]
    [SerializeField] private int cantidadVectores = 5;
    [SerializeField] private float intervaloAparicion = 1.2f;
    [SerializeField] private float velocidadVector = 3f;
    [SerializeField] private bool iniciarAlComenzar = true;

    [Header("Amenaza e intensidad por defecto / oleada")]
    [SerializeField] private TipoAmenaza tipoAmenazaPorDefecto = TipoAmenaza.Calor;
    [SerializeField] private float intensidadPorDefecto = 1f;
    [SerializeField] private List<ConfiguracionVector> configuracionPorVector = new List<ConfiguracionVector>();

    // 14 coordenadas de casilla verificadas: inicio (7, 0, 0) -> fin (-1, -1, 0)
    private static readonly Vector3Int[] CoordenadasRuta =
    {
        new Vector3Int(7, 0, 0),    // 1
        new Vector3Int(6, 0, 0),    // 2
        new Vector3Int(5, 0, 0),    // 3
        new Vector3Int(4, 0, 0),    // 4
        new Vector3Int(3, 0, 0),    // 5
        new Vector3Int(3, 1, 0),    // 6
        new Vector3Int(3, 2, 0),    // 7
        new Vector3Int(2, 2, 0),    // 8
        new Vector3Int(1, 2, 0),    // 9
        new Vector3Int(0, 2, 0),    // 10
        new Vector3Int(-1, 2, 0),   // 11
        new Vector3Int(-1, 1, 0),   // 12
        new Vector3Int(-1, 0, 0),   // 13
        new Vector3Int(-1, -1, 0)   // 14
    };

    private readonly List<Vector2> _rutaMundo = new List<Vector2>();
    private Coroutine _rutinaOleada;

    private void Awake()
    {
        if (gridManager == null)
        {
            gridManager = FindFirstObjectByType<GridManager>();
        }
    }

    private void Start()
    {
        ConstruirRutaMundo();

        if (iniciarAlComenzar)
        {
            IniciarOleada();
        }
    }

    public void ConstruirRutaMundo()
    {
        _rutaMundo.Clear();

        if (gridManager == null)
        {
            Debug.LogError("VectorSpawner: falta asignar GridManager.", this);
            return;
        }

        foreach (Vector3Int coord in CoordenadasRuta)
        {
            Vector3 posMundo = gridManager.ObtenerPosicion(coord);
            _rutaMundo.Add(new Vector2(posMundo.x, posMundo.y));
        }
    }

    public void IniciarOleada()
    {
        if (_rutaMundo.Count == 0)
        {
            ConstruirRutaMundo();
        }

        if (_rutaMundo.Count == 0 || vectorPrefab == null)
        {
            Debug.LogWarning("VectorSpawner: no hay puntos de ruta o falta vectorPrefab.", this);
            return;
        }

        if (_rutinaOleada != null)
        {
            StopCoroutine(_rutinaOleada);
        }

        _rutinaOleada = StartCoroutine(RutinaGeneracion());
    }

    private IEnumerator RutinaGeneracion()
    {
        for (int i = 0; i < cantidadVectores; i++)
        {
            GenerarUnVector(i);

            if (i < cantidadVectores - 1 && intervaloAparicion > 0f)
            {
                yield return new WaitForSeconds(intervaloAparicion);
            }
        }

        _rutinaOleada = null;
    }

    public void GenerarUnVector(int indiceVector = 0)
    {
        if (_rutaMundo.Count == 0 || vectorPrefab == null)
        {
            return;
        }

        TipoAmenaza tipoAsignado = tipoAmenazaPorDefecto;
        float intensidadAsignada = intensidadPorDefecto;

        if (configuracionPorVector != null && indiceVector >= 0 && indiceVector < configuracionPorVector.Count)
        {
            tipoAsignado = configuracionPorVector[indiceVector].tipoAmenaza;
            intensidadAsignada = configuracionPorVector[indiceVector].intensidad;
        }

        GenerarUnVector(tipoAsignado, intensidadAsignada, velocidadVector);
    }

    public VectorRouteMover GenerarUnVector(TipoAmenaza tipo, float intensidad, float velocidad)
    {
        if (_rutaMundo.Count == 0)
        {
            ConstruirRutaMundo();
        }

        if (_rutaMundo.Count == 0 || vectorPrefab == null)
        {
            return null;
        }

        Vector2 inicio = _rutaMundo[0];
        GameObject instancia = Instantiate(
            vectorPrefab,
            new Vector3(inicio.x, inicio.y, 0f),
            Quaternion.identity,
            contenedorVectores
        );

        VectorAmenaza amenaza = instancia.GetComponent<VectorAmenaza>();
        if (amenaza != null)
        {
            amenaza.Configurar(tipo, intensidad, velocidad);
        }
        else
        {
            Debug.LogWarning("VectorSpawner: el prefab instanciado no tiene VectorAmenaza.", instancia);
        }

        VectorRouteMover mover = instancia.GetComponent<VectorRouteMover>();
        if (mover != null)
        {
            mover.InitializeRoute(_rutaMundo, velocidad);
            mover.StartMovement();
        }
        else
        {
            Debug.LogWarning("VectorSpawner: el prefab instanciado no tiene VectorRouteMover.", instancia);
        }

        return mover;
    }
}
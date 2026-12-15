using UnityEngine;

public class GestorImpactoAtmosferico : MonoBehaviour
{
    [Header("Dependencias")]
    [SerializeField]
    private GestorEstadoHidricoPlantas gestorHidrico;

    [SerializeField]
    private GameResultManager resultado;

    [Header("Parametros experimentales UT 1807")]
    [SerializeField, Min(0.1f)]
    private float radioImpacto = 7f;

    [SerializeField, Min(0f)]
    private float perdidaBasePorSegundo = 12f;

    public float EstresTotalAplicado { get; private set; }

    private void Awake()
    {
        if (gestorHidrico == null)
            gestorHidrico =
                FindAnyObjectByType<GestorEstadoHidricoPlantas>();

        if (resultado == null)
            resultado =
                FindAnyObjectByType<GameResultManager>();
    }

    private void LateUpdate()
    {
        if (gestorHidrico == null || resultado == null)
            return;

        if (resultado.EstadoActual !=
            GameResultManager.EstadoPartida.EnCurso)
            return;

        var vectores = FindObjectsByType<VectorRouteMover>(
            FindObjectsSortMode.None);

        foreach (var planta in gestorHidrico.Plantas.Values)
        {
            if (!planta.esViable)
                continue;

            float estres = 0f;

            foreach (var vector in vectores)
            {
                if (!vector.isActiveAndEnabled ||
                    !vector.IsMoving ||
                    vector.HasFinishedRoute)
                    continue;

                if (!vector.TryGetComponent<VectorAmenaza>(
                    out var amenaza))
                    continue;

                float distancia = Vector2.Distance(
                    vector.transform.position,
                    planta.posicionMundo);

                if (distancia > radioImpacto)
                    continue;

                float multiplicador =
                    amenaza.Tipo == TipoAmenaza.Calor
                    ? 1.25f : 1f;

                estres += perdidaBasePorSegundo
                    * amenaza.Intensidad
                    * multiplicador
                    * Time.deltaTime;
            }

            if (estres <= 0f)
                continue;

            float antes = planta.hidratacion;

            gestorHidrico.AplicarEstres(
                planta.celda, estres);

            EstresTotalAplicado += Mathf.Max(
                0f, antes - planta.hidratacion);
        }
    }
}

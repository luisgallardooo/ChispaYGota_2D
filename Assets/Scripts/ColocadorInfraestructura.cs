using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ColocadorInfraestructura : MonoBehaviour
{
    [System.Serializable]
    public class TipoInfraestructura
    {
        public string nombre = "Sensor Básico";
        public GameObject prefab;
        public int costoCreditos = 25;
    }

    [Header("Dependencias Existentes (No duplicar)")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private GestorCreditos gestorCreditos;
    [SerializeField] private Camera camaraPrincipal;

    [Header("Catálogo de Infraestructura (UT 1824)")]
    [SerializeField] private List<TipoInfraestructura> catalogoEquipos = new List<TipoInfraestructura>();
    [SerializeField] private int indiceSeleccionado = 0;

    [Header("Contenedor en Escena")]
    [SerializeField] private Transform contenedorEquipos;

    private readonly Dictionary<Vector3Int, EquipoFitomonitoreo> equiposPorCasilla = new Dictionary<Vector3Int, EquipoFitomonitoreo>();

    public IReadOnlyDictionary<Vector3Int, EquipoFitomonitoreo> EquiposInstalados => equiposPorCasilla;

    public int CantidadEquipos => catalogoEquipos.Count;

    public TipoInfraestructura ObtenerEquipoCatalogo(int indice)
    {
        if (indice < 0 || indice >= catalogoEquipos.Count)
            return null;

        return catalogoEquipos[indice];
    }

    public TipoInfraestructura EquipoSeleccionadoActual =>
        (catalogoEquipos != null && indiceSeleccionado >= 0 && indiceSeleccionado < catalogoEquipos.Count)
            ? catalogoEquipos[indiceSeleccionado]
            : null;

    private void Awake()
    {
        if (camaraPrincipal == null)
            camaraPrincipal = Camera.main;

        if (gridManager == null)
            gridManager = FindAnyObjectByType<GridManager>();

        if (gestorCreditos == null)
            gestorCreditos = GetComponent<GestorCreditos>();
    }

    private void Update()
    {
        if (GestorInspeccionMovil.ModoActivo)
            return;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame) SeleccionarEquipo(0);
            if (Keyboard.current.digit2Key.wasPressedThisFrame) SeleccionarEquipo(1);
            if (Keyboard.current.digit3Key.wasPressedThisFrame) SeleccionarEquipo(2);
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            Vector2 posRaton = Mouse.current.position.ReadValue();
            if (InterfazVivero.PunteroSobreHUD(posRaton))
                return;

            IntentarColocarEnPosicionPantalla(posRaton);
        }
    }

    public void SeleccionarEquipo(int indice)
    {
        if (indice >= 0 && indice < catalogoEquipos.Count)
        {
            indiceSeleccionado = indice;
            Debug.Log($"[UT 1824] Equipo seleccionado: {catalogoEquipos[indice].nombre} (Costo: {catalogoEquipos[indice].costoCreditos}).");
        }
    }

    public bool IntentarColocarEnPosicionPantalla(Vector2 posicionPantalla)
    {
        if (camaraPrincipal == null || gridManager == null || gestorCreditos == null)
        {
            Debug.LogError("[UT 1824] Faltan referencias obligatorias (Camera, GridManager o GestorCreditos).");
            return false;
        }

        if (catalogoEquipos.Count == 0 || indiceSeleccionado < 0 || indiceSeleccionado >= catalogoEquipos.Count)
        {
            Debug.LogWarning("[UT 1824] No hay un equipo válido seleccionado en el catálogo.");
            return false;
        }

        TipoInfraestructura equipoConfig = catalogoEquipos[indiceSeleccionado];
        if (equipoConfig.prefab == null)
        {
            Debug.LogError($"[UT 1824] El equipo '{equipoConfig.nombre}' no tiene Prefab asignado.");
            return false;
        }

        Vector3 posicionMundo = camaraPrincipal.ScreenToWorldPoint(new Vector3(posicionPantalla.x, posicionPantalla.y, -camaraPrincipal.transform.position.z));
        posicionMundo.z = 0f;

        Vector3Int casilla = gridManager.ObtenerCasilla(posicionMundo);
        return IntentarColocarEnCasilla(casilla, equipoConfig);
    }

    public bool IntentarColocarEnCasilla(Vector3Int casilla, TipoInfraestructura equipoConfig)
    {
        GridManager.TipoCasilla tipo = gridManager.ObtenerTipoCasilla(casilla);
        if (tipo != GridManager.TipoCasilla.Libre)
        {
            Debug.LogWarning($"[UT 1824] Colocación rechazada en {casilla}: casilla no edificable ({tipo}).");
            return false;
        }

        if (equiposPorCasilla.ContainsKey(casilla))
        {
            Debug.LogWarning($"[UT 1824] Colocación rechazada en {casilla}: ya existe un equipo instalado.");
            return false;
        }

        if (!gestorCreditos.IntentarGastar(equipoConfig.costoCreditos, equipoConfig.nombre))
            return false;

        Vector3 centroCasilla = gridManager.ObtenerPosicion(casilla);
        centroCasilla.z = 0f;

        GameObject instancia = Instantiate(equipoConfig.prefab, centroCasilla, Quaternion.identity, contenedorEquipos);
        EquipoFitomonitoreo componenteEquipo = instancia.GetComponent<EquipoFitomonitoreo>();
        if (componenteEquipo == null)
            componenteEquipo = instancia.AddComponent<EquipoFitomonitoreo>();

        componenteEquipo.Inicializar(casilla, equipoConfig.nombre, equipoConfig.costoCreditos);
        equiposPorCasilla.Add(casilla, componenteEquipo);

        Debug.Log($"[UT 1824] '{equipoConfig.nombre}' instalado en casilla {casilla}.");
        return true;
    }

    public bool EstaCasillaOcupada(Vector3Int casilla)
    {
        return equiposPorCasilla.ContainsKey(casilla);
    }

    public EquipoFitomonitoreo ObtenerEquipoEnCasilla(Vector3Int casilla)
    {
        equiposPorCasilla.TryGetValue(casilla, out EquipoFitomonitoreo equipo);
        return equipo;
    }
}
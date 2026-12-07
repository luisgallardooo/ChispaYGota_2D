using UnityEngine;

public class EquipoFitomonitoreo : MonoBehaviour
{
    [SerializeField] private string nombreEquipo = "Sensor Fitomonitoreo";
    [SerializeField] private int costoInstalacion = 25;
    [SerializeField] private float radioCoberturaCasillas = 2f;

    public string NombreEquipo => nombreEquipo;
    public int CostoInstalacion => costoInstalacion;
    public float RadioCoberturaCasillas => radioCoberturaCasillas;
    public Vector3Int CasillaInstalada { get; private set; }
    public bool Operativo { get; private set; } = true;

    public void Inicializar(Vector3Int casilla, string nombre, int costo)
    {
        CasillaInstalada = casilla;
        nombreEquipo = nombre;
        costoInstalacion = costo;
        Operativo = true;
        gameObject.name = $"{nombreEquipo}_{casilla.x}_{casilla.y}";
    }
}
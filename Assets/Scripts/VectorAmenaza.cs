using UnityEngine;

public enum TipoAmenaza
{
    Calor,
    Deshidratacion
}

public class VectorAmenaza : MonoBehaviour
{
    [SerializeField] private TipoAmenaza tipoAmenaza = TipoAmenaza.Calor;
    [SerializeField] private float intensidad = 1f;
    [SerializeField] private float velocidad = 3f;

    public TipoAmenaza Tipo => tipoAmenaza;
    public float Intensidad => intensidad;
    public float Velocidad => velocidad;

    public void Configurar(TipoAmenaza nuevoTipo, float nuevaIntensidad, float nuevaVelocidad)
    {
        tipoAmenaza = nuevoTipo;
        intensidad = Mathf.Max(0f, nuevaIntensidad);
        velocidad = Mathf.Max(0.01f, nuevaVelocidad);
    }
}
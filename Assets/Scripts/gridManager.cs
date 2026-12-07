
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridManager : MonoBehaviour
{
    public Tilemap terreno;
    public Tilemap rutas;
    public Tilemap plantas;
    public SpriteRenderer silo;

    public enum TipoCasilla
    {
        Libre,
        Ruta,
        Planta,
        Silo,
        FueraDelMapa
    }

    public TipoCasilla ObtenerTipoCasilla(Vector3Int casilla)
    {
        if (!terreno.HasTile(casilla))
            return TipoCasilla.FueraDelMapa;

        Vector3 centro = terreno.GetCellCenterWorld(casilla);

        if (silo != null)
        {
            Bounds limites = silo.bounds;
            Vector3 punto = new Vector3(
                centro.x, centro.y, limites.center.z);

            if (limites.Contains(punto))
                return TipoCasilla.Silo;
        }

        if (rutas.HasTile(casilla))
            return TipoCasilla.Ruta;

        if (plantas.HasTile(casilla))
            return TipoCasilla.Planta;

        return TipoCasilla.Libre;
    }

    public Vector3Int ObtenerCasilla(Vector3 posicion)
    {
        return terreno.WorldToCell(posicion);
    }

    public Vector3 ObtenerPosicion(Vector3Int casilla)
    {
        return terreno.GetCellCenterWorld(casilla);
    }

    
}

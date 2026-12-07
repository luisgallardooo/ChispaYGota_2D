
using System;
using UnityEngine;

public class SiloManager : MonoBehaviour
{
    [Header("Configuracion del silo")]
    public float capacidadMaxima = 100f;
    public float integridadMaxima = 100f;

    [Range(0f, 1f)]
    public float umbralCritico = 0.20f;

    public float AguaActual { get; private set; }
    public float IntegridadActual { get; private set; }

    public enum EstadoSilo
    {
        Normal,
        Critico,
        Agotado,
        Destruido
    }

    public EstadoSilo EstadoActual { get; private set; }

    public event Action<EstadoSilo> SiloNoOperativo;

    private void Awake()
    {
        capacidadMaxima = Mathf.Max(1f, capacidadMaxima);
        integridadMaxima = Mathf.Max(1f, integridadMaxima);

        AguaActual = capacidadMaxima;
        IntegridadActual = integridadMaxima;

        ActualizarEstado();
    }

    public void ConsumirAgua(float cantidad)
    {
        if (EstadoActual == EstadoSilo.Destruido)
            return;

        AguaActual = Mathf.Clamp(
            AguaActual - Mathf.Max(0f, cantidad),
            0f, capacidadMaxima);

        ActualizarEstado();
    }

    public void ReponerAgua(float cantidad)
    {
        if (EstadoActual == EstadoSilo.Destruido)
            return;

        AguaActual = Mathf.Clamp(
            AguaActual + Mathf.Max(0f, cantidad),
            0f, capacidadMaxima);

        ActualizarEstado();
    }

    public void AplicarDanio(float cantidad)
    {
        IntegridadActual = Mathf.Clamp(
            IntegridadActual - Mathf.Max(0f, cantidad),
            0f, integridadMaxima);

        ActualizarEstado();
    }

    private void ActualizarEstado()
    {
        EstadoSilo anterior = EstadoActual;

        if (IntegridadActual <= 0f)
            EstadoActual = EstadoSilo.Destruido;

        else if (AguaActual <= 0f)
            EstadoActual = EstadoSilo.Agotado;

        else if (AguaActual / capacidadMaxima < umbralCritico)
            EstadoActual = EstadoSilo.Critico;

        else
            EstadoActual = EstadoSilo.Normal;

        if (anterior != EstadoActual &&
            (EstadoActual == EstadoSilo.Agotado ||
             EstadoActual == EstadoSilo.Destruido))
        {
            SiloNoOperativo?.Invoke(EstadoActual);
        }
    }

    private void OnGUI()
    {
        float porcentaje = AguaActual / capacidadMaxima;

        GUI.Box(new Rect(10, 10, 250, 100), "Silo principal");

        GUI.Label(new Rect(20, 35, 230, 20),
            "Agua: " + porcentaje.ToString("P0"));

        Color colorAnterior = GUI.color;

        GUI.color = Color.gray;

        GUI.DrawTexture(new Rect(20, 58, 230, 15),
            Texture2D.whiteTexture);

        if (EstadoActual == EstadoSilo.Normal)
            GUI.color = Color.cyan;
        else if (EstadoActual == EstadoSilo.Critico)
            GUI.color = Color.yellow;
        else
            GUI.color = Color.red;

        if (porcentaje > 0f)
        {
            GUI.DrawTexture(
                new Rect(20, 58, 230 * porcentaje, 15),
                Texture2D.whiteTexture);
        }

        GUI.Label(new Rect(20, 78, 230, 25),
            "Estado: " + EstadoActual);

        GUI.color = colorAnterior;
    }

    // Metodos temporales de comprobacion.
#if UNITY_EDITOR
    [ContextMenu("Prueba - Consumir 25 de agua")]
    private void ProbarConsumo()
    {
        if (!Application.isPlaying)
            return;

        SiloNoOperativo += RegistrarNotificacion;
        ConsumirAgua(25f);
        SiloNoOperativo -= RegistrarNotificacion;
    }

    [ContextMenu("Prueba - Reponer 10 de agua")]
    private void ProbarReposicion()
    {
        if (Application.isPlaying)
            ReponerAgua(10f);
    }

    [ContextMenu("Prueba - Destruir silo")]
    private void ProbarDestruccion()
    {
        if (!Application.isPlaying)
            return;

        SiloNoOperativo += RegistrarNotificacion;
        AplicarDanio(integridadMaxima);
        SiloNoOperativo -= RegistrarNotificacion;
    }

    private void RegistrarNotificacion(EstadoSilo estado)
    {
        Debug.Log("Notificacion de derrota: " + estado);
    }
#endif
}

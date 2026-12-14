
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
        using (new InterfazVivero.Escala())
        {
            var u = new Rect(16, 16, 290, 164);

            float agua = AguaActual /
                Mathf.Max(1f, capacidadMaxima);

            float integridad = IntegridadActual /
                Mathf.Max(1f, integridadMaxima);

            Color estado = EstadoActual == EstadoSilo.Normal
                ? InterfazVivero.Verde
                : EstadoActual == EstadoSilo.Critico
                    ? InterfazVivero.Oro
                    : InterfazVivero.Alerta;

            InterfazVivero.Panel(u, estado);

            InterfazVivero.Texto(
                new Rect(30, 25, 262, 24),
                "SILO PRINCIPAL", 16,
                InterfazVivero.Verde, true);

            InterfazVivero.Texto(
                new Rect(30, 55, 262, 20),
                $"Agua disponible: {agua:P0}", 15,
                InterfazVivero.Blanco);

            InterfazVivero.Barra(
                new Rect(30, 80, 262, 10),
                agua, InterfazVivero.Agua);

            InterfazVivero.Texto(
                new Rect(30, 97, 262, 20),
                $"Integridad: {integridad:P0}", 15,
                InterfazVivero.Blanco);

            InterfazVivero.Barra(
                new Rect(30, 121, 262, 10),
                integridad, InterfazVivero.Verde);

            InterfazVivero.Texto(
                new Rect(30, 140, 262, 25),
                $"Estado: {EstadoActual}", 14,
                estado, true);

            InterfazVivero.Panel(
                new Rect(
                    InterfazVivero.Ancho / 2 - 160,
                    16, 320, 55),
                InterfazVivero.Verde);

            InterfazVivero.Texto(
                new Rect(
                    InterfazVivero.Ancho / 2 - 160,
                    20, 320, 25),
                "CHISPA & GOTA", 20,
                InterfazVivero.Blanco, true,
                TextAnchor.MiddleCenter);

            InterfazVivero.Texto(
                new Rect(
                    InterfazVivero.Ancho / 2 - 160,
                    45, 320, 18),
                "VIVERO INTELIGENTE", 12,
                InterfazVivero.Verde, false,
                TextAnchor.MiddleCenter);
        }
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

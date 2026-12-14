using System;
using System.Collections.Generic;
using UnityEngine;

public static class InterfazVivero
{
    public static readonly Color Fondo =
        new Color32(17, 36, 32, 245);

    public static readonly Color Borde =
        new Color32(49, 82, 71, 255);

    public static readonly Color Verde =
        new Color32(118, 211, 161, 255);

    public static readonly Color Agua =
        new Color32(80, 190, 229, 255);

    public static readonly Color Oro =
        new Color32(246, 211, 121, 255);

    public static readonly Color Alerta =
        new Color32(234, 105, 105, 255);

    public static readonly Color Blanco =
        new Color32(244, 249, 246, 255);

    public static readonly Color Secundario =
        new Color32(170, 194, 184, 255);

    private static readonly Dictionary<
        (int, Color, bool, TextAnchor, bool), GUIStyle
    > estilos = new();

    public static float Factor =>
        Mathf.Max(0.01f, Mathf.Min(
            Screen.width / 1280f,
            Screen.height / 720f));

    public static float Ancho => Screen.width / Factor;
    public static float Alto => Screen.height / Factor;

    public static bool PunteroSobreHUD(Vector2 posicionPantalla)
    {
        Vector2 punto = new Vector2(
            posicionPantalla.x / Factor,
            (Screen.height - posicionPantalla.y) / Factor);

        Rect silo = new Rect(16, 16, 290, 164);

        Rect titulo = new Rect(
            Ancho / 2f - 160f, 16, 320, 55);

        Rect creditos = new Rect(
            Ancho - 356, 16, 340, 164);

        Rect alertas = new Rect(
            Ancho - 356, 192, 340, 76);

        Rect construccion = new Rect(
            Ancho - 356, 280, 340, 220);

        Rect movil = GestorInspeccionMovil.ModoActivo
            ? new Rect(Ancho / 2f - 310f,
                       Alto - 150f, 620, 134)
            : new Rect(Ancho / 2f - 310f,
                       Alto - 76f, 620, 60);

        return silo.Contains(punto) ||
               titulo.Contains(punto) ||
               creditos.Contains(punto) ||
               alertas.Contains(punto) ||
               construccion.Contains(punto) ||
               movil.Contains(punto);
    }

    public sealed class Escala : IDisposable
    {
        private readonly Matrix4x4 matrizAnterior;
        private readonly Color colorAnterior;
        private readonly int profundidadAnterior;

        public Escala()
        {
            matrizAnterior = GUI.matrix;
            colorAnterior = GUI.color;
            profundidadAnterior = GUI.depth;

            GUI.matrix = Matrix4x4.Scale(
                new Vector3(Factor, Factor, 1f));

            GUI.color = Color.white;
        }

        public void Dispose()
        {
            GUI.matrix = matrizAnterior;
            GUI.color = colorAnterior;
            GUI.depth = profundidadAnterior;
        }
    }

    public static void Rectangulo(Rect rect, Color color)
    {
        Color anterior = GUI.color;
        GUI.color = color;

        GUI.DrawTexture(rect, Texture2D.whiteTexture);

        GUI.color = anterior;
    }

    public static void Panel(Rect rect, Color acento)
    {
        Rectangulo(
            new Rect(rect.x + 3, rect.y + 4,
                     rect.width, rect.height),
            new Color(0f, 0f, 0f, 0.25f));

        Rectangulo(rect, Borde);

        Rectangulo(
            new Rect(rect.x + 1, rect.y + 1,
                     rect.width - 2, rect.height - 2),
            Fondo);

        Rectangulo(
            new Rect(rect.x, rect.y, rect.width, 3),
            acento);
    }

    public static void Texto(
        Rect rect,
        string texto,
        int tamano,
        Color color,
        bool negrita = false,
        TextAnchor alineacion = TextAnchor.MiddleLeft,
        bool ajustar = false)
    {
        var clave =
            (tamano, color, negrita, alineacion, ajustar);

        if (!estilos.TryGetValue(clave, out GUIStyle estilo))
        {
            estilo = new GUIStyle(GUI.skin.label);

            estilo.fontSize = tamano;
            estilo.fontStyle = negrita
                ? FontStyle.Bold
                : FontStyle.Normal;

            estilo.normal.textColor = color;
            estilo.alignment = alineacion;
            estilo.wordWrap = ajustar;
            estilo.padding = new RectOffset(0, 0, 0, 0);

            estilos.Add(clave, estilo);
        }

        GUI.Label(rect, texto, estilo);
    }

    public static void Barra(
        Rect rect, float porcentaje, Color color)
    {
        Rectangulo(rect,
            new Color32(48, 68, 63, 255));

        float ancho =
            rect.width * Mathf.Clamp01(porcentaje);

        if (ancho > 0f)
        {
            Rectangulo(
                new Rect(rect.x, rect.y,
                         ancho, rect.height),
                color);
        }
    }
}

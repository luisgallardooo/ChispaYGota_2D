using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class GestorCreditos : MonoBehaviour
{
    [Header("Configuración de Saldo (UT 1722)")]
    [SerializeField] private int saldoInicial = 100;

    [Header("Generación Solar Pasiva (PA 1296)")]
    [SerializeField] private bool generacionSolarActiva = true;
    [SerializeField] private float intervaloGeneracionSegundos = 10f;
    [SerializeField] private int creditosPorIntervaloSolar = 5;

    [Header("Pruebas Rápidas en Editor (Opcional)")]
    [SerializeField] private bool permitirTeclaAbonoPrueba = true;
    [SerializeField] private int montoAbonoPrueba = 25;

    private int saldoActual;
    private float temporizadorSolar;

    public int SaldoActual => saldoActual;
    public int CreditosPorIntervaloSolar => creditosPorIntervaloSolar;
    public float IntervaloGeneracionSegundos => intervaloGeneracionSegundos;
    public float TiempoRestanteSiguienteAbono => Mathf.Max(0f, intervaloGeneracionSegundos - temporizadorSolar);

    public event Action<int> OnSaldoCambiado;
    public event Action<string, int, int> OnSaldoInsuficiente;

    private void Awake()
    {
        saldoActual = Mathf.Max(0, saldoInicial);
        temporizadorSolar = 0f;
    }

    private void Start()
    {
        OnSaldoCambiado?.Invoke(saldoActual);
    }

    private void Update()
    {
        if (generacionSolarActiva && intervaloGeneracionSegundos > 0f && creditosPorIntervaloSolar > 0)
        {
            temporizadorSolar += Time.deltaTime;
            if (temporizadorSolar >= intervaloGeneracionSegundos)
            {
                temporizadorSolar -= intervaloGeneracionSegundos;
                AbonarCreditos(creditosPorIntervaloSolar, "Generación solar pasiva");
            }
        }

        // Atajo opcional con tecla 'B' para probar abono autorizado (PA 1296) sin esperar 10s
        if (permitirTeclaAbonoPrueba && Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
        {
            AbonarCreditos(montoAbonoPrueba, "Abono autorizado (Prueba)");
        }
    }

    public int ConsultarSaldo()
    {
        return saldoActual;
    }

    public bool TieneSaldoSuficiente(int costo)
    {
        if (costo < 0) return false;
        return saldoActual >= costo;
    }

    public bool IntentarGastar(int costo, string concepto = "")
    {
        if (costo < 0)
        {
            Debug.LogWarning($"[UT 1722 - GestorCreditos] Costo inválido ({costo}) para {concepto}.");
            return false;
        }

        if (saldoActual < costo)
        {
            Debug.LogWarning($"[UT 1722 - GestorCreditos] Saldo insuficiente ({saldoActual} < {costo}) para {concepto}.");
            OnSaldoInsuficiente?.Invoke(concepto, costo, saldoActual);
            return false;
        }

        saldoActual -= costo;
        OnSaldoCambiado?.Invoke(saldoActual);
        Debug.Log($"[UT 1722 - GestorCreditos] Descontados {costo} créditos ({concepto}). Saldo restante: {saldoActual}.");
        return true;
    }

    public void AbonarCreditos(int monto, string motivo = "Abono autorizado")
    {
        if (monto <= 0)
        {
            Debug.LogWarning($"[UT 1722 - GestorCreditos] Monto de abono inválido ({monto}).");
            return;
        }

        saldoActual += monto;
        OnSaldoCambiado?.Invoke(saldoActual);
        Debug.Log($"[UT 1722 - GestorCreditos] Abonados +{monto} créditos ({motivo}). Saldo actual: {saldoActual}.");
    }
}
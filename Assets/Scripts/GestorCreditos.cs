using System;
using UnityEngine;

public class GestorCreditos : MonoBehaviour
{
    [Header("Configuración Provisional (Acordar con equipo/PO)")]
    [SerializeField] private int saldoInicial = 100;

    private int saldoActual;

    public int SaldoActual => saldoActual;
    public event Action<int> OnSaldoCambiado;

    private void Awake()
    {
        saldoActual = Mathf.Max(0, saldoInicial);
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
            Debug.LogWarning($"[GestorCreditos] Costo inválido ({costo}) para {concepto}.");
            return false;
        }

        if (saldoActual < costo)
        {
            Debug.LogWarning($"[GestorCreditos] Saldo insuficiente ({saldoActual} < {costo}) para {concepto}.");
            return false;
        }

        saldoActual -= costo;
        OnSaldoCambiado?.Invoke(saldoActual);
        Debug.Log($"[GestorCreditos] Descontados {costo} créditos ({concepto}). Saldo restante: {saldoActual}.");
        return true;
    }

    public void AbonarCreditos(int monto, string motivo = "")
    {
        if (monto <= 0) return;

        saldoActual += monto;
        OnSaldoCambiado?.Invoke(saldoActual);
        Debug.Log($"[GestorCreditos] Abonados {monto} créditos ({motivo}). Saldo actual: {saldoActual}.");
    }
}
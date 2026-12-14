using System;
using System.Collections.Generic;
using UnityEngine;

public class VectorRouteMover : MonoBehaviour
{
    [Header("Configuración de movimiento")]
    [SerializeField] private float fallbackSpeed = 3f;
    [SerializeField] private float waypointReachThreshold = 0.05f;
    [SerializeField] private bool rotateTowardsTarget = false;

    [Header("Ruta (puntos en orden)")]
    [SerializeField] private List<Transform> waypointTransforms = new List<Transform>();

    [Header("Pruebas locales (opcional)")]
    [SerializeField] private bool autoStartOnPlay = false;

    private readonly List<Vector2> _waypoints = new List<Vector2>();
    private int _currentIndex = 0;
    private bool _isMoving = false;
    private bool _hasFinishedRoute = false;

#if HAS_STRESS_VECTOR
    private StressVector _stressVector;
#endif

    public bool IsMoving => _isMoving;
    public bool HasFinishedRoute => _hasFinishedRoute;

    public event Action<VectorRouteMover> OnRouteCompleted;

    private void Awake()
    {
#if HAS_STRESS_VECTOR
        _stressVector = GetComponent<StressVector>();
#endif
    }

    private void Start()
    {
        if (autoStartOnPlay && _waypoints.Count == 0 && waypointTransforms.Count > 0)
        {
            InitializeFromTransforms(waypointTransforms);
            StartMovement();
        }
    }

    public void InitializeRoute(IEnumerable<Vector2> routePoints, float? speedOverride = null)
    {
        _waypoints.Clear();
        if (routePoints != null)
        {
            foreach (Vector2 point in routePoints)
            {
                _waypoints.Add(point);
            }
        }

        if (speedOverride.HasValue)
        {
            fallbackSpeed = Mathf.Max(0.01f, speedOverride.Value);
        }

        ResetMovementState();
    }

    public void InitializeFromTransforms(IEnumerable<Transform> points, float? speedOverride = null)
    {
        _waypoints.Clear();
        if (points != null)
        {
            foreach (Transform t in points)
            {
                if (t != null)
                {
                    _waypoints.Add(t.position);
                }
            }
        }

        if (speedOverride.HasValue)
        {
            fallbackSpeed = Mathf.Max(0.01f, speedOverride.Value);
        }

        ResetMovementState();
    }

    public void StartMovement()
    {
        if (_hasFinishedRoute || _waypoints.Count == 0)
        {
            return;
        }

        transform.position = _waypoints[0];
        _currentIndex = 0;
        _isMoving = true;
    }

    public void StopMovement()
    {
        _isMoving = false;
    }

    private void ResetMovementState()
    {
        _currentIndex = 0;
        _isMoving = false;
        _hasFinishedRoute = false;
    }

    private float GetCurrentSpeed()
    {
#if HAS_STRESS_VECTOR
        if (_stressVector != null && _stressVector.Velocidad > 0f)
        {
            return _stressVector.Velocidad;
        }
#endif
        return Mathf.Max(0.01f, fallbackSpeed);
    }

    private void Update()
    {
        if (!_isMoving || _hasFinishedRoute || _waypoints.Count == 0)
        {
            return;
        }

        Vector2 targetPosition = _waypoints[_currentIndex];
        Vector2 currentPosition = transform.position;
        Vector2 direction = targetPosition - currentPosition;

        if (rotateTowardsTarget && direction.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
        }

        float step = GetCurrentSpeed() * Time.deltaTime;
        transform.position = Vector2.MoveTowards(currentPosition, targetPosition, step);

        if (Vector2.Distance(transform.position, targetPosition) <= waypointReachThreshold)
        {
            transform.position = targetPosition;
            _currentIndex++;

            if (_currentIndex >= _waypoints.Count)
            {
                CompleteRouteOnce();
            }
        }
    }

    private void CompleteRouteOnce()
    {
        if (_hasFinishedRoute)
        {
            return;
        }

        _hasFinishedRoute = true;
        _isMoving = false;

#if HAS_STRESS_VECTOR
        if (_stressVector != null)
        {
            _stressVector.FinalizarRecorrido();
            return;
        }
#endif

        OnRouteCompleted?.Invoke(this);
    }

    private void OnDrawGizmos()
    {
        List<Vector2> pointsToDraw = _waypoints.Count > 0 ? _waypoints : GetEditorPoints();
        if (pointsToDraw.Count < 2)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        for (int i = 0; i < pointsToDraw.Count - 1; i++)
        {
            Gizmos.DrawLine(pointsToDraw[i], pointsToDraw[i + 1]);
            Gizmos.DrawSphere(pointsToDraw[i], 0.12f);
        }
        Gizmos.DrawSphere(pointsToDraw[pointsToDraw.Count - 1], 0.15f);
    }

    private List<Vector2> GetEditorPoints()
    {
        List<Vector2> result = new List<Vector2>();
        foreach (Transform t in waypointTransforms)
        {
            if (t != null)
            {
                result.Add(t.position);
            }
        }
        return result;
    }
}
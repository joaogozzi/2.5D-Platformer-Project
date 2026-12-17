using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    #region Variables

    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Follow")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 1f, -10f);
    [SerializeField] private float smoothTime = 0.15f;

    [Header("Dead Zone")]
    [Tooltip("Área ao redor do centro da câmera onde o jogador anda sem a câmera se mexer. " +
             "X = largura, Y = altura (em unidades). A câmera só começa a seguir quando ele sai dessa área.")]
    [SerializeField] private Vector2 deadZoneSize = new Vector2(3f, 2f);

    [Header("Look Ahead")]
    [SerializeField] private bool useLookAhead = true;
    [SerializeField] private float lookAheadDistance = 2f;
    [SerializeField] private float lookAheadSmoothTime = 0.3f;

    private Vector3 followVelocity;
    private Vector3 focusPoint;
    private bool hasFocusPoint;
    private float lookAheadVelocity;
    private float currentLookAheadX;
    private float lastTargetX;

    // Posição "limpa" da câmera (sem tremor). O CameraShake é somado por cima.
    private Vector3 followPosition;
    private bool hasFollowPosition;

    #endregion

    #region Unity Methods

    private void LateUpdate()
    {
        if (!hasFollowPosition)
        {
            followPosition = transform.position;
            hasFollowPosition = true;
        }

        if (target == null)
        {
            transform.position = followPosition + CameraShake.Tick(Time.unscaledDeltaTime);
            return;
        }

        UpdateLookAhead();
        UpdateFocusPoint();

        Vector3 desiredPosition = focusPoint + offset;
        desiredPosition.x += currentLookAheadX;

        followPosition = Vector3.SmoothDamp(followPosition, desiredPosition, ref followVelocity, smoothTime);

        transform.position = followPosition + CameraShake.Tick(Time.unscaledDeltaTime);
    }

    #endregion

    #region Dead Zone

    private void UpdateFocusPoint()
    {
        Vector3 targetPosition = target.position;

        if (!hasFocusPoint)
        {
            focusPoint = targetPosition;
            hasFocusPoint = true;
            return;
        }

        float halfWidth = Mathf.Max(deadZoneSize.x, 0f) * 0.5f;
        float halfHeight = Mathf.Max(deadZoneSize.y, 0f) * 0.5f;

        // O ponto de foco só é empurrado quando o jogador encosta na borda da área.
        float deltaX = targetPosition.x - focusPoint.x;
        if (deltaX > halfWidth)
            focusPoint.x = targetPosition.x - halfWidth;
        else if (deltaX < -halfWidth)
            focusPoint.x = targetPosition.x + halfWidth;

        float deltaY = targetPosition.y - focusPoint.y;
        if (deltaY > halfHeight)
            focusPoint.y = targetPosition.y - halfHeight;
        else if (deltaY < -halfHeight)
            focusPoint.y = targetPosition.y + halfHeight;

        focusPoint.z = targetPosition.z;
    }

    /// <summary>Centraliza a câmera no jogador na hora (ex.: depois de respawn).</summary>
    public void SnapToTarget()
    {
        if (target == null)
            return;

        focusPoint = target.position;
        hasFocusPoint = true;
        followVelocity = Vector3.zero;
        followPosition = focusPoint + offset;
        followPosition.x += currentLookAheadX;
    }

    private void OnDrawGizmosSelected()
    {
        // Mostra a área morta na Scene view (caixa amarela).
        Vector3 center = hasFocusPoint ? focusPoint : (target != null ? target.position : transform.position - offset);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(new Vector3(center.x, center.y, 0f), new Vector3(deadZoneSize.x, deadZoneSize.y, 0f));
    }

    #endregion

    #region Look Ahead

    private void UpdateLookAhead()
    {
        if (!useLookAhead)
        {
            currentLookAheadX = 0f;
            return;
        }

        float deltaX = target.position.x - lastTargetX;

        float targetDirection = Mathf.Abs(deltaX) > 0.001f ? Mathf.Sign(deltaX) : 0f;

        float desiredLookAhead = targetDirection * lookAheadDistance;

        currentLookAheadX = Mathf.SmoothDamp(currentLookAheadX, desiredLookAhead, ref lookAheadVelocity, lookAheadSmoothTime);

        lastTargetX = target.position.x;
    }

    #endregion
}

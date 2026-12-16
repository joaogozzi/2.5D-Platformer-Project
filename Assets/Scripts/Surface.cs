using UnityEngine;

/// <summary>
/// Regra de uma superfície: "Auto" segue a layer do objeto, "Yes"/"No" forçam o comportamento.
/// </summary>
public enum SurfaceRule
{
    Auto,
    Yes,
    No
}

/// <summary>
/// Diz como o player (e os inimigos) devem tratar um collider, independente da layer dele.
///
/// Por padrão (Auto):
///   - Layer Ground: dá para ficar em pé no topo, mas NÃO dá wall jump nas laterais.
///   - Layer Wall:   dá wall jump nas laterais, mas o topo NÃO conta como chão.
///
/// Coloque este componente num bloco (ou num pai de vários blocos) para mudar isso:
///   - Parede cujo topo deve ser chão  -> Stand On Top = Yes
///   - Chão que deve aceitar wall jump -> Wall Jump On Sides = Yes
///
/// Atalhos: Tools > Cardboard Spire > Surfaces.
/// </summary>
[DisallowMultipleComponent]
public class Surface : MonoBehaviour
{
    [Tooltip("O topo deste objeto conta como chão (pular, pousar, inimigos andarem em cima).")]
    public SurfaceRule standOnTop = SurfaceRule.Auto;

    [Tooltip("As laterais deste objeto aceitam wall slide / wall jump.")]
    public SurfaceRule wallJumpOnSides = SurfaceRule.Auto;

    /// <summary>O topo deste collider conta como chão?</summary>
    public static bool CanStandOn(Collider2D collider, LayerMask groundLayers)
    {
        if (collider == null)
            return false;

        Surface surface = collider.GetComponentInParent<Surface>();

        if (surface != null && surface.standOnTop != SurfaceRule.Auto)
            return surface.standOnTop == SurfaceRule.Yes;

        return InMask(collider.gameObject.layer, groundLayers);
    }

    /// <summary>As laterais deste collider aceitam wall jump?</summary>
    public static bool CanWallJump(Collider2D collider, LayerMask wallLayers)
    {
        if (collider == null)
            return false;

        Surface surface = collider.GetComponentInParent<Surface>();

        if (surface != null && surface.wallJumpOnSides != SurfaceRule.Auto)
            return surface.wallJumpOnSides == SurfaceRule.Yes;

        return InMask(collider.gameObject.layer, wallLayers);
    }

    private static bool InMask(int layer, LayerMask mask)
    {
        return (mask.value & (1 << layer)) != 0;
    }

#if UNITY_EDITOR
    // Desenha na Scene as bordas liberadas: verde = chão no topo, ciano = wall jump.
    private void OnDrawGizmos()
    {
        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();

        for (int i = 0; i < colliders.Length; i++)
        {
            Collider2D col = colliders[i];

            if (col.isTrigger || col.GetComponentInParent<Surface>() != this)
                continue;

            Bounds b = col.bounds;
            Vector3 tl = new Vector3(b.min.x, b.max.y, 0f);
            Vector3 tr = new Vector3(b.max.x, b.max.y, 0f);
            Vector3 bl = new Vector3(b.min.x, b.min.y, 0f);
            Vector3 br = new Vector3(b.max.x, b.min.y, 0f);
            Vector3 lift = Vector3.up * 0.03f;

            if (standOnTop == SurfaceRule.Yes)
            {
                Gizmos.color = new Color(0.3f, 1f, 0.3f, 1f);
                Gizmos.DrawLine(tl + lift, tr + lift);
                Gizmos.DrawLine(tl, tr);
            }
            else if (standOnTop == SurfaceRule.No)
            {
                Gizmos.color = new Color(1f, 0.35f, 0.3f, 1f);
                Gizmos.DrawLine(tl, tr);
            }

            if (wallJumpOnSides == SurfaceRule.Yes)
            {
                Vector3 side = Vector3.right * 0.03f;
                Gizmos.color = new Color(0.3f, 0.9f, 1f, 1f);
                Gizmos.DrawLine(tl, bl);
                Gizmos.DrawLine(tl - side, bl - side);
                Gizmos.DrawLine(tr, br);
                Gizmos.DrawLine(tr + side, br + side);
            }
            else if (wallJumpOnSides == SurfaceRule.No)
            {
                Gizmos.color = new Color(1f, 0.35f, 0.3f, 1f);
                Gizmos.DrawLine(tl, bl);
                Gizmos.DrawLine(tr, br);
            }
        }
    }
#endif
}

using UnityEditor;
using UnityEngine;

/// <summary>
/// Atalhos para marcar blocos da cena sem mexer em layer nenhuma.
/// Selecione um ou mais objetos (ou o pai de vários blocos) e use o menu
/// Tools > Cardboard Spire > Surfaces, ou clique com o botão direito na Hierarchy
/// (GameObject > Cardboard Surfaces). Tudo aceita Ctrl+Z.
/// </summary>
public static class SurfaceTools
{
    private const string Menu = "Tools/Cardboard Spire/Surfaces/";
    private const string ContextMenuRoot = "GameObject/Cardboard Surfaces/";

    [MenuItem(Menu + "Top Is Ground (Stand On Top)", false, 100)]
    [MenuItem(ContextMenuRoot + "Top Is Ground (Stand On Top)", false, 0)]
    private static void MakeTopGround() => Apply(top: SurfaceRule.Yes, sides: null, "Top Is Ground");

    [MenuItem(Menu + "Sides Allow Wall Jump", false, 101)]
    [MenuItem(ContextMenuRoot + "Sides Allow Wall Jump", false, 1)]
    private static void MakeSidesWallJump() => Apply(top: null, sides: SurfaceRule.Yes, "Sides Allow Wall Jump");

    [MenuItem(Menu + "Top Is Ground + Sides Allow Wall Jump", false, 102)]
    [MenuItem(ContextMenuRoot + "Top Is Ground + Sides Allow Wall Jump", false, 2)]
    private static void MakeBoth() => Apply(top: SurfaceRule.Yes, sides: SurfaceRule.Yes, "Top + Sides");

    [MenuItem(Menu + "Block Wall Jump On Sides", false, 120)]
    [MenuItem(ContextMenuRoot + "Block Wall Jump On Sides", false, 20)]
    private static void BlockSides() => Apply(top: null, sides: SurfaceRule.No, "Block Wall Jump");

    [MenuItem(Menu + "Reset (Follow Layer)", false, 140)]
    [MenuItem(ContextMenuRoot + "Reset (Follow Layer)", false, 40)]
    private static void ResetSurfaces()
    {
        int removed = 0;

        foreach (GameObject go in Selection.gameObjects)
        {
            Surface surface = go.GetComponent<Surface>();
            if (surface == null)
                continue;

            Undo.DestroyObjectImmediate(surface);
            removed++;
        }

        Debug.Log($"[Surfaces] Removido de {removed} objeto(s). Eles voltam a seguir a layer (Ground = chão, Wall = wall jump).");
    }

    [MenuItem(Menu + "Select All Marked Surfaces", false, 160)]
    private static void SelectAll()
    {
        Surface[] all = Object.FindObjectsByType<Surface>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        GameObject[] gos = new GameObject[all.Length];

        for (int i = 0; i < all.Length; i++)
            gos[i] = all[i].gameObject;

        Selection.objects = gos;
        Debug.Log($"[Surfaces] {all.Length} objeto(s) com regra de superfície.");
    }

    [MenuItem(Menu + "Top Is Ground (Stand On Top)", true)]
    [MenuItem(Menu + "Sides Allow Wall Jump", true)]
    [MenuItem(Menu + "Top Is Ground + Sides Allow Wall Jump", true)]
    [MenuItem(Menu + "Block Wall Jump On Sides", true)]
    [MenuItem(Menu + "Reset (Follow Layer)", true)]
    [MenuItem(ContextMenuRoot + "Top Is Ground (Stand On Top)", true)]
    [MenuItem(ContextMenuRoot + "Sides Allow Wall Jump", true)]
    [MenuItem(ContextMenuRoot + "Top Is Ground + Sides Allow Wall Jump", true)]
    [MenuItem(ContextMenuRoot + "Block Wall Jump On Sides", true)]
    [MenuItem(ContextMenuRoot + "Reset (Follow Layer)", true)]
    private static bool HasSelection() => Selection.gameObjects.Length > 0;

    private static void Apply(SurfaceRule? top, SurfaceRule? sides, string label)
    {
        int changed = 0;
        int noCollider = 0;

        foreach (GameObject go in Selection.gameObjects)
        {
            if (go.GetComponentInChildren<Collider2D>(true) == null)
                noCollider++;

            Surface surface = go.GetComponent<Surface>();

            if (surface == null)
                surface = Undo.AddComponent<Surface>(go);
            else
                Undo.RecordObject(surface, label);

            if (top.HasValue)
                surface.standOnTop = top.Value;

            if (sides.HasValue)
                surface.wallJumpOnSides = sides.Value;

            EditorUtility.SetDirty(surface);
            changed++;
        }

        string msg = $"[Surfaces] '{label}' aplicado em {changed} objeto(s).";
        if (noCollider > 0)
            msg += $" Atenção: {noCollider} deles não têm Collider2D (nem nos filhos) e não terão efeito.";

        Debug.Log(msg);
    }
}

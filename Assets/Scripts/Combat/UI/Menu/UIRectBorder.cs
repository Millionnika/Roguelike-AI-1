using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Лёгкий UI-контур рамки (только по периметру, без заливки центра),
/// который не просвечивает сквозь полупрозрачный фон или CanvasGroup при анимациях.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UIRectBorder : MaskableGraphic
{
    [SerializeField, Min(0.5f)] private float thickness = 1.5f;

    public float Thickness
    {
        get => thickness;
        set
        {
            float clamped = Mathf.Max(0.5f, value);
            if (!Mathf.Approximately(thickness, clamped))
            {
                thickness = clamped;
                SetVerticesDirty();
            }
        }
    }

    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        SetVerticesDirty();
    }

    protected override void OnTransformParentChanged()
    {
        base.OnTransformParentChanged();
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 0.1f || rect.height <= 0.1f)
        {
            return;
        }

        Canvas rootCanvas = canvas;
        float scaleFactor = rootCanvas != null ? Mathf.Max(0.25f, rootCanvas.scaleFactor) : 1f;
        float minPhysicalThickness = 1.35f / scaleFactor;
        float t = Mathf.Min(Mathf.Max(minPhysicalThickness, thickness), rect.width * 0.5f, rect.height * 0.5f);

        float ox0 = rect.xMin;
        float oy0 = rect.yMin;
        float ox1 = rect.xMax;
        float oy1 = rect.yMax;

        float ix0 = ox0 + t;
        float iy0 = oy0 + t;
        float ix1 = ox1 - t;
        float iy1 = oy1 - t;

        // Keep vertex colors neutral white so Graphic.color / CanvasRenderer tints the border accurately without stale vertex bake
        Color32 c = new Color32(255, 255, 255, 255);

        // 0..3: внешний периметр (BL, TL, TR, BR)
        vh.AddVert(new Vector3(ox0, oy0), c, Vector2.zero);
        vh.AddVert(new Vector3(ox0, oy1), c, Vector2.zero);
        vh.AddVert(new Vector3(ox1, oy1), c, Vector2.zero);
        vh.AddVert(new Vector3(ox1, oy0), c, Vector2.zero);

        // 4..7: внутренний периметр (BL, TL, TR, BR)
        vh.AddVert(new Vector3(ix0, iy0), c, Vector2.zero);
        vh.AddVert(new Vector3(ix0, iy1), c, Vector2.zero);
        vh.AddVert(new Vector3(ix1, iy1), c, Vector2.zero);
        vh.AddVert(new Vector3(ix1, iy0), c, Vector2.zero);

        // Левая грань
        vh.AddTriangle(0, 1, 5);
        vh.AddTriangle(0, 5, 4);
        // Верхняя грань
        vh.AddTriangle(1, 2, 6);
        vh.AddTriangle(1, 6, 5);
        // Правая грань
        vh.AddTriangle(2, 3, 7);
        vh.AddTriangle(2, 7, 6);
        // Нижняя грань
        vh.AddTriangle(3, 0, 4);
        vh.AddTriangle(3, 4, 7);
    }
}

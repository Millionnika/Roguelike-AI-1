using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class ShipDestructionPart
{
    public Sprite sprite;
    public Vector2 localPosition;
    public float localScale = 1f;
}

/// <summary>
/// Optional authored debris sprites used by ShipDeathExplosionVfx instead of
/// copying the intact ship's renderers.
/// </summary>
public sealed class ShipDestructionParts : MonoBehaviour
{
    public List<ShipDestructionPart> parts = new List<ShipDestructionPart>();
}
